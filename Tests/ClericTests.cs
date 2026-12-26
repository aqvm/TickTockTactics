using TickTockTactics;
using TickTockTactics.Workshop;
using Xunit;
using static TickTockTactics.Workshop.Catalog;

namespace Tests;

public class ClericTests
{
    private static readonly Unit Cleric = Company.Start().Members[1].Deploy() with { Orders = [] };
    private static readonly Unit Ally = Company.Start().Members[0].Deploy() with
        { PhysicalArmor = 0, MaxHp = 1000, Speed = 1 };
    private static readonly Unit Enemy = BellTolls.Create(false).Units[2] with { Speed = 1, MaxHp = 5000 };
    private static readonly Ability Mend = Skill("mend").Action!;
    private static readonly Ability Ward = Skill("sanctuary").Action!;
    private static readonly Ability Purify = Skill("purify").Action!;
    private static readonly Reaction Mercy = Skill("recover").Reaction!;
    private static Unit Cast(Unit actor, Ability a) => actor with { OpeningGauge = Battle.FullGauge, Orders = [new(a)] };
    private static Unit Hit(params int[] amounts) => Cast(Enemy with { Speed = 100 },
        new("Strike", Target.Ranged, [.. amounts.Select(n => new Effect(EffectKind.Damage, n))]));
    private static Unit Poison(int stacks) => Cast(Enemy, new("Spores", Target.Ranged, [new(EffectKind.Poison, stacks)]));
    private static Recording Run(int end, params Unit[] units) => Simulation.Run(new([.. units], 42, end));
    private static Status At(Recording run, int tick, Unit unit) => run.Frames[tick].Units.Single(s => s.Id == unit.Id);

    [Fact]
    public void WorkshopClericFitsFourPointsAndTriageTravels()
    {
        var r = Company.Start().Members[1];
        foreach (var skill in Skills.Where(s => s.School == Job.Cleric && s.Cost > 0))
            r = r.Train(skill) with { Current = r.Current.Toggle(skill) };
        var u = r.Deploy();
        Assert.Equal((1050, 75, 100), (u.MaxHp, u.Speed, u.Power));
        Assert.Equal(0, r.Remaining(Job.Cleric));
        Assert.True(u.Benediction && u.DivineTriage);
        Assert.Equal(Mercy, u.Reaction);
        var knight = (r with { Current = r.Current.Equip(Job.Knight, Job.Cleric) }).Deploy();
        Assert.True(knight.DivineTriage);
        Assert.False(knight.Benediction);
    }

    [Theory]
    [InlineData(500, 300)]
    [InlineData(510, 450)]
    public void TriageChecksHealthBeforeHealing(int damage, int healing)
    {
        var run = Run(1, Ally, Cast(Cleric with { DivineTriage = true }, Mend), Hit(damage));
        Assert.Equal(1000 - damage + healing, At(run, 0, Ally).Hp);
        Assert.Equal(10m, At(run, 0, Ally).Readiness);
    }

    [Fact]
    public void BenedictionRequiresRealHealingOfAnotherAndGrantsOncePerAction()
    {
        var twice = Mend with { Effects = [.. Mend.Effects, .. Mend.Effects] };
        var run = Run(1, Ally, Cast(Cleric, twice), Hit(700));
        Assert.Equal(900, At(run, 0, Ally).Hp);
        Assert.Single(run.Events, e => e.Kind == EventKind.ReadinessGained);
        Assert.DoesNotContain(Run(1, Ally, Cast(Cleric, Mend), Enemy).Events, e => e.Kind == EventKind.ReadinessGained);
        var self = Run(1, Cast(Cleric, Mend), Hit(400));
        Assert.Equal(950, At(self, 0, Cleric).Hp);
        Assert.DoesNotContain(self.Events, e => e.Kind == EventKind.ReadinessGained);
    }

    [Fact]
    public void MercyCanRescueTwiceBelowThresholdAfterRefreshAndCarrySurplus()
    {
        var ally = Ally with { OpeningGauge = 1900, Speed = 20 };
        var healer = Cleric with { Reaction = Mercy, OpeningGauge = Battle.FullGauge };
        var second = Hit(150) with { Id = 4, Cell = new(2, Rank.Front), Speed = 50 };
        var run = Run(1, ally, healer, Hit(950), second);
        Assert.Equal(2, run.Events.Count(e => e.Action == "Mercy" && e.Kind == EventKind.Heal));
        Assert.Equal(200, At(run, 0, ally).Hp);
        Assert.Equal(115m, At(run, 0, ally).Readiness);
        Assert.Equal(1, Assert.Single(run.Events, e => e.Actor == 1 && e.Kind == EventKind.Chosen).Tick);
        Assert.Equal(16m, At(run, 1, ally).Readiness);
    }

