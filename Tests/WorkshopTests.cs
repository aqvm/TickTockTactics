using System.Text.Json;
using TickTockTactics;
using TickTockTactics.Workshop;
using Xunit;

namespace Tests;

public class WorkshopTests
{
    private static readonly Company Start = Company.Start();
    private static readonly Recruit First = Start.Members[0];
    private static readonly Skill Rupture = Catalog.Skill("firebolt");
    private static Recruit Hybrid()
    {
        var kit = First.Current.Equip(Job.Knight, Job.Mage).Toggle(Rupture);
        return First.Train(Rupture) with
        {
            Current = kit with { Orders = [new(Rupture.Id, Condition.BasicUnavailable)] }
        };
    }

    [Fact]
    public void ScreenedKnightCanLearnFullStrengthAlternativeOrForfeit()
    {
        var screened = Start.Place(1, First.Position!.Value with { Rank = Rank.Back });
        var loss = Simulation.Run(screened.Battle());
        Assert.Contains(loss.Events, e => e.Kind == EventKind.Forfeit && e.Actor == 1 && e.Tick == 30);
        Assert.Equal(10, loss.Frames[30].Units[0].Gauge);
        var hybrid = Hybrid() with { Position = screened.Members[0].Position };
        var fight = Simulation.Run(screened.Update(hybrid).Battle());
        var hit = Assert.Single(fight.Events, e => e.Actor == 1 && e.Tick == 30 && e.Kind == EventKind.Damage && e.Target == 3);
        Assert.Equal("Aether Rupture", hit.Action);
        Assert.Equal(150, hit.Amount);
        Assert.Equal(0, hybrid.Stats().Opening);
        var open = Simulation.Run(Start.Update(Hybrid()).Battle());
        Assert.Contains(open.Events, e => e.Actor == 1 && e.Tick == 30 && e.Action == "Strike");
    }

    [Fact]
    public void ChangingDeliveryUnequipsOnlyTheIncompatibleTechnique()
    {
        var crosscut = Catalog.Skill("crosscut");
        var melee = Build.Start(Job.Thief).Equip(Job.Thief, Job.Knight).Toggle(crosscut).Toggle(Catalog.Skill("slam"));
        var recruit = (First.Train(crosscut) with { Current = melee }).Save("Duelist");
        var ranged = melee.Equip(Job.Mage, Job.Knight);
        Assert.Contains("slam", ranged.Actives);
        Assert.DoesNotContain("crosscut", ranged.Actives);
        Assert.False(ranged.Allows(crosscut));
        Assert.Throws<InvalidOperationException>(() => ranged.Toggle(crosscut));
        var mage = recruit with { Current = ranged };
        Assert.True(mage.Knows(crosscut));
        Assert.Empty(mage.Issues());
        Assert.Contains("crosscut", mage.Presets["Duelist"].Actives);
        Assert.True(ranged.Equip(Job.Thief, Job.Knight).Allows(crosscut));
    }

