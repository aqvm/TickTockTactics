using TickTockTactics;
using Xunit;
using static TickTockTactics.BellTolls;

namespace Tests;

public class TimelineTests
{
    private static readonly Unit A = Create(false).Units[0];
    private static readonly Unit B = Create(false).Units[2] with { Speed = 100, MaxHp = 1000, Basic = Strike };
    private static readonly Unit Medic = Create(false).Units[1];
    private static Recording Fight(int ticks, params Unit[] units) =>
        Simulation.Run(new([.. units], 42, ticks));

    [Fact]
    public void EmptyGaugesAccumulateSpeedAndKeepFractionalProgress()
    {
        var run = Fight(70, A with { Speed = 92 }, B with { Speed = 1 });
        Assert.All(run.Frames[0].Units, s => Assert.Equal(0, s.Gauge));
        Assert.Equal(new[] { 22, 44, 66 }, run.Events.Where(e => e.Kind == EventKind.Damage).Select(e => e.Tick));
        Assert.Equal(24, run.Frames[22].Units[0].Gauge);
        Assert.Equal(72, run.Frames[66].Units[0].Gauge);
    }

    [Fact]
    public void SpeedBeatsFirstRuleAndLethalHitCancelsSlowerAction()
    {
        var faster = A with { Speed = 101 };
        var slower = B with { MaxHp = 150, Orders = [new(Strike)] };
        var run = Fight(25, slower, faster);
        Assert.Equal(Outcome.CompanyWon, run.Result);
        var hit = Assert.Single(run.Events, e => e.Kind == EventKind.Damage);
        Assert.Equal((20, Knight, 0), (hit.Tick, hit.Actor, hit.Rule));
        var cancel = Assert.Single(run.Events, e => e.Kind == EventKind.Cancelled);
        Assert.Equal((Guard, 0, "Actor died"), (cancel.Actor, cancel.Rule, cancel.Reason));
        Assert.Equal(hit.ActionId, cancel.CausedBy);
    }

    [Fact]
    public void SameSpeedIgnoresRuleIndex()
    {
        var never = new Order(Mend, Condition.BelowPercent, 50);
        var priority = B with { Orders = [never, new(Strike)] };
        foreach (var late in new[] { A, A with { Orders = [never, never, new(Strike)] } })
        {
            var run = Fight(20, late, priority);
            var ordinary = Fight(20, A, B);
            Assert.Equal(ordinary.Events.Where(e => e.Kind == EventKind.Damage).Select(e => e.Actor),
                run.Events.Where(e => e.Kind == EventKind.Damage).Select(e => e.Actor));
            Assert.NotEqual(42u, run.FinalRandomState);
        }
    }

    [Fact]
    public void SeededFinalDrawReplaysRegardlessOfInputOrderAndCanFavorEitherSide()
    {
        var winners = new HashSet<int>();
        foreach (uint seed in new uint[] { 42, 1000, 321, 5000, 9999 })
        {
            var first = Simulation.Run(new([A, B], seed, 20));
            var other = Simulation.Run(new([B, A], seed, 20));
            Assert.Equal(first.Events.ToArray(), other.Events.ToArray());
            var choice = first.Events.First(e => e.Kind == EventKind.Chosen);
            Assert.Contains("seeded tie", choice.Reason);
            winners.Add(choice.Actor);
        }
        Assert.Equal(2, winners.Count);
    }

    [Fact]
    public void LaterActorSeesEarlierDamage()
    {
        var fast = B with { Speed = 101, Basic = Strike with { Effects = [new(EffectKind.Damage, 700)] } };
        var healer = Medic with { Speed = 100 };
        var run = Fight(20, A with { Speed = 1 }, fast, healer);
        Assert.Equal(600, run.Frames[^1].Units[0].Hp);
        Assert.Contains(run.Events, e => e.Actor == Cleric && e.Kind == EventKind.Heal);
    }

    [Fact]
    public void LaterActorTargetsSurvivor()
    {
        var run = Fight(21, A with { Speed = 101 }, Medic with { Speed = 100 },
            B with { MaxHp = 100, Speed = 1 }, Create(false).Units[3]);
        Assert.DoesNotContain(run.Events, e => e.Kind == EventKind.Cancelled);
        Assert.Equal(100, run.Frames[^1].Units.Single(s => s.Id == Cleric).Gauge);
        Assert.Equal(850, run.Frames[^1].Units.Single(s => s.Id == Keeper).Hp);
    }

    [Fact]
    public void ScreensAndLaneTiesRespectFormation()
    {
        var left = A with { Id = 10, Cell = new(0, Rank.Front) };
        var right = A with { Cell = new(2, Rank.Front) };
        var back = A with { Id = 9, Cell = new(0, Rank.Back) };
        var run = Fight(20, left, right, back, B);
        Assert.Contains(run.Events, e => e.Actor == Guard && e.Target == 10);
        Assert.Contains(run.Events, e => e.Actor == 9 && e.Kind == EventKind.Forfeit);
        Assert.True(back.Cell.Adjacent(left.Cell));
        Assert.False(back.Cell.Adjacent(B.Cell));
    }

    [Fact]
    public void OpeningAdvantageDoesNotChangeIntervalAndEffectsCompose()
    {
        var combo = Strike with { Effects = [new(EffectKind.Damage, 60), new(EffectKind.Damage, 40)] };
        var run = Fight(20, A with { OpeningGauge = Battle.FullGauge, Basic = combo }, B with { Speed = 1 });
        var hits = run.Events.Where(e => e.Kind == EventKind.Damage).ToArray();
        Assert.Equal(new[] { 0, 0, 20, 20 }, hits.Select(e => e.Tick));
        Assert.Equal(hits[0].ActionId, hits[1].ActionId);
        Assert.Equal(800, hits[^1].After);
    }

    [Fact]
    public void NinetySecondLimitStillResolvesFinalTick()
    {
        var run = Fight(1800, A with { Speed = 10 }, B with { Speed = 1, MaxHp = 2000 });
        Assert.Equal(Outcome.Timeout, run.Result);
        Assert.Equal(1800, run.Events[^1].Tick);
    }

    [Fact]
    public void DeploymentRejectsInvalidInputs()
    {
        void Invalid(Unit u) => Assert.Throws<ArgumentException>(() => Fight(60, A, u, B));
        Invalid(Medic with { Id = Knight });
        Invalid(Medic with { Cell = A.Cell });
        Invalid(Medic with { Cell = new(3, Rank.Front) });
        Invalid(Medic with { Orders = [new(Mend, Condition.LethalWithinSecond)] });
        Invalid(Medic with { Speed = 0 });
        Invalid(Medic with { OpeningGauge = -1 });
        Invalid(Medic with { Orders = [.. Enumerable.Repeat(new Order(Mend), 7)] });
    }
}
