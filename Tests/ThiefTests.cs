using System.Text.Json;
using System.Text.Json.Serialization;
using TickTockTactics;
using TickTockTactics.Workshop;
using Xunit;
using static TickTockTactics.Workshop.Catalog;

namespace Tests;

public class ThiefTests
{
    private const int Ready = Battle.FullGauge;
    private static readonly Recruit Recruit = Company.Start().Members[0] with { Current = Build.Start(Job.Thief) };
    private static readonly Unit Thief = Recruit.Deploy();
    private static readonly Unit Ally = Company.Start().Members[1].Deploy() with { Orders = [], Speed = 1 };
    private static Ability Hit(int damage, Target target = Target.Ranged) =>
        new("Strike", target, [new(EffectKind.Damage, damage)]);
    private static readonly Unit Foe = new(3, "Guard", Side.Opposition, Thief.Cell, 1000, 1, Hit(80), []);
    private static readonly Unit Other = Foe with { Id = 4, Cell = new(0, Rank.Front) };
    private static readonly Order Smoke = new(Skill("smoke").Action!);
    private static readonly Order Exploit = new(Skill("cut").Action!);
    private static readonly Order Spikes = new(Skill("caltrops").Action!);
    private static readonly Reaction Opportunity = Skill("counter").Reaction!;
    private static Recording Run(int end, params Unit[] units) => Simulation.Run(new([.. units], 42, end));
    private static Status At(Recording r, int tick, Unit u) => r.Frames[tick].Units.Single(s => s.Id == u.Id);
    private static IEnumerable<Entry> Hits(Recording r, Unit actor) =>
        r.Events.Where(e => e.Kind == EventKind.Damage && e.Actor == actor.Id);

    [Fact]
    public void FullKitAndOldSavesPreserveNamesAndOrders()
    {
        var r = Recruit;
        foreach (var id in new[] { "hood", "smoke", "counter", "caltrops" })
            r = r.Train(Skill(id)) with { Current = r.Current.Toggle(Skill(id)) };
        r = r with { Name = "Rogue", Current = r.Current with { Orders = [new("cut")] } };
        var json = JsonSerializer.Serialize(new { Version = 2, Company = Company.Start().Update(r) },
            new JsonSerializerOptions { Converters = { new JsonStringEnumConverter() } }).Replace("\"Thief\"", "\"Rogue\"");
        var restored = Storage.Parse(json).Members[0];
        Assert.Equal("Rogue", restored.Name);
        Assert.Equal(0, restored.Remaining(Job.Thief));
        var u = restored.Deploy();
        Assert.Equal((850,100,0), (u.MaxHp,u.Speed,u.OpeningGauge));
        Assert.True(u.Hooded && u.Backstab && u.Orders.Single().Ability.Exploit);
        Assert.Equal(Opportunity, u.Reaction);
    }

    [Fact]
    public void SmokeSwapsOnceAndConcealsBothUntilTheirIndividualTurns()
    {
        var r = Run(40, Thief with { Orders = [Smoke, Exploit], Hooded = true }, Ally, Foe with { Speed = 80 });
        Assert.True(At(r, 0, Thief).Stealth);
        Assert.Equal(Thief.Cell, At(r, 20, Ally).Cell);
        Assert.Equal(Ally.Cell, At(r, 20, Thief).Cell);
        Assert.True(At(r, 20, Ally).Stealth && At(r, 20, Thief).Stealth);
        Assert.Contains(r.Events, e => e.Kind == EventKind.Forfeit && e.Tick == 25);
        Assert.True(At(r, 40, Ally).Stealth);
        Assert.False(At(r, 40, Thief).Stealth);
        Assert.Equal("Throwing Knife", Hits(r, Thief).Single().Weapon);
        Assert.Single(r.Events, e => e.Kind == EventKind.Swap);
    }

