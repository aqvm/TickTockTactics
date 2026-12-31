namespace TickTockTactics.Workshop;

public static class BellFoundry
{
    private static readonly Ability Brace = new("Brace", Target.Self, [new(EffectKind.HitExposure, 25)]);
    private static readonly Ability Vent = new("Vent", Target.Self, [new(EffectKind.HitExposure, 200)]);
    private static readonly Ability Stoke = new("Stoke", Target.Self, [new(EffectKind.ChargeAttack, 200)]);

    private static Unit Press(int id, string name, int lane, int hp, int speed, int damage, params Ability?[] cycle) =>
        new(id, name, Side.Opposition, new(lane, Rank.Front), hp, speed,
            new("Hammerfall", Target.LeadingRank, [new(EffectKind.Damage, damage)]), [], Power: damage)
        { Loadout = [.. cycle] };

    private static Unit Spark(int id, int lane) =>
        new(id, "Spark", Side.Opposition, new(lane, Rank.Back), 540, 86,
            new("Cinder", Target.Ranged, [new(EffectKind.Damage, 105, Type: DamageType.Magical)]), [], Power: 105);

    public static readonly Expedition Route = new("The Bell Foundry",
    [
        new("The Stamp Mill", "Hammerfall strikes the nearest occupied rank. Choose who stands there.",
            [Press(20, "Stamp", 1, 1650, 85, 225, Stoke, null, null, null)]),
        new("The Cooling Pit", "A braced shell resists hits. Watch for the vents to open.",
            [Press(20, "Kiln", 1, 2250, 82, 185, Brace, null, Vent, null)]),
        new("Twin Hammers", "Two hammers strike out of step. Sparks pick off exposed targets.",
            [Press(20, "Anvil", 0, 1350, 68, 180, Stoke, null, null, null),
             Press(21, "Rivet", 2, 1450, 83, 170, Brace, null, Vent, null), Spark(22, 1)]),
        new("The Bellmaker", "Survive the charged strike. Land your heaviest hits while the shell vents.",
            [Press(20, "Bellmaker", 1, 4200, 78, 415, Brace, Stoke, null, Vent), Spark(22, 0)])
    ]);
}
