namespace TickTockTactics;

public static partial class Simulation
{
    public static Recording Run(Battle input)
    {
        input.Validate();
        return new Timeline(input).Record();
    }

    private sealed partial class Timeline
    {
        private readonly Battle battle;
        private readonly Unit[] units;
        private readonly Dictionary<int, Status> state;
        private readonly List<Entry> events = [];
        private uint random;
        private int nextAction, tick, forecasts;
        private readonly bool projecting;

        public Timeline(Battle input)
        {
            battle = input;
            units = [.. input.Units.OrderBy(u => u.Id)];
            state = units.ToDictionary(u => u.Id, u => new Status(u.Id, u.MaxHp, u.OpeningGauge));
            random = input.Seed;
        }

        private Timeline(Timeline live)
        {
            battle = live.battle;
            units = live.units;
            state = new(live.state);
            tick = live.tick;
            nextAction = live.nextAction;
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
                TakeTurns();
                frames.Add(new(tick, [.. units.Select(u => state[u.Id])]));
                if (Finished() is { } done)
                    return new(battle, done, [.. frames], [.. events], random, forecasts);
                Advance();
            }
        }

        private void Advance()
        {
            tick++;
            foreach (var u in units.Where(Alive))
            {
                var s = state[u.Id];
                state[u.Id] = s with { Gauge = s.Gauge + u.Speed };
            }
        }

        // Fork after gauge gain but before choices. Include this tick and the exact horizon.
        private Prediction[] Project()
        {
            if (projecting) throw new InvalidOperationException("Nested forecast.");
            forecasts++;
            var fork = new Timeline(this);
            while (true)
            {
                fork.TakeTurns();
                if (fork.tick == tick + Battle.TicksPerSecond || fork.Finished() != null) break;
                fork.Advance();
            }
            return [.. fork.events.Where(e => e.Kind == EventKind.Death)
                .Select(e => new Prediction(e.Tick, e.Actor, e.Target!.Value, e.Action))];
        }

        private uint Next(uint count)
        {
            // Mix the seed before the first draw so neighboring seeds can produce different openings.
            unchecked
            {
                uint x = random += 0x9e3779b9u;
                x = (x ^ (x >> 16)) * 0x21f0aaadu;
                x = (x ^ (x >> 15)) * 0x735a2d97u;
                x ^= x >> 15;
                return (uint)(((ulong)x * count) >> 32);
            }
        }

        private void TakeTurns()
        {
            var choices = Decide();
            if (choices.Count == 0) return;
            // A draw is needed only inside a true tie. Shuffle from canonical actor ID order.
            int sequence = 0;
            foreach (var group in choices.GroupBy(c => (c.Actor.Speed, Priority: c.Rule == 0 ? int.MaxValue : c.Rule))
                         .OrderByDescending(g => g.Key.Speed).ThenBy(g => g.Key.Priority))
            {
                var tied = group.ToArray();
                for (int i = tied.Length - 1; i > 0; i--)
                {
                    int j = (int)Next((uint)i + 1);
                    (tied[i], tied[j]) = (tied[j], tied[i]);
                }
                foreach (var choice in tied) Resolve(choice, ++sequence, tied.Length > 1);
            }
        }

        private void Resolve(Choice c, int sequence, bool draw)
        {
            var actor = state[c.Actor.Id];
            var target = state[c.Target.Id];
            var entry = new Entry(tick, EventKind.Chosen, actor.Id, c.Rule, c.Ability.Name,
                target.Id, ++nextAction, sequence, c.Reason + (draw ? " (seeded tie)" : ""), c.Forecast);
            events.Add(entry);
            if (actor.Hp == 0)
            {
                events.Add(entry with { Kind = EventKind.Cancelled, Reason = "Actor died", CausedBy = actor.KilledBy });
                return;
            }
            // Carry fractional progress, never bank a turn or retarget after simultaneous choices.
            state[actor.Id] = actor with { Gauge = actor.Gauge - Battle.FullGauge };
            if (target.Hp == 0)
            {
                events.Add(entry with { Kind = EventKind.Cancelled, Reason = "Target died", CausedBy = target.KilledBy });
                return;
            }
            foreach (var effect in c.Ability.Effects)
            {
                var before = state[target.Id];
                int amount = effect.Amount;
                if (effect.BonusRoll > 0) amount += (int)Next((uint)effect.BonusRoll + 1);
                bool heal = effect.Kind == EffectKind.Heal;
                int hp = heal ? (int)Math.Min(c.Target.MaxHp, (long)before.Hp + amount) : Math.Max(0, before.Hp - amount);
                state[target.Id] = before with { Hp = hp, KilledBy = hp == 0 ? entry.ActionId : null };
                var impact = entry with { Kind = heal ? EventKind.Heal : EventKind.Damage,
                    Before = before.Hp, After = hp, Amount = amount, Forecast = null };
                events.Add(impact);
                if (hp != 0) continue;
                events.Add(impact with { Kind = EventKind.Death });
                break;
            }
        }
    }
}
