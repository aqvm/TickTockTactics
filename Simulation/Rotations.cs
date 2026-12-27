namespace TickTockTactics;

public static partial class Rotations
{
    public static Battle WithRotations(this Battle input) => input with
    {
        Units = [.. input.Units.Select(u => u.StandardBearer || u.Loadout.IsDefaultOrEmpty
            ? u : u with { Rotating = true, Orders = [] })]
    };

    // Construct the preview solely from friends. The inert target supplies ordinary
    // weapon reach. It cannot act, provoke reactions, die or contribute to initiative.
    public static Recording Preview(IEnumerable<Unit> friends, int ticks = 200, uint seed = 42)
    {
        var team = friends.Where(u => u.Side == Side.Company).Select(u => u with { Premonition = false }).ToArray();
        var dummy = new Unit(-1, "Practice target", Side.Opposition, new(1, Rank.Front),
            int.MaxValue, 1, new("Tap", Target.Melee, [new(EffectKind.Damage, 1)]), []);
        return Simulation.Run(new Battle([.. team, dummy], seed, ticks).WithRotations());
    }

    public static string Priorities(Unit u) => u.Priority switch
    {
        ForecastPriority.Recovery => "Survivors · allied HP · cleansing",
        ForecastPriority.Delay => "Survivors · enemy turns denied · allied HP",
        ForecastPriority.Protection => "Survivors · kills · allied HP",
        ForecastPriority.Execution => "Kills · damage · survivors",
        _ => "Damage · kills · survivors"
    };
}

public static partial class Simulation
{
    private sealed partial class Timeline
    {
        private sealed record Play(int Number, string Scheduled, Choice? Cast, string? Vision = null)
        {
            public int Bit => Number == 0 ? 0 : 1 << (Number - 1);
        }
        private Play? forced;

        private Play Slot(Unit actor, int index)
        {
            var skill = actor.Loadout[index];
            var basic = actor.AlternateBasic == null ? actor.Basic : actor.Basic with { Target = Target.Basic };
            if (skill != null)
            {
                var effect = skill.Effects.FirstOrDefault()?.Kind;
                var order = effect switch
                {
                    EffectKind.Heal => new Order(skill, Condition.BelowPercent, 100, Selector.LowestHealth),
                    EffectKind.Sanctuary => new Order(skill, Condition.WithoutSanctuary, Select: Selector.LowestHealth),
                    EffectKind.FutureFocus => new Order(skill, Select: Selector.LowestHealth),
                    EffectKind.Hasten => new Order(skill, Condition.Unhastened, 1),
                    _ when skill.Effects.Any(e => e.Kind == EffectKind.ReduceReadiness) =>
                        new Order(skill, Select: Selector.NextReady),
                    _ when skill.Target is Target.Ranged or Target.Basic => new Order(skill, Select: Selector.LowestHealth),
                    _ => new Order(skill)
                };
                var cast = Evaluate(this, actor, index + 1, order, out _);
                if (cast != null) return new(index + 1, skill.Name, cast with { Reason = "Scheduled" });
            }
            var attack = Evaluate(this, actor, 0, new(basic), out _);
            if (skill != null && attack != null) attack = attack with { Reason = $"{skill.Name} unavailable" };
            return new(index + 1, skill?.Name ?? actor.Basic.Name, attack);
        }

        private Play PickSlot(Unit actor, Turn[] turns, int position)
        {
            var s = state[actor.Id];
            if (s.Preparing)
            {
                var stitch = actor.Loadout.OfType<Ability>().Single(a => a.Effects.Any(e => e.Kind == EffectKind.Stitch));
                return new(0, stitch.Name, new(0, stitch, actor, "Complete Stitch", null, null, null));
            }
            Play? best = null;
            (long, long, long) high = default;
            bool triedBasic = false;
            for (int i = 0; i < 4; i++)
            {
                if ((s.SpentSlots & (1 << i)) != 0) continue;
                var candidate = Slot(actor, i);
                if (!actor.Premonition) return candidate;
                if (candidate.Cast is null or { Rule: 0 })
                {
                    if (triedBasic) continue;
                    triedBasic = true;
                }

                // Evaluate one intervention on a private stream. Everyone else
                // with Prescience stays passive, including off-turn reactions.
                forecasts++;
                var fork = new Timeline(this) { observer = actor, forced = candidate };
                fork.ResolveTurns(turns, position);
                while (!fork.horizon && fork.Alive(actor) && fork.Finished() == null)
                {
                    fork.Advance();
                    fork.TakeTurns();
                }
                var score = fork.Score(actor, this);
                if (best == null || score.CompareTo(high) > 0)
                {
                    high = score;
                    best = candidate with { Vision = Rotations.Priorities(actor) };
                }
            }
            return best!;
        }

        private (long, long, long) Score(Unit actor, Timeline now)
        {
            long alive = 0, hp = 0, debuffs = 0, kills = 0, damage = 0, turns = 0;
            foreach (var u in units)
            {
                var s = state[u.Id];
                if (u.Side == actor.Side)
                {
                    if (s.Hp > 0) alive++;
                    hp += s.Hp;
                    debuffs += s.Ailments.Sum(a => (long)a.Stacks);
                }
                else
                {
                    if (s.Hp == 0) kills++;
                    damage += now.state[u.Id].Hp - (long)s.Hp;
                    turns += s.TurnsTaken - now.state[u.Id].TurnsTaken;
                }
            }
            return actor.Priority switch
            {
                ForecastPriority.Recovery => (alive, hp, -debuffs),
                ForecastPriority.Delay => (alive, -turns, hp),
                ForecastPriority.Protection => (alive, kills, hp),
                ForecastPriority.Execution => (kills, damage, alive),
                _ => (damage, kills, alive)
            };
        }
    }
}
