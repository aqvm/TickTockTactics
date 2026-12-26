using System.Text.Json;
using TickTockTactics;
using TickTockTactics.Workshop;
using Xunit;
using static TickTockTactics.Workshop.Catalog;

namespace Tests;

public class MageTests
{
    private const int Ready = Battle.FullGauge;
    private static readonly Company Team = Company.Start();
    private static readonly Recruit Oswin = Team.Members[3] with { Position = new(1, Rank.Front) };
    private static readonly Unit Mage = Oswin.Deploy() with { OpeningGauge = Ready };
    private static readonly Unit Knight = Team.Members[0].Deploy() with { OpeningGauge = Ready };
    private static readonly Unit Left = new(3, "Left", Side.Opposition, new(0, Rank.Front), 2000, 1,
        new("Arrow", Target.Ranged, [new(EffectKind.Damage, 100)]), []);
    private static readonly Unit Middle = Left with { Id = 4, Cell = new(1, Rank.Front) };
    private static readonly Unit Right = Left with { Id = 7, Cell = new(2, Rank.Front) };
    private static readonly Order Battery = new(Skill("flare").Action!);
    private static readonly Order Rupture = new(Skill("firebolt").Action!);
    private static readonly Order Feedback = new(Skill("feedback").Action!);
    private static readonly Reaction Snare = Skill("snare").Reaction!;
    private static Recording Run(int end, params Unit[] units) => Simulation.Run(new([.. units], 42, end));
    private static Status At(Recording r, int tick, Unit u) => r.Frames[tick].Units.Single(s => s.Id == u.Id);
    private static Entry[] Hits(Recording r, Unit u) =>
        [.. r.Events.Where(e => e.Actor == u.Id && e.Kind == EventKind.Damage)];

    [Fact]
    public void WorkshopKitFitsAndOnlyPrimaryGrantsMastery()
    {
        var r = Oswin;
        foreach (var skill in Skills.Where(s => s.School == Job.Mage && s.Cost > 0))
            r = r.Train(skill) with { Current = r.Current.Toggle(skill) };
        var mage = r.Deploy();
        Assert.Equal((800, 160, 70, 0), (mage.MaxHp, mage.Power, mage.Speed, mage.OpeningGauge));
        Assert.Equal(0, r.Remaining(Job.Mage));
        Assert.True(mage.ArcaneMastery && mage.FocalPoint);
        Assert.Equal(Snare, mage.Reaction);
        var hybrid = r with { Current = r.Current.Equip(Job.Knight, Job.Mage) };
        Assert.False(hybrid.Deploy().ArcaneMastery);
        Assert.True(hybrid.Deploy().FocalPoint);
        Assert.Equal(200, hybrid.Deploy().Power);
        Assert.Equal(100, Profile(Job.Herald).Power);
    }

    [Fact]
    public void BatteryHasFiveIndependentAttacksAndFiveSecondaryHits()
    {
        var r = Run(1, Mage with { Orders = [Battery] }, Left, Middle, Right);
        var hits = Hits(r, Mage);
        Assert.Equal(10, hits.Length);
        Assert.All(hits.Chunk(2), pair =>
        {
            Assert.Equal((Left.Id, 40), (pair[0].Target!.Value, pair[0].Amount!.Value));
            Assert.Equal((Middle.Id, 20), (pair[1].Target!.Value, pair[1].Amount!.Value));
            Assert.True(pair[1].Chain);
            Assert.Equal(pair[0].Attack, pair[1].Attack);
        });
        Assert.Contains(Mage.Id, At(r, 0, Left).TargetedBy);
        Assert.Empty(At(r, 0, Middle).TargetedBy);
    }

    [Fact]
    public void ChainSurvivesPrimaryDeathAndCanReachHiddenEnemyWithoutBeingArea()
    {
        var r = Run(1, Mage with { Orders = [Battery] }, Left with { MaxHp = 10 },
            Middle with { Hooded = true, Standard = StandardSupport.Cover }, Right);
        Assert.Equal(2, Hits(r, Mage).Length);
        Assert.Equal(1980, At(r, 0, Middle).Hp);
        Assert.True(At(r, 0, Middle).Stealth);
        Assert.False(At(r, 0, Middle).CoverSpent);
    }

