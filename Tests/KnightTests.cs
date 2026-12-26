using TickTockTactics;
using TickTockTactics.Workshop;
using Xunit;
using static TickTockTactics.Workshop.Catalog;

namespace Tests;

public class KnightTests
{
    private static readonly Unit Knight = Company.Start().Members[0].Deploy();
    private static readonly Unit Enemy = BellTolls.Create(false).Units[2] with
        { Speed = 1, MaxHp = 5000, Basic = new("Shot", Target.Ranged, [new(EffectKind.Damage, 400)]) };
    private static readonly Unit Ward = Knight with { PhysicalArmor = 0, Speed = 1 };
    private static readonly Ability Crosscut = Skill("crosscut").Resolve(Profile(Job.Knight));
    private static readonly Ability Bash = Skill("slam").Action!;
    private static readonly Ability Formation = Skill("formation").Action!;
    private static Unit Guard(int id, int lane, Rank rank = Rank.Front, int speed = 1) =>
        Ward with { Id = id, Cell = new(lane, rank), Reaction = Skill("interpose").Reaction, Speed = speed };
    private static Recording Run(int end, params Unit[] units) => Simulation.Run(new([.. units], 42, end));
    private static Status Last(Recording r, Unit unit) => r.Frames[^1].Units.Single(u => u.Id == unit.Id);
    private static Unit Ready(Unit u, Ability? a = null) =>
        u with { OpeningGauge = Battle.FullGauge, Orders = a == null ? [] : [new(a)] };

    [Fact]
    public void KnightKitFitsBudgetAndHasNoHiddenStatModifiers()
    {
        var r = Company.Start().Members[0];
        foreach (var s in Skills.Where(s => s.School == Job.Knight && s.Cost > 0))
            r = r.Train(s) with { Current = r.Current.Toggle(s) };
        var deployed = r.Deploy();
        Assert.Equal(0, r.Remaining(Job.Knight));
        Assert.Equal(3, r.Current.Actives.Length);
        Assert.Equal((1500, 67, 50), (deployed.MaxHp, deployed.Speed, deployed.PhysicalArmor));
        Assert.Equal(100d / 67, deployed.Interval, 8);
        Assert.Equal(200, deployed.Power);
        Assert.True(deployed.TemperedSteel);
        Assert.Equal(Trigger.AdjacentHit, deployed.Reaction!.On);
    }

    [Theory]
    [InlineData(DamageType.Physical, true, 350)]
    [InlineData(DamageType.Magical, true, 400)]
    [InlineData(DamageType.Physical, false, 400)]
    public void PlateOnlyBlocksPhysicalHits(DamageType type, bool hit, int expected)
    {
        var attack = Enemy.Basic with { Effects = [new(EffectKind.Damage, 400, Type: type, Hit: hit)] };
        var run = Run(1, Knight, Ready(Enemy, attack));
        Assert.Equal(1500 - expected, Last(run, Knight).Hp);
    }

    [Fact]
    public void BashCanDelayAnAlreadyReadyEnemyEvenWhenFullyBlocked()
    {
        var foe = Ready(Enemy with { PhysicalArmor = 150, Speed = 50 });
        var run = Run(10, Ready(Knight, Bash), foe);
        Assert.Equal(75m, run.Frames[0].Units.Single(u => u.Id == foe.Id).Readiness);
        Assert.Equal(5000, Last(run, foe).Hp);
        Assert.Contains(run.Events, e => e.Kind == EventKind.Delayed && e.Tick == 0);
        Assert.Equal(10, Assert.Single(run.Events, e => e.Actor == foe.Id && e.Kind == EventKind.Chosen).Tick);
        Assert.Equal(0, Run(1, Ready(Knight, Bash), Enemy).Frames[0].Units[1].Gauge);
    }

    [Fact]
    public void CrosscutRequiresMeleeButRetainsMagicAndSecondaryEffects()
    {
        var skill = Skill("crosscut");
        var mage = Profile(Job.Mage);
        Assert.Throws<InvalidOperationException>(() => skill.Resolve(mage));
        var blade = mage with { Basic = mage.Basic with { Target = Target.Melee,
            Effects = mage.Basic.Effects.Add(new(EffectKind.ReduceReadiness, 5)) } };
        var technique = skill.Resolve(blade);
        Assert.Equal(Target.Melee, technique.Target);
        var run = Run(1, Ready(Knight with { Basic = blade.Basic, Power = 90 }, technique),
            Enemy with { PhysicalArmor = 500, OpeningGauge = 1000 });
        var hits = run.Events.Where(e => e.Kind == EventKind.Damage).ToArray();
        Assert.Equal(2, hits.Length);
        Assert.All(hits, h =>
        {
            Assert.Equal(68, h.Amount);
            Assert.Equal(DamageType.Magical, h.Detail!.Type);
            Assert.Equal(hits[0].ActionId, h.ActionId);
        });
        Assert.Equal(2, run.Events.Count(e => e.Kind == EventKind.ReadinessLost));
    }