    [Fact]
    public void SmokeChecksUsersHealthAndRequiresALivingPartner()
    {
        var thief = Thief with { Orders = [Smoke with { When = Condition.BelowPercent, Threshold = 95 }] };
        var enemy = Foe with { OpeningGauge = Ready };
        Assert.Contains(Run(20, thief, Ally, enemy).Events, e => e.Kind == EventKind.Swap);
        Assert.Equal("Dagger", Hits(Run(20, thief, enemy), thief).Single().Action);
        Assert.False(At(Run(1, thief with { Hooded = true }, enemy), 0, thief).Stealth);
    }

    [Fact]
    public void HiddenEnemyDoesNotScreenAndLastSurvivorIsRevealed()
    {
        var r = Run(1, Thief with { Hooded = true }, Ally, Foe with { Basic = Hit(3000, Target.Melee), OpeningGauge = Ready });
        Assert.Equal(Ally.Id, Hits(r, Foe).Single().Target);
        Assert.False(At(r, 0, Thief).Stealth);
    }

    [Fact]
    public void AreaCanHitHiddenUnitsWithoutClosingTheirOpening()
    {
        var r = Run(20, Thief with { Hooded = true }, Ally, Foe with { Basic = Hit(80, Target.AllEnemies), OpeningGauge = Ready });
        Assert.True(At(r, 0, Thief).Stealth);
        Assert.Equal(770, At(r, 0, Thief).Hp);
        Assert.Equal(150, Hits(r, Thief).Single().Amount);
    }

    [Fact]
    public void BackstabRemembersEvenFullyBlockedTargetingPerOpponent()
    {
        var r = Run(40, Thief with { PhysicalArmor = 100, Orders = [Spikes] }, Foe with { OpeningGauge = Ready }, Other);
        Assert.Equal(new int?[] { 40, 60, 40, 60 }, Hits(r, Thief).Select(e => e.Amount));
        Assert.All(Hits(r, Thief), e => Assert.Equal(e.Target == Other.Id, e.Detail!.Backstab));
    }

    [Fact]
    public void MeleeExploitPiercesArmorAndSpendsFormationHit()
    {
        var r = Run(20, Thief with { Orders = [Exploit] }, Foe with { PhysicalArmor = 100 },
            Other with { OpeningGauge = Ready, Orders = [new(Skill("formation").Action!)] });
        var hit = Hits(r, Thief).Single();
        Assert.Equal("Dagger", hit.Weapon);
        Assert.Equal(150, hit.Amount);
        Assert.True(hit.Detail!.Piercing);
        Assert.Equal(2, At(r, 20, Foe).HitsLeft);
        Assert.Equal(100, At(r, 20, Thief).Speed);
    }

    [Fact]
    public void CrosscutStaysMeleeWhileRangedExploitHasteExpiresOnNextTurn()
    {
        var thief = Thief with { Cell = Ally.Cell, Orders = [new(Skill("crosscut").Resolve(Profile(Job.Thief))),
            Exploit with { When = Condition.Backstab }] };
        var r = Run(40, thief, Ally with { Cell = Thief.Cell }, Foe with { Speed = 80, PhysicalArmor = 50 });
        Assert.Equal(105, At(r, 20, thief).Speed);
        Assert.Equal(100, At(r, 40, thief).Speed);
        Assert.Equal(new[] { "Exploit Opening", "Throwing Knife" }, Hits(r, thief).Select(e => e.Action));
        Assert.Equal(new int?[] { 100, 50 }, Hits(r, thief).Select(e => e.Amount));
    }

    [Fact]
    public void CaltropsHitsOnlyFrontAndExpiresAfterThreeTurnsEvenOnArmoredTarget()
    {
        var r = Run(60, Thief with { Speed = 90, Orders = [Spikes with { When = Condition.NotSlowed }], OpeningGauge = Ready },
            Foe with { PhysicalArmor = 100, Speed = 105 }, Other with { Cell = Ally.Cell });
        Assert.Null(At(r, 0, Other).Slow);
        Assert.Equal(100, At(r, 0, Foe).Speed);
        Assert.Equal(1, At(r, 40, Foe).Slow!.Turns);
        Assert.Null(At(r, 60, Foe).Slow);
        Assert.Equal(105, At(r, 60, Foe).Speed);
    }

