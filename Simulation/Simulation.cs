using System.Collections.Immutable;

namespace TickTockTactics;

public static partial class Simulation
{
    public static Recording Run(Battle input)
    {
        input.Validate();
        return new Timeline(input).Record();
    }

    // Only immutable definitions and immutable per-unit records cross the fork boundary.
    private sealed partial class Timeline
    {
        private readonly Battle battle;
        private readonly Unit[] units;
        private readonly Dictionary<int, Status> state;
        private readonly List<Entry> events = [];
        private uint random;
        private int nextCast;
        private int tick;
        private int forecasts;
        private readonly bool projecting;

        public Timeline(Battle input)
        {
            battle = input;
            units = [.. input.Units.OrderBy(u => u.Id)];
            state = units.ToDictionary(u => u.Id, u => new Status(u.Id, u.MaxHp, 0, null));
            random = input.Seed;
        }

        private Timeline(Timeline live)
        {
            battle = live.battle;
            units = live.units;
            state = new(live.state);
            tick = live.tick;
            nextCast = live.nextCast;
            random = live.random;
            projecting = true;
        }

        private bool Alive(Unit u) => state[u.Id].Hp > 0;

        private Outcome? Finished()
        {
            if (!units.Any(u => u.Side == Side.Company && Alive(u))) return Outcome.OppositionWon;
            if (!units.Any(u => u.Side == Side.Opposition && Alive(u))) return Outcome.CompanyWon;
            if (tick == battle.EndTick)
                return tick == 1800 ? Outcome.Timeout : Outcome.ObservationEnded;
            return null;
        }

        public Recording Record()
        {
            List<Frame> frames = [];
            while (true)
            {
                Resolve();
                var result = Finished();
                if (result is null) Decide();
                frames.Add(new(tick, [.. units.Select(u => state[u.Id])]));
                if (result is { } done)
                    return new(battle, done, [.. frames], [.. events], random, forecasts);
                tick++;
            }
        }

        // Enter after this tick's impacts. Include impacts exactly one second away.
        private Prediction[] Project()
        {
            if (projecting) throw new InvalidOperationException("Nested forecast.");
            forecasts++;
            var fork = new Timeline(this);
            while (fork.tick < tick + Battle.TicksPerSecond && fork.Finished() is null)
            {
                fork.Decide();
                fork.tick++;
                fork.Resolve();
            }
            return [.. fork.events.Where(e => e.Kind == EventKind.Death)
                .Select(e => new Prediction(e.Tick, e.Actor, e.Target!.Value, e.Action))];
        }

        private void Resolve()
        {
            // Materialize before interrupts, deaths or the last effect clear a pending cast.
            var impacts = units.Select(u => state[u.Id].Pending).OfType<Cast>()
                .Where(c => c.Due == tick)
                .SelectMany(c => c.Ability.Effects.Select(effect => (Cast: c, Effect: effect)))
                .OrderBy(x => x.Effect.Kind).ThenBy(x => x.Cast.Actor).ThenBy(x => x.Cast.Id)
                .ToArray();

            foreach (var (cast, effect) in impacts)
            {
                if (state[cast.Actor].Pending != cast) continue;
                var actor = units.Single(u => u.Id == cast.Actor);
                if (!Targets(actor, cast.Ability.Target).Any(u => u.Id == cast.Target))
                {
                    if (state[cast.Target].Hp == 0)
                    {
                        Cancel(cast, "Target died", state[cast.Target].KilledByCast);
                    }
                    else Cancel(cast, "Target out of reach");
                    continue;
                }
                Apply(cast, effect);
            }

            foreach (var u in units)
                if (state[u.Id].Pending?.Due == tick)
                    state[u.Id] = state[u.Id] with { Pending = null };
        }

        private void Cancel(Cast c, string reason, int? cause = null)
        {
            state[c.Actor] = state[c.Actor] with { Pending = null };
            events.Add(new(tick, EventKind.Cancelled, c.Actor, c.Rule, c.Ability.Name,
                c.Target, c.Id, c.Due, reason, After: state[c.Target].Hp, CausedBy: cause));
        }

        private void Apply(Cast c, Effect effect)
        {
            var target = state[c.Target];
            Entry Impact(EventKind kind) => new(tick, kind, c.Actor, c.Rule, c.Ability.Name,
                c.Target, c.Id, c.Due, Before: target.Hp, After: state[c.Target].Hp);

            if (effect.Kind == EffectKind.Interrupt)
            {
                events.Add(Impact(EventKind.Interrupted) with
                    { Reason = target.Pending is null ? "No active cast" : target.Pending.Ability.Name });
                if (target.Pending is { } pending) Cancel(pending, "Interrupted", c.Id);
                return;
            }

            int amount = effect.Amount;
            if (effect.BonusRoll > 0)
            {
                random = unchecked(1664525u * random + 1013904223u);
                amount += (int)(((ulong)random * ((uint)effect.BonusRoll + 1)) >> 32);
            }
            bool heal = effect.Kind == EffectKind.Heal;
            int maximum = units.Single(u => u.Id == c.Target).MaxHp;
            int hp = heal ? (int)Math.Min(maximum, (long)target.Hp + amount) : Math.Max(0, target.Hp - amount);
            state[c.Target] = target with { Hp = hp };
            events.Add(Impact(heal ? EventKind.Heal : EventKind.Damage) with { Amount = amount });
            if (hp != 0) return;
            state[c.Target] = state[c.Target] with { KilledByCast = c.Id };
            events.Add(Impact(EventKind.Death));
            if (target.Pending is { } lost) Cancel(lost, "Caster died", c.Id);
        }
    }
}