    [Fact]
    public void ChainedDamageIgnoresPrimaryMitigationAndUsesSecondaryDefenses()
    {
        var ward = new Order(Skill("sanctuary").Action!, Select: Selector.Self);
        var r = Run(1, Mage, Left with { MaxHp = 200, OpeningGauge = Ready, Speed = 101, Orders = [ward] },
            Middle with { PhysicalArmor = 90 });
        Assert.Equal(new int?[] { 50, 80 }, Hits(r, Mage).Select(e => e.Amount));
    }

    [Fact]
    public void BorrowedBatteryUsesPowerWithoutInheritingMeleeArmorOrChain()
    {
        var caster = Knight with { Cell = new(1, Rank.Back), Orders = [Battery] };
        var r = Run(1, caster, Mage with { OpeningGauge = 0 }, Left with { PhysicalArmor = 500 }, Middle);
        Assert.Equal(5, Hits(r, caster).Length);
        Assert.All(Hits(r, caster), e =>
        {
            Assert.Equal(50, e.Amount);
            Assert.Equal(DamageType.Magical, e.Detail!.Type);
            Assert.False(e.Chain);
        });
    }

    [Fact]
    public void RoundOnlyAtHitAndHalvesGoUp()
    {
        var r = Run(1, Mage with { Power = 90, Orders = [Battery] }, Left, Middle);
        var hits = Hits(r, Mage);
        Assert.Equal(23, hits[0].Amount);
        Assert.Equal(11, hits[1].Amount); // 11.25, not half of the rounded 23
    }

    [Theory]
    [InlineData(Selector.Default, 0, 3)]
    [InlineData(Selector.Fewest, 1, 2)]
    [InlineData(Selector.Left, 0, 3)]
    [InlineData(Selector.Right, 1, 2)]
    public void SquareSelectsTwoLanesAndOnlyOneFocusedVictim(Selector selector, int lane, int count)
    {
        var r = Run(1, Mage with { Orders = [Rupture with { Select = selector }], FocalPoint = true },
            Left, Middle, Right, Left with { Id = 8, Cell = new(0, Rank.Back) });
        var hits = Hits(r, Mage);
        Assert.Equal(count, hits.Length);
        Assert.All(hits, e => { Assert.Equal(lane, e.AreaStart); Assert.False(e.Chain); });
        Assert.Equal(240, Assert.Single(hits, e => e.Focused).Amount);
        Assert.All(hits.Where(e => !e.Focused), e => Assert.Equal(120, e.Amount));
    }

    [Theory]
    [InlineData(Selector.LowestHealth, 0)]
    [InlineData(Selector.HighestHealth, 1)]
    public void SquareSelectsByHealthAcrossRanks(Selector selector, int lane)
    {
        var ally = Knight with { Speed = 100, Basic = Left.Basic, Cell = new(0, Rank.Back) };
        var r = Run(1, Mage with { Orders = [Rupture with { Select = selector }] }, ally, Left, Right);
        Assert.Equal(lane, Hits(r, Mage).Single().AreaStart);
    }

    [Fact]
    public void EmptySquaresSkipAndSingleVictimAlwaysGetsDouble()
    {
        var r = Run(1, Mage with { FocalPoint = true, Orders = [Rupture with { Select = Selector.Left },
            Rupture with { When = Condition.AreaCount, Threshold = 2 }, Rupture with { Select = Selector.Fewest }] }, Right);
        Assert.Equal(240, Hits(r, Mage).Single().Amount);
        Assert.Equal(3, Hits(r, Mage).Single().Rule);
        Assert.Equal(2, r.Events.Count(e => e.Kind == EventKind.Skipped));
    }

