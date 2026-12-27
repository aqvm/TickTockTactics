using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace TickTockTactics.Workshop;

public sealed record Aptitude(int Hp, int Speed, string Trait)
{
    [JsonIgnore] public int Cost => Hp + 2 * Speed + Catalog.Trait(Trait).Cost;

    // Lab sampler only. Campaign recruitment and final costs come later.
    public static Aptitude Sample(Random random)
    {
        var trait = Catalog.Traits[random.Next(Catalog.Traits.Length)];
        var legal = (from hp in Enumerable.Range(-10, 21)
                     from speed in Enumerable.Range(-5, 11)
                     where hp + 2 * speed + trait.Cost == 0
                     select new Aptitude(hp, speed, trait.Id)).ToArray();
        return legal[random.Next(legal.Length)];
    }
}

public sealed record Tactic(string Action, Condition When = Condition.Always,
    Selector Target = Selector.Default, int Threshold = 50, bool Foresight = false);

public sealed record Build(Job Primary, Job? Secondary, ImmutableArray<string> Actives,
    string? Reaction, ImmutableArray<string> Supports, ImmutableArray<Tactic> Orders)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public ImmutableArray<string?> Slots { get; init; }

    // Keep equipped skills in their existing positions. Fill vacancies in equip order.
    public Build Rotate()
    {
        var slots = Slots.IsDefault ? new string?[4] : Slots.ToArray();
        for (int i = 0; i < slots.Length; i++)
            if (slots[i] is string id && !Actives.Contains(id)) slots[i] = null;
        foreach (var id in Actives)
            if (!slots.Contains(id)) slots[Array.IndexOf(slots, null)] = id;
        return this with { Slots = [.. slots], Orders = [] };
    }

    public Build Swap(int from, int to)
    {
        var b = Rotate();
        return b with { Slots = b.Slots.SetItem(from, b.Slots[to]).SetItem(to, b.Slots[from]) };
    }

    [JsonIgnore] public bool IsHerald => Primary == Job.Herald;
    [JsonIgnore] public int SupportLimit => IsHerald ? 3 : 1;
    public static Build Start(Job job) => job == Job.Herald
        ? new(job, null, [], null, [Catalog.Starter(job).Id], [])
        : new(job, null, [Catalog.Starter(job).Id], null, [], []);
    public string? EquipIssue(Skill skill)
    {
        if (IsHerald && skill.Slot == Slot.Active) return "Heralds plant the flag automatically.";
        if (IsHerald && skill.Slot == Slot.Support && Supports.Length >= SupportLimit && !Supports.Contains(skill.Id))
            return "Remove a support before adding another.";
        if (skill.Slot == Slot.Active && skill.School != Primary && skill.School != Secondary)
            return $"Assign {skill.School} as a primary or secondary job first.";
        return skill.CompatibilityIssue(Catalog.Profile(Primary));
    }

    public bool Allows(Skill skill) => EquipIssue(skill) == null;

    public Build Equip(Job job, Job? other)
    {
        if (job == Job.Herald)
        {
            var supports = !IsHerald && !Supports.Contains("standard") ? Supports.Insert(0, "standard") : Supports;
            return this with { Primary = job, Secondary = null, Actives = [], Orders = [], Supports = supports };
        }
        var next = this with { Primary = job, Secondary = job == other || other == Job.Herald ? null : other,
            Supports = [.. Supports.Take(1)] };
        var kept = Actives.Where(id => next.Allows(Catalog.Skill(id))).ToList();
        if ((Slots.IsDefault || job != Primary && kept.Count < 3) && !kept.Any(id => Catalog.Skill(id).School == job)) kept.Insert(0, Catalog.Starter(job).Id);
        return next with { Actives = [.. kept.Take(3)] };
    }

    public Build Toggle(Skill s)
    {
        if (!Actives.Contains(s.Id) && EquipIssue(s) is string issue) throw new InvalidOperationException(issue);
        return s.Slot switch
        {
            Slot.Reaction => this with { Reaction = Reaction == s.Id ? null : s.Id },
            Slot.Support => this with { Supports = Supports.Contains(s.Id) ? Supports.Remove(s.Id) :
                IsHerald ? Supports.Add(s.Id) : [s.Id] },
            _ => this with { Actives = Actives.Contains(s.Id) ? Actives.Remove(s.Id) : Actives.Add(s.Id) }
        };
    }
}

