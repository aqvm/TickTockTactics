namespace TickTockTactics;

public static partial class Simulation
{
    private sealed partial class Timeline
    {
        private Cell Position(Unit unit) => state[unit.Id].Cell;

        private bool CanBackstab(Unit actor, Unit enemy) =>
            actor.Backstab && actor.Side != enemy.Side && !state[actor.Id].TargetedBy.Contains(enemy.Id);

        private Ability? BasicAgainst(Unit actor, Unit enemy)
        {
            if (actor.Basic.Target is not (Target.Melee or Target.Ranged)) return null;
            if (Targets(actor, actor.Basic.Target).Contains(enemy)) return actor.Basic;
            return actor.AlternateBasic is { } alternate && Targets(actor, alternate.Target).Contains(enemy)
                ? alternate : null;
        }

        private void Reveal(Unit unit, string reason)
        {
            var s = state[unit.Id];
            if (!s.Stealth) return;
            state[unit.Id] = s with { Stealth = false };
            events.Add(new(tick, EventKind.Revealed, unit.Id, 0, "Stealth", unit.Id, Reason: reason));
        }

        private void SpendReaction(Unit unit)
        {
            Reveal(unit, "Reaction");
            state[unit.Id] = state[unit.Id] with { ReactionReady = false };
        }

        private void BeginTurn(Unit actor, Status s)
        {
            if (s.Slow is { } slow)
            {
                s = s with { Ailments = slow.Turns > 1
                    ? s.Ailments.Replace(slow, slow with { Turns = slow.Turns - 1 })
                    : s.Ailments.Remove(slow) };
                if (slow.Turns == 1)
                    events.Add(new(tick, EventKind.Expired, slow.Source, 0, slow.Name, actor.Id, CausedBy: slow.ActionId));
            }
            state[actor.Id] = s with { Hasten = 0, LinkedAlly = null, Haste = false, Collecting = false, TurnsTaken = s.TurnsTaken + 1 };
            Reveal(actor, "Turn");
        }

        private void Slow(Entry attack, Unit victim, int turns)
        {
            var s = state[victim.Id];
            var slow = new Affliction("Caltrops", 1, 0, tick, 0, attack.Actor, attack.ActionId!.Value, turns);
            state[victim.Id] = s with { Ailments = s.Slow is { } old
                ? s.Ailments.Replace(old, slow) : s.Ailments.Add(slow) };
            events.Add(attack with { Kind = EventKind.Slowed, Target = victim.Id, Amount = turns });
        }

        // Mercy and Opportunist share one initiative draw. A preceding responder can
        // heal, kill or reveal a target, or spend another responder's reaction.
        private void ThresholdReactions(Entry cause, Unit patient, bool crossed)
        {
            bool Eligible(Unit u)
            {
                var s = state[patient.Id];
                if (!Available(patient) || !CanReact(u)) return false;
                return u.Reaction?.On switch
                {
                    Trigger.AllyInDanger => u.Id != patient.Id && u.Side == patient.Side && 4L * s.Hp < s.MaxHp,
                    Trigger.Opportunity => crossed && u.Side != patient.Side && 10L * s.Hp < 3L * s.MaxHp &&
                        BasicAgainst(u, patient) != null,
                    _ => false
                };
            }
            foreach (var turn in Initiative(units.Where(Eligible)))
            {
                var u = turn.Actor;
                if (!Eligible(u)) continue;
                if (u.Reaction!.On == Trigger.AllyInDanger)
                {
                    React(cause, u, patient, Trigger.AllyInDanger);
                    continue;
                }
                ReactWithBasic(cause, u, patient, "Enemy fell below 30%", effectiveness: 25);
            }
        }
    }
}