    [Fact]
    public void CaltropsCanBeDodgedAndCleansed()
    {
        var r = Run(1, Thief with { OpeningGauge = Ready, Orders = [Spikes] },
            Foe with { Standard = StandardSupport.Cover },
            Other with { OpeningGauge = Ready, Orders = [new(Skill("purify").Action!, Condition.Slowed)] });
        Assert.Null(At(r, 0, Foe).Slow);
        Assert.Null(At(r, 0, Other).Slow);
        Assert.Contains(r.Events, e => e.Kind == EventKind.Avoided);
        Assert.Contains(r.Events, e => e.Kind == EventKind.Purified && e.Target == Other.Id);
    }

    [Theory]
    [InlineData(110, 305)]
    [InlineData(90, 267)]
    public void MercyAndOpportunistRecheckAfterFasterReaction(int healerSpeed, int hp)
    {
        var r = Run(1, Thief with { Reaction = Opportunity, Hooded = true },
            Ally with { OpeningGauge = Ready, Basic = Hit(770) }, Foe,
            Other with { Reaction = Skill("recover").Reaction, Speed = healerSpeed });
        Assert.Equal(hp, At(r, 0, Foe).Hp);
        Assert.Equal(healerSpeed > Thief.Speed, At(r, 0, Thief).Stealth);
        Assert.Equal(healerSpeed > Thief.Speed ? 1 : 2, r.Events.Count(e => e.Kind == EventKind.Reaction));
    }

    [Theory]
    [InlineData(750, 100, false, 1)] // Both HP values below 30% after the reaction refreshes
    [InlineData(765, 50, true, 2)]   // Mercy with Triage heals from 197 to 310 before the second crossing
    [InlineData(700, 1, false, 1)]   // landing exactly at 30% does not count
    public void OpportunistRequiresANewCrossing(int opening, int followup, bool mercy, int count)
    {
        var thief = Thief with { Reaction = Opportunity, Orders = [new(Skill("feedback").Action!)] };
        var attacker = Ally with { Speed = 90, OpeningGauge = Ready, Basic = Hit(followup),
            Orders = [new(Hit(opening), Condition.OddTurn)] };
        var r = Run(23, thief, attacker, Foe, Other with { DivineTriage = true, Reaction = mercy ? Skill("recover").Reaction : null });
        var attacks = Hits(r, thief).ToArray();
        Assert.Equal(count, attacks.Length);
        Assert.Equal(opening == 700 ? 23 : 0, attacks[0].Tick);
        Assert.All(attacks, e => Assert.Equal(25, e.Detail!.Effectiveness));
        Assert.Equal(opening == 750, At(r, 23, thief).ReactionReady);
    }

    [Fact]
    public void MageOpportunityChainsAtHalfOfQuarterPowerAndKeepsItsBasic()
    {
        var mage = (Company.Start().Members[3] with { Position = Thief.Cell }).Deploy() with { Reaction = Opportunity };
        var r = Run(29, mage, Ally with { OpeningGauge = Ready, Basic = Hit(710) }, Foe, Other);
        Assert.Equal(new int?[] { 38, 19, 150, 75 }, Hits(r, mage).Select(e => e.Amount));
    }

    [Fact]
    public void OpportunistConsumesSteelRecordsTargetingAndDoesNotSpendTurn()
    {
        var knight = Company.Start().Members[0].Deploy() with { PhysicalArmor = 80, TemperedSteel = true, Reaction = Opportunity };
        var r = Run(1, knight, Ally with { OpeningGauge = Ready, Basic = Hit(710) },
            Foe with { Speed = 50, OpeningGauge = Ready });
        var hit = Hits(r, knight).Single();
        Assert.Equal("Opportunist", hit.Action);
        Assert.Equal(70, hit.Amount);
        Assert.Equal(20, hit.Detail!.SteelBonus);
        Assert.Equal(0, At(r, 0, knight).Prevented);
        Assert.Contains(knight.Id, At(r, 0, Foe).TargetedBy);
        Assert.False(At(r, 0, knight).ReactionReady);
    }