    [Theory]
    [InlineData(750, 250)]
    [InlineData(760, 465)]
    [InlineData(1000, 0)]
    public void MercyChecksStrictSurvivalThresholdAndUsesTriage(int damage, int hp)
    {
        var run = Run(1, Ally, Cleric with { DivineTriage = true, Reaction = Mercy }, Hit(damage));
        Assert.Equal(hp, At(run, 0, Ally).Hp);
        Assert.Equal(hp == 465 ? 10m : 0m, At(run, 0, Ally).Readiness);
    }

    [Theory]
    [InlineData(800, 100, 650)]
    [InlineData(50, 800, 150)]
    [InlineData(0, 800, 200)]
    public void SanctuaryCapsOnlyTheNextHit(int first, int second, int hp)
    {
        var run = Run(1, Ally with { TemperedSteel = true }, Cast(Cleric, Ward),
            Hit(first, second) with { Speed = 10 });
        Assert.Equal(hp, At(run, 0, Ally).Hp);
        Assert.False(At(run, 0, Ally).Sanctuary);
        Assert.Equal(0, At(run, 0, Ally).Prevented);
    }

    [Fact]
    public void PoisonBypassesHitDefensesAndExpiresAfterFivePulses()
    {
        var run = Run(101, Ally with { PhysicalArmor = 500 }, Cast(Cleric with { Speed = 2 }, Ward), Poison(2));
        var pulses = run.Events.Where(e => e.Action == "Poison" && e.Kind == EventKind.Damage).ToArray();
        Assert.Equal(new[] { 20, 40, 60, 80, 100 }, pulses.Select(e => e.Tick));
        Assert.All(pulses, e => Assert.True(e.Detail is { Hit: false, Type: DamageType.Magical }));
        Assert.Equal(800, At(run, 100, Ally).Hp);
        Assert.True(At(run, 100, Ally).Sanctuary);
        Assert.Null(At(run, 100, Ally).Poison);
    }

    [Fact]
    public void PoisonRefreshPreservesPulseTimeAndPurifySkipsCleanAllies()
    {
        var healer = Cleric with { Speed = 80, Orders = [new(Purify, Condition.PoisonStacks, 3)] };
        var extra = Poison(1) with { Id = 4, Cell = new(2, Rank.Front), Speed = 50, OpeningGauge = 1500 };
        var run = Run(50, Ally, healer, Poison(2), extra);
        Assert.Equal(110, At(run, 10, Ally).Poison!.Expires);
        Assert.Equal(940, At(run, 20, Ally).Hp);
        Assert.Null(At(run, 25, Ally).Poison);
        Assert.Equal(3, Assert.Single(run.Events, e => e.Kind == EventKind.Purified).Amount);
        Assert.Contains(run.Events, e => e.Tick == 50 && e.Action == "Light bolt");
    }

    [Fact]
    public void PurificationRanksRemainingDurationThenStacksThenRecency()
    {
        Affliction a = new("A", 2, 100, 4, 20, 1, 2);
        var b = a with { Name = "B", Applied = 5 };
        var c = a with { Name = "C", Stacks = 3 };
        var d = a with { Name = "D", Expires = 101, Stacks = 1 };
        Assert.Equal(d, Affliction.Choose([a, b, c, d]));
        Assert.Equal(c, Affliction.Choose([a, b, c]));
        Assert.Equal(b, Affliction.Choose([a, b]));
        Assert.Equal(a, Affliction.Choose([a, b, c, d], "A"));
    }

    [Fact]
    public void PremonitionSeesLethalPoisonWithoutApplyingItTwice()
    {
        var healer = Cleric with { Speed = 100, OpeningGauge = 1000, Premonition = true,
            Orders = [new(Mend, Condition.LethalWithinSecond)] };
        var run = Run(20, Ally, healer, Poison(10), Hit(850) with { Id = 4, Speed = 50, Cell = new(2, Rank.Front) });
        Assert.Contains(run.Events, e => e.Tick == 10 && e.Forecast is { Cause: "Poison", Tick: 20 });
        Assert.Equal(250, At(run, 20, Ally).Hp);
    }
}
