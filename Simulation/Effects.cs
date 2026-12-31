namespace TickTockTactics;

public static partial class Simulation
{
    private sealed partial class Timeline
    {
        private void Apply(Entry action, Unit actor, Unit target, Ability ability)
        {
            bool area = ability.Target is Target.AllEnemies or Target.FrontEnemies or Target.LeadingRank or Target.Square;
            if (area) action = action with { Target = null };
            var source = state[actor.Id];
            bool blessed = false;
            bool offensive = actor.Side != target.Side &&
                ability.Effects.Any(e => e.Kind == EffectKind.Damage);
            bool magical = offensive && ability.Effects.Any(e => e.Kind == EffectKind.Damage && e.Type == DamageType.Magical);
            if (offensive) action = action with { ChargePercent = source.ChargePercent };
            if (magical) action = action with { Feedback = source.Feedback };
            events.Add(action);
            if (!area && offensive)
                state[target.Id] = state[target.Id] with { TargetedBy = state[target.Id].TargetedBy.Add(actor.Id) };
            // Steel belongs to the next attack, including a reaction. Interpose still
            // boosts the next ordinary offensive action.
            bool empowered = offensive && action.Kind is EventKind.Chosen or EventKind.FollowUp && source.Empowered;
            int stored = offensive ? source.StoredDamage : 0;
            if (offensive)
                state[actor.Id] = source with
                {
                    Empowered = source.Empowered && !empowered, Prevented = 0,
                    ChargePercent = 100, Feedback = magical ? 0 : source.Feedback
                };

            // Divide the flat bonus once. Odd points go to the earlier attacks.
            if (ability.Exploit && ability.Target == Target.Ranged)
            {
                state[actor.Id] = state[actor.Id] with { Haste = true };
                events.Add(action with { Kind = EventKind.Haste, Target = actor.Id, Amount = 5 });
            }
            for (int i = 0; i < ability.Attacks && Available(actor) && (area || Available(target)); i++)
            {
                int extra = stored / ability.Attacks + (i < stored % ability.Attacks ? 1 : 0);
                var attack = action with { Attack = i + 1, Forecast = null };
                foreach (var effect in ability.Effects)
                {
                    if (!Available(actor) || (!area && !Available(target))) return;
                    int amount = effect.Amount;
                    if (effect.BonusRoll > 0) amount += (int)Next((uint)effect.BonusRoll + 1);
                    switch (effect.Kind)
                    {
                        case EffectKind.HitExposure:
                            state[actor.Id] = state[actor.Id] with { ExposurePercent = amount };
                            break;
                        case EffectKind.ChargeAttack:
                            state[actor.Id] = state[actor.Id] with { ChargePercent = amount };
                            break;
                        case EffectKind.Hasten:
                            foreach (var ally in Companions(actor))
                            {
                                int bonus = Scale(ally.Power, .5m);
                                state[ally.Id] = state[ally.Id] with { Hasten = bonus };
                                events.Add(attack with { Kind = EventKind.Hastened, Target = ally.Id, Amount = bonus });
                            }
                            break;
                        case EffectKind.FutureFocus:
                            state[actor.Id] = state[actor.Id] with { LinkedAlly = target.Id };
                            events.Add(attack with { Kind = EventKind.Linked });
                            break;
                        case EffectKind.Stitch:
                            Stitch(attack, actor);
                            break;
                        case EffectKind.SwapAndHide:
                            ChangeRank(attack, actor, smoke: true);
                            break;
                        case EffectKind.Swap:
                            ChangeRank(attack, actor);
                            break;
                        case EffectKind.Displace:
                            ChangeRank(attack, target);
                            break;
                        case EffectKind.UseBasic:
                            FollowUp(attack, actor);
                            break;
                        case EffectKind.Feedback:
                            state[actor.Id] = state[actor.Id] with { Collecting = true };
                            break;
                        case EffectKind.PlantFlag:
                            state[actor.Id] = state[actor.Id] with { FlagRaised = true };
                            events.Add(attack with { Kind = EventKind.Planted, Reason = source.FlagRaised ? "Renewed" : "Raised" });
                            break;
                        case EffectKind.Heal:
                            Heal(attack, actor, target, amount, ref blessed);
                            break;
                        case EffectKind.Sanctuary:
                            state[target.Id] = state[target.Id] with { Sanctuary = true };
                            events.Add(attack with { Kind = EventKind.Sanctuary });
                            break;
                        case EffectKind.Poison:
                            Poison(attack, target, amount);
                            break;
                        case EffectKind.Purify:
                            Purify(attack, target, !actor.Rotating && action.Rule > 0 ? actor.Orders[action.Rule - 1].When switch
                            {
                                Condition.PoisonStacks => "Poison",
                                Condition.Slowed => "Caltrops",
                                _ => null
                            } : null);
                            break;
                        case EffectKind.Formation:
                            Formation(attack, actor, amount);
                            break;
                        case EffectKind.ReduceReadiness:
                            Drain(attack, target, amount);
                            break;
                        case EffectKind.Damage:
                            decimal basis = effect.PowerPercent > 0 ? actor.Power * (effect.PowerPercent / 100m) : amount;
                            decimal damage = (basis * ability.Effectiveness / 100 + extra)
                                * (empowered ? 1.2m : 1m) * state[actor.Id].Rally;
                            if (effect.Type == DamageType.Magical) damage *= 1m + action.Feedback / 100m;
                            Damage(attack, actor, target, effect, damage, extra, empowered,
                                area ? ability.Target : null, ability.Exploit && ability.Target == Target.Melee, ability.Effectiveness);
                            extra = 0;
                            break;
                        default:
                            throw new ArgumentOutOfRangeException(nameof(effect));
                    }
                    Observe();
                }
            }
        }