    [Fact]
    public void ForecastCanEscapeALethalHitWithoutLeakingProjectedHistory()
    {
        var thief = Thief with { Premonition = true, Orders = [Smoke with { When = Condition.LethalWithinSecond }] };
        var r = Run(25, thief, Ally, Foe with { Speed = 80, Basic = Hit(1000) });
        var choice = Assert.Single(r.Events, e => e.Kind == EventKind.Chosen);
        Assert.Equal(thief.Id, choice.Forecast!.Victim);
        Assert.Equal(25, choice.Forecast.Tick);
        Assert.Empty(At(r, 25, thief).TargetedBy);
        Assert.Equal(thief.MaxHp, At(r, 25, thief).Hp);
        Assert.Single(r.Events, e => e.Kind == EventKind.Swap);
        Assert.Equal(thief.Cell, r.Input.Units[0].Cell);
    }

    [Fact]
    public void PoisonCanPromptAThrowWithoutBreakingStealthOnItsOwn()
    {
        var poison = new Ability("Venom", Target.Ranged, [new(EffectKind.Damage, 700), new(EffectKind.Poison, 1)]);
        var thief = Thief with { Cell = Ally.Cell, Reaction = Opportunity, Hooded = true, Speed = 90 };
        var r = Run(20, thief, Ally with { Cell = Thief.Cell, Basic = poison, OpeningGauge = Ready }, Foe);
        Assert.True(At(r, 19, thief).Stealth);
        var response = Hits(r, thief).Single();
        Assert.Equal(20, response.Tick);
        Assert.Equal("Throwing Knife", response.Weapon);
        Assert.Equal(38, response.Amount);
        Assert.False(At(r, 20, thief).Stealth);
    }

    [Fact]
    public void ScreenedKnightKeepsReactionAndSteelWhenOpportunityIsOutOfReach()
    {
        var knight = Company.Start().Members[0].Deploy() with
            { Cell = Ally.Cell, Reaction = Opportunity, PhysicalArmor = 80, TemperedSteel = true };
        var r = Run(1, knight, Ally with { Cell = Thief.Cell, Basic = Hit(750), OpeningGauge = Ready },
            Foe with { Speed = 80, OpeningGauge = Ready });
        Assert.Empty(Hits(r, knight));
        Assert.True(At(r, 0, knight).ReactionReady);
        Assert.Equal(20, At(r, 0, knight).StoredDamage);
    }

    [Fact]
    public void BorrowedExploitUsesThePrimaryJobsActualWeapon()
    {
        var cleric = Ally with { OpeningGauge = Ready, Orders = [Exploit] };
        var r = Run(1, cleric, Foe);
        var hit = Hits(r, cleric).Single();
        Assert.Equal(cleric.Basic.Name, hit.Weapon);
        Assert.Equal(cleric.Basic.Effects[0].Type, hit.Detail!.Type);
        Assert.Equal(cleric.Speed + 5, At(r, 0, cleric).Speed);
        Assert.False(hit.Detail.Backstab);
    }

    [Fact]
    public void TwoBombsCanReverseTheSwapButBothThievesThenAttack()
    {
        var front = Thief with { Orders = [Smoke, Exploit] };
        var rear = front with { Id = Ally.Id, Cell = Ally.Cell, Speed = 99 };
        var battle = Run(42, front, rear, Foe);
        Assert.Equal(new[] { front.Id, rear.Id }, battle.Events.Where(e => e.Kind == EventKind.Swap).Select(e => e.Actor));
        foreach (var thief in new[] { front, rear })
        {
            Assert.True(At(battle, 42, thief).SmokeSpent);
            Assert.False(At(battle, 42, thief).Stealth);
            Assert.Contains(battle.Events, e => e.Actor == thief.Id && e.Kind == EventKind.Chosen && e.Rule == 2);
        }
    }
}
