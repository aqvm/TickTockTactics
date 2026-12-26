namespace TickTockTactics;

public static class BellTolls
{
    public const int Knight = 1, Cleric = 2, Guard = 3, Keeper = 4;

    public static readonly Ability Strike = new("Strike", Target.Melee, [new(EffectKind.Damage, 150)]);
    public static readonly Ability Bolt = new("Light bolt", Target.Ranged, [new(EffectKind.Damage, 50, Type: DamageType.Magical)]);
    public static readonly Ability Mend = new("Mend", Target.Ally, [new(EffectKind.Heal, 300)]);

    public static Battle Create(bool predictive, uint seed = 42)
    {
        Order reactive = new(Mend, Condition.BelowPercent, 50);
        Order foresee = new(Mend, Condition.LethalWithinSecond);
        Ability blow = new("Guard's blow", Target.Melee, [new(EffectKind.Damage, 400)]);
        Ability bell = blow with { Name = "Bell strike" };

        return new([
            new(Knight, "Knight", Side.Company, new(1, Rank.Front), 1000, 100, Strike, [], Power: 150),
            new(Cleric, "Cleric", Side.Company, new(1, Rank.Back), 800, 50, Bolt,
                predictive ? [foresee, reactive] : [reactive], predictive, Power: 50),
            new(Guard, "Guard", Side.Opposition, new(1, Rank.Front), 450, 80, blow, [], Power: 400),
            new(Keeper, "Bell keeper", Side.Opposition, new(2, Rank.Front), 900, 33, bell, [], OpeningGauge: Battle.TicksPerSecond, Power: 400)
        ], seed, EndTick: 60);
    }
}
