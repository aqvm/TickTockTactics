namespace TickTockTactics;

public static partial class Simulation
{
    private sealed partial class Timeline
    {
        private IEnumerable<Unit> Targets(Unit actor, Target target)
        {
            if (target == Target.Self) return [actor];
            if (target == Target.Formation) return Neighbors(actor).Any() ? [actor] : [];
            var here = Position(actor);
            var living = units.Where(Available);
            var allies = living.Where(u => u.Side == actor.Side);
            if (target == Target.Partner)
                return allies.Where(u => u.Id != actor.Id && Position(u).Lane == here.Lane);
            if (target == Target.Behind)
                return here.Rank == Rank.Front ? allies.Where(u => Position(u) == new Cell(here.Lane, Rank.Back)) : [];
            if (target == Target.Basic)
                return Targets(actor, actor.Basic.Target).Concat(actor.AlternateBasic is { } second
                    ? Targets(actor, second.Target) : []).DistinctBy(u => u.Id);
            if (target is Target.Ally or Target.AdjacentAlly or Target.OtherAlly)
                return allies.Where(u => target == Target.Ally || (target == Target.OtherAlly ? actor.Id != u.Id : here.Adjacent(Position(u))))
                    .OrderBy(u => (decimal)state[u.Id].Hp / state[u.Id].MaxHp).ThenBy(u => u.Id);

            var enemies = living.Where(u => u.Side != actor.Side);
            if (target is Target.AllEnemies or Target.Square) return enemies;
            if (target == Target.LeadingRank)
            {
                var rank = enemies.Any(u => Position(u).Rank == Rank.Front) ? Rank.Front : Rank.Back;
                return enemies.Where(u => Position(u).Rank == rank);
            }
            if (target == Target.FrontEnemies) return enemies.Where(u => Position(u).Rank == Rank.Front);
            enemies = enemies.Where(u => !state[u.Id].Stealth);
            if (target == Target.Ranged) return enemies;
            if (here.Rank == Rank.Back &&
                units.Any(u => Alive(u) && u.Side == actor.Side && Position(u) == new Cell(here.Lane, Rank.Front))) return [];

            return units.Where(u => Alive(u) && actor.Side != u.Side && !state[u.Id].Stealth).OrderBy(u => Math.Abs(Position(u).Lane - here.Lane))
                .ThenBy(u => Position(u).Lane).ThenBy(u => Position(u).Rank).Take(1).Where(Available);
        }

        private sealed record Choice(int Rule, Ability Ability, Unit Target, string Reason, Prediction? Forecast, string? Weapon, int? AreaStart);

        private IEnumerable<Unit> Companions(Unit actor) =>
            units.Where(u => u.Side == actor.Side && u.Id != actor.Id && Available(u));

        private IEnumerable<Unit> Legal(Unit actor, Ability ability)
        {
            if (!actor.Rotating && state[actor.Id].SmokeSpent && ability.Effects.Any(e => e.Kind == EffectKind.SwapAndHide)) return [];
            if (ability.Effects.Any(e => e.Kind == EffectKind.Stitch) && stitches[(int)actor.Side] > 0) return [];
            if (ability.Effects.Any(e => e.Kind == EffectKind.Hasten) && !Companions(actor).Any()) return [];
            var legal = Targets(actor, ability.Target);
            return ability.Effects.Any(e => e.Kind == EffectKind.Purify)
                ? legal.Where(u => state[u.Id].Ailments.Count > 0) : legal;
        }

