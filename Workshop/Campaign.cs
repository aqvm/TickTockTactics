using System.Collections.Immutable;

namespace TickTockTactics.Workshop;

public sealed record Contract(string Id, Expedition Route, Job? Reward, string Brief)
{
    public string Key(int wave) => $"{Id}/{wave}";
}

public static class Contracts
{
    public static readonly Contract Foundry = new("foundry", BellFoundry.Route, Job.Chronomancer,
        "Time your attacks against an armored shell.");

    private static Expedition Caravan()
    {
        var foes = ShiftingSands.Opponents;
        var guard = foes[0];
        var dancer = foes[3];
        var thief = foes[2];
        return new("The Shifting Sands", [
            new("Passing Steps", "The dancer trades places with a partner. Watch which lane opens.",
                [guard, dancer]),
            new("The Ambush", "A hidden blade joins the dance. Spread out or protect a single defender.",
                [guard, thief, dancer]),
            new("The Glass Court", "Break the dance while the Magus blasts clustered ranks.",
                [guard, foes[1], thief, dancer with { Name = "Glass Queen", MaxHp = 1500, Power = 165 }])
        ]);
    }

    public static readonly Contract Sands = new("sands", Caravan(), Job.Thief,
        "Track moving targets and spread out.");
    private static Expedition Garden()
    {
        var guard = FungalGrotto.Opponents[0];
        var cap = FungalGrotto.Opponents[1];
        var crush = new Ability("Briar lash", Target.Ranged, [new(EffectKind.Damage, 390)]);
        var heart = cap with
        {
            Name = "Heartbloom", MaxHp = 2450, Speed = 104,
            Loadout = [null, null, crush, null]
        };
        return new("The Rot Garden", [
            new("First Spores", "Poison stacks. Repeated darts refresh its duration without delaying damage.",
                [cap with { MaxHp = 1450, Cell = new(1, Rank.Front) }]),
            new("Tangled Roots", "A slow guard screens the poison source. Reach past it or break through.",
                [guard, cap]),
            new("Heartbloom", "The bloom mixes darts with a heavy lash. Clear the stacks or race the poison.",
                [guard with { MaxHp = 1700 }, heart])
        ]);
    }

    public static readonly Contract GardenTrial = new("garden", Garden(), null,
        "Break through the roots before poison builds.");
    public static readonly ImmutableArray<Contract> All = [Foundry, Sands, GardenTrial];
}

public sealed record Campaign(Company Roster, ImmutableArray<Job> Victories)
{
    public ImmutableDictionary<string, WaveNotes> Journal { get; init; } = ImmutableDictionary<string, WaveNotes>.Empty;

    public WaveNotes Notes(Contract contract, int wave) => Journal.GetValueOrDefault(contract.Key(wave), WaveNotes.Empty);
    public bool Cleared(Contract contract) => contract.Reward is Job job ? Available(job) :
        Notes(contract, contract.Route.Waves.Length - 1).Wins > 0;

    // A pre-journal save can prove a route was cleared, but cannot recover actions.
    public bool Discovered(Contract contract, int wave) =>
        (uint)wave < contract.Route.Waves.Length && (Cleared(contract) || Notes(contract, wave).Attempts > 0);

    public ExpeditionRun Practice(Contract contract, int wave)
    {
        if (!Contracts.All.Contains(contract) || !Discovered(contract, wave))
            throw new InvalidOperationException("Fight this wave in the campaign first.");
        return new(new(contract.Route.Name, [contract.Route.Waves[wave]]), Roster, 42u + (uint)wave);
    }

