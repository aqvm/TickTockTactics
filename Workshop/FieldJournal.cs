using System.Collections.Immutable;

namespace TickTockTactics.Workshop;

public sealed record Sighting(int Enemy, string Action);
public sealed record Deployment(int Id, Cell Cell, Build Kit);

public sealed record WaveNotes(int Attempts, int Wins, ImmutableArray<Sighting> Seen,
    ImmutableArray<Deployment> LastWin)
{
    public static WaveNotes Empty { get; } = new(0, 0, [], []);

    internal WaveNotes Record(Recording fight, Company party)
    {
        var enemies = fight.Input.Units.Where(u => u.Side == Side.Opposition).Select(u => u.Id).ToHashSet();
        var witnessed = fight.Events.Where(e => enemies.Contains(e.Actor) &&
            e.Kind is EventKind.Chosen or EventKind.Reaction or EventKind.FollowUp)
            .Select(e => new Sighting(e.Actor, e.Action));
        bool won = fight.Result == Outcome.CompanyWon;
        return new(Attempts + 1, Wins + (won ? 1 : 0),
            [.. Seen.Union(witnessed).OrderBy(s => s.Enemy).ThenBy(s => s.Action, StringComparer.Ordinal)],
            won ? [.. party.Members.Where(r => r.Position != null)
                .Select(r => new Deployment(r.Id, r.Position!.Value, r.Current))] : LastWin);
    }

    // Never equip an old skill or change a job. Check everyone before applying anything.
    public bool Fits(Company party)
    {
        if (LastWin.IsDefaultOrEmpty || LastWin.Length != party.Members.Count(m => m.Position != null))
            return false;
        foreach (var plan in LastWin)
        {
            var kit = party.Members.SingleOrDefault(m => m.Id == plan.Id && m.Position != null)?.Current;
            if (kit == null || kit.Primary != plan.Kit.Primary || kit.Secondary != plan.Kit.Secondary ||
                kit.Reaction != plan.Kit.Reaction || !kit.Supports.Order().SequenceEqual(plan.Kit.Supports.Order()) ||
                !kit.Slots.Order().SequenceEqual(plan.Kit.Slots.Order())) return false;
        }
        return true;
    }

    internal void Validate(Wave wave, Company roster)
    {
        if (Attempts < 1 || Wins < 0 || Wins > Attempts || Seen.IsDefault || LastWin.IsDefault ||
            Seen.Any(s => string.IsNullOrWhiteSpace(s.Action) || !wave.Enemies.Any(u => u.Id == s.Enemy)) ||
            (Wins == 0 ? LastWin.Length != 0 : LastWin.Length is < 2 or > 4) ||
            LastWin.DistinctBy(p => p.Id).Count() != LastWin.Length ||
            LastWin.DistinctBy(p => p.Cell).Count() != LastWin.Length)
            throw new InvalidDataException("Invalid field journal.");
        foreach (var plan in LastWin)
        {
            if (!roster.Members.Any(m => m.Id == plan.Id) || plan.Cell.Lane is < 0 or > 2 || !Enum.IsDefined(plan.Cell.Rank) ||
                plan.Kit.Slots.IsDefault || plan.Kit.Slots.Length != 4 || !plan.Kit.Slots.Contains(null) ||
                plan.Kit.Supports.IsDefault || plan.Kit.Supports.Length > plan.Kit.SupportLimit ||
                plan.Kit.Supports.Any(id => Catalog.Skill(id).Slot != Slot.Support) ||
                plan.Kit.Reaction is string reaction && Catalog.Skill(reaction).Slot != Slot.Reaction ||
                plan.Kit.Slots.OfType<string>().Any(id => Catalog.Skill(id).Slot != Slot.Active))
                throw new InvalidDataException("Invalid saved formation.");
        }
    }
}
