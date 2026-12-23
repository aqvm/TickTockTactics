namespace TickTockTactics;

public static class BellTolls
{
    public const int Knight = 1, Cleric = 2, Guard = 3, Keeper = 4;

    public static readonly Ability Strike = new("Strike", Target.Melee, [new(EffectKind.Damage, 15)]);
    public static readonly Ability Bolt = new("Light bolt", Target.Ranged, [new(EffectKind.Damage, 5)]);
    public static readonly Ability Throw = new("Throw", Target.Ranged, [new(EffectKind.Damage, 4)]);
    public static readonly Ability Mend = new("Mend", Target.Ally, [new(EffectKind.Heal, 30)]);

    public static Battle Create(bool predictive, uint seed = 42)
    {
        Order reactive = new(Mend, Condition.BelowPercent, 50);
        Order foresee = new(Mend, Condition.LethalWithinSecond);
        Ability blow = new("Guard's blow", Target.Melee, [new(EffectKind.Damage, 40)]);
        Ability bell = blow with { Name = "Bell strike" };

        return new([
            new(Knight, "Knight", Side.Company, new(1, Rank.Front), 100, 60, Strike, [], ScreenedBasic: Throw),
            new(Cleric, "Cleric", Side.Company, new(1, Rank.Back), 80, 30, Bolt,
                predictive ? [foresee, reactive] : [reactive], predictive),
            new(Guard, "Guard", Side.Opposition, new(1, Rank.Front), 45, 48, blow, [], ScreenedBasic: Throw),
            new(Keeper, "Bell keeper", Side.Opposition, new(2, Rank.Front), 90, 20, bell, [], ScreenedBasic: Throw)
        ], seed, EndTick: 60);
    }
}
