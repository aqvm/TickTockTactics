using TickTockTactics;
using TickTockTactics.Workshop;
using Xunit;

namespace Tests;

public class CampaignTests
{
    private static CampaignTrip Finish(Campaign campaign, Contract contract)
    {
        var trip = campaign.Depart(contract);
        while (true)
        {
            trip.Fight();
            if (trip.Run.Stage != JourneyStage.Victory) return trip;
            trip.Run.Continue();
        }
    }

    [Fact]
    public void LearningAfterLossOpensAPathThroughTheFoundry()
    {
        var first = Finish(Campaign.Start(), Contracts.Foundry);
        Assert.Equal(JourneyStage.Defeat, first.Run.Stage);
        Assert.Equal(3, first.Run.Index);
        Assert.Empty(first.Progress.Victories);
        var roster = first.Progress.Roster;
        foreach (var r in roster.Members)
            Assert.Equal(r.Position == null ? 0 : 3, r.Points.Values.Sum());
        foreach (var id in new[] { "formation", "sanctuary", "lead", "firebolt" })
        {
            var skill = Catalog.Skill(id);
            var m = roster.Members.First(r => r.Current.Primary == skill.School);
            roster = roster.Update(m.Train(skill) with { Current = m.Current.Toggle(skill).Rotate() });
        }
        var trained = first.Progress with { Roster = roster };
        var second = Finish(trained, Contracts.Foundry);
        Assert.True(second.Unlocked);
        Assert.True(second.Progress.Available(Job.Chronomancer));
        Assert.False(second.Progress.Available(Job.Thief));
        Assert.Throws<InvalidOperationException>(() => second.Fight());
        var repeat = Finish(second.Progress, Contracts.Foundry);
        Assert.Equal(JourneyStage.Complete, repeat.Run.Stage);
        Assert.False(repeat.Unlocked);
        Assert.Single(repeat.Progress.Victories);
        Assert.All(repeat.Progress.Roster.Members.Where(m => m.Position != null),
            m => Assert.Equal(Campaign.TrainingLimit(m.Current.Primary), m.Points[m.Current.Primary]));
    }

    [Fact]
    public void FieldMovesAreTemporaryAndBenchedRecruitsDoNotTrain()
    {
        var campaign = Campaign.Start();
        var trip = campaign.Depart(Contracts.Sands);
        trip.Run.Place(1, new(0, Rank.Front));
        trip.Run.Swap(2, 0, 2);
        trip.Fight();
        Assert.Equal(JourneyStage.Victory, trip.Run.Stage);
        Assert.Throws<InvalidOperationException>(() => trip.Fight());
        var roster = trip.Progress.Roster.Members;
        Assert.Equal(campaign.Roster.Members[0].Position, roster[0].Position);
        Assert.Equal("mend", roster[1].Current.Slots[0]);
        Assert.Equal(1, roster[1].Points[Job.Cleric]);
        Assert.Equal(0, roster[4].Points[Job.Knight]);
        Assert.Equal(0, campaign.Roster.Members[1].Points[Job.Cleric]);
    }

    [Fact]
    public void RejectLockedJobsAndBorrowedStartersEvenInPresets()
    {
        var campaign = Campaign.Start();
        var m = campaign.Roster.Members[0];
        foreach (var build in new[] {
            Build.Start(Job.Thief).Rotate(),
            m.Current.Equip(Job.Knight, Job.Chronomancer).Rotate(),
            (m.Current with { Actives = ["cut"] }).Rotate()
        })
        {
            var edited = m with { Presets = m.Presets.Add("Locked", build) };
            var invalid = campaign with { Roster = campaign.Roster.Update(edited) };
            Assert.Throws<InvalidDataException>(() => invalid.Depart(Contracts.Sands));
        }
    }

    [Fact]
    public void WinningUnlocksJobForReservesButDoesNotTeachPaidSkills()
    {
        var trip = Finish(Campaign.Start(), Contracts.Sands);
        Assert.True(trip.Unlocked);
        var campaign = trip.Progress;
        var reserve = campaign.Roster.Members[5] with { Current = Build.Start(Job.Thief).Rotate() };
        Assert.Throws<InvalidOperationException>(() => reserve.Train(Catalog.Skill("smoke")));
        campaign = campaign with { Roster = campaign.Roster.Update(reserve.Save("New job")) };
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        try
        {
            Storage.SaveCampaign(path, campaign);
            Assert.ThrowsAny<Exception>(() => Storage.Load(path));
            var restored = Storage.LoadCampaign(path);
            Assert.True(restored.Available(Job.Thief));
            var saved = restored.Roster.Members[5];
            Assert.Equal(Job.Thief, saved.Presets["New job"].Primary);
            Assert.Equal(3, restored.Roster.Members[0].Points[Job.Knight]);
            Assert.Empty(saved.Learned);
            Assert.Equal(reserve.Aptitude, saved.Aptitude);
        }
        finally { File.Delete(path); }
    }
}
