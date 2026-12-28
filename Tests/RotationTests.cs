using TickTockTactics;
using TickTockTactics.Workshop;
using Xunit;
using static TickTockTactics.Workshop.Catalog;

namespace Tests;

public class RotationTests
{
    private static readonly Unit Actor = Company.Start().Members[0].Deploy() with
        { OpeningGauge = Battle.FullGauge, Speed = 100, Orders = [], PhysicalArmor = 0, Priority = ForecastPriority.Damage };
    private static readonly Unit Foe = new(3, "Target", Side.Opposition, Actor.Cell, 20000, 1,
        new("Dart", Target.Ranged, [new(EffectKind.Damage, 125)]), []);
    private static Ability A(string id) => Skill(id).Action!;
    private static Recording Play(int ticks, params Unit[] team) =>
        Simulation.Run(new Battle([.. team], 42, ticks).WithRotations());
    private static Entry[] Turns(Recording r, int id = 1) =>
        r.Events.Where(e => e.Actor == id && e.Kind is EventKind.Chosen or EventKind.Forfeit).ToArray();

    [Fact]
    public void FourSlotsRequireBasicAndDistinctActives()
    {
        Assert.Throws<ArgumentException>(() => Play(1, Actor with { Loadout = [null] }, Foe));
        Assert.Throws<ArgumentException>(() => Play(1, Actor with { Loadout = [A("slam"), null, A("slam"), null] }, Foe));
        Assert.Throws<ArgumentException>(() => Play(1, Actor with { Loadout = [A("slam"), A("echo"), A("mend"), A("stitch")] }, Foe));
    }

    [Fact]
    public void FillersCanMoveAndRemovingASkillKeepsItsNeighbors()
    {
        var b = Build.Start(Job.Knight).Rotate().Swap(0, 3).Toggle(Skill("formation")).Rotate();
        Assert.Equal(new string?[] { "formation", null, null, "slam" }, b.Slots);
        b = b.Toggle(Skill("formation")).Rotate();
        Assert.Null(b.Slots[0]);
        Assert.Equal("slam", b.Slots[3]);
        var blank = b.Toggle(Skill("slam")).Rotate();
        Assert.Empty((Company.Start().Members[0] with { Current = blank }).Issues());
    }

    [Fact]
    public void FallbackSpendsSlotAndNeverScansAhead()
    {
        var turns = Turns(Play(80, Actor with { Loadout = [A("mend"), A("slam"), null, null] }, Foe));
        Assert.Equal(new[] { 1, 2, 3, 4, 1 }, turns.Select(t => t.Slot));
        Assert.Equal("Mend", turns[0].Scheduled);
        Assert.Equal(Actor.Basic.Name, turns[0].Action);
        Assert.Equal("Shield Bash", turns[1].Action);
    }

    [Fact]
    public void ScreenedForfeitSpendsSlotAndRearmsInterpose()
    {
        var screen = Actor with { Id = 0, Speed = 1, OpeningGauge = 0 };
        var back = Actor with { Cell = new(1, Rank.Back), Reaction = Skill("interpose").Reaction,
            Loadout = [A("slam"), A("formation"), null, null] };
        var run = Play(21, back, screen, Foe with { OpeningGauge = Battle.FullGauge, Speed = 110 });
        Assert.Equal(EventKind.Forfeit, Turns(run)[0].Kind);
        Assert.Equal(2, Turns(run)[1].Slot);
        Assert.Equal(new[] { 0, 19 }, run.Events.Where(e => e.Kind == EventKind.Reaction && e.Actor == back.Id).Select(e => e.Tick));
        Assert.True(run.Frames[0].Units.Single(s => s.Id == back.Id).ReactionReady);
    }

    [Fact]
    public void StitchInsertsAnExtraTurnOnlyWhenUnhurt()
    {
        var caster = Actor with { Loadout = [A("stitch"), null, null, null] };
        var clean = Play(100, caster, Foe);
        Assert.Equal(new[] { 1, 0, 2, 3, 4, 1 }, Turns(clean).Select(t => t.Slot));
        Assert.Equal(9, clean.Frames[20].CompanyStitches);
        var broken = Play(20, caster, Foe with { Speed = 150 });
        Assert.Contains(broken.Events, e => e.Kind == EventKind.Unraveled);
        Assert.Equal(2, Turns(broken)[1].Slot);
    }

    [Fact]
    public void PresciencePullsForwardWithoutDuplicatingAndDoesNotRecurse()
    {
        var seer = Actor with { Premonition = true, Loadout = [null, A("flare"), null, null] };
        var enemy = Foe with { Premonition = true, Loadout = [null, null, null, null], Speed = 101 };
        var r = Play(80, seer, enemy);
        Assert.Equal(new[] { 2, 1, 3, 4, 2 }, Turns(r).Select(t => t.Slot));
        Assert.NotNull(Turns(r)[0].Vision);
        Assert.InRange(r.ForecastCount, 1, 20);
        Assert.Equal(r.Events.ToArray(), Play(80, seer, enemy).Events.ToArray());
    }

    [Fact]
    public void ClericChoosesHealingOverDamageAndCanPurifyWithoutAnOrder()
    {
        var medic = Actor with { Priority = ForecastPriority.Recovery, Benediction = true, Premonition = true, Loadout = [null, A("mend"), null, null] };
        var enemy = Foe with { Speed = 105, OpeningGauge = Battle.FullGauge };
        Assert.Equal("Mend", Turns(Play(1, medic, enemy))[0].Action);
        var dart = new Ability("Poison", Target.Ranged, [new(EffectKind.Damage, 1), new(EffectKind.Poison, 1)]);
        var run = Play(1, medic with { Loadout = [A("purify"), null, null, null] }, enemy with { Basic = dart });
        Assert.Contains(run.Events, e => e.Kind == EventKind.Purified);
    }

    [Fact]
    public void RepeatSmokeRequiresRegainingTheFrontAndWaitingAFullCycle()
    {
        var front = Actor with { Loadout = [A("smoke"), null, null, null] };
        var rear = front with { Id = 2, Cell = new(1, Rank.Back), OpeningGauge = 1000 };
        var loop = Play(81, front, rear, Foe);
        Assert.Equal(new[] { 0, 10, 80 }, loop.Events.Where(e => e.Kind == EventKind.Swap).Select(e => e.Tick));
        var alone = Play(81, front, rear with { Loadout = [null, null, null, null] }, Foe);
        Assert.Single(alone.Events, e => e.Kind == EventKind.Swap);
    }

    [Fact]
    public void PreviewIncludesFriendlyHasteAndIgnoresOpposition()
    {
        var caster = Actor with { Loadout = [A("echo"), null, null, null] };
        var ally = Actor with { Id = 2, Cell = new(2, Rank.Front), OpeningGauge = 0 };
        var fast = Rotations.Preview([caster, ally, Foe with { OpeningGauge = Battle.FullGauge }]);
        var slow = Rotations.Preview([caster with { Loadout = [null, A("echo"), null, null] }, ally]);
        Assert.True(Turns(fast, 2)[0].Tick < Turns(slow, 2)[0].Tick);
        Assert.DoesNotContain(fast.Events, e => e.Actor == Foe.Id);
    }
}