        // Selection is evaluated at the observation point, but the actual cast
        // must still have a legal target in the live formation.
        private Choice? Evaluate(Timeline live, Unit actor, int rule, Order order, out string reason)
        {
            bool fallback = rule == 0;
            var ability = order.Ability;
            var legal = live.Legal(actor, ability);
            int? areaStart = null;
            if (ability.Target == Target.Square)
            {
                areaStart = ChooseSquare(Targets(actor, Target.Square).ToArray(), order.Select);
                legal = legal.Where(u => live.InSquare(u, areaStart));
            }
            var candidates = (order.Select switch
            {
                Selector.LowestHealth => legal.OrderBy(u => (decimal)state[u.Id].Hp / state[u.Id].MaxHp),
                Selector.HighestHealth => legal.OrderByDescending(u => (decimal)state[u.Id].Hp / state[u.Id].MaxHp),
                Selector.NextReady => legal.OrderBy(u => Math.Max(0,
                    (Battle.FullGauge - state[u.Id].Gauge + Speed(u) - 1) / Speed(u))).ThenByDescending(u => Speed(u)),
                Selector.Self => legal.Where(u => u.Id == actor.Id),
                _ => legal
            }).ToArray();
            // Smoke Bomb trades places with a partner, but responds to danger to its user.
            bool escape = ability.Target == Target.Behind;
            Unit? chosen;
            if (order.When == Condition.LethalWithinSecond)
            {
                chosen = candidates.FirstOrDefault(u => state[escape ? actor.Id : u.Id].Hp == 0);
                reason = "Lethal threat";
            }
            else if (order.When == Condition.Preparing)
            {
                chosen = state[actor.Id].Preparing ? candidates.FirstOrDefault() : null;
                reason = chosen == null ? "Not stitching" : "Finish Stitch";
            }
            else if (order.When == Condition.Unhastened)
            {
                int count = Companions(actor).Count(u => state[u.Id].Hasten == 0);
                chosen = count >= order.Threshold ? candidates.FirstOrDefault() : null;
                reason = $"{count} without Hasten";
            }
            else if (order.When == Condition.AreaCount)
            {
                int count = Targets(actor, Target.Square).Count(u => InSquare(u, areaStart));
                chosen = count >= order.Threshold ? candidates.FirstOrDefault() : null;
                reason = $"{count} in area, need {order.Threshold}";
            }
            else if (order.When == Condition.FeedbackAtLeast)
            {
                chosen = state[actor.Id].Feedback >= order.Threshold ? candidates.FirstOrDefault() : null;
                reason = $"Feedback +{state[actor.Id].Feedback}%, need {order.Threshold}%";
            }
            else if (order.When == Condition.OddTurn)
            {
                chosen = state[actor.Id].TurnsTaken % 2 == 0 ? candidates.FirstOrDefault() : null;
                reason = chosen == null ? "Even turn" : "Odd turn";
            }
            else if (order.When == Condition.BasicUnavailable)
            {
                chosen = Targets(actor, Target.Basic).Any() ? null : candidates.FirstOrDefault();
                reason = chosen == null ? "Basic available" : "Basic unavailable";
            }
            else if (order.When == Condition.Backstab)
            {
                chosen = candidates.FirstOrDefault(u => CanBackstab(actor, u));
                reason = chosen == null ? "No opening" : "Backstab available";
            }
            else if (order.When is Condition.Slowed or Condition.NotSlowed)
            {
                bool slowed = order.When == Condition.Slowed;
                chosen = candidates.FirstOrDefault(u => (state[u.Id].Slow != null) == slowed);
                reason = (chosen != null) == slowed ? "Caltrops active" : "No Caltrops";
            }
            else if (order.When == Condition.PoisonStacks)
            {
                chosen = candidates.FirstOrDefault(u => state[u.Id].Poison?.Stacks >= order.Threshold);
                reason = chosen == null ? "Not enough Poison" : $"Poison at least {order.Threshold}";
            }
            else if (order.When == Condition.WithoutSanctuary)
            {
                chosen = candidates.FirstOrDefault(u => !state[u.Id].Sanctuary);
                reason = chosen == null ? "Already warded" : "No Sanctuary";
            }
            else if (order.When == Condition.Unprotected)
            {
                chosen = candidates.FirstOrDefault(u => state[u.Id].HitsLeft == 0);
                reason = chosen == null ? "Already protected" : "No protection";
            }
            else if (order.When == Condition.GaugeAtLeast)
            {
                chosen = candidates.FirstOrDefault(u => state[u.Id].Gauge * 100 >= Battle.FullGauge * order.Threshold);
                reason = chosen == null ? "Readiness below threshold" : $"Readiness at least {order.Threshold}";
            }
            else if (order.When == Condition.BelowPercent)
            {
                chosen = candidates.FirstOrDefault(u =>
                {
                    var subject = state[escape ? actor.Id : u.Id];
                    return 100L * subject.Hp < (long)subject.MaxHp * order.Threshold;
                });
                reason = chosen == null ? $"None below {order.Threshold}%" : $"Below {order.Threshold}%";
            }
            else
            {
                chosen = candidates.FirstOrDefault();
                reason = actor.StandardBearer ? "Automatic" : fallback ? "Basic attack" : "Always";
            }


            if (chosen == null)
            {
                if (candidates.Length == 0) reason = state[actor.Id].SmokeSpent && ability.Effects.Any(e => e.Kind == EffectKind.SwapAndHide)
                    ? "Smoke Bomb spent" : "No legal target";
                return null;
            }
            string? weapon = null;
            if (ability.Target == Target.Basic)
            {
                var basic = live.BasicAgainst(actor, chosen)!;
                if (!fallback) weapon = basic.Name;
                ability = fallback ? basic : basic with { Name = ability.Name, Exploit = ability.Exploit };
            }
            return new(rule, ability, chosen, reason, null, weapon, areaStart);
        }

        private Choice? Decide(Unit actor, Turn[] turns, int position)
        {
            Choice?[]? predictions = null;
            for (int i = 0; i <= actor.Orders.Length; i++)
            {
                bool fallback = i == actor.Orders.Length;
                int rule = fallback ? 0 : i + 1;
                Order order = fallback ? new(actor.AlternateBasic == null ? actor.Basic :
                    actor.Basic with { Target = Target.Basic }) : actor.Orders[i];
                string reason;
                Choice? choice;
                if (order.Predictive)
                {
                    predictions ??= Project(actor, turns, position);
                    choice = predictions[i];
                    reason = "No match before next turn";
                }
                else choice = Evaluate(this, actor, rule, order, out reason);
                if (choice != null) return choice;
                events.Add(new(tick, EventKind.Skipped, actor.Id, rule, order.Ability.Name, Reason: reason));
            }
            return null;
        }
    }
}
