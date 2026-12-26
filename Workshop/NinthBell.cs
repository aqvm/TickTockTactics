using System.Collections.Immutable;
using static TickTockTactics.Workshop.EncounterRoster;

namespace TickTockTactics.Workshop;

public static class NinthBell
{
    public static readonly ImmutableArray<Unit> Opponents = [
        Enemy(3, "Knight", new(1, Rank.Front), Job.Knight, ["interpose", "formation", "crosscut"],
            new("formation", Condition.Unprotected), new("crosscut")),
        Enemy(4, "Chronomage", new(1, Rank.Back), Job.Chronomancer, ["stitch", "stop"],
            new("stitch", Condition.Preparing), new("stitch"), new("echo", Condition.Unhastened, Threshold: 1)),
        Enemy(7, "Cleric", new(2, Rank.Back), Job.Cleric, ["purify", "recover", "triage"],
            new("purify"), new("mend", Condition.BelowPercent, Threshold: 60))
    ];
}
