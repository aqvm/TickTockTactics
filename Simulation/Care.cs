namespace TickTockTactics;

public sealed record Affliction(string Name, int Stacks, int Expires, int Applied, int NextPulse, int Source, int ActionId, int Turns = 0)
{
    public static Affliction? Choose(IEnumerable<Affliction> effects, string? requested = null, Func<Affliction, int>? expiry = null) =>
        effects.Where(a => requested == null || a.Name == requested)
            .OrderByDescending(a => expiry?.Invoke(a) ?? a.Expires)
            .ThenByDescending(a => a.Stacks)
            .ThenByDescending(a => a.Applied)
            .ThenByDescending(a => a.ActionId)
            .ThenBy(a => a.Name, StringComparer.Ordinal)
            .FirstOrDefault();
}

public static partial class Simulation
{
    private sealed partial class Timeline
    {
        // Each action has one target. Multiple healing effects share its Benediction allowance.
        private void Heal(Entry attack, Unit actor, Unit target, int amount, ref bool blessed)
        {
            var s = state[target.Id];
            int original = amount;
            bool triage = actor.DivineTriage && SupportsActive(actor) && 2L * s.Hp < s.MaxHp;
            if (triage) amount = Scale(amount, 1.5m);
            int hp = (int)Math.Min(s.MaxHp, (long)s.Hp + amount);
            bool grant = hp > s.Hp && !blessed && actor.Benediction && target.Id != actor.Id;
            int readiness = grant ? 10 : 0;
            int gauge = s.Gauge + readiness * Battle.TicksPerSecond;
            state[target.Id] = s with { Hp = hp, Gauge = gauge };
            events.Add(attack with { Kind = EventKind.Heal, Before = s.Hp, After = hp, Amount = amount,
                Healing = new(original, triage, readiness) });
            if (hp == s.Hp) return;
            if (grant)
            {
                blessed = true;
                events.Add(attack with { Kind = EventKind.ReadinessGained, Action = "Benediction",
                    Before = s.Gauge, After = gauge, Amount = gauge - s.Gauge });
            }
            React(attack, target, actor, Trigger.Healed);
        }

        private void Poison(Entry attack, Unit target, int stacks)
        {
            var s = state[target.Id];
            var old = s.Poison;
            // Refresh expiry without postponing the next pulse under rapid reapplication.
            var poison = new Affliction("Poison", (old?.Stacks ?? 0) + stacks,
                tick + 5 * Battle.TicksPerSecond, tick, old?.NextPulse ?? tick + Battle.TicksPerSecond,
                attack.Actor, attack.ActionId!.Value);
            state[target.Id] = s with { Ailments = old == null ? s.Ailments.Add(poison) : s.Ailments.Replace(old, poison) };
            events.Add(attack with { Kind = EventKind.Poisoned, Amount = poison.Stacks });
        }

        private void Purify(Entry attack, Unit target, string? requested)
        {
            var s = state[target.Id];
            int Expiry(Affliction a) => a.Turns == 0 ? a.Expires : tick +
                Math.Max(0, (a.Turns * Battle.FullGauge - s.Gauge + Speed(target) - 1) / Speed(target));
            if (Affliction.Choose(s.Ailments, requested, Expiry) is not { } removed) return;
            state[target.Id] = s with { Ailments = s.Ailments.Remove(removed) };
            events.Add(attack with { Kind = EventKind.Purified, Reason = removed.Name, Amount = removed.Stacks });
        }

        private void TickAilments()
        {
            foreach (var target in units.Where(Available))
            {
                var s = state[target.Id];
                if (s.Poison is not { } poison || tick < Math.Min(poison.NextPulse, poison.Expires)) continue;
                bool expired = tick >= poison.Expires;
                state[target.Id] = s with { Ailments = expired ? s.Ailments.Remove(poison) :
                    s.Ailments.Replace(poison, poison with { NextPulse = tick + Battle.TicksPerSecond }) };
                if (tick == poison.NextPulse)
                {
                    var source = units.Single(u => u.Id == poison.Source);
                    var pulse = new Entry(tick, EventKind.Damage, source.Id, 0, poison.Name, target.Id,
                        ++nextAction, CausedBy: poison.ActionId);
                    var damage = new Effect(EffectKind.Damage, 20 * poison.Stacks, Type: DamageType.Magical, Hit: false);
                    Damage(pulse, source, target, damage, Scale(damage.Amount, state[source.Id].Rally), 0, false);
                }
                if (expired) events.Add(new(tick, EventKind.Expired, poison.Source, 0, poison.Name,
                    target.Id, CausedBy: poison.ActionId));
            }
        }
    }
}
