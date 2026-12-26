namespace TickTockTactics;

public static partial class Simulation
{
    private sealed partial class Timeline
    {
        private bool SupportsActive(Unit u) => Alive(u) && (!u.StandardBearer || state[u.Id].FlagRaised);

        private bool Active(Unit u, StandardSupport support) =>
            (u.Standard & support) != 0 && SupportsActive(u);

        // Keep the multiplier unrounded. Round only the final value, never each stack.
        private static int Scale(int value, decimal multiplier) => RoundAmount(value * multiplier);

        private static int RoundAmount(decimal value) =>
            (int)Math.Min(int.MaxValue, decimal.Round(value, 0, MidpointRounding.AwayFromZero));

        private int Speed(Unit u)
        {
            int standards = units.Count(a => a.Id != u.Id && a.Side == u.Side && Active(a, StandardSupport.Defend));
            var s = state[u.Id];
            long rate = s.Hasten + (long)Scale(u.Speed, s.Rally * (1m + 0.10m * standards));
            return (int)Math.Clamp(rate + (s.Haste ? 5 : 0) - (s.Slow == null ? 0 : 5), 1, Battle.FullGauge);
        }

        private void Lead(Entry action, Unit actor)
        {
            foreach (var ally in Neighbors(actor))
            {
                var s = state[ally.Id];
                int gain = 5 * Battle.TicksPerSecond;
                state[ally.Id] = s with { Gauge = s.Gauge + gain };
                events.Add(action with { Kind = EventKind.ReadinessGained, Action = "Lead by Example",
                    Target = ally.Id, Before = s.Gauge, After = s.Gauge + gain, Amount = gain });
            }
        }

        private void Rally(Entry cause, Unit fallen)
        {
            // All fatalities of the Hit are known. Each dead bearer gets only their own
            // farewell, even when their ordinary reaction was already spent.
            foreach (var bearer in units)
            {
                if (Silent(bearer) || bearer.Side != fallen.Side || bearer.Reaction?.On != Trigger.Fallen) continue;
                bool farewell = bearer.Id == fallen.Id;
                var b = state[bearer.Id];
                if (!farewell && !CanReact(bearer)) continue;
                SpendReaction(bearer);
                int percent = farewell ? 10 : 5;
                events.Add(new(tick, EventKind.Rally, bearer.Id, 0, bearer.Reaction.Name, fallen.Id,
                    ++nextAction, cause.Sequence, farewell ? "Bearer fell" : "Ally fell",
                    Amount: percent, CausedBy: cause.ActionId));
                foreach (var ally in units.Where(u => u.Side == fallen.Side && Available(u)))
                {
                    var s = state[ally.Id];
                    decimal factor = s.Rally * (1m + percent / 100m);
                    int max = Scale(ally.MaxHp, factor);
                    int hp = max - (s.MaxHp - s.Hp);
                    state[ally.Id] = s with { Rally = factor, MaxHp = max, Hp = hp };
                    events.Add(new(tick, EventKind.RallyGain, bearer.Id, 0, bearer.Reaction.Name, ally.Id,
                        nextAction, cause.Sequence, Before: s.Hp, After: hp, Amount: max - s.MaxHp,
                        Bonus: new(max, Speed(ally), factor)));
                }
            }
        }

        private bool AvoidAreaHit(Entry attack, Unit target)
        {
            var s = state[target.Id];
            if (s.CoverSpent || !Active(target, StandardSupport.Cover)) return false;
            state[target.Id] = s with { CoverSpent = true };
            events.Add(attack with { Kind = EventKind.Avoided, Action = "Take Cover!", Target = target.Id });
            return true;
        }
    }
}
