using TickTockTactics;
using TickTockTactics.Workshop;
using Xunit;

namespace Tests;

public class GrottoTests
{
    [Theory]
    [InlineData(0, false)]
    [InlineData(0, true)]
    [InlineData(1, false)]
    [InlineData(1, true)]
    [InlineData(4, true)]
    [InlineData(6, true)]
    public void CompareOrders(int threshold, bool full)
    {
        var company = Company.Start();
        var cleric = company.Members[1];
        foreach (var skill in Catalog.Skills.Where(s => s.School == Job.Cleric && s.Cost > 0 && (full || s.Id == "purify")))
            cleric = cleric.Train(skill) with { Current = cleric.Current.Toggle(skill) };
        if (threshold > 0)
            cleric = cleric with { Current = cleric.Current with { Orders = cleric.Current.Orders.Add(
                new("purify", Condition.PoisonStacks, Threshold: threshold)) } };
        var battle = company.Update(cleric).Battle(Encounter.Grotto);
        var run = Simulation.Run(battle);
        Assert.Equal(!full && threshold == 0 ? Outcome.OppositionWon : Outcome.CompanyWon, run.Result);
        Assert.Equal(threshold > 0, run.Events.Any(e => e.Kind == EventKind.Purified));
        Assert.Contains(run.Events, e => e.Kind == EventKind.Poisoned);
        Assert.Equal(run.Events.ToArray(), Simulation.Run(battle).Events.ToArray());
    }
}
