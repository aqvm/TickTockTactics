using System.Collections.Immutable;

namespace TickTockTactics.Workshop;

public sealed record Wave(string Name, string Brief, ImmutableArray<Unit> Enemies);
public sealed record Expedition(string Name, ImmutableArray<Wave> Waves);

public enum JourneyStage { Planning, Victory, Defeat, Complete }

// The workshop owns the original company. The run owns a snapshot and exposes
// only the changes a captain can make in the field.
public sealed class ExpeditionRun
{
    public Expedition Route { get; }
    public Company Party { get; private set; }
    public uint Seed { get; }
    public int Index { get; private set; }
    public uint WaveSeed => unchecked(Seed + (uint)Index);
    public Wave Current => Route.Waves[Index];
    public JourneyStage Stage { get; private set; }
    public Recording? LastFight { get; private set; }

    public ExpeditionRun(Expedition route, Company roster, uint seed)
    {
        if (route.Waves.IsDefaultOrEmpty) throw new ArgumentException("An expedition needs waves.");
        Route = route;
        Seed = seed;
        Party = roster.Rotate();
        _ = Party.Against(Current.Enemies, seed);
    }

    private Recruit Deployed(int id)
    {
        if (Stage != JourneyStage.Planning) throw new InvalidOperationException("Wave already committed.");
        return Party.Members.SingleOrDefault(r => r.Id == id && r.Position != null)
            ?? throw new InvalidOperationException("Only deployed recruits may move.");
    }

    public void Place(int id, Cell cell)
    {
        _ = Deployed(id);
        if (cell.Lane is < 0 or > 2 || !Enum.IsDefined(cell.Rank)) throw new ArgumentOutOfRangeException(nameof(cell));
        Party = Party.Place(id, cell);
    }

    public void Swap(int id, int from, int to)
    {
        var r = Deployed(id);
        if (r.Current.IsHerald) throw new InvalidOperationException("The standard is automatic.");
        Party = Party.Update(r with { Current = r.Current.Swap(from, to) });
    }

    public void Recall(WaveNotes notes)
    {
        if (Stage != JourneyStage.Planning || !notes.Fits(Party))
            throw new InvalidOperationException("The winning party or its equipped skills have changed.");
        var next = Party;
        foreach (var plan in notes.LastWin)
        {
            var r = Deployed(plan.Id);
            next = next.Update(r with { Position = plan.Cell, Current = r.Current with { Slots = plan.Kit.Slots } });
        }
        Party = next;
    }

    public Recording Fight()
    {
        if (Stage != JourneyStage.Planning) throw new InvalidOperationException("Wave already committed.");
        // Deploy from the plan, never the final frame. Even casualties and Smoke
        // Bomb swaps leave no combat state on the next wave's starting board.
        var battle = Party.Against(Current.Enemies, WaveSeed).WithRotations();
        LastFight = Simulation.Run(battle);
        Stage = LastFight.Result != Outcome.CompanyWon ? JourneyStage.Defeat :
            Index + 1 == Route.Waves.Length ? JourneyStage.Complete : JourneyStage.Victory;
        return LastFight;
    }

    public void Continue()
    {
        if (Stage != JourneyStage.Victory) throw new InvalidOperationException("No next wave.");
        Index++;
        LastFight = null;
        Stage = JourneyStage.Planning;
    }
}