public sealed record Recruit(int Id, string Name, Aptitude Aptitude, ImmutableDictionary<Job, int> Points,
    ImmutableArray<string> Learned, Build Current, ImmutableDictionary<string, Build> Presets, Cell? Position)
{
    public bool Knows(Skill skill) => skill.Cost == 0 || Learned.Contains(skill.Id);
    public int Remaining(Job job) => Points[job] - Learned.Select(Catalog.Skill)
        .Where(s => s.School == job).Sum(s => s.Cost);

    public Recruit Train(Skill skill)
    {
        if (skill.Cost == 0) return this;
        if (Knows(skill)) return this with { Learned = Learned.Remove(skill.Id) };
        if (Remaining(skill.School) < skill.Cost) throw new InvalidOperationException("Insufficient job points.");
        return this with { Learned = Learned.Add(skill.Id) };
    }

    public Recruit Save(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Give the build a name.");
        return this with { Presets = Presets.SetItem(name.Trim(), Current) };
    }

    public IEnumerable<string> Issues()
    {
        var b = Current;
        if (b.IsHerald && (b.Secondary != null || !b.Actives.IsEmpty || !b.Orders.IsEmpty))
            yield return "Heralds have no secondary job, active slots or orders.";
        if (b.Secondary == Job.Herald) yield return "Herald teaches portable supports and a reaction. Choose another secondary.";
        if (b.Supports.Length > b.SupportLimit || b.Supports.Distinct().Count() != b.Supports.Length)
            yield return $"Equip up to {b.SupportLimit} distinct supports.";
        if (b.Secondary == b.Primary) yield return "Choose two different jobs.";
        if (b.Actives.Length > 3 || b.Actives.Distinct().Count() != b.Actives.Length)
            yield return "Equip up to three distinct actives.";
        if (!b.Slots.IsDefault && (b.Slots.Length != 4 || !b.Slots.Contains(null) || !b.Slots.OfType<string>().Order().SequenceEqual(b.Actives.Order())))
            yield return "Rotation and equipped abilities must agree.";
        if (b.Slots.IsDefault && !b.IsHerald && !b.Actives.Any(id => Catalog.Skill(id).School == b.Primary))
            yield return $"Equip a {b.Primary} active.";
        foreach (var s in b.Actives.Select(Catalog.Skill))
        {
            if (s.Slot != Slot.Active) yield return $"{s.Label} needs a different slot.";
            else if (b.EquipIssue(s) is string issue) yield return issue;
        }
        foreach (var id in b.Actives.Concat(b.Supports).Append(b.Reaction).OfType<string>())
            if (!Knows(Catalog.Skill(id))) yield return $"Relearn or remove {Catalog.Skill(id).Label}.";
        if (b.Supports.Any(id => Catalog.Skill(id).Slot != Slot.Support) ||
            b.Reaction != null && Catalog.Skill(b.Reaction).Slot != Slot.Reaction)
            yield return "Check reaction and support slots.";
        if (b.Orders.Length > 6) yield return "Remove excess orders.";
        foreach (var t in b.Orders)
        {
            if (!b.Actives.Contains(t.Action)) yield return $"Equip {Catalog.Skill(t.Action).Label} or change its order.";
            var action = Catalog.Skill(t.Action).Action;
            if (t.Target == Selector.Self && action?.Target != Target.Ally)
                yield return "Self requires an allied target.";
            if (t.When == Condition.Backstab && b.Primary != Job.Thief)
                yield return "Backstab requires Thief as primary. Change your order or job.";
            if ((t.Foresight || t.When == Condition.LethalWithinSecond) &&
                !b.Supports.Any(id => Catalog.Skill(id).Support?.Forecast == true))
                yield return "Equip Prescience or change the prediction rule.";
            if (t.When == Condition.AreaCount && action?.Target != Target.Square) yield return "Choose an area for this order.";
            if (t.Target is Selector.Fewest or Selector.Left or Selector.Right && action?.Target != Target.Square)
                yield return "Choose an area target.";
            int limit = t.When switch { Condition.AreaCount => 4, Condition.Unhastened => 3, Condition.FeedbackAtLeast => 1000, _ => 100 };
            if (t.Threshold < 1 || t.Threshold > limit) yield return $"Use a threshold between 1 and {limit}.";
        }
    }

    public (int Hp, int Speed, int Power, int Opening, bool Forecast, int Armor, bool Steel, bool Benediction, bool Triage, StandardSupport Standard) Stats()
    {
        var job = Catalog.Profile(Current.Primary);
        var trait = Catalog.Trait(Aptitude.Trait).Bonus;
        var supports = Current.Supports.Select(id => Catalog.Skill(id).Support!).ToArray();
        static int Scale(int value, int percent) => (value * (100 + percent) + 50) / 100;
        Modifier[] bonuses = [trait, job.Innate, .. supports];
        return (Scale(job.Health, Aptitude.Hp) + bonuses.Sum(m => m.Health),
            Scale(job.Speed, Aptitude.Speed) + bonuses.Sum(m => m.Speed), job.Power,
            bonuses.Sum(m => m.Opening), bonuses.Any(m => m.Forecast), job.Innate.Armor, supports.Any(m => m.Steel),
            job.Innate.Benediction, supports.Any(m => m.Triage),
            supports.Aggregate(StandardSupport.None, (set, m) => set | m.Standard));
    }

    public Unit Deploy()
    {
        if (Issues().FirstOrDefault() is string issue) throw new InvalidOperationException(issue);
        var stats = Stats();
        var profile = Catalog.Profile(Current.Primary);
        return new(Id, Name, Side.Company, Position ?? throw new InvalidOperationException("On bench."),
            stats.Hp, stats.Speed, profile.Basic,
            [.. Current.Orders.Select(t => new Order(Catalog.Skill(t.Action).Resolve(profile), t.When, t.Threshold, t.Target, t.Foresight))],
            stats.Forecast, stats.Opening, Current.Reaction == null ? null : Catalog.Skill(Current.Reaction).Reaction,
            stats.Armor, stats.Steel, stats.Benediction, stats.Triage, stats.Standard, profile.Alternate, profile.Innate.Backstab,
            Current.Supports.Any(id => Catalog.Skill(id).Support!.Hooded), stats.Power, profile.Innate.Mastery,
            Current.Supports.Any(id => Catalog.Skill(id).Support!.Focus), profile.Innate.Temporal)
        {
            Rotating = !Current.Slots.IsDefault && !Current.IsHerald,
            Priority = Current.Primary switch
            {
                Job.Knight => ForecastPriority.Protection,
                Job.Cleric => ForecastPriority.Recovery,
                Job.Thief => ForecastPriority.Execution,
                Job.Chronomancer => ForecastPriority.Delay,
                _ => ForecastPriority.Damage
            },
            Loadout = [.. Current.Rotate().Slots.Select(id => id == null ? null : Catalog.Skill(id).Resolve(profile))]
        };
    }
}

