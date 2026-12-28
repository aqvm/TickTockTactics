namespace TickTockTactics;

public static partial class Simulation
{
    private sealed partial class Timeline
    {
        private void Drain(Entry attack, Unit target, int amount)
        {
            var s = state[target.Id];
            int gauge = Math.Max(0, s.Gauge - amount * Battle.TicksPerSecond);
            state[target.Id] = s with { Gauge = gauge };
            events.Add(attack with { Kind = EventKind.ReadinessLost, Target = target.Id, Before = s.Gauge,
                After = gauge, Amount = s.Gauge - gauge });
        }

        private void Unravel(Unit actor)
        {
            state[actor.Id] = state[actor.Id] with { Preparing = false };
            events.Add(new(tick, EventKind.Unraveled, actor.Id, 0, "A Stitch in Time", actor.Id));
        }

        private void Stitch(Entry action, Unit actor)
        {
            if (!state[actor.Id].Preparing)
            {
                state[actor.Id] = state[actor.Id] with { Preparing = true };
                events.Add(action with { Kind = EventKind.Preparing });
                return;
            }
            stitches[(int)actor.Side] = 9;
            foreach (var ally in units.Where(u => u.Side == actor.Side && state[u.Id].Preparing))
                state[ally.Id] = state[ally.Id] with { Preparing = false };
            events.Add(action with { Kind = EventKind.Stitched, Amount = 9 });
        }

        private bool StopTime(Entry cause, Unit victim)
        {
            var responders = Initiative(units.Where(u => u.Side == victim.Side && u.Id != victim.Id &&
                CanReact(u) && u.Reaction?.On == Trigger.LethalMagic));
            if (responders.Length == 0) return false;
            var seer = responders[0].Actor;
            SpendReaction(seer);
            const int duration = 7; // 1.05 seconds at normal presentation speed.
            var s = state[victim.Id];
            var ailments = s.Ailments;
            if (s.Poison is { } p)
                ailments = ailments.Replace(p, p with { NextPulse = p.NextPulse + duration, Expires = p.Expires + duration });
            state[victim.Id] = s with { Frozen = duration, Ailments = ailments };
            events.Add(new(tick, EventKind.Reaction, seer.Id, 0, seer.Reaction!.Name, victim.Id,
                ++nextAction, cause.Sequence, "Lethal magic", CausedBy: cause.ActionId));
            events.Add(new(tick, EventKind.Frozen, seer.Id, 0, seer.Reaction.Name, victim.Id, nextAction,
                Amount: duration, CausedBy: cause.ActionId));
            return true;
        }

        private sealed record Incoming(Unit Victim, int Damage, Entry Attack);

        // Interpose can give a single unit several shares of a wave. Compare the
        // resulting casualties, not just which individual shares look lethal.
        // Six cells plus at most one interception per defender bounds this at 12.
        private int Protect(List<Incoming> wave, Side side)
        {
            int left = stitches[(int)side];
            if (left == 0) return 0;
            int all = 0;
            for (int i = 0; i < wave.Count; i++)
                if (wave[i].Damage > 0) all |= 1 << i;
            if (System.Numerics.BitOperations.PopCount((uint)all) <= left) return all;
            var groups = wave.Select((hit, i) => (hit, i)).GroupBy(x => x.hit.Victim.Id).ToArray();
            int bestDeaths = int.MaxValue;
            long bestDamage = long.MaxValue;
            List<int> ties = [];
            for (int mask = all; mask != 0; mask = (mask - 1) & all)
            {
                if (System.Numerics.BitOperations.PopCount((uint)mask) != left) continue;
                int deaths = 0;
                long damage = 0;
                foreach (var group in groups)
                {
                    long taken = 0;
                    foreach (var (hit, i) in group)
                        if ((mask & (1 << i)) == 0) taken += hit.Damage;
                    if (taken >= state[group.Key].Hp) deaths++;
                    damage += taken;
                }
                if (deaths > bestDeaths || deaths == bestDeaths && damage > bestDamage) continue;
                if (deaths < bestDeaths || damage < bestDamage) ties.Clear();
                bestDeaths = deaths;
                bestDamage = damage;
                ties.Add(mask);
            }
            return ties.Count == 1 ? ties[0] : ties[(int)Next((uint)ties.Count)];
        }

        private void ResolveWave(List<Incoming> wave, Unit actor, Effect effect, List<Unit> fallen,
            List<(Unit Patient, bool Crossed)> hurt)
        {
            if (wave.Count == 0) return;
            int protectedMask = Protect(wave, wave[0].Victim.Side);
            for (int i = 0; i < wave.Count; i++)
            {
                var (recipient, amount, attack) = wave[i];
                if (!Available(recipient)) continue;
                var detail = attack.Detail!;
                int dealt = amount;
                string? prevention = null;
                if ((protectedMask & (1 << i)) != 0)
                {
                    int remaining = --stitches[(int)recipient.Side];
                    events.Add(new(tick, EventKind.Prevented, recipient.Id, 0, "A Stitch in Time",
                        recipient.Id, Amount: remaining, CausedBy: attack.ActionId));
                    prevention = "Stitch";
                    dealt = 0;
                }
                else if (effect.Hit && effect.Type == DamageType.Magical && actor.Side != recipient.Side &&
                    amount >= state[recipient.Id].Hp && StopTime(attack, recipient))
                {
                    prevention = "Time Stop";
                    dealt = 0;
                }

                var s = state[recipient.Id];
                int hp = Math.Max(0, s.Hp - dealt);
                bool interrupted = s.FlagRaised && effect.Hit && dealt > 0;
                bool broken = s.LinkedAlly != null && effect.Hit && dealt > 0;
                state[recipient.Id] = s with
                {
                    Hp = hp, Stealth = hp > 0 && s.Stealth, KilledBy = hp == 0 ? attack.ActionId : null,
                    FlagRaised = s.FlagRaised && hp > 0 && !interrupted,
                    LinkedAlly = broken || hp == 0 ? null : s.LinkedAlly
                };
                var impact = attack with { Kind = EventKind.Damage, Before = s.Hp, After = hp, Amount = dealt,
                    Detail = detail with { Prevented = amount - dealt, Prevention = prevention } };
                events.Add(impact);
                if (Available(recipient) && !detail.Redirected && effect.SlowTurns > 0) Slow(impact, recipient, effect.SlowTurns);
                if (interrupted) events.Add(impact with { Kind = EventKind.Interrupted });
                if (broken) events.Add(impact with { Kind = EventKind.LinkBroken, Action = "Future Focus" });
                if (dealt > 0 && s.Preparing) Unravel(recipient);
                if (dealt > 0 && effect.Hit && actor.TemporalStrikes && actor.Side != recipient.Side && !detail.Redirected)
                    Drain(attack with { Action = "Temporal Strikes" }, recipient, 5);
                if (hp == 0)
                {
                    fallen.Add(recipient);
                    events.Add(impact with { Kind = EventKind.Death });
                }
                else if (dealt > 0)
                {
                    GatherFeedback(impact, recipient);
                    // A redirected share and a direct hit may affect the same unit.
                    // Remember the actual crossing before any other reactions run.
                    bool crossed = 10L * s.Hp >= 3L * s.MaxHp && 10L * hp < 3L * s.MaxHp;
                    int index = hurt.FindIndex(h => h.Patient.Id == recipient.Id);
                    if (index < 0) hurt.Add((recipient, crossed));
                    else if (crossed) hurt[index] = (recipient, true);
                }
            }
        }
    }
}
