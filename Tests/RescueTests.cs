using System.Text.Json;
using TickTockTactics;
using Xunit;
using static TickTockTactics.BellTolls;

namespace Tests;

public class RescueTests
{
    [Theory]
    [InlineData(false, 60, 0)]
    [InlineData(true, 90, 10)]
    public void SameGaugeDifferentDecision(bool predictive, int afterChoice, int finalHp)
    {
        var run = Simulation.Run(Create(predictive));
        Assert.Equal(Outcome.ObservationEnded, run.Result);
        Assert.Equal(61, run.Frames.Length);
        int Hp(int tick) => run.Frames[tick].Units.Single(u => u.Id == Knight).Hp;
        Assert.Equal(100, Hp(24));
        Assert.Equal(60, Hp(25));
        Assert.Equal(afterChoice, Hp(40));
        Assert.Equal(afterChoice - 40, Hp(50));
        Assert.Equal(finalHp, Hp(60));
        var choice = Assert.Single(run.Events, e => e.Kind == EventKind.Chosen && e.Actor == Cleric);
        Assert.Equal(40, choice.Tick);
        Assert.Equal(0, run.Frames[40].Units.Single(s => s.Id == Cleric).Gauge);
        if (predictive)
        {
            Assert.Equal(new Prediction(60, Keeper, Knight, "Bell strike"), choice.Forecast);
            Assert.Equal(Knight, choice.Target);
            Assert.Equal(EventKind.Heal, Assert.Single(run.Events, e =>
                e.ActionId == choice.ActionId && e.Kind != EventKind.Chosen).Kind);
        }
        else
        {
            Assert.Equal(0, run.ForecastCount);
            Assert.Equal("Light bolt", choice.Action);
            Assert.Contains(run.Events, e => e.Kind == EventKind.Death && e.Target == Knight);
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void CanonicalEventsAndFramesAreRepeatable(bool predictive)
    {
        var first = Simulation.Run(Create(predictive));
        var second = Simulation.Run(Create(predictive));
        Assert.Equal(JsonSerializer.Serialize(first), JsonSerializer.Serialize(second));
        var reversed = first.Input with { Units = [.. first.Input.Units.Reverse()] };
        Assert.Equal(first.Events.ToArray(), Simulation.Run(reversed).Events.ToArray());
    }

    [Fact]
    public void BothSeersShareOneProjectionAndCannotPredictEachOthersRescue()
    {
        var b = Create(true);
        var other = b.Units[1] with { Id = 5, Cell = new(0, Rank.Back) };
        var run = Simulation.Run(b with { Units = b.Units.Add(other) });
        Assert.Equal(1, run.ForecastCount);
        var saves = run.Events.Where(e => e.Forecast != null).ToArray();
        Assert.Equal(2, saves.Length);
        Assert.All(saves, e => Assert.Equal(new Prediction(60, Keeper, Knight, "Bell strike"), e.Forecast));
        Assert.Equal(20, run.Frames[^1].Units[0].Hp);
    }

    [Fact]
    public void ProjectionIncludesOrdinaryDecisionsAndStopsAtOneSecond()
    {
        var b = Create(true);
        var other = b.Units[1] with { Id = 5, Cell = new(0, Rank.Back),
            Orders = [new(Mend, Condition.BelowPercent, 100)], Premonition = false };
        var run = Simulation.Run(b with { Units = b.Units.Add(other) });
        Assert.Contains(run.Events, e => e.Actor == 5 && e.Kind == EventKind.Heal);
        Assert.DoesNotContain(run.Events, e => e.Forecast != null);

        var earlier = b.Units[1] with { OpeningGauge = 30 };
        var shortHorizon = Simulation.Run(b with { Units = b.Units.SetItem(1, earlier) });
        Assert.Contains(shortHorizon.Events, e => e.Tick == 39 && e.Action == "Light bolt");
        Assert.DoesNotContain(shortHorizon.Events, e => e.Forecast != null);
    }

    [Fact]
    public void UnusedForecastLeavesRandomRollsAndRealActionsUntouched()
    {
        var b = Create(true);
        var enemy = b.Units[2] with { Speed = 30, Basic = Strike with { Effects = [new(EffectKind.Damage, 1, 5)] } };
        var scout = b.Units[1] with { Orders = [new(Mend, Condition.LethalWithinSecond)] };
        var observe = b with { Units = [scout, enemy], EndTick = 120 };
        var without = scout with { Orders = [new(Mend, Condition.BelowPercent, 1)] };
        var baseline = Simulation.Run(observe with { Units = [without, enemy] });
        var run = Simulation.Run(observe);
        Assert.Equal(3, run.ForecastCount);
        Assert.NotEqual(b.Seed, run.FinalRandomState);
        Assert.Equal(baseline.FinalRandomState, run.FinalRandomState);
        Assert.Equal(JsonSerializer.Serialize(baseline.Frames), JsonSerializer.Serialize(run.Frames));
        Assert.Equal(baseline.Events.Select(Normalize), run.Events.Select(Normalize));
        static Entry Normalize(Entry e) => e.Kind == EventKind.Skipped ? e with { Reason = null } : e;
    }
}
