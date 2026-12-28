using System.Collections.Immutable;
using static TickTockTactics.Workshop.EncounterRoster;


namespace TickTockTactics.Workshop;

public static class ShiftingSands
{
    private static readonly Ability Step = new("Passing Step", Target.Partner,
        [new(EffectKind.Swap), new(EffectKind.UseBasic)]);

    public static readonly ImmutableArray<Unit> Opponents = [
        Enemy(3, "Guard", new(2, Rank.Front), Job.Knight, ["interpose"]),
        Enemy(4, "Magus", new(1, Rank.Back), Job.Mage, ["firebolt", "focus"],
            new("firebolt", Condition.AreaCount, Threshold: 3), new("flare")),
        Enemy(7, "Thief", new(0, Rank.Front), Job.Thief, ["caltrops", "counter", "hood"],
            new("caltrops", Condition.NotSlowed), new("cut")),
        new(8, "Dancer", Side.Opposition, new(2, Rank.Back), 850, 85,
            new("Chakram", Target.Ranged, [new(EffectKind.Damage, PowerPercent: 100)]),
            [new(Step, Condition.OddTurn)], Power: 100)
    ];
}

internal static class EncounterRoster
{
    // Use actual workshop loadouts so changes to the schools apply to both teams.
    public static Unit Enemy(int id, string name, Cell cell, Job job, string[] learned, params Tactic[] orders)
    {
        var recruit = Company.Start().Members[0] with
        {
            Id = id, Name = name, Position = cell, Current = Build.Start(job)
        };
        foreach (var skill in learned.Select(Catalog.Skill))
            recruit = recruit.Train(skill) with { Current = recruit.Current.Toggle(skill) };
        recruit = recruit with { Current = recruit.Current with
        {
            Actives = [.. orders.Select(o => o.Action).Concat(recruit.Current.Actives).Distinct()],
            Orders = [.. orders]
        } };
        return recruit.Deploy() with { Side = Side.Opposition };
    }

}
