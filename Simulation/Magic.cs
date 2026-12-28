namespace TickTockTactics;

public static partial class Simulation
{
    private sealed partial class Timeline
    {
        private bool InSquare(Unit u, int? start) =>
            start is not int lane || Position(u).Lane == lane || Position(u).Lane == lane + 1;

        // The 3×2 formation has just two legal squares. Include hidden units.
        // Equal scores prefer the busier square, then the left one.
        private int ChooseSquare(Unit[] enemies, Selector selector)
        {
            if (selector == Selector.Left) return 0;
            if (selector == Selector.Right) return 1;
            var left = enemies.Where(u => InSquare(u, 0)).ToArray();
            var right = enemies.Where(u => InSquare(u, 1)).ToArray();
            if (left.Length == 0) return 1;
            if (right.Length == 0) return 0;
            decimal Health(Unit u) => (decimal)state[u.Id].Hp / state[u.Id].MaxHp;
            decimal Score(Unit[] group) => selector switch
            {
                Selector.Fewest => -group.Length,
                Selector.LowestHealth => -group.Min(Health),
                Selector.HighestHealth => group.Max(Health),
                _ => group.Length
            };
            int compare = Score(right).CompareTo(Score(left));
            return compare > 0 || compare == 0 && right.Length > left.Length ? 1 : 0;
        }

        private Unit? DrawTarget(Unit[] candidates) => candidates.Length switch
        {
            0 => null,
            1 => candidates[0],
            _ => candidates[(int)Next((uint)candidates.Length)]
        };

        private Unit? ChainTarget(Unit primary)
        {
            var origin = Position(primary);
            int Distance(Unit u) => Math.Abs(Position(u).Lane - origin.Lane)
                + Math.Abs((int)Position(u).Rank - (int)origin.Rank);
            var nearest = units.Where(u => Available(u) && u.Side == primary.Side && u.Id != primary.Id)
                .GroupBy(Distance).MinBy(g => g.Key);
            return nearest == null ? null : DrawTarget(nearest.ToArray());
        }

        private void GatherFeedback(Entry cause, Unit victim)
        {
            var s = state[victim.Id];
            if (!s.Collecting) return;
            int bonus = s.Feedback + 25;
            state[victim.Id] = s with { Feedback = bonus };
            events.Add(new(tick, EventKind.Feedback, victim.Id, 0, "Feedback", victim.Id,
                Amount: bonus, CausedBy: cause.ActionId));
        }
    }
}