public enum Encounter { Bell, Grotto, Barrage, Sands, NinthBell }

public sealed record Company(ImmutableArray<Recruit> Members)
{
    public static Company Start()
    {
        static Recruit New(int id, string name, Job job, Cell? cell) =>
            new(id, name, new(0, 0, "plain"), Enum.GetValues<Job>().ToImmutableDictionary(j => j, _ => 4),
                [], Build.Start(job), ImmutableDictionary<string, Build>.Empty, cell);
        return new([
            New(1, "Mathilde", Job.Knight, new(1, Rank.Front)),
            New(2, "Benedict", Job.Cleric, new(1, Rank.Back)) with
                { Current = Build.Start(Job.Cleric) with { Orders = [new("mend", Condition.BelowPercent)] } },
            New(5, "Agnes", Job.Herald, null),
            New(6, "Oswin", Job.Mage, null)
        ]);
    }

    public Company Rotate() => new([.. Members.Select(r => r with
    {
        Current = r.Current.Rotate(),
        Presets = r.Presets.ToImmutableDictionary(p => p.Key, p => p.Value.Rotate())
    })]);

    public Company Update(Recruit r) => this with { Members = Members.SetItem(
        Members.IndexOf(Members.Single(m => m.Id == r.Id)), r) };

    public Company Place(int id, Cell? cell)
    {
        var member = Members.Single(m => m.Id == id);
        var occupant = cell == null ? null : Members.SingleOrDefault(m => m.Position == cell);
        var next = occupant == null ? this : Update(occupant with { Position = member.Position });
        return next.Update(member with { Position = cell });
    }

    public Battle Against(IEnumerable<Unit> opponents, uint seed = 42)
    {
        var team = Members.Where(m => m.Position != null).ToArray();
        if (team.Length is < 2 or > 4) throw new InvalidOperationException("Deploy two to four recruits.");
        foreach (var m in team)
            if (m.Issues().FirstOrDefault() is string issue) throw new InvalidOperationException($"{m.Name} / {issue}");
        return new([.. team.Select(m => m.Deploy()), .. opponents], seed);
    }

    public Battle Battle(Encounter encounter = Encounter.Bell) => Against(encounter switch
        {
            Encounter.NinthBell => NinthBell.Opponents,
            Encounter.Sands => ShiftingSands.Opponents,
            Encounter.Grotto => FungalGrotto.Opponents,
            Encounter.Barrage => Barrage.Opponents,
            Encounter.Bell => BellTolls.Create(false).Units.Where(u => u.Side == Side.Opposition),
            _ => throw new ArgumentOutOfRangeException(nameof(encounter))
        });
}