        private IEnumerable<Unit> Neighbors(Unit target) =>
            units.Where(u => u.Side == target.Side && Available(u) && Position(u).Adjacent(Position(target)));

        private void Formation(Entry action, Unit actor, int percent)
        {
            var allies = Neighbors(actor).ToArray();
            foreach (var unit in allies.Append(actor))
            {
                int strength = unit == actor ? percent * allies.Length : percent;
                var s = state[unit.Id];
                if (strength < s.Protection || strength == 0) continue;
                state[unit.Id] = s with { Protection = strength, HitsLeft = 3 };
                events.Add(action with { Kind = EventKind.Protection, Target = unit.Id, Amount = strength });
            }
        }

        private void Damage(Entry attack, Unit actor, Unit target, Effect effect, decimal raw, int steel, bool empowered,
            Target? area = null, bool piercing = false, int effectiveness = 100)
        {
            // One wave commits every impact before any death bonuses, healing or counters.
            List<Unit> fallen = [];
            List<(Unit Patient, bool Crossed)> hurt = [];
            List<Incoming> wave = [];
            if (area is { } scope)
            {
                var victims = Targets(actor, scope).Where(u => InSquare(u, attack.AreaStart)).ToArray();
                var focus = actor.FocalPoint && SupportsActive(actor) && effect.Type == DamageType.Magical
                    ? DrawTarget(victims) : null;
                foreach (var victim in victims)
                {
                    if (!Alive(victim) || AvoidAreaHit(attack, victim)) continue;
                    bool focused = victim == focus;
                    Impact(attack with { Focused = focused }, actor, victim, effect, focused ? 2 * raw : raw,
                        steel, empowered, piercing, wave, effectiveness);
                }
            }
            else
            {
                // Snapshot the destination before the first Hit. Both Hits share
                // the original attack, with independent mitigation and no recursion.
                var chain = actor.ArcaneMastery && actor.Side != target.Side && effect.Hit &&
                    effect.Type == DamageType.Magical ? ChainTarget(target) : null;
                Impact(attack, actor, target, effect, raw, steel, empowered, piercing, wave, effectiveness);
                if (chain != null && Alive(chain))
                    Impact(attack with { Chain = true }, actor, chain, effect, raw / 2, steel, empowered,
                        piercing, wave, effectiveness);
            }
            ResolveWave(wave, actor, effect, fallen, hurt);
            foreach (var dead in fallen)
            {
                Rally(attack, dead);
                var survivors = units.Where(u => u.Side == dead.Side && Alive(u)).Take(2).ToArray();
                if (survivors.Length == 1) Reveal(survivors[0], "Last survivor");
            }
            Observe();
            foreach (var (recipient, crossed) in hurt)
            {
                ThresholdReactions(attack, recipient, crossed);
                React(attack, recipient, actor, Trigger.Damaged);
            }
        }

