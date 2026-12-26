using TickTockTactics;
using TickTockTactics.Workshop;
using Xunit;
using static TickTockTactics.Workshop.Catalog;

namespace Tests;

public class ChronomancerTests
{
    private const int Ready = Battle.FullGauge;
    private static readonly Recruit Recruit = Company.Start().Members[1] with { Current = Build.Start(Job.Chronomancer) };
    private static readonly Unit Seer = Recruit.Deploy() with { OpeningGauge = Ready };
    private static readonly Unit Ally = Company.Start().Members[0].Deploy() with { Speed = 1, PhysicalArmor = 0, MaxHp = 500 };
    private static Ability Attack(int n, int attacks = 1, bool magic = false, bool area = false) =>
        new("Attack", area ? Target.AllEnemies : Target.Ranged,
            [new(EffectKind.Damage, n, Type: magic ? DamageType.Magical : DamageType.Physical)], attacks);
    private static readonly Unit Foe = new(3, "Foe", Side.Opposition, Ally.Cell, 2000, 1, Attack(300), []);
    private static readonly Order Stitch = new(Skill("stitch").Action!);
    private static readonly Order Focus = new(Skill("future").Action!);
    private static readonly Order Hasten = new(Skill("echo").Action!);
    private static readonly Reaction Stop = Skill("stop").Reaction!;
    private static Recording Run(int end, params Unit[] units) => Simulation.Run(new([.. units], 42, end));
    private static Status At(Recording r, int tick, Unit u) => r.Frames[tick].Units.Single(s => s.Id == u.Id);
    private static Entry First(Recording r) => r.Events.First(e => e.Actor == Seer.Id && e.Kind == EventKind.Chosen);