    [Fact]
    public void MageCanBashInMeleeAndFallsBackToMagicBoltWhenScreened()
    {
        var build = Build.Start(Job.Mage).Equip(Job.Mage, Job.Knight).Toggle(Skill("slam"));
        var mage = (Company.Start().Members[0] with { Current = build with { Orders = [new("slam")] } }).Deploy();
        var front = Run(30, mage, Enemy);
        var bash = Assert.Single(front.Events, e => e.Kind == EventKind.Damage);
        Assert.Equal("Shield Bash", bash.Action);
        Assert.Equal(DamageType.Physical, bash.Detail!.Type);
        Assert.Contains(front.Events, e => e.Kind == EventKind.ReadinessLost);
        var back = Run(30, mage with { Cell = new(1, Rank.Back) }, Guard(2, 1), Enemy);
        Assert.Equal("Magic Bolt", Assert.Single(back.Events, e => e.Kind == EventKind.Damage).Action);
    }

    [Fact]
    public void CrosscutStopsAfterFirstKill()
    {
        var run = Run(1, Ready(Knight, Crosscut), Enemy with { MaxHp = 150 }, Enemy with { Id = 8, Cell = new(2, Rank.Front) });
        Assert.Single(run.Events, e => e.Kind == EventKind.Damage);
    }

    [Fact]
    public void OnlyOrthogonalNeighborsGainProtectionAndHitCountersAreIndependent()
    {
        var a = Guard(4, 0) with { Reaction = null };
        var b = Guard(5, 2) with { Reaction = null };
        var c = Guard(6, 1, Rank.Back) with { Reaction = null };
        var diagonal = Guard(7, 0, Rank.Back);
        var run = Run(1, Ready(Knight, Formation), a, b, c, diagonal, Ready(Enemy));
        Assert.Equal((45, 2, 1330), (Last(run, Knight).Protection, Last(run, Knight).HitsLeft, Last(run, Knight).Hp));
        foreach (var ally in new[] { a, b, c })
            Assert.Equal((15, 3), (Last(run, ally).Protection, Last(run, ally).HitsLeft));
        Assert.Equal(0, Last(run, diagonal).Protection);
    }

    [Fact]
    public void FormationConsumesZeroDamageHitsAndExpiresBeforeFourthHit()
    {
        var ally = Guard(2, 0) with { Reaction = null };
        var hit = new Effect(EffectKind.Damage, 50);
        var attack = Enemy.Basic with { Effects = [hit, hit, hit, new(EffectKind.Damage, 400)] };
        var run = Run(1, Ready(Knight, Formation), ally, Ready(Enemy, attack));
        Assert.Equal(new int?[] { 0, 0, 0, 350 }, run.Events.Where(e => e.Kind == EventKind.Damage).Select(e => e.Amount));
        Assert.Equal(0, Last(run, Knight).Protection);
    }

    [Fact]
    public void WeakerProtectionCannotRefreshStrongerAndEqualStrengthRefreshes()
    {
        var left = Guard(2, 0, speed: 40) with { Reaction = null, OpeningGauge = 1960, Orders = [new(Formation)] };
        var right = Guard(4, 2) with { Reaction = null };
        var run = Run(30, Ready(Knight, Formation), left, right, Ready(Enemy));
        var afterWeaker = run.Frames[1].Units[0];
        Assert.Equal((30, 2), (afterWeaker.Protection, afterWeaker.HitsLeft));
        Assert.Equal((30, 3), (Last(run, Knight).Protection, Last(run, Knight).HitsLeft));
    }

