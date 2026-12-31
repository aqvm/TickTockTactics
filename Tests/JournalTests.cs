using System.Text.Json.Nodes;
using TickTockTactics;
using TickTockTactics.Workshop;
using Xunit;

namespace Tests;

public class JournalTests
{
    private static readonly Contract Garden = Contracts.GardenTrial;

    private static Campaign Finish(Campaign campaign, Contract contract)
    {
        var trip = campaign.Depart(contract);
        while (true)
        {
            trip.Fight();
            if (trip.Run.Stage != JourneyStage.Victory) return trip.Progress;
            trip.Run.Continue();
        }
    }

    [Fact]
    public void OnlyResolvedCampaignWavesAreRecorded()
    {
        var fresh = Campaign.Start();
        Assert.Throws<InvalidOperationException>(() => fresh.Practice(Garden, 0));
        var trip = fresh.Depart(Garden);
        var fight = trip.Fight();
        var notes = trip.Progress.Notes(Garden, 0);
        Assert.Equal(1, notes.Wins);
        var sighting = Assert.Single(notes.Seen);
        Assert.Equal("Spore dart", sighting.Action);
        Assert.Contains(fight.Events, e => e.Kind == EventKind.Chosen && e.Actor == sighting.Enemy && e.Action == sighting.Action);
        Assert.Throws<InvalidOperationException>(() => trip.Progress.Practice(Garden, 1));
        Assert.Throws<InvalidOperationException>(() => trip.Progress.Practice(Contracts.Sands, 0));
        Assert.Empty(fresh.Journal);
    }

    [Fact]
    public void DefeatOpensRepeatablePracticeWithoutAdvancingProgress()
    {
        var campaign = Finish(Campaign.Start(), Garden);
        var notes = campaign.Notes(Garden, 2);
        Assert.Equal(1, notes.Attempts);
        Assert.Equal(0, notes.Wins);
        Assert.Empty(notes.LastWin);
        Assert.False(campaign.Cleared(Garden));
        var first = campaign.Practice(Garden, 2);
        Assert.Equal(44u, first.WaveSeed);
        var fight = first.Fight();
        var again = campaign.Practice(Garden, 2);
        Assert.Equal(fight.Events.ToArray(), again.Fight().Events.ToArray());
        Assert.Same(notes, campaign.Notes(Garden, 2));
        Assert.Equal(2, campaign.Roster.Members[0].Points[Job.Knight]);
    }

    [Theory]
    [InlineData("purify")]
    [InlineData("crosscut fort firebolt focus lead recover")]
    public void MultipleSolutionsAndALaterLossPreserveLastWin(string skills)
    {
        var lost = Finish(Campaign.Start(), Garden);
        var roster = lost.Roster;
        foreach (var id in skills.Split(' '))
        {
            var skill = Catalog.Skill(id);
            var m = roster.Members.First(r => r.Current.Primary == skill.School);
            roster = roster.Update(m.Train(skill) with { Current = m.Current.Toggle(skill).Rotate() });
        }
        var won = Finish(lost with { Roster = roster }, Garden);
        Assert.True(won.Cleared(Garden));
        Assert.Empty(won.Victories);
        var notes = won.Notes(Garden, 2);
        Assert.True(notes.Fits(roster));
        Assert.False(notes.Fits(lost.Roster));
        var retry = Finish(won with { Roster = lost.Roster }, Garden);
        Assert.Equal(1, retry.Notes(Garden, 2).Wins);
        Assert.Equal(3, retry.Notes(Garden, 2).Attempts);
        Assert.Equal(notes.LastWin, retry.Notes(Garden, 2).LastWin);
        var practice = retry.Practice(Garden, 2);
        Assert.Throws<InvalidOperationException>(() => practice.Recall(notes));
        Assert.True(retry.Cleared(Garden));
    }

    [Fact]
    public void RecallRestoresOnlySlotsAndPositionsBeforeFighting()
    {
        var campaign = Finish(Campaign.Start(), Contracts.Sands);
        var run = campaign.Practice(Contracts.Sands, 2);
        var notes = campaign.Notes(Contracts.Sands, 2);
        run.Swap(1, 0, 2);
        run.Place(1, new(1, Rank.Back));
        Assert.True(notes.Fits(run.Party));
        run.Recall(notes);
        foreach (var r in run.Party.Members.Where(m => m.Position != null))
        {
            var saved = notes.LastWin.Single(p => p.Id == r.Id);
            Assert.Equal(saved.Cell, r.Position);
            Assert.Equal(saved.Kit.Slots.ToArray(), r.Current.Slots.ToArray());
        }
        Assert.Equal(Outcome.CompanyWon, run.Fight().Result);
        Assert.Throws<InvalidOperationException>(() => run.Recall(notes));
    }

    [Fact]
    public void EarlierSaveKeepsUnlocksWithoutInventingSightings()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        try
        {
            Storage.SaveCampaign(path, Finish(Campaign.Start(), Contracts.Sands));
            var data = JsonNode.Parse(File.ReadAllText(path))!;
            data["Version"] = 1;
            data["Campaign"]!.AsObject().Remove("Journal");
            File.WriteAllText(path, data.ToJsonString());
            var restored = Storage.LoadCampaign(path);
            Assert.True(restored.Cleared(Contracts.Sands));
            Assert.Empty(restored.Journal);
            Assert.True(restored.Available(Job.Thief));
            Assert.Equal(44u, restored.Practice(Contracts.Sands, 2).WaveSeed);
            Assert.False(restored.Discovered(Contracts.Sands, 3));
            Assert.False(restored.Discovered(Contracts.Foundry, 0));
        }
        finally { File.Delete(path); }
    }
}