        private void Impact(Entry attack, Unit actor, Unit target, Effect effect, decimal raw, int steel,
            bool empowered, bool piercing, List<Incoming> wave, int effectiveness)
        {
            // A stance modifies the original hit before interception and defenses.
            int exposure = effect.Hit ? state[target.Id].ExposurePercent : 100;
            raw *= (attack.ChargePercent / 100m) * (exposure / 100m);
            bool backstab = effect.Hit && CanBackstab(actor, target);
            if (backstab) raw *= 1.5m;
            // Interpose is a pre-mitigation reaction. Only split the original target's
            // remaining share. Redirected portions never enter this stage again.
            var shares = new List<(Unit Unit, int Amount)>();
            int remaining = RoundAmount(raw);
            if (effect.Hit && raw > 0)
            {
                var eligible = Neighbors(target).Where(u => u.Reaction?.On == Trigger.AdjacentHit &&
                    CanReact(u));
                foreach (var guard in Initiative(eligible))
                {
                    if (remaining == 0) break;
                    remaining /= 2;
                    var protector = guard.Actor;
                    SpendReaction(protector);
                    state[protector.Id] = state[protector.Id] with { Empowered = true };
                    state[target.Id] = state[target.Id] with { Empowered = true };
                    shares.Add((protector, remaining));
                    events.Add(new(tick, EventKind.Reaction, protector.Id, 0, protector.Reaction!.Name,
                        target.Id, ++nextAction, attack.Sequence, "Adjacent ally hit",
                        Amount: remaining, CausedBy: attack.ActionId, Attack: attack.Attack));
                }
            }
            shares.Add((target, remaining));

            // All shares belong to a single Hit. Apply them before any after-damage reactions.
            foreach (var (recipient, amount) in shares)
            {
                var s = state[recipient.Id];
                decimal share = shares.Count == 1 ? raw : amount;
                int afterPercent = effect.Hit && !piercing ? RoundAmount(share * (100 - s.Protection) / 100) : amount;
                bool focus = units.Any(u => Alive(u) && state[u.Id].LinkedAlly is int partner &&
                    (u.Id == recipient.Id || partner == recipient.Id));
                int defended = focus ? RoundAmount(share * (effect.Hit && !piercing ? 100 - s.Protection : 100) / 200) : afterPercent;
                int armor = effect.Hit && !piercing && effect.Type == DamageType.Physical
                    ? Math.Min(defended, recipient.PhysicalArmor) : 0;
                int mitigated = defended - armor;
                int dealt = effect.Hit && s.Sanctuary ? Math.Min(mitigated, s.MaxHp / 4) : mitigated;
                // Reserve charge-based defenses in Hit order. Health is committed
                // only after every simultaneous share has competed for Stitch.
                int hits = effect.Hit ? Math.Max(0, s.HitsLeft - 1) : s.HitsLeft;
                int banked = recipient.TemperedSteel && SupportsActive(recipient) ? amount - mitigated : 0;
                state[recipient.Id] = s with
                {
                    HitsLeft = hits, Protection = hits == 0 ? 0 : s.Protection,
                    Sanctuary = s.Sanctuary && !effect.Hit, Prevented = s.Prevented + banked
                };
                var detail = new DamageDetail(effect.Type, effect.Hit, RoundAmount(raw), amount, amount - afterPercent,
                    armor, steel, empowered, recipient != target, mitigated - dealt, state[actor.Id].Rally, banked, backstab, piercing,
                    effect.PowerPercent, effectiveness, afterPercent - defended,
                    ExposurePercent: exposure, ChargePercent: attack.ChargePercent);
                wave.Add(new(recipient, dealt, attack with { Target = recipient.Id, Detail = detail }));
            }
        }

        private void React(Entry cause, Unit reactor, Unit source, Trigger trigger)
        {
            var s = state[reactor.Id];
            if (!CanReact(reactor) || reactor.Reaction is not { } reaction || reaction.On != trigger) return;
            var recipient = reaction.TargetSelf ? reactor : source;
            if (!Available(recipient)) return;
            if (recipient.Side != reactor.Side && state[recipient.Id].Stealth) return;
            SpendReaction(reactor);
            Apply(new(tick, EventKind.Reaction, reactor.Id, 0, reaction.Name, recipient.Id,
                ++nextAction, cause.Sequence, trigger.ToString(), CausedBy: cause.ActionId),
                reactor, recipient, new(reaction.Name, Target.Ally, [reaction.Effect!]));
        }
    }
}