    [Fact]
    public void FeedbackPersistsThroughHealingAndBuffsEveryProjectileAndChain()
    {
        var mage = Mage with { Speed = 100, Orders = [
            new(BellTolls.Mend, Condition.BelowPercent, 90),
            Battery with { When = Condition.FeedbackAtLeast, Threshold = 50 }, Feedback] };
        var enemy = Left with { OpeningGauge = Ready, Basic = Left.Basic with { Attacks = 2 } };
        var r = Run(40, mage, enemy, Middle);
        Assert.Equal(50, At(r, 0, mage).Feedback);
        Assert.True(At(r, 0, mage).Collecting);
        Assert.False(At(r, 20, mage).Collecting);
        Assert.Equal(50, At(r, 20, mage).Feedback);
        Assert.Equal(0, At(r, 40, mage).Feedback);
        Assert.Equal(10, Hits(r, mage).Length);
        Assert.All(Hits(r, mage), e => Assert.Equal(e.Chain ? 30 : 60, e.Amount));
    }

    [Fact]
    public void FeedbackStacksThroughRecastsAndIgnoresFullyMitigatedDamage()
    {
        var mage = Mage with { Speed = 100, PhysicalArmor = 50, Orders = [Feedback] };
        var enemy = Left with { Speed = 80, OpeningGauge = Ready, Basic = Left.Basic with
            { Effects = [new(EffectKind.Damage, 50), new(EffectKind.Damage, 51)] } };
        var r = Run(25, mage, enemy);
        Assert.Equal(50, At(r, 25, mage).Feedback);
    }

    [Fact]
    public void PoisonCanChargeFeedback()
    {
        var r = Run(20, Mage with { Orders = [Feedback] }, Left with { OpeningGauge = Ready,
            Orders = [new(new("Spores", Target.Ranged, [new(EffectKind.Poison, 2)]))] });
        Assert.Equal(25, At(r, 20, Mage).Feedback);
    }

    [Fact]
    public void SmokePrecedesSwapAndCannotSpendSnare()
    {
        var r = Run(1, Mage with { OpeningGauge = 0, Reaction = Snare },
            Left with { OpeningGauge = Ready, Orders = [new(Skill("smoke").Action!)] },
            Middle with { Cell = new(0, Rank.Back) });
        Assert.True(At(r, 0, Mage).ReactionReady);
        Assert.Empty(Hits(r, Mage));
        Assert.True(At(r, 0, Left).Stealth && At(r, 0, Middle).Stealth);
    }

    [Fact]
    public void ForcedMovementTriggersSnareAndConsumesStoredFeedbackOnMagicalReaction()
    {
        var mage = Mage with { Reaction = Snare, Orders = [Feedback] };
        var wind = Knight with { Id = 9, Speed = 50, Cell = new(0, Rank.Front),
            Orders = [new(new("Push", Target.Ranged, [new(EffectKind.Displace)]))] };
        var r = Run(1, mage, wind, Left with { OpeningGauge = Ready, Speed = 60 }, Middle);
        Assert.Equal(Rank.Back, At(r, 0, Left).Cell.Rank);
        Assert.Equal(0, At(r, 0, mage).Feedback);
        Assert.Equal(new int?[] { 200, 100 }, Hits(r, mage).Select(e => e.Amount));
        Assert.All(Hits(r, mage), e => Assert.Equal("Spell Snare", e.Action));
        Assert.Single(r.Events, e => e.Kind == EventKind.Reaction);
    }

    [Fact]
    public void SandsReplaysIdenticallyWithAlternatingStepsAndInitiatorOnly()
    {
        var party = Team.Place(6, new(0, Rank.Back)).Place(5, new(2, Rank.Back));
        var oswin = party.Members[3].Train(Skill("snare"));
        party = party.Update(oswin with { Current = oswin.Current.Toggle(Skill("snare")) });
        var battle = party.Battle(Encounter.Sands);
        var r = Simulation.Run(battle);
        var steps = r.Events.Where(e => e.Kind == EventKind.Swap && e.Action == "Passing Step").ToArray();
        Assert.True(steps.Length >= 2);
        Assert.Equal(new[] { 24, 71 }, steps.Take(2).Select(e => e.Tick));
        var triggers = r.Events.Where(e => e.Kind == EventKind.Reaction && e.Action == "Spell Snare").ToArray();
        Assert.NotEmpty(triggers);
        Assert.All(triggers, e => Assert.Equal(8, e.Target));
        Assert.Contains(r.Events, e => e.Kind == EventKind.Damage && e.Actor == 4 && e.Focused);
        var reversed = Simulation.Run(battle with { Units = [.. battle.Units.Reverse()] });
        Assert.Equal(JsonSerializer.Serialize(r.Events), JsonSerializer.Serialize(reversed.Events));
    }

