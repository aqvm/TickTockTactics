using System.Text.Json;
using TickTockTactics;
using Xunit;
using static TickTockTactics.BellTolls;

namespace Tests;

public class RescueTests
{
    [Theory]
    [InlineData(false, 50, 65, 0)]
    [InlineData(true, 40, 55, 10)]
    public void SameIncomingHitsDifferentDecision(bool predictive, int start, int due, int finalHp)
    {
        var run = Simulation.Run(Create(predictive));
        Assert.Equal(Outcome.ObservationEnded, run.Result);
        Assert.Equal(66, run.Frames.Length);
        int Hp(int tick) => run.Frames[tick].Units.Single(u => u.Id == Knight).Hp;
        Assert.Equal(100, Hp(49));
        Assert.Equal(40, Hp(50));
        Assert.Equal(predictive ? 70 : 40, Hp(55));
        Assert.Equal(finalHp, Hp(60));
        Assert.Equal(finalHp, Hp(65));
        Assert.Collection(run.Events.Where(e => e.Kind == EventKind.Damage),
            e => Assert.Equal((50, Guard, Knight, 60), (e.Tick, e.Actor, e.Target!.Value, e.Amount!.Value)),
            e => Assert.Equal((60, Keeper, Knight, 60), (e.Tick, e.Actor, e.Target!.Value, e.Amount!.Value)));

        var cast = Assert.Single(run.Events, e => e.Kind == EventKind.Cast && e.Actor == Cleric);
        Assert.Equal((start, 1, "Mend"), (cast.Tick, cast.Rule, cast.Action));
        Assert.Equal(Knight, cast.Target);
        Assert.Equal(due, cast.Due);
        var impact = Assert.Single(run.Events, e => e.Tick == due && e.CastId == cast.CastId);
        Assert.All(run.Events.Where(e => e.Tick < start && e.Actor == Cleric),
            e => Assert.True(e.Kind is EventKind.Wait or EventKind.Skipped));
        if (predictive)
        {
            Assert.Contains(run.Events, e => e.Tick == 39 && e.Rule == 1 &&
                e.Actor == Cleric && e.Kind == EventKind.Skipped);
            Assert.Equal(new Prediction(60, Keeper, Knight, "Bell strike"), cast.Forecast);
            Assert.Equal(EventKind.Heal, impact.Kind);
            Assert.Equal(30, impact.Amount);
            Assert.DoesNotContain(run.Events, e => e.Kind == EventKind.Death);
        }
        else
        {
            Assert.Equal(0, run.ForecastCount);
            var death = Assert.Single(run.Events, e => e.Kind == EventKind.Death);
            Assert.Equal(60, death.Tick);
            Assert.Equal(EventKind.Cancelled, impact.Kind);
            Assert.Equal("Target died", impact.Reason);
            Assert.Equal(death.CastId, impact.CausedBy);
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
    public void ProjectedOrdinaryAttacksAreVisibleBeforeEitherHasCommitted()
    {
        var b = Create(true);
        var attack = Strike with { CastTicks = 20, Effects = [new(EffectKind.Damage, 60)] };
        var guard = b.Units[2] with { Orders = [new(attack with { CastTicks = 10 })] };
        var keeper = b.Units[3] with { Orders = [new(attack)] };
        var run = Simulation.Run(b with { Units = [b.Units[0], b.Units[1], guard, keeper], EndTick = 20 });
        var decision = Assert.Single(run.Events, e => e.Forecast != null);
        Assert.Equal(0, decision.Tick);
        Assert.Equal(new Prediction(20, Keeper, Knight, "Strike"), decision.Forecast);
        Assert.Equal(10, run.Frames[^1].Units[0].Hp);
    }

    [Fact]
    public void BothSeersPredictTheSameDeathWithOneForkPerTick()
    {
        var battle = Create(true);
        var other = battle.Units[1] with { Id = 5, Name = "Second Cleric", Cell = new(0, Rank.Back) };
        var run = Simulation.Run(battle with { Units = battle.Units.Add(other) });
        Assert.Equal(41, run.ForecastCount);
        var saves = run.Events.Where(e => e.Forecast != null).ToArray();
        Assert.Equal(new[] { Cleric, 5 }, saves.Select(e => e.Actor));
        Assert.All(saves, e =>
        {
            Assert.Equal(40, e.Tick);
            Assert.Equal(new Prediction(60, Keeper, Knight, "Bell strike"), e.Forecast);
        });
        Assert.Equal(40, run.Frames[^1].Units.Single(u => u.Id == Knight).Hp);
    }

    [Fact]
    public void BothSeersAccountForOrdinaryDecisionsAndPreviouslyCommittedHealing()
    {
        var b = Create(true);
        // At tick 40 a third healer finishes recovery and starts a non-predictive heal.
        // Its earlier heal was wasted at full health. Both seers must now hold fire.
        var medic = b.Units[1] with
        {
            Id = 5, Cell = new(0, Rank.Back), Premonition = false,
            Orders = [new(Mend with { RecoveryTicks = 25 })]
        };
        var seer = b.Units[1] with
        {
            Id = 6, Cell = new(0, Rank.Front), Orders = [new(Mend, Condition.LethalWithinSecond), Order.Wait]
        };
        var one = b.Units[1] with { Orders = seer.Orders };
        var run = Simulation.Run(b with { Units = [b.Units[0], one, b.Units[2], b.Units[3], medic, seer] });
        Assert.Contains(run.Events, e => e.Tick == 40 && e.Actor == 5 && e.Kind == EventKind.Cast);
        Assert.Contains(run.Events, e => e.Tick == 55 && e.Actor == 5 && e.After == 70);
        Assert.DoesNotContain(run.Events, e => e.Forecast != null || e.Kind == EventKind.Death);
        Assert.Equal(65, run.ForecastCount);
    }

    [Fact]
    public void UnusedForecastLeavesActualRollsAndCommittedActionsUntouched()
    {
        var b = Create(true);
        var enemy = b.Units[2] with
        {
            Orders = [new(Strike with { CastTicks = 7, Effects = [new(EffectKind.Damage, 1, 5)] })]
        };
        var scout = b.Units[1] with { Orders = [new(Mend, Condition.LethalWithinSecond), Order.Wait] };
        var observe = b with { Units = [b.Units[0], scout, enemy], EndTick = 40 };
        var without = scout with { Orders = [new(Mend, Condition.BelowPercent, 1), Order.Wait] };
        var baseline = Simulation.Run(observe with { Units = [b.Units[0], without, enemy] });
        var run = Simulation.Run(observe);
        Assert.Equal(40, run.ForecastCount);
        Assert.Equal(0, baseline.ForecastCount);
        Assert.NotEqual(b.Seed, run.FinalRandomState);
        Assert.Equal(baseline.FinalRandomState, run.FinalRandomState);
        Assert.Equal(JsonSerializer.Serialize(baseline.Frames), JsonSerializer.Serialize(run.Frames));
        // Only the explanation for skipping the different first rule should change.
        Assert.Equal(baseline.Events.Select(Normalize), run.Events.Select(Normalize));
        Assert.Equal(new int?[] { 2, 1, 4 }, run.Events.Where(e => e.Kind == EventKind.Damage).Select(e => e.Amount));
        Assert.NotEqual(run.FinalRandomState, Simulation.Run(observe with { Seed = 123 }).FinalRandomState);

        static Entry Normalize(Entry e) => e.Kind == EventKind.Skipped ? e with { Reason = null } : e;
    }
}
