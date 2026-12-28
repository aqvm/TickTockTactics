using System.Collections.Immutable;

namespace TickTockTactics;

public static class FungalGrotto
{
    private static readonly Ability Dart = new("Spore dart", Target.Ranged,
        [new(EffectKind.Damage, 80), new(EffectKind.Poison, 2)]);
    private static readonly Ability Slam = new("Root crush", Target.Melee, [new(EffectKind.Damage, 550)]);

    public static readonly ImmutableArray<Unit> Opponents = [
        new(3, "Root guard", Side.Opposition, new(1, Rank.Front), 1150, 30, Slam, [], Power: 550),
        new(4, "Sporecap", Side.Opposition, new(1, Rank.Back), 900, 90, Dart, [], Power: 80)
    ];
}