    [Fact]
    public void InterposeSplitsBeforeArmorInSpeedOrderAndOnlyOriginalNeighborsRespond()
    {
        var slower = Guard(2, 0, speed: 5);
        var faster = Guard(4, 2, speed: 10) with { PhysicalArmor = 50, TemperedSteel = true };
        var diagonal = Guard(5, 2, Rank.Back);
        var run = Run(1, Ward, slower, faster, diagonal,
            Ready(Enemy, Enemy.Basic with { Effects = [new(EffectKind.Damage, 401)] }));
        Assert.Equal(new[] { 4, 2 }, run.Events.Where(e => e.Kind == EventKind.Reaction).Select(e => e.Actor));
        Assert.Equal(1350, Last(run, faster).Hp);
        Assert.Equal(50, Last(run, faster).Prevented);
        Assert.Equal(1400, Last(run, slower).Hp);
        Assert.Equal(1400, Last(run, Ward).Hp);
        Assert.True(Last(run, diagonal).ReactionReady);
        Assert.False(Last(run, diagonal).Empowered);
        Assert.All(new[] { Ward, faster, slower }, u => Assert.True(Last(run, u).Empowered));
    }

    [Theory]
    [InlineData(DamageType.Physical, true, 120, 170, 80)]
    [InlineData(DamageType.Magical, true, 170, 170, 30)]
    [InlineData(DamageType.Physical, false, 0, 400, 0)]
    public void SplitThenApplyEachRecipientsDefenses(DamageType type, bool hit, int taken, int allyTaken, int prevented)
    {
        var protector = Knight with { Id = 2, Reaction = Skill("interpose").Reaction, TemperedSteel = true };
        var ally = Ward with { Cell = new(0, Rank.Front) };
        var shot = Enemy.Basic with { Effects = [new(EffectKind.Damage, 400, Type: type, Hit: hit)] };
        var run = Run(1, Ready(protector, Formation), ally, Ready(Enemy, shot));
        Assert.Equal(1500 - taken, Last(run, protector).Hp);
        Assert.Equal(1500 - allyTaken, Last(run, ally).Hp);
        Assert.Equal(prevented, Last(run, protector).Prevented);
        Assert.Equal(hit ? 2 : 3, Last(run, protector).HitsLeft);
        Assert.Equal(hit ? 2 : 3, Last(run, ally).HitsLeft);
    }

    [Fact]
    public void ScreenedInterposerCanProtectAgainAfterForfeiting()
    {
        var back = Guard(2, 1, Rank.Back, speed: 100);
        var run = Run(31, Ward, back, Enemy with { Speed = 200 });
        Assert.Equal(new[] { 10, 30 }, run.Events.Where(e => e.Kind == EventKind.Reaction).Select(e => e.Tick));
        Assert.Contains(run.Events, e => e.Actor == back.Id && e.Tick == 20 && e.Kind == EventKind.Forfeit);
        Assert.True(run.Frames[20].Units.Single(u => u.Id == back.Id).ReactionReady);
        Assert.True(Last(run, back).Empowered);
    }

    [Fact]
    public void InterposeCannotSplitTheSecondAttackOrNonHits()
    {
        var guard = Guard(2, 0);
        var run = Run(1, Ward, guard, Ready(Enemy with { Power = 200 }, Crosscut));
        Assert.Single(run.Events, e => e.Kind == EventKind.Reaction);
        Assert.Equal(1275, Last(run, Ward).Hp);
        Assert.Equal(1425, Last(run, guard).Hp);
        var dot = Enemy.Basic with { Effects = [new(EffectKind.Damage, 100, Hit: false)] };
        Assert.Empty(Run(1, Ward, guard, Ready(Enemy, dot)).Events.Where(e => e.Kind == EventKind.Reaction));
    }

    [Fact]
    public void EmpowermentDoesNotStackAndAffectsBothSwingsOnlyOnce()
    {
        var unit = Knight with { Orders = [new(Crosscut)] };
        var run = Run(60, unit, Guard(2, 0), Guard(4, 2), Ready(Enemy));
        Assert.Equal(new int?[] { 180, 180, 150, 150 }, run.Events.Where(e =>
            e.Actor == 1 && e.Kind == EventKind.Damage).Select(e => e.Amount));
    }

    [Fact]
    public void TemperedSteelAccumulatesFractionsAndSplitsOneBonusAcrossBothHits()
    {
        var tiny = new Effect(EffectKind.Damage, 30);
        var run = Run(60, Knight with { TemperedSteel = true, Orders = [new(Crosscut)] },
            Ready(Enemy, Enemy.Basic with { Effects = [tiny, tiny, tiny, tiny] }));
        Assert.Equal(30, run.Frames[0].Units[0].StoredDamage);
        Assert.Equal(new int?[] { 165, 165, 150, 150 }, run.Events.Where(e => e.Actor == 1 &&
            e.Kind == EventKind.Damage).Select(e => e.Amount));
        Assert.Equal(0, Last(run, Knight).Prevented);
    }
}
