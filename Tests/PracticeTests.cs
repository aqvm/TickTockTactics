using TickTockTactics;
using Xunit;

namespace Tests;

public class PracticeTests
{
    [Fact]
    public void InitialPlanFailsButTwoDifferentAdjustmentsCanWin()
    {
        var first = PracticePlan.Initial;
        var loss = Simulation.Run(first.Build());
        Assert.Equal(Outcome.OppositionWon, loss.Result);
        Assert.Contains(loss.Events, e => e.Kind == EventKind.Death && e.Target == BellTolls.Knight && e.Tick == 60);
        var foresight = first with { Premonition = true, ClericOrders = first.ClericOrders.Insert(0, Instruction.Predict) };
        var rescue = Simulation.Run(foresight.Build());
        Assert.Equal(Outcome.CompanyWon, rescue.Result);
        Assert.Contains(rescue.Events, e => e.Tick == 40 && e.Forecast?.Tick == 60);
        var fast = first with { ClericOrders = [Instruction.MendWounded] };
        var quick = Simulation.Run(fast.Build());
        Assert.Equal(Outcome.CompanyWon, quick.Result);
        Assert.Equal(0, quick.ForecastCount);
        Assert.Contains(quick.Events, e => e.Tick == 40 && e.Action == "Mend" && e.After == 900);
    }

    [Fact]
    public void PositionSwapPreservesBothUnitsAndChangesTargets()
    {
        var initial = PracticePlan.Initial;
        var swapped = initial.Place(BellTolls.Knight, initial.ClericCell);
        Assert.Equal(initial.KnightCell, swapped.ClericCell);
        var replay = Simulation.Run(swapped.Build());
        Assert.Contains(replay.Events, e => e.Actor == BellTolls.Guard && e.Tick == 25 && e.Target == BellTolls.Cleric);
        Assert.Contains(replay.Events, e => e.Kind == EventKind.Death && e.Tick == 50 && e.Target == BellTolls.Cleric);
        Assert.Contains(replay.Events, e => e.Actor == BellTolls.Keeper && e.Tick == 60 && e.Target == BellTolls.Knight);
    }
}
