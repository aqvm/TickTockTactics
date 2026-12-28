using TickTockTactics;
using TickTockTactics.Workshop;
using static TickTockTactics.Workshop.Job;
using static TickTockTactics.Condition;
using static TickTockTactics.Selector;

// All templates use real recruits with neutral aptitudes and normal training
// budgets. Cells 0..2 are front, 3..5 are back. No custom combat units.
internal static class Teams
{
    internal static Build Kit(Job job, string? reaction, string supports, params Tactic[] orders)
    {
        var actions = orders.Select(t => t.Action).Distinct().ToList();
        var schools = actions.Select(a => Catalog.Skill(a).School).Distinct().ToList();
        if (job != Herald && !schools.Contains(job)) actions.Add(Catalog.Starter(job).Id);
        var secondary = schools.Where(j => j != job).Cast<Job?>().SingleOrDefault();
        return new(job, secondary, [.. actions], reaction,
            [.. supports.Split(' ', StringSplitOptions.RemoveEmptyEntries)], [.. orders]);
    }

    internal static Company Party(params (int cell, Build build)[] picks)
    {
        var team = Company.Start();
        for (int i = 0; i < 4; i++)
        {
            var r = team.Members[i] with { Position = null };
            if (i < picks.Length)
            {
                var (cell, b) = picks[i];
                foreach (var id in b.Actives.Concat(b.Supports).Append(b.Reaction).OfType<string>().Distinct())
                    r = r.Train(Catalog.Skill(id));
                r = r with { Position = new(cell % 3, (Rank)(cell / 3)), Current = b };
                _ = r.Deploy();
            }
            team = team.Update(r);
        }
        return team;
    }

    internal static readonly Build Tank = Kit(Knight, "interpose", "fort",
        new("formation", Unprotected), new("crosscut"));
    internal static readonly Build Sword = Kit(Knight, "counter", "fort", new Tactic("crosscut"));
    internal static readonly Build Medic = Kit(Cleric, "recover", "triage",
        new("purify"), new("mend", BelowPercent, Threshold: 70));
    internal static readonly Build Seer = Kit(Cleric, "stop", "sight",
        new("sanctuary", LethalWithinSecond), new("mend", BelowPercent, Threshold: 40, Foresight: true),
        new("purify"), new("mend", BelowPercent, Threshold: 65));
    internal static readonly Build Battery = Kit(Mage, "counter", "cover", new Tactic("flare", Target: LowestHealth));
    internal static readonly Build Blast = Kit(Mage, "counter", "focus",
        new("firebolt", AreaCount, Threshold: 2), new("flare", Target: LowestHealth));
    internal static readonly Build Flag = Kit(Herald, "rally-to-me", "standard lead cover");
    internal static readonly Build Knives = Kit(Thief, "counter", "hood",
        new("caltrops", NotSlowed), new("cut", Target: LowestHealth));
    internal static readonly Build Tempo = Kit(Chronomancer, "stop", "standard",
        new("echo", Unhastened, Threshold: 2), new("flare", Target: NextReady));
    internal static readonly Build Ward = Kit(Chronomancer, "stop", "cover",
        new("stitch"), new("echo", Unhastened, Threshold: 1));
    internal static Company Opening => Party(
        (1, Kit(Knight, "interpose", "fort", new("formation"), new("slam"), new("crosscut"))),
        (3, Seer), (4, Kit(Chronomancer, "stop", "cover", new("echo"), new("stitch"))),
        (5, Kit(Mage, "counter", "focus", new("firebolt"), new("flare"), new("feedback"))));

    internal static readonly Build Delay = Kit(Chronomancer, "counter", "standard", new Tactic("flare", Target: NextReady));
    internal static readonly Build Gun = Kit(Knight, "recover", "focus", new Tactic("firebolt"));
    internal static readonly Build Clock = Kit(Knight, "recover", "standard",
        new("echo", Unhastened, Threshold: 2), new("crosscut"));
    internal static readonly Build Juggler = Kit(Thief, "snare", "hood",
        new("smoke"), new("cut", Target: LowestHealth));
    internal static readonly Build Rebel = Kit(Chronomancer, "interpose", "fort",
        new("future"), new("stitch"));
    internal static readonly Build Patient = Kit(Mage, "interpose", "focus",
        new("firebolt", FeedbackAtLeast, Threshold: 50), new("feedback"));
    internal static readonly Build Clever = Kit(Cleric, "stop", "sight",
        new("mend", BelowPercent, Threshold: 30), new("sanctuary", LethalWithinSecond),
        new("purify", PoisonStacks, Threshold: 3), new("mend", BelowPercent, Threshold: 45, Foresight: true),
        new("purify"), new("mend", BelowPercent, Threshold: 75));

