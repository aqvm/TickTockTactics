using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using TickTockTactics;
using TickTockTactics.Workshop;
using Xunit;
using static TickTockTactics.Workshop.Catalog;
using static TickTockTactics.StandardSupport;

namespace Tests;

public class HeraldTests
{
    private static readonly Recruit Agnes = Company.Start().Members[2] with { Position = new(0, Rank.Back) };
    private static readonly Unit Banner = Agnes.Deploy();
    private static readonly Unit Ally = Company.Start().Members[0].Deploy() with
        { Cell = new(0, Rank.Front), PhysicalArmor = 0, MaxHp = 1000, Speed = 40 };
    private static readonly Reaction Rally = Skill("rally-to-me").Reaction!;
    private static Unit Foe(int speed, int damage, bool area = false, int attacks = 1, bool hit = true) =>
        new(3, "Foe", Side.Opposition, new(0, Rank.Front), 9990, speed,
            new("Arrow", area ? Target.AllEnemies : Target.Ranged, [new(EffectKind.Damage, damage, Hit: hit)], attacks), []);
    private static Recording Run(int end, params Unit[] units) => Simulation.Run(new([.. units], 42, end));
    private static Status At(Recording r, int tick, Unit u) => r.Frames[tick].Units.Single(s => s.Id == u.Id);

    [Fact]
    public void ThreeDistinctPortableSupportsAndNoOrders()
    {
        var b = Agnes.Current;
        Assert.Equal((950, 80, 0), (Banner.MaxHp, Banner.Speed, Banner.OpeningGauge));
        Assert.Equal(Defend, Banner.Standard);
        Assert.True(Banner.StandardBearer);
        Assert.Empty(b.Actives);
        Assert.Throws<InvalidOperationException>(() => b.Toggle(Skill("mend")));
        var hybrid = b.Toggle(Skill("triage")).Toggle(Skill("fort")).Toggle(Skill("recover"));
        var r = Agnes.Train(Skill("triage")).Train(Skill("fort")).Train(Skill("recover")) with { Current = hybrid };
        Assert.True(r.Deploy().DivineTriage && r.Deploy().TemperedSteel);
        Assert.Throws<InvalidOperationException>(() => hybrid.Toggle(Skill("lead")));
        Assert.Equal(2, hybrid.Toggle(Skill("fort")).Supports.Length);
        Assert.Single(hybrid.Equip(Job.Knight, null).Supports);
        foreach (var bad in new[] { b with { Secondary = Job.Mage }, b with { Actives = ["slam"] },
                     b with { Supports = ["standard","standard"] }, b with { Orders = [new("mend")] } })
            Assert.Throws<InvalidOperationException>(() => (Agnes with { Current = bad }).Deploy());
        var knight = Build.Start(Job.Knight).Toggle(Skill("standard"));
        Assert.True(knight.Allows(Skill("lead")));
        var trained = (Agnes with { Current = knight }).Deploy();
        Assert.Equal(44, At(Run(1, Ally, trained, Foe(1,10)), 0, Ally).Speed);
    }

    [Fact]
    public void RaiseBeforeLeadingThenInterruptAndRecover()
    {
        var diagonal = Ally with { Id = 2, Cell = new(1, Rank.Front) };
        var run = Run(50, Banner with { Standard = Defend | Lead }, Ally, diagonal, Foe(60, 10, true));
        Assert.False(At(run, 24, Banner).FlagRaised);
        Assert.Equal(40, At(run, 24, Ally).Speed);
        Assert.True(At(run, 25, Banner).FlagRaised);
        Assert.Equal(44, At(run, 25, Ally).Speed);
        Assert.Equal(80, At(run, 25, Banner).Speed);
        Assert.Equal(55m, At(run, 25, Ally).Readiness);
        Assert.Equal(50m, At(run, 25, diagonal).Readiness);
        Assert.False(At(run, 34, Banner).FlagRaised);
        Assert.Equal(40, At(run, 34, Ally).Speed);
        Assert.True(At(run, 50, Banner).FlagRaised);
        Assert.Equal(new[] {25,50}, run.Events.Where(e => e.Kind == EventKind.ReadinessGained).Select(e => e.Tick));
    }

    [Theory]
    [InlineData(true, 50, true)]
    [InlineData(true, 40, false)]
    [InlineData(false, 0, true)]
    public void OnlyDamagingHitsInterrupt(bool hit, int armor, bool raised)
    {
        var run = Run(34, Banner with { PhysicalArmor = armor }, Foe(60, 50, hit: hit));
        Assert.Equal(raised, At(run, 34, Banner).FlagRaised);
    }

