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
        private readonly int[] stitches = new int[2];
        private bool Available(Unit u) => Alive(u) && state[u.Id].Frozen == 0;
        private bool Silent(Unit u) => observer != null && (u.Rotating && u.Premonition || u.Orders.Any(o => o.Predictive));
        private bool CanReact(Unit u) => Available(u) && !Silent(u) && state[u.Id].ReactionReady;

        public Timeline(Battle input)
        {
            battle = input;
            units = [.. input.Units.OrderBy(u => u.Id)];
            state = units.ToDictionary(u => u.Id, u => new Status(u.Id, u.MaxHp, u.OpeningGauge, u.Reaction != null) { MaxHp = u.MaxHp, Cell = u.Cell,
                Stealth = u.Hooded && units.Any(a => a.Side == u.Side && a.Id != u.Id) });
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
            stitches = (int[])live.stitches.Clone();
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
                frames.Add(new(tick, [.. units.Select(u => state[u.Id] with { Speed = Speed(u) })], stitches[0], stitches[1]));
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
                if (s.Frozen > 0)
                {
                    state[u.Id] = s with { Frozen = s.Frozen - 1 };
                    if (s.Frozen == 1) events.Add(new(tick, EventKind.Thawed, u.Id, 0, "Stasis", u.Id));
                    continue;
                }
                state[u.Id] = s with { Gauge = s.Gauge + Speed(u) };
            }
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

        private readonly record struct Turn(Unit Actor, bool Tied, int Speed);

        private void TakeTurns()
        {
            Observe();
            var turns = Initiative(units.Where(u => Available(u) && state[u.Id].Gauge >= Battle.FullGauge));
            // Freeze eligibility before any mid-tick Benediction grants.
            TickAilments();
            ResolveTurns(turns, 0);
        }

        private Turn[] Initiative(IEnumerable<Unit> eligible)
        {
            var ready = eligible.Select(u => new Turn(u, false, Speed(u))).OrderByDescending(t => t.Speed).ToArray();
            var turns = new Turn[ready.Length];
            for (int start = 0, end; start < ready.Length; start = end)
            {
                end = start + 1;
                while (end < ready.Length && ready[end].Speed == ready[start].Speed) end++;
                for (int i = end - 1; i > start; i--)
                {
                    int j = start + (int)Next((uint)(i - start + 1));
                    (ready[i], ready[j]) = (ready[j], ready[i]);
                }
                for (int i = start; i < end; i++) turns[i] = ready[i] with { Tied = end > start + 1 };
            }
            return turns;
        }

        private void ResolveTurns(Turn[] turns, int start)
        {
            for (int i = start; i < turns.Length; i++)
            {
                if (horizon || observer != null && !Alive(observer)) return;
                var actor = turns[i].Actor;
                var current = state[actor.Id];
                if (current.Hp == 0)
                {
                    events.Add(new(tick, EventKind.Cancelled, actor.Id, 0, "Turn",
                        Sequence: i + 1, Reason: "Actor died", CausedBy: current.KilledBy));
                    continue;
                }
                if (!units.Any(u => Alive(u) && u.Side != actor.Side)) return;
                // A faster actor can displace this turn with Shield Bash.
                if (current.Frozen > 0) continue;
                if (current.Gauge < Battle.FullGauge)
                {
                    events.Add(new(tick, EventKind.Delayed, actor.Id, 0, "Turn",
                        Sequence: i + 1, Reason: "Readiness below 100"));
                    continue;
                }
                if (actor == observer && observerSkipped) { horizon = true; return; }
                bool silent = Silent(actor);
                if (actor == observer) observerSkipped = true;
                var play = actor == observer && forced != null ? forced :
                    !silent && actor.Rotating ? PickSlot(actor, turns, i) : null;
                if (play != null)
                {
                    silent = false;
                    int mask = current.SpentSlots | play.Bit;
                    current = current with { SpentSlots = mask == 15 ? 0 : mask };
                }
                var choice = play != null ? play.Cast : silent ? null : Decide(actor, turns, i);
                BeginTurn(actor, current with { Gauge = current.Gauge - Battle.FullGauge,
                    ReactionReady = actor.Reaction != null, CoverSpent = false });
                if (current.Preparing && choice?.Ability.Effects.Any(e => e.Kind == EffectKind.Stitch) != true)
                    Unravel(actor);
                if (silent) { Observe(); continue; }
                if (choice == null)
                {
                    events.Add(new(tick, EventKind.Forfeit, actor.Id, 0, actor.Basic.Name,
                        Sequence: i + 1, Reason: "No legal target", InitiativeSpeed: turns[i].Speed,
                        Slot: play?.Number ?? 0, Scheduled: play?.Scheduled, Vision: play?.Vision));
                    continue;
                }

                var entry = new Entry(tick, EventKind.Chosen, actor.Id, choice.Rule, choice.Ability.Name,
                    choice.Target.Id, ++nextAction, i + 1, choice.Reason + (turns[i].Tied ? " (seeded tie)" : ""), choice.Forecast,
                    InitiativeSpeed: turns[i].Speed, Weapon: choice.Weapon, AreaStart: choice.AreaStart,
                    Slot: play?.Number ?? 0, Scheduled: play?.Scheduled, Vision: play?.Vision);
                Apply(entry, actor, choice.Target, choice.Ability);
                if (Alive(actor) && Active(actor, StandardSupport.Lead)) Lead(entry, actor);
                Observe();
            }
        }
    }
}