    public static Campaign Start()
    {
        var random = new Random(42);
        Recruit New(int id, string name, Job job, Cell? cell = null) =>
            new(id, name, Aptitude.Sample(random),
                Enum.GetValues<Job>().ToImmutableDictionary(j => j, _ => 0),
                [], Build.Start(job).Rotate(), ImmutableDictionary<string, Build>.Empty, cell);

        return new(new([
            New(1, "Mathilde", Job.Knight, new(1, Rank.Front)),
            New(2, "Benedict", Job.Cleric, new(0, Rank.Back)),
            New(5, "Agnes", Job.Herald, new(1, Rank.Back)),
            New(6, "Oswin", Job.Mage, new(2, Rank.Back)),
            New(11, "Ivo", Job.Knight),
            New(12, "Sabine", Job.Mage)
        ]), []);
    }

    public bool Available(Job job) => job is Job.Knight or Job.Cleric or Job.Herald or Job.Mage || Victories.Contains(job);

    internal void Validate()
    {
        if (Victories.IsDefault || Victories.Distinct().Count() != Victories.Length ||
            Victories.Any(j => !Contracts.All.Any(c => c.Reward == j)))
            throw new InvalidDataException("Invalid contract history.");
        Storage.ValidateRoster(Roster, Start().Roster);
        var waves = Contracts.All.SelectMany(c => c.Route.Waves.Select((w,i) => (Key: c.Key(i), Wave: w)))
            .ToDictionary(w => w.Key, w => w.Wave);
        foreach (var (key, notes) in Journal)
        {
            if (!waves.TryGetValue(key, out var wave)) throw new InvalidDataException("Unknown wave.");
            notes.Validate(wave, Roster);
        }
        foreach (var r in Roster.Members)
        {
            if (r.Learned.Any(id => !Available(Catalog.Skill(id).School)) ||
                Enum.GetValues<Job>().Any(j => r.Points[j] > (Available(j) ? TrainingLimit(j) : 0)))
                throw new InvalidDataException("Invalid training record.");
            foreach (var b in r.Presets.Values.Append(r.Current))
                if (!Available(b.Primary) || b.Secondary is Job other && !Available(other) ||
                    b.Actives.Concat(b.Supports).Append(b.Reaction).OfType<string>().Any(id => !Available(Catalog.Skill(id).School)) ||
                    b.Slots.IsDefault || !b.Orders.IsEmpty)
                    throw new InvalidDataException("Invalid campaign build.");
        }
    }

    public static int TrainingLimit(Job job) => Catalog.Skills.Where(s => s.School == job).Sum(s => s.Cost);

    public CampaignTrip Depart(Contract contract)
    {
        Validate();
        if (!Contracts.All.Contains(contract)) throw new ArgumentException("Unknown expedition.");
        return new(this, contract);
    }
}

// Only resolving a new wave awards progress. Scrubbing, replaying and returning
// to the map never modify the roster. Field edits remain local to the trip.
public sealed class CampaignTrip
{
    public Campaign Progress { get; private set; }
    public Contract Contract { get; }
    public ExpeditionRun Run { get; }
    public bool Unlocked { get; private set; }

    internal CampaignTrip(Campaign campaign, Contract contract)
    {
        Progress = campaign;
        Contract = contract;
        Run = new(contract.Route, campaign.Roster, 42);
    }

    public Recording Fight()
    {
        var battle = Run.Fight();
        var notes = Progress.Notes(Contract, Run.Index).Record(battle, Run.Party);
        Progress = Progress with { Journal = Progress.Journal.SetItem(Contract.Key(Run.Index), notes) };
        if (battle.Result != Outcome.CompanyWon) return battle;
        var roster = Progress.Roster;
        foreach (var r in roster.Members.Where(m => m.Position != null))
        {
            var job = r.Current.Primary;
            if (r.Points[job] < Campaign.TrainingLimit(job))
                roster = roster.Update(r with { Points = r.Points.SetItem(job, r.Points[job] + 1) });
        }
        Unlocked = Run.Stage == JourneyStage.Complete && Contract.Reward is Job reward && !Progress.Available(reward);
        Progress = Progress with
        {
            Roster = roster,
            Victories = Unlocked ? Progress.Victories.Add(Contract.Reward!.Value) : Progress.Victories
        };
        return battle;
    }
}