    [Fact]
    public void AvoidancePrecedesInterposeAndConsumesOnlyOneWave()
    {
        var guard = Ally with { Id = 6, Reaction = Skill("interpose").Reaction };
        var run = Run(34, Banner with { Standard = Cover }, guard, Foe(60, 100, true, 2));
        Assert.Single(run.Events, e => e.Kind == EventKind.Avoided && e.Attack == 1);
        Assert.Single(run.Events, e => e.Kind == EventKind.Reaction && e.Attack == 2);
        Assert.Single(run.Events, e => e.Kind == EventKind.Interrupted && e.Attack == 2);
        Assert.Equal(900, At(run, 34, Banner).Hp);
        Assert.Equal(750, At(run, 34, guard).Hp);
    }

    [Fact]
    public void CoverStartsActiveOnOtherJobsAndRefreshesEachTurn()
    {
        var unit = Ally with { Standard = Cover, Speed = 100 };
        var run = Run(31, unit, Foe(200, 50, true));
        Assert.Equal(new[] { 10, 30 }, run.Events.Where(e => e.Kind == EventKind.Avoided).Select(e => e.Tick));
        Assert.Equal(950, At(run, 31, unit).Hp);
    }

    [Fact]
    public void FirstVolleyBeforePlantConnectsAndLastSurvivorKeepsPlanting()
    {
        var run = Run(76, Banner with { Standard = Cover }, Foe(100, 50, true));
        Assert.Equal(900, At(run, 20, Banner).Hp);
        Assert.Equal(3, run.Events.Count(e => e.Kind == EventKind.Planted));
        Assert.DoesNotContain(run.Events, e => e.Actor == Banner.Id && e.Kind == EventKind.Damage);
    }

    [Fact]
    public void RallyStacksWithFarewellEvenWhenSpentAndPreservesMissingHp()
    {
        var survivor = Ally with { Id = 8, Cell = new(1, Rank.Front), MaxHp = 2000, Speed = 20 };
        var run = Run(100, Ally with { MaxHp = 200 }, Banner with { Reaction = Rally, Speed = 1 },
            survivor, Foe(100, 1000));
        var boosts = run.Events.Where(e => e.Kind == EventKind.Rally).Select(e => e.Amount);
        Assert.Equal(new int?[] {5, 10}, boosts);
        Assert.False(At(run, 20, Banner).ReactionReady);
        var s = At(run, 60, survivor);
        Assert.Equal((2310, 1310, 23, 1.155m), (s.MaxHp, s.Hp, s.Speed, s.Rally));
        Assert.Equal(231, Assert.Single(run.Events, e => e.Kind == EventKind.Damage && e.Actor == survivor.Id).Amount);
    }

    [Fact]
    public void SimultaneousLossesGiveOnlyTheFarewellAndNoResurrection()
    {
        var survivor = Ally with { Id = 8, Cell = new(1, Rank.Front), MaxHp = 2000 };
        var run = Run(20, Ally, Banner with { Reaction = Rally }, survivor, Foe(100, 1000, true));
        Assert.Equal(10, Assert.Single(run.Events, e => e.Kind == EventKind.Rally).Amount);
        Assert.Equal(0, At(run, 20, Ally).Hp);
        Assert.Equal(0, At(run, 20, Banner).Hp);
        Assert.Equal(1200, At(run, 20, survivor).Hp);
        var gain = Assert.Single(run.Events, e => e.Kind == EventKind.RallyGain);
        Assert.Equal((1000, 1200, 2200), (gain.Before!.Value, gain.After!.Value, gain.Bonus!.MaxHp));
        Assert.DoesNotContain(run.Events, e => e.Kind == EventKind.Heal);
    }

    [Fact]
    public void MultipleBorrowersStackMultiplicativelyWhileOrdinaryTriggersRespectCooldown()
    {
        var one = Ally with { Id = 6, Reaction = Rally, Cell = new(2, Rank.Front), MaxHp = 4000 };
        var two = one with { Id = 7, Cell = new(2, Rank.Back) };
        var run = Run(40, Ally, Banner, one, two, Foe(100, 1200));
        Assert.Equal(2, run.Events.Count(e => e.Kind == EventKind.Rally));
        Assert.Equal(1.1025m, At(run, 40, one).Rally);
        Assert.Equal(4410, At(run, 40, two).MaxHp);
    }

