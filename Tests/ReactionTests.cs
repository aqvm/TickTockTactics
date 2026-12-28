using TickTockTactics;
using Xunit;

namespace Tests;

public class ReactionTests
{
    private static readonly Reaction Counter = new("Counter", Trigger.Damaged, new(EffectKind.Damage, 1), false);
    private static readonly Unit Defender = BellTolls.Create(false).Units[0] with { Reaction = Counter };
    private static readonly Unit Attacker = BellTolls.Create(false).Units[2] with
    {
        Speed = 200, Basic = new("Ping", Target.Ranged, [new(EffectKind.Damage, 2)])
    };

    [Fact]
    public void AnOrdinaryActionRefreshesTheReaction()
    {
        var run = Simulation.Run(new([Defender, Attacker], 1, 39));
        Assert.Equal(new[] { 10, 30 }, run.Events.Where(e => e.Kind == EventKind.Reaction).Select(e => e.Tick));
        Assert.True(run.Frames[0].Units[0].ReactionReady);
        Assert.False(run.Frames[10].Units[0].ReactionReady);
        Assert.Equal(1000, run.Frames[10].Units[0].Gauge);
        Assert.True(run.Frames[20].Units[0].ReactionReady);
        Assert.False(run.Frames[30].Units[0].ReactionReady);
    }

    [Fact]
    public void ForfeitRefreshesOnceAtTheTurnBoundary()
    {
        var blocked = Defender with { Cell = new(1, Rank.Back) };
        var screen = BellTolls.Create(false).Units[1] with { Cell = new(1, Rank.Front) };
        var run = Simulation.Run(new([blocked, screen, Attacker], 1, 35));
        Assert.Equal(new[] { 10, 30 }, run.Events.Where(e => e.Kind == EventKind.Reaction).Select(e => e.Tick));
        Assert.Contains(run.Events, e => e.Kind == EventKind.Forfeit && e.Tick == 20);
        Assert.True(run.Frames[20].Units[0].ReactionReady);
    }

    [Fact]
    public void CounterChainStopsAndRetainsCause()
    {
        var both = Attacker with { Reaction = Counter, Basic = Attacker.Basic with
            { Effects = [new(EffectKind.Damage, 1), new(EffectKind.Damage, 1)] } };
        var run = Simulation.Run(new([Defender, both], 1, 10));
        var root = Assert.Single(run.Events, e => e.Kind == EventKind.Chosen);
        var reactions = run.Events.Where(e => e.Kind == EventKind.Reaction).ToArray();
        Assert.Equal(2, reactions.Length);
        Assert.Equal(root.ActionId, reactions[0].CausedBy);
        Assert.Equal(reactions[0].ActionId, reactions[1].CausedBy);
        Assert.All(run.Frames[^1].Units, u => Assert.False(u.ReactionReady));
    }

    [Fact]
    public void LethalHitCannotTriggerCounter()
    {
        var run = Simulation.Run(new([Defender with { MaxHp = 2 }, Attacker], 1, 10));
        Assert.DoesNotContain(run.Events, e => e.Kind == EventKind.Reaction);
    }
}