    [Fact]
    public void OldRangedCrosscutSaveIsRepairableButCannotDeploy()
    {
        var skill = Catalog.Skill("crosscut");
        var draft = new Build(Job.Mage, Job.Knight, ["flare", "crosscut"], null, [], [new("crosscut")]);
        var mage = (First with { Current = draft }).Train(skill).Save("Legacy");
        var json = JsonSerializer.Serialize(new { Version = 2, Company = Start.Update(mage) },
            new JsonSerializerOptions { Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() } });
        var loaded = Storage.Parse(json);
        var saved = loaded.Members[0];
        Assert.Contains("crosscut", saved.Presets["Legacy"].Actives);
        Assert.Contains("melee basic attack", Assert.Throws<InvalidOperationException>(() => loaded.Battle()).Message);
        var repaired = saved with { Current = saved.Current.Toggle(skill) with { Orders = [] } };
        Assert.Empty(repaired.Issues());
        Assert.True(repaired.Knows(skill));
        Assert.Equal("Magic Bolt", repaired.Deploy().Basic.Name);
    }

    [Fact]
    public void RefundPreservesNamedBuildAndCareerAndFlagsRepair()
    {
        var r = Hybrid().Save("Hybrid");
        var refund = r.Train(Rupture);
        Assert.Equal(4, refund.Remaining(Job.Mage));
        Assert.Equal(3, r.Remaining(Job.Mage));
        Assert.False(Start.Members[1].Knows(Rupture));
        Assert.Contains("firebolt", refund.Presets["Hybrid"].Actives);
        Assert.Throws<InvalidOperationException>(() => refund.Deploy());
        Assert.Empty(refund.Train(Rupture).Issues());
        var changed = r with { Current = Build.Start(Job.Cleric) };
        Assert.True(changed.Knows(Rupture));
        Assert.Equal("Light bolt", changed.Deploy().Basic.Name);
    }

    [Fact]
    public void AptitudesAreIndependentOfCareerAndSamplerBalancesSpeedAgainstTraits()
    {
        var random = new Random(83);
        var rolls = Enumerable.Range(0, 500).Select(_ => Aptitude.Sample(random)).ToList();
        Assert.All(rolls, a =>
        {
            Assert.InRange(a.Hp, -10, 10);
            Assert.InRange(a.Speed, -5, 5);
            Assert.Equal(0, a.Hp + 2 * a.Speed + Catalog.Trait(a.Trait).Cost);
        });
        Assert.Contains(rolls, a => a.Hp < 0 && a.Speed < 0);
        var r = First with { Aptitude = new(10, -5, "plain") };
        Assert.Equal(1650, r.Deploy().MaxHp);
        Assert.Equal(64, r.Deploy().Speed);
        var mage = r with { Current = Build.Start(Job.Mage) };
        Assert.Equal(r.Aptitude, mage.Aptitude);
        Assert.Equal(880, mage.Deploy().MaxHp);
    }

    [Fact]
    public void RejectsInvalidAbilitiesAndOrdersAtDeployment()
    {
        void Invalid(Build b) => Assert.Throws<InvalidOperationException>(() => (Hybrid() with { Current = b }).Deploy());
        var b = Hybrid().Current;
        Invalid(b with { Actives = ["firebolt"] });
        Invalid(b with { Secondary = null });
        Invalid(b with { Actives = ["slam", "slam"] });
        Invalid(b with { Actives = ["slam", "flare", "firebolt", "cut"] });
        Invalid(b with { Orders = [new("slam", Target: Selector.Self)] });
        Invalid(b with { Orders = [new("firebolt", Condition.LethalWithinSecond)] });
        Invalid(b with { Orders = [.. Enumerable.Repeat(new Tactic("slam"), 7)] });
        Assert.Throws<InvalidOperationException>(() => Start.Place(1, null).Battle());
    }

    [Fact]
    public void SaveReloadReproducesBattleAndPreservesAlternateRoles()
    {
        var r = Hybrid().Save("Spell sword").Train(Catalog.Skill("counter")).Train(Catalog.Skill("sight"));
        r = r with { Current = Build.Start(Job.Cleric) with
            { Reaction = "counter", Supports = ["sight"], Orders = [new("mend", Condition.LethalWithinSecond)] } };
        var team = Start.Update(r.Save("Medic")).Place(5, new(0, Rank.Front)).Place(6, new(2, Rank.Back));
        var dir = Directory.CreateTempSubdirectory();
        try
        {
            var path = Path.Combine(dir.FullName, "company.json");
            Storage.Save(path, Start);
            Storage.Save(path, team);
            var restored = Storage.Load(path);
            Assert.Equal(2, Storage.Load(path + ".bak").Members.Count(m => m.Position != null));
            Assert.Equal(6, restored.Battle().Units.Length);
            Assert.Equal(Simulation.Run(team.Battle()).Events.ToArray(), Simulation.Run(restored.Battle()).Events.ToArray());
            var medic = restored.Members[0];
            Assert.True(medic.Deploy().Premonition);
            Assert.NotNull(medic.Deploy().Reaction);
            var knight = medic with { Current = medic.Presets["Spell sword"] };
            Assert.Equal("Strike", knight.Deploy().Basic.Name);
            Assert.Equal("Light bolt", medic.Deploy().Basic.Name);
            Assert.NotEqual(Simulation.Run(team.Battle()).Events.Length,
                Simulation.Run(team.Update(knight).Battle()).Events.Length);
        }
        finally { dir.Delete(true); }
    }

    [Fact]
    public void RejectsFutureSaveFormat()
    {
        Assert.Throws<InvalidDataException>(() => Storage.Parse(JsonSerializer.Serialize(new { Version = 99, Company = Start })));
    }

    [Fact]
    public void SelectorResolvesAmongEligibleTargetsAtActionTime()
    {
        var b = BellTolls.Create(false);
        var unit = b.Units[1] with { OpeningGauge = Battle.FullGauge,
            Orders = [new(BellTolls.Bolt, Condition.GaugeAtLeast, 40, Selector.HighestHealth)] };
        var run = Simulation.Run(new([unit, b.Units[2] with { OpeningGauge = 1000 },
            b.Units[3] with { OpeningGauge = 1000 }], 1, 1));
        // Equal health percentages tie on stable unit ID.
        Assert.Equal(3, run.Events[0].Target);
        var filtered = Simulation.Run(new([unit, b.Units[2], b.Units[3] with { OpeningGauge = 1000 }], 1, 1));
        Assert.Equal(4, filtered.Events[0].Target);
    }
}