    [Fact]
    public void OriginalSaveConvertsBothHeraldAndBorrowedOrdersAndRefundsRetiredSkills()
    {
        var options = new JsonSerializerOptions { Converters = { new JsonStringEnumConverter() } };
        var old = JsonSerializer.SerializeToNode(new { Version = 1, Company = Company.Start() }, options)!;
        var members = old["Company"]!["Members"]!.AsArray();
        foreach (var r in members)
        {
            var build = r!["Current"]!.AsObject();
            build.Remove("Supports");
            build["Support"] = null;
        }
        var agnes = members[2]!;
        agnes["Learned"] = new JsonArray("rally", "triage");
        var herald = agnes["Current"]!;
        herald["Actives"] = new JsonArray("aid", "rally", "mend");
        herald["Support"] = "triage";
        herald["Secondary"] = "Cleric";
        herald["Orders"] = JsonSerializer.SerializeToNode(new[] { new Tactic("aid") }, options);
        agnes["Presets"]!["Banner"] = herald.DeepClone();
        var other = members[0]!["Current"]!;
        other["Secondary"] = "Herald";
        other["Actives"] = new JsonArray("slam", "aid");
        other["Orders"] = JsonSerializer.SerializeToNode(new[] { new Tactic("aid"), new Tactic("slam") }, options);
        var team = Storage.Parse(old.ToJsonString());
        Assert.Equal(4, team.Members[2].Remaining(Job.Herald));
        Assert.Equal(new[] { "standard", "triage" }, team.Members[2].Presets["Banner"].Supports.ToArray());
        Assert.Null(team.Members[0].Current.Secondary);
        Assert.Equal("slam", Assert.Single(team.Members[0].Current.Orders).Action);
        Assert.All(team.Members, m => Assert.Empty(m.Issues()));
    }

    [Fact]
    public void ArrowStormRepeatsWithPortableSupportsAndSavedPlans()
    {
        var r = Agnes;
        foreach (var s in new[] { Skill("cover"), Skill("lead"), Skill("rally-to-me") })
            r = r.Train(s) with { Current = r.Current.Toggle(s) };
        var team = Company.Start().Update(r.Save("Colors"));
        var run = Simulation.Run(team.Battle(Encounter.Barrage));
        Assert.Contains(run.Events, e => e.Kind == EventKind.Avoided && e.Tick == 34);
        Assert.Contains(run.Events, e => e.Kind == EventKind.Interrupted && e.Tick == 65);
        Assert.True(At(run, 75, Banner).FlagRaised);
        Assert.DoesNotContain(run.Events, e => e.Kind == EventKind.Damage && e.Tick == 34 && e.Target == 5);
        var json = JsonSerializer.Serialize(new { Version = 2, Company = team },
            new JsonSerializerOptions { Converters = { new JsonStringEnumConverter() } });
        var saved = Storage.Parse(json);
        var replay = Simulation.Run(saved.Battle(Encounter.Barrage));
        Assert.Equal(run.Events.ToArray(), replay.Events.ToArray());
        Assert.Equal(3, saved.Members[2].Presets["Colors"].Supports.Length);
    }

    [Fact]
    public void BorrowedReactionsWorkEvenWhileTheStandardIsDownButTriageNeedsTheFlag()
    {
        var healer = Banner with { Reaction = Skill("recover").Reaction, DivineTriage = true };
        var early = Run(20, Ally, healer, Foe(100, 900));
        var late = Run(34, Ally, healer, Foe(60, 900));
        Assert.Equal(250, At(early, 20, Ally).Hp);
        Assert.Equal(325, At(late, 34, Ally).Hp);
    }

    [Fact]
    public void RallyChangesHealthThresholdsAndHealingCeilingsWithoutTriggeringBenediction()
    {
        var cleric = Company.Start().Members[1].Deploy() with
        {
            Id = 7, Cell = new(2, Rank.Back), Reaction = Rally, Speed = 80, PhysicalArmor = 1000,
            Orders = [new(BellTolls.Mend, Condition.BelowPercent, 95)]
        };
        var shield = Ally with { Id = 6, MaxHp = 2000, Cell = new(1, Rank.Front), PhysicalArmor = 800 };
        var run = Run(25, Ally, cleric, shield, Foe(100,1000,true));
        Assert.DoesNotContain(run.Events, e => e.Tick == 20 && e.Kind == EventKind.ReadinessGained);
        Assert.Equal(2100, At(run, 20, shield).MaxHp);
        Assert.Equal(1900, At(run, 20, shield).Hp);
        Assert.Equal(2100, At(run, 25, shield).Hp);
        Assert.Equal(1103, At(run, 25, cleric).Hp);
    }
}