    [Fact]
    public void KitAndSightRoundTrip()
    {
        var r = Recruit;
        foreach (var skill in Skills.Where(s => s.School == Job.Chronomancer && s.Cost != 0))
            r = r.Train(skill) with { Current = r.Current.Toggle(skill) };
        r = r with { Current = r.Current with { Orders = [new("future", Condition.BelowPercent, Foresight: true)] } };
        var json = System.Text.Json.JsonSerializer.Serialize(new { Version = 3, Company = Company.Start().Update(r) },
            new System.Text.Json.JsonSerializerOptions { Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() } });
        var u = Storage.Parse(json).Members[1].Deploy();
        Assert.Equal((900, 80, 60, 0), (u.MaxHp, u.Power, u.Speed, u.OpeningGauge));
        Assert.True(u.TemporalStrikes && u.Premonition && u.Orders.Single().Foresight);
        Assert.Equal(Stop, u.Reaction);
        Assert.Equal(0, r.Remaining(Job.Chronomancer));
    }

    [Fact]
    public void BatteryDrainsFiveTimesButNotOnRedirects()
    {
        var protector = Foe with { Id = 4, Cell = new(0, Rank.Front), Reaction = Skill("interpose").Reaction };
        var r = Run(1, Seer with { Orders = [new(Skill("flare").Action!)] }, Foe with { OpeningGauge = Ready }, protector);
        Assert.Equal(5, r.Events.Count(e => e.Kind == EventKind.ReadinessLost));
        Assert.All(r.Events.Where(e => e.Kind == EventKind.ReadinessLost), e => Assert.Equal(Foe.Id, e.Target));
        Assert.Equal(75, At(r, 0, Foe).Readiness);
    }

    [Fact]
    public void HastenIsPerRecipientAndDoesNotStack()
    {
        var second = Seer with { Id = 8, Cell = new(2, Rank.Front), Orders = [Hasten], Speed = 59 };
        var r = Run(20, Seer with { Orders = [Hasten with { When = Condition.OddTurn }] }, Ally, second, Foe);
        Assert.Equal(101, At(r, 0, Ally).Speed);
        Assert.Equal(100, At(r, 0, Seer).Speed);
        Assert.Equal(59, At(r, 0, second).Speed);
        Assert.Equal(0, At(r, 20, Ally).Hasten);
        Assert.Equal(20, At(r, 20, Ally).Gauge);
    }

    [Fact]
    public void FutureFocusProtectsEntireWaveThenBreaksOnCasterDamage()
    {
        var r = Run(1, Seer with { Orders = [Focus] }, Ally,
            Foe with { OpeningGauge = Ready, Basic = Attack(100, 2, area: true) });
        Assert.Equal(350, At(r, 0, Ally).Hp);
        Assert.Equal(750, At(r, 0, Seer).Hp);
        Assert.Null(At(r, 0, Seer).LinkedAlly);
        Assert.Single(r.Events, e => e.Kind == EventKind.LinkBroken);
    }

    [Fact]
    public void PoisonIsHalvedWithoutBreakingFocus()
    {
        var r = Run(20, Seer with { Id = 0, Orders = [Focus] }, Ally,
            Foe with { OpeningGauge = Ready, Orders = [new(new("Poison", Target.Ranged, [new(EffectKind.Poison, 2)]))] });
        var s = r.Frames[20].Units.Single(u => u.Id == 0);
        Assert.Equal(880, s.Hp);
        Assert.Equal(1, s.LinkedAlly);
    }

    [Fact]
    public void TimeStopCancelsRemainderAndSuspendsReadiness()
    {
        var r = Run(8, Seer with { Reaction = Stop, OpeningGauge = 0 }, Ally with { OpeningGauge = 600 },
            Foe with { OpeningGauge = Ready, Basic = Attack(300, 5, magic: true) });
        Assert.Equal(200, At(r, 0, Ally).Hp);
        Assert.Equal(7, At(r, 0, Ally).Frozen);
        Assert.Equal(600, At(r, 7, Ally).Gauge);
        Assert.Equal(601, At(r, 8, Ally).Gauge);
        Assert.Single(r.Events, e => e.Kind == EventKind.Frozen);
        Assert.Single(r.Events, e => e.Detail?.Prevention == "Time Stop");
        Assert.Equal(2, r.Events.Count(e => e.Kind == EventKind.Damage));
    }

    [Fact]
    public void StasisBlocksMeleeAndHealingAndPausesPoison()
    {
        var poison = Foe with { Id = 4, Cell = new(0, Rank.Front), OpeningGauge = Ready, Speed = 70,
            Orders = [new(new("Poison", Target.Ranged, [new(EffectKind.Poison, 1)]))] };
        var melee = Foe with { Id = 5, Cell = new(2, Rank.Front), Basic = Attack(200) with { Target = Target.Melee },
            OpeningGauge = Ready, Speed = 10 };
        var r = Run(27, Seer with { Speed = 40, Reaction = Stop, Orders = [new(BellTolls.Mend, Condition.BelowPercent, 90)] },
            Ally, poison, melee, Foe with { Speed = 60, OpeningGauge = Ready, Basic = Attack(500, magic: true) });
        Assert.Contains(r.Events, e => e.Kind == EventKind.Forfeit && e.Actor == 5);
        Assert.DoesNotContain(r.Events, e => e.Kind == EventKind.Heal);
        Assert.Equal(500, At(r, 26, Ally).Hp);
        Assert.Equal(480, At(r, 27, Ally).Hp);
    }

    [Fact]
    public void StitchCannotRefreshAndConsumesOnePerPositiveShare()
    {
        var r = Run(41, Seer with { TemporalStrikes = false, Speed = 100, Orders = [Stitch] }, Ally,
            Foe with { Speed = 50, Basic = Attack(80, 5) });
        Assert.Equal(9, r.Frames[20].CompanyStitches);
        Assert.Equal(4, r.Frames[40].CompanyStitches);
        Assert.Equal(5, r.Events.Count(e => e.Detail?.Prevention == "Stitch"));
        Assert.Equal(500, At(r, 40, Ally).Hp);
        Assert.False(At(r, 40, Seer).Preparing);
    }

    [Fact]
    public void PoisonUnravelsStitchBeforeSecondCast()
    {
        var r = Run(20, Seer with { Speed = 100, Orders = [Stitch] },
            Foe with { OpeningGauge = Ready, Orders = [new(new("Venom", Target.Ranged, [new(EffectKind.Poison, 1)]))] });
        Assert.Equal(0, r.Frames[20].CompanyStitches);
        Assert.Contains(r.Events, e => e.Kind == EventKind.Unraveled);
        Assert.True(At(r, 20, Seer).Preparing);
    }

    [Theory]
    [InlineData(50, 50, 700)]
    [InlineData(500, 400, 900)]
    public void LastWardSavesLifeBeforeMaximizingDamage(int hp, int allyAfter, int seerAfter)
    {
        var r = Run(25, Seer with { Speed = 100, Orders = [Stitch] }, Ally with { MaxHp = hp, PhysicalArmor = 100 },
            Foe with { Speed = 90, Basic = Attack(200, 8) },
            Foe with { Id = 4, Speed = 80, Cell = new(2, Rank.Front), Basic = Attack(200, area: true) });
        Assert.Equal(1, r.Frames[24].CompanyStitches);
        Assert.Equal(0, r.Frames[25].CompanyStitches);
        Assert.Equal(allyAfter, At(r, 25, Ally).Hp);
        Assert.Equal(seerAfter, At(r, 25, Seer).Hp);
    }

    [Fact]
    public void PassiveObserverCannotKillAttackerOrUseTimeStopInTheirOwnForecast()
    {
        var r = Run(25, Seer with { Premonition = true, Reaction = Stop,
            Orders = [Focus with { When = Condition.LethalWithinSecond }, new(Seer.Basic)] },
            Ally, Foe with { MaxHp = 20, Speed = 80, Basic = Attack(500, magic: true) });
        Assert.Equal(25, First(r).Forecast!.Tick);
        Assert.Equal(250, At(r, 25, Ally).Hp);
    }

    [Fact]
    public void AnotherSeersOrdinaryAttacksAreInvisibleButPlainPrescienceIsNot()
    {
        var seer = Seer with { Premonition = true, Orders = [Focus with { When = Condition.BelowPercent, Threshold = 50, Foresight = true }] };
        var enemy = Foe with { Speed = 80, Premonition = true, Orders = [new(Foe.Basic), new(Foe.Basic, Foresight: true)] };
        Assert.Null(First(Run(25, seer, Ally, enemy)).Forecast);
        Assert.Equal(25, First(Run(25, seer, Ally, enemy with { Orders = [] })).Forecast!.Tick);
    }

    [Fact]
    public void HorizonEndsAtNextActualOpportunityIncludingSameTickOrdering()
    {
        var seer = Seer with { Speed = 100, Premonition = true, Orders = [
            Focus with { When = Condition.BelowPercent, Threshold = 20, Foresight = true },
            Focus with { When = Condition.BelowPercent, Threshold = 50, Foresight = true }] };
        var slow = Run(19, seer, Ally, Foe with { Speed = 101 });
        Assert.Null(First(slow).Forecast);
        Assert.Equal(1, slow.ForecastCount);
        var fast = Run(20, seer, Ally, Foe with { Speed = 101 });
        Assert.Equal(20, First(fast).Forecast!.Tick);
        Assert.Equal(2, First(fast).Rule);
        var later = Run(20, seer, Ally, Foe with { Speed = 99, OpeningGauge = 20 });
        Assert.Null(First(later).Forecast);
    }

    [Fact]
    public void PreemptivePurifyStillRequiresPresentPoison()
    {
        var r = Run(20, Seer with { Premonition = true,
            Orders = [new(Skill("purify").Action!, Condition.PoisonStacks, 1, Foresight: true)] },
            Ally, Foe with { Speed = 100, Orders = [new(new("Venom", Target.Ranged, [new(EffectKind.Poison, 1)]))] });
        Assert.Equal("Temporal Pulse", First(r).Action);
    }

    [Fact]
    public void WardRecognizesLethalCombinedSharesEvenWhenNeitherIsLethalAlone()
    {
        // The volley spends eight wards (seven Hits plus an interception).
        // At tick 41 the protector takes 30 redirected + 130 direct against
        // 150 HP. The largest individual Hit, 200 on the third ally, is safe.
        var protector = Seer with { Speed = 100, MaxHp = 150, PhysicalArmor = 70,
            Reaction = Skill("interpose").Reaction, Orders = [Stitch], TemporalStrikes = false };
        var third = Ally with { Id = 5, Cell = new(0, Rank.Front) };
        var r = Run(41, protector, Ally, third,
            Foe with { Speed = 90, Basic = Attack(200, 7) },
            Foe with { Id = 4, Speed = 49, Cell = new(2, Rank.Front), Basic = Attack(200, area: true) });
        Assert.Equal(1, r.Frames[40].CompanyStitches);
        Assert.Equal(120, At(r, 41, protector).Hp);
        Assert.Equal(300, At(r, 41, third).Hp);
        Assert.Equal(400, At(r, 41, Ally).Hp);
    }

    [Fact]
    public void ReadinessLossExtendsTheForecastUntilTheDelayedTurn()
    {
        var seer = Seer with { Speed = 100, Premonition = true, Orders = [
            Focus with { When = Condition.BelowPercent, Threshold = 50, Foresight = true }] };
        var drain = new Ability("Drain", Target.Ranged, [new(EffectKind.ReduceReadiness, 25)]);
        var enemy = Foe with { Speed = 90 };
        var delay = Foe with { Id = 4, Speed = 125, Cell = new(2, Rank.Front),
            Orders = [new(drain, Select: Selector.NextReady)] };
        Assert.Null(First(Run(24, seer, Ally, enemy)).Forecast);
        Assert.Equal(23, First(Run(24, seer, Ally, enemy, delay)).Forecast!.Tick);
    }

    [Fact]
    public void ForecastSeesBriefDangerEvenIfAHealReversesItInTheSameTick()
    {
        var seer = Seer with { Premonition = true, Orders = [
            Focus with { When = Condition.BelowPercent, Threshold = 50, Foresight = true }] };
        var medic = Ally with { Id = 5, Cell = new(0, Rank.Back), Speed = 99, OpeningGauge = 20,
            Orders = [new(BellTolls.Mend)] };
        var r = Run(20, seer, Ally, medic, Foe with { Speed = 100 });
        Assert.Equal("200/500 HP", First(r).Forecast!.Evidence);
        Assert.Equal(500, At(r, 20, Ally).Hp);
    }
}