    [Fact]
    public void TakeCoverCanWasteFocalPointWithoutMovingItToAnotherVictim()
    {
        var mage = Mage with { FocalPoint = true, Orders = [Rupture] };
        var r = Run(1, mage, Left, Middle);
        int? focus = Hits(r, mage).Single(e => e.Focused).Target;
        var rerun = Run(1, mage, Left with { Standard = focus == Left.Id ? StandardSupport.Cover : 0 },
            Middle with { Standard = focus == Middle.Id ? StandardSupport.Cover : 0 });
        Assert.Equal(focus, rerun.Events.Single(e => e.Kind == EventKind.Avoided).Target);
        Assert.Equal(120, Hits(rerun, mage).Single().Amount);
    }

    [Fact]
    public void PhysicalAttackKeepsFeedbackAndMagicalAreaAppliesItBeforeFocus()
    {
        var mage = Mage with { Speed = 100, FocalPoint = true, Orders = [
            new(Skill("slam").Action!, Condition.GaugeAtLeast, 50),
            Rupture with { When = Condition.FeedbackAtLeast, Threshold = 25 }, Feedback] };
        // Left charges Feedback. Middle is the Mage's melee target and reaches
        // 65 Readiness by turn two, then acts after recovering from the Bash.
        var r = Run(40, mage, Left with { OpeningGauge = Ready }, Middle with { Speed = 65 });
        Assert.Contains(Hits(r, mage), e => e.Action == "Shield Bash" && e.Tick == 20);
        Assert.Equal(25, At(r, 20, mage).Feedback);
        Assert.Equal(0, At(r, 40, mage).Feedback);
        var hits = Hits(r, mage).Where(e => e.Tick == 40).ToArray();
        Assert.Equal(300, hits.Single(e => e.Focused).Amount);
        Assert.Equal(150, hits.Single(e => !e.Focused).Amount);
    }

    [Fact]
    public void SnareChecksNewMeleeReachAndCanStopTheDancersFollowUp()
    {
        var dancer = ShiftingSands.Opponents.Single(u => u.Id == 8) with { OpeningGauge = Ready, MaxHp = 150 };
        var guard = Right with { Id = 3 };
        var knight = Knight with { OpeningGauge = 0, Reaction = Snare };
        var r = Run(1, knight, dancer, guard);
        Assert.Equal(0, At(r, 0, dancer).Hp);
        Assert.Empty(Hits(r, dancer));
        var escape = Run(1, knight, dancer with { Cell = guard.Cell }, guard with { Cell = dancer.Cell });
        Assert.True(At(escape, 0, knight).ReactionReady);
        Assert.Single(Hits(escape, dancer));
    }

    [Fact]
    public void ChainingTiesAndFocalPointUseTheBattleSeed()
    {
        var leftBack = Right with { Cell = new(0, Rank.Back) };
        var draws = Enumerable.Range(1, 32).Select(seed =>
        {
            var battle = new Battle([Mage, Left, Middle, leftBack], (uint)seed, 1);
            var chain = Simulation.Run(battle).Events.Single(e => e.Chain);
            var area = Simulation.Run(battle with
            {
                Units = battle.Units.SetItem(0, Mage with { Orders = [Rupture], FocalPoint = true })
            }).Events.Single(e => e.Focused);
            return (chain.Target, area.Target);
        }).ToArray();
        Assert.Equal(2, draws.Select(d => d.Item1).Distinct().Count());
        Assert.Equal(3, draws.Select(d => d.Item2).Distinct().Count());
    }
}
