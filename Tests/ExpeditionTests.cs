using TickTockTactics;
using TickTockTactics.Workshop;
using Xunit;

namespace Tests;

public class ExpeditionTests
{
    private static readonly Unit Trap = new(20, "Trap", Side.Opposition, new(1, Rank.Front), 1, 1,
        new("Crush", Target.LeadingRank, [new(EffectKind.Damage, 9000)]), [], OpeningGauge: Battle.FullGauge);
    private static readonly Wave Ambush = new("Trap", "", [Trap]);

    [Fact]
    public void VictoriesResetCasualtiesAndKeepOnlyThePlan()
    {
        var roster = Company.Start().Rotate();
        var run = new ExpeditionRun(new("Test", [Ambush, Ambush]), roster, 42);
        Assert.Throws<InvalidOperationException>(() => run.Place(5, new(0, Rank.Back)));
        Assert.Throws<InvalidOperationException>(() => run.Continue());
        var cell = new Cell(2, Rank.Front);
        run.Place(1, cell);
        run.Swap(2, 0, 3);
        var first = run.Fight();
        Assert.Equal(0, first.Frames[^1].Units.Single(u => u.Id == 1).Hp);
        Assert.Equal(JourneyStage.Victory, run.Stage);
        Assert.Throws<InvalidOperationException>(() => run.Swap(1, 1, 2));
        Assert.Throws<InvalidOperationException>(() => run.Fight());
        run.Continue();
        Assert.Null(run.LastFight);
        var next = run.Fight();
        Assert.Equal(43u, next.Input.Seed);
        var knight = next.Input.Units.Single(u => u.Id == 1);
        Assert.Equal(cell, knight.Cell);
        Assert.Equal(knight.MaxHp, next.Events.First(e => e.Kind == EventKind.Damage && e.Target == 1).Before);
        Assert.Equal("Mend", next.Input.Units.Single(u => u.Id == 2).Loadout[3]!.Name);
        Assert.Equal("mend", roster.Members[1].Current.Slots[0]);
        Assert.NotEqual(cell, roster.Members[0].Position);
        Assert.Equal(JourneyStage.Complete, run.Stage);
        Assert.Throws<InvalidOperationException>(() => run.Continue());
    }

    [Fact]
    public void MovingBothRecruitsToBackCannotDodgeTheHammerOrRetryALoss()
    {
        var run = new ExpeditionRun(new("Test", [Ambush, Ambush]), Company.Start(), 42);
        run.Place(1, new(0, Rank.Back));
        var battle = run.Fight();
        Assert.Equal(2, battle.Events.Count(e => e.Kind == EventKind.Death));
        Assert.Equal(JourneyStage.Defeat, run.Stage);
        Assert.Throws<InvalidOperationException>(() => run.Fight());
        Assert.Throws<InvalidOperationException>(() => run.Continue());
        Assert.Throws<InvalidOperationException>(() => run.Place(1, new(1, Rank.Front)));
    }

    private static Unit Dummy(int id, DamageType type) => new(id, "Dummy", Side.Company,
        new(id, Rank.Front), 50000, 100, new("Tap", Target.Ranged, [new(EffectKind.Damage, 100, Type: type)]), []);

    [Fact]
    public void StokeDoublesOneWholeRankAttackThenExpires()
    {
        var press = BellFoundry.Route.Waves[0].Enemies[0];
        var recording = Simulation.Run(new Battle([Dummy(1, DamageType.Physical), Dummy(2, DamageType.Magical), press], 42, 80).WithRotations());
        var hits = recording.Events.Where(e => e.Actor == press.Id && e.Kind == EventKind.Damage).ToArray();
        Assert.Equal(new[] { 450, 450, 225, 225 }, hits.Select(e => e.Detail!.Raw));
        Assert.Equal(new[] { 200, 200, 100, 100 }, hits.Select(e => e.Detail!.ChargePercent));
    }

    [Theory]
    [InlineData(DamageType.Physical)]
    [InlineData(DamageType.Magical)]
    public void ShellChangesOnTheKilnsOwnTurns(DamageType type)
    {
        var kiln = BellFoundry.Route.Waves[1].Enemies[0] with { Speed = 80 };
        var battle = new Battle([Dummy(1, type), kiln], 42, 130).WithRotations();
        var result = Simulation.Run(battle);
        var hits = result.Events.Where(e => e.Actor == 1 && e.Kind == EventKind.Damage);
        Assert.Equal(new[] { 100, 25, 25, 200, 200, 200 }, hits.Select(e => e.Detail!.Raw));
        Assert.Equal(result.Events.ToArray(), Simulation.Run(battle).Events.ToArray());
    }
}
