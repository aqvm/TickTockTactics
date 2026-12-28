namespace TickTockTactics;

public static partial class Simulation
{
    private sealed partial class Timeline
    {
        private void ReactWithBasic(Entry cause, Unit reactor, Unit target, string reason, int? effectiveness = null)
        {
            if (BasicAgainst(reactor, target) is not { } basic) return;
            SpendReaction(reactor);
            Apply(new(tick, EventKind.Reaction, reactor.Id, 0, reactor.Reaction!.Name, target.Id,
                ++nextAction, cause.Sequence, reason, CausedBy: cause.ActionId,
                Weapon: basic.Name), reactor, target, effectiveness is int percent ? basic with { Effectiveness = percent } : basic);
        }

        // On a voluntary exchange only the initiator provokes. A hostile push
        // instead exposes its victim. Check reach after the formation changes.
        private void ChangeRank(Entry action, Unit mover, bool smoke = false)
        {
            var here = Position(mover);
            var there = here with { Rank = here.Rank == Rank.Front ? Rank.Back : Rank.Front };
            var partner = units.FirstOrDefault(u => u.Side == mover.Side && Position(u) == there);
            if (partner != null && state[partner.Id].Frozen > 0) return;
            if (smoke)
            {
                state[mover.Id] = state[mover.Id] with { Stealth = true, SmokeSpent = !mover.Rotating };
                state[partner!.Id] = state[partner.Id] with { Stealth = true };
            }
            state[mover.Id] = state[mover.Id] with { Cell = there };
            // Keep even a fallen unit's marker in a distinct cell.
            if (partner != null) state[partner.Id] = state[partner.Id] with { Cell = here };
            events.Add(action with { Kind = mover.Id == action.Actor ? EventKind.Swap : EventKind.Move });

            bool Eligible(Unit u) => u.Side != mover.Side && CanReact(u) && Available(mover)
                && u.Reaction?.On == Trigger.EnemyMoved
                && BasicAgainst(u, mover) != null;
            foreach (var turn in Initiative(units.Where(Eligible)))
                if (Eligible(turn.Actor)) ReactWithBasic(action, turn.Actor, mover, "Enemy moved");
        }

        private void FollowUp(Entry action, Unit actor)
        {
            var target = Targets(actor, Target.Basic).FirstOrDefault();
            if (target == null || BasicAgainst(actor, target) is not { } basic) return;
            Apply(action with { Kind = EventKind.FollowUp, Target = target.Id, Weapon = basic.Name },
                actor, target, basic);
        }
    }
}