    internal static readonly Dictionary<string, Company> All = new()
    {
        ["Guild"] = Party((1, Tank), (4, Medic), (0, Knives), (5, Blast)),
        ["Battery"] = Party((1, Tank), (4, Medic), (0, Battery), (5, Battery)),
        ["Citadel"] = Party((1, Tank), (4, Seer), (3, Ward), (5, Blast)),
        ["Volley"] = Party((0, Blast), (1, Blast), (2, Blast), (4, Blast)),
        ["Cannons"] = Party((0, Gun), (1, Gun), (2, Gun), (4, Gun)),
        ["Watch"] = Party((0, Delay), (1, Delay), (2, Delay), (4, Delay)),
        ["Relay"] = Party((0, Clock), (1, Clock), (2, Clock), (4, Tempo)),
        ["Knives"] = Party((0, Knives), (1, Knives), (2, Knives), (4, Knives)),
        ["Parade"] = Party((1, Sword), (0, Flag), (2, Flag), (4, Flag)),
        ["Choir"] = Party((1, Medic), (0, Medic), (2, Medic), (4, Medic)),
        ["Smoke"] = Party((0, Juggler), (2, Juggler), (3, Juggler), (5, Juggler)),
        ["Backfire"] = Party((1, Tank), (4, Rebel), (0, Patient), (3, Battery)),
        ["Ward"] = Party((1, Tank), (4, Ward), (0, Sword), (2, Sword)),
        ["Clever"] = Party((1, Tank), (4, Clever), (3, Tempo), (5, Battery)),
        ["Rush"] = Party((0, Sword), (1, Sword), (2, Sword), (4, Flag)),
        ["Council"] = Party((0, Flag), (1, Flag), (2, Flag), (4, Gun))
    };

    // Keep the teaching puzzle independent from the Ward league benchmark.
    internal static Company Timing => Party((1, Tank), (4, Ward), (0, Sword),
        (2, Sword with { Reaction = "recover" }));

    internal static readonly Company OneSwap = Party((0, Juggler), (2, Juggler), (3, Knives), (5, Knives));
    internal static Build Reader(string action, Job job, int threshold, bool sight) =>
        Kit(job, "stop", "sight", new Tactic(action, BelowPercent, Threshold: threshold, Foresight: sight));
    internal static readonly Company EarlyWard = Party((1, Tank), (4, Reader("sanctuary", Cleric, 50, true)));
    internal static readonly Company EarlyMend = Party((1, Clock), (4, Reader("mend", Cleric, 50, true)));
    internal static Build Switcher(Job school, int threshold)
    {
        var kit = Kit(school, "recover", "focus", new("firebolt"), new("flare", Target: LowestHealth));
        return kit with { Orders = threshold == 5 ? [kit.Orders[1]] :
            [kit.Orders[0] with { When = AreaCount, Threshold = threshold }, kit.Orders[1]] };
    }

    internal static readonly Company Breakpoint = Party((1, Battery), (0, Flag), (4, Switcher(Mage, 2)));
    internal static readonly Company Duo = Party((1, Sword), (4, Gun));

    internal static readonly Build TimeThief = Kit(Thief, "stop", "focus", new Tactic("firebolt"));
    internal static readonly Build Runner = Kit(Thief, "stop", "cover", new Tactic("echo"));
    internal static readonly Build CoverMage = Kit(Mage, "counter", "cover", new Tactic("firebolt"));
    internal static readonly Company TimeThieves = Party((0, TimeThief), (3, TimeThief), (2, TimeThief), (5, TimeThief));
    internal static readonly Company RelayRace = Party((0, CoverMage), (3, CoverMage), (2, Runner), (5, Runner));

    internal static Battle Duel(Company home, string opponent, uint seed = 42)
    {
        string[] names = ["Sabine", "Guy", "Eleanor", "Hugh"];
        var visitors = All[opponent].Members.Where(r => r.Position != null)
            .Select((r, i) => r.Deploy() with { Side = Side.Opposition, Id = r.Id + 10, Name = names[i] });
        return home.Against(visitors, seed);
    }
}
