namespace TickTockTactics;

public static class BellTolls
{
    public const int Knight = 1, Cleric = 2, Guard = 3, Keeper = 4;

    public static readonly Ability Strike = new("Strike", Target.Melee, 12, 6,
        [new(EffectKind.Damage, 10)]);
    public static readonly Ability Mend = new("Mend", Target.Ally, 15, 10,
        [new(EffectKind.Heal, 30)]);

    public static Battle Create(bool predictive, uint seed = 42)
    {
        Order reactive = new(Mend, Condition.BelowPercent, 50);
        Order foresee = new(Mend, Condition.LethalWithinSecond);
        Ability blow = new("Guard's blow", Target.Melee, 50, 20, [new(EffectKind.Damage, 60)]);
        Ability bell = blow with { Name = "Bell strike", CastTicks = 60 };

        return new([
            new(Knight, "Knight", Side.Company, new(1, Rank.Front), 100, Strike, [Order.Wait]),
            new(Cleric, "Cleric", Side.Company, new(1, Rank.Back), 80, Strike,
                predictive ? [foresee, reactive, Order.Wait] : [reactive, Order.Wait], predictive),
            new(Guard, "Guard", Side.Opposition, new(1, Rank.Front), 100, Strike, [new(blow)]),
            new(Keeper, "Bell keeper", Side.Opposition, new(2, Rank.Front), 100, Strike, [new(bell)])
        ], seed, EndTick: 65);
    }
}
