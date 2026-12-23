namespace TickTockTactics;

public static partial class Simulation
{
    private sealed partial class Timeline
    {
        private IEnumerable<Unit> Targets(Unit actor, Target target)
        {
            var living = units.Where(Alive);
            var allies = living.Where(u => u.Side == actor.Side);
            if (target is Target.Ally or Target.AdjacentAlly)
                return allies.Where(u => target == Target.Ally || actor.Cell.Adjacent(u.Cell))
                    .OrderBy(u => (decimal)state[u.Id].Hp / u.MaxHp).ThenBy(u => u.Id);

            var enemies = living.Where(u => u.Side != actor.Side);
            if (target == Target.Ranged) return enemies;
            if (actor.Cell.Rank == Rank.Back &&
                allies.Any(u => u.Cell == new Cell(actor.Cell.Lane, Rank.Front))) return [];

            return enemies.OrderBy(u => Math.Abs(u.Cell.Lane - actor.Cell.Lane))
                .ThenBy(u => u.Cell.Lane).ThenBy(u => u.Cell.Rank).Take(1);
        }

        private void Decide()
        {
            Prediction[]? deaths = null;
            List<Cast> decisions = [];
            foreach (var actor in units)
            {
                var current = state[actor.Id];
                if (current.Hp == 0 || current.ReadyAt > tick || current.Pending != null) continue;
                for (int i = 0; i <= actor.Orders.Length; i++)
                {
                    bool fallback = i == actor.Orders.Length;
                    int rule = fallback ? 0 : i + 1;
                    Order order = fallback ? new(actor.Basic) : actor.Orders[i];
                    if (order.Ability is not { } ability)
                    {
                        events.Add(new(tick, EventKind.Wait, actor.Id, rule, "Wait", Reason: "Explicit wait"));
                        break;
                    }
                    if (projecting && order.When == Condition.LethalWithinSecond) continue;

                    var candidates = Targets(actor, ability.Target).ToArray();
                    Prediction? prediction = null;
                    Unit? chosen;
                    string reason;
                    if (order.When == Condition.LethalWithinSecond)
                    {
                        deaths ??= Project();
                        prediction = deaths.FirstOrDefault(d => candidates.Any(u => u.Id == d.Victim));
                        chosen = candidates.FirstOrDefault(u => u.Id == prediction?.Victim);
                        reason = prediction is null ? "No lethal threat within 20 ticks" : "Lethal threat";
                    }
                    else if (order.When == Condition.BelowPercent)
                    {
                        chosen = candidates.FirstOrDefault(u =>
                            100L * state[u.Id].Hp < (long)u.MaxHp * order.Threshold);
                        reason = chosen == null ? $"None below {order.Threshold}%" : $"Below {order.Threshold}%";
                    }
                    else
                    {
                        chosen = candidates.FirstOrDefault();
                        reason = fallback ? "Basic attack" : "Always";
                    }

                    if (chosen == null)
                    {
                        if (candidates.Length == 0) reason = "No legal target";
                        events.Add(new(tick, fallback ? EventKind.Wait : EventKind.Skipped,
                            actor.Id, rule, ability.Name, Reason: reason));
                        continue;
                    }

                    var cast = new Cast(++nextCast, actor.Id, rule, ability, chosen.Id, tick + ability.CastTicks);
                    decisions.Add(cast);
                    events.Add(new(tick, EventKind.Cast, actor.Id, rule, ability.Name,
                        chosen.Id, cast.Id, cast.Due, reason, prediction));
                    break;
                }
            }

            // No actor can observe another actor's new choice during this decision phase.
            foreach (var c in decisions)
                state[c.Actor] = state[c.Actor] with { Pending = c, ReadyAt = c.Due + c.Ability.RecoveryTicks };
        }
    }
}
