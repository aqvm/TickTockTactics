using TickTockTactics;
using Xunit;
using static TickTockTactics.BellTolls;

namespace Tests;

public class TimelineTests
{
    private static readonly Unit Hero = Create(false).Units[0];
    private static readonly Unit Enemy = Create(false).Units[2];
    private static readonly Unit Healer = Create(false).Units[1];
    private static Recording Fight(int ticks, params Unit[] units) =>
        Simulation.Run(new([.. units], 42, ticks));

    [Fact]
    public void EqualTickHealPrecedesDamageEvenWithHigherActorId()
    {
        var b = Create(false);
        var healer = Healer with
        {
            Id = 20, Orders = [new(Mend with { CastTicks = 10 }, Condition.BelowPercent, 50), Order.Wait]
        };
        var run = Fight(65, Hero, healer, Enemy, b.Units[3]);
        Assert.Collection(run.Events.Where(e => e.Tick == 60),
            e => Assert.True(e.Kind == EventKind.Heal && e.After == 70),
            e => Assert.True(e.Kind == EventKind.Damage && e.After == 10),
            e => Assert.True(e.Actor == Knight && e.Kind == EventKind.Wait));
    }

    [Fact]
    public void EqualTargetsAndSimultaneousHitsUseStableIds()
    {
        var low = Hero with { Id = 7 };
        var high = Healer with { Id = 8, Orders = [Order.Wait] };
        var shooter = Enemy with { Orders = [new(Strike with { Target = Target.Ranged })] };
        var second = shooter with { Id = 2, Cell = new(0, Rank.Back) };
        var run = Fight(12, high, shooter, low, second);
        var hits = run.Events.Where(e => e.Kind == EventKind.Damage);
        Assert.Equal(new[] { 2, 3 }, hits.Select(e => e.Actor));
        Assert.All(hits, e => Assert.Equal(7, e.Target));
    }

    [Fact]
    public void EmptyFrontExposesBackRankToBellKeeper()
    {
        var exposed = Healer with { Id = 5, Cell = new(2, Rank.Back), Orders = [Order.Wait] };
        var run = Fight(65, Hero, Healer, exposed, Enemy, Create(false).Units[3]);
        var strike = Assert.Single(run.Events, e => e.Actor == Keeper && e.Kind == EventKind.Damage);
        Assert.Equal(5, strike.Target);
        Assert.Equal(20, strike.After);
    }

    [Fact]
    public void MeleePrefersLeftAtEqualDistanceAndScreensBackline()
    {
        var left = Hero with { Id = 10, Cell = new(0, Rank.Front) };
        var right = Hero with { Cell = new(2, Rank.Front) };
        var back = Healer with { Cell = new(0, Rank.Back), Orders = [] };
        var run = Fight(12, left, right, back, Enemy with { Orders = [] });
        Assert.Equal(10, Assert.Single(run.Events, e => e.Kind == EventKind.Damage).Target);
        Assert.Contains(run.Events, e => e.Actor == Cleric && e.Rule == 0 &&
            e.Kind == EventKind.Wait && e.Reason == "No legal target");
        Assert.True(back.Cell.Adjacent(left.Cell));
        Assert.False(back.Cell.Adjacent(Enemy.Cell));
    }

    [Fact]
    public void SkippedRuleFallsThroughAndRecoveryUsesExactBoundary()
    {
        var fighter = Hero with { Orders = [new(Mend, Condition.BelowPercent, 50)] };
        var run = Fight(31, fighter, Enemy with { Orders = [Order.Wait] });
        Assert.Equal(new[] { 0, 18 }, run.Events.Where(e => e.Kind == EventKind.Cast && e.Rule == 0).Select(e => e.Tick));
        Assert.Equal(new[] { 12, 30 }, run.Events.Where(e => e.Kind == EventKind.Damage).Select(e => e.Tick));
        Assert.Contains(run.Events, e => e.Kind == EventKind.Skipped && e.Rule == 1);
    }

    [Fact]
    public void InterruptAndDamageShareOneOriginAndPreventSameTickStrike()
    {
        var bash = Strike with { Effects = [new(EffectKind.Damage, 20), new(EffectKind.Interrupt)] };
        var run = Fight(13, Hero with { Id = 8, Orders = [new(bash)] }, Enemy with { Orders = [] });
        var hit = Assert.Single(run.Events, e => e.Kind == EventKind.Damage);
        var interrupt = Assert.Single(run.Events, e => e.Kind == EventKind.Interrupted);
        var cancel = Assert.Single(run.Events, e => e.Kind == EventKind.Cancelled);
        Assert.Equal(hit.CastId, interrupt.CastId);
        Assert.Equal(hit.CastId, cancel.CausedBy);
        Assert.Equal(Guard, cancel.Actor);
        Assert.Equal("Interrupted", cancel.Reason);
        Assert.Equal(80, hit.After);
    }

    [Fact]
    public void DeathCancelsPendingCastImmediatelyAndEndsBattle()
    {
        var run = Fight(65, Hero with { MaxHp = 10, Orders = [new(Strike with { CastTicks = 15 })] },
            Enemy with { Orders = [] });
        Assert.Equal(Outcome.OppositionWon, run.Result);
        Assert.Equal(12, run.Frames[^1].Tick);
        Assert.Contains(run.Events, e => e.Kind == EventKind.Cancelled && e.Reason == "Caster died");
        Assert.Null(run.Frames[^1].Units[0].Pending);
    }

    [Fact]
    public void NinetySecondsOfWaitingTimesOut()
    {
        var run = Fight(1800, Hero, Enemy with { Orders = [Order.Wait] });
        Assert.Equal(Outcome.Timeout, run.Result);
        Assert.Equal(1800, run.Frames[^1].Tick);
    }

    [Fact]
    public void DeploymentRejectsInvalidInputs()
    {
        void Invalid(Unit u) => Assert.Throws<ArgumentException>(() => Fight(60, Hero, u, Enemy));
        Invalid(Healer with { Id = Knight });
        Invalid(Healer with { Cell = Hero.Cell });
        Invalid(Healer with { Cell = new(3, Rank.Front) });
        Invalid(Healer with { Orders = [new(Mend, Condition.LethalWithinSecond)] });
        Invalid(Healer with { Orders = [new(Mend with { CastTicks = 0 })] });
        Invalid(Healer with { Orders = [.. Enumerable.Repeat(Order.Wait, 7)] });
    }
}
