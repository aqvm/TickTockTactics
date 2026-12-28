using System.Collections.Immutable;

namespace TickTockTactics;

// The first volley lands after the standard rises. Follow-up fire tests recovery.
public static class Barrage
{
    private static readonly Ability Volley = new("Volley", Target.AllEnemies, [new(EffectKind.Damage, 120)]);
    private static readonly Ability Bolts = new("Double volley", Target.AllEnemies,
        [new(EffectKind.Damage, 70)], Attacks: 2);

    public static readonly ImmutableArray<Unit> Opponents = [
        new(3, "Archer", Side.Opposition, new(1, Rank.Front), 1000, 60, Volley, [], Power: 120),
        new(4, "Bow captain", Side.Opposition, new(2, Rank.Back), 1000, 31, Bolts, [], Power: 70)
    ];
}
