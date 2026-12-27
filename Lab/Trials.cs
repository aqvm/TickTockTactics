using TickTockTactics;
using TickTockTactics.Workshop;
using static Teams;
using static TickTockTactics.Workshop.Job;
using static TickTockTactics.Condition;

internal static class Trials
{
    // Identical loadouts. Only the orders change. Always face the same 15 rivals.
    internal static IEnumerable<(string Name, Company Team, string Baseline)> Offense()
    {
        var kit = Kit(Knight, "recover", "focus", new("firebolt"), new("crosscut"), new("flare"));
        var area = kit.Orders[0];
        var blade = kit.Orders[1];
        var bolts = kit.Orders[2];
        (string name, Tactic[] plan)[] plans =
        [
            ("AlwaysArea", [area]), ("AlwaysBattery", [bolts]), ("BladeFirst", [blade, bolts]),
            ("Two", [area with { When = AreaCount, Threshold = 2 }, blade, bolts]),
            ("Three", [area with { When = AreaCount, Threshold = 3 }, blade, bolts]),
            ("Four", [area with { When = AreaCount, Threshold = 4 }, blade, bolts]),
            ("ThreeThenBattery", [area with { When = AreaCount, Threshold = 3 }, bolts])
        ];
        foreach (var (name, plan) in plans)
        {
            var b = kit with { Orders = [.. plan] };
            yield return (name, Party((0, b), (1, b), (2, b), (4, b)), "Cannons");
        }
    }

    internal static IEnumerable<(string Name, Company Team, string Baseline)> DuoOrders()
    {
        var kit = Kit(Knight, "recover", "focus", new("firebolt"), new("flare"));
        for (int i = 1; i <= 5; i++)
        {
            var b = kit with { Orders = i == 5 ? [kit.Orders[1]] :
                [kit.Orders[0] with { When = AreaCount, Threshold = i }, kit.Orders[1]] };
            yield return ($"Duo{i}", Party((1, Sword), (4, b)), "");
        }
    }

    // Find encounters where changing one recruit's priority beats either fixed attack.
    internal static IEnumerable<(string Name, Company Team, string Baseline)> Windows()
    {
        (string name, Build kit)[] partners =
            [.. Partners, ("Medic", Medic), ("Flag", Flag), ("Delay", Delay), ("Ward", Ward), ("Gun", Gun)];
        foreach (var (name, front) in partners)
        foreach (var (other, side) in partners)
        foreach (var school in new[] { Knight, Mage, Thief })
        foreach (int i in new[] { 1, 2, 3, 5 })
        {
            var b = Switcher(school, i);
            yield return ($"{name}-{other}-{school}-{i}", Party((1, front), (0, side), (4, b)), "");
        }
    }

    // Each challenger inherits the comparison team's opponent list.
    internal static IEnumerable<(string Name, Company Team, string Baseline)> Variants()
    {
        static Company Four(Build b) => Party((0, b), (1, b), (2, b), (4, b));
        static Company Wide(Build b) => Party((0, b), (2, b), (3, b), (5, b));
        static Build Spell(Job job, string? reaction, string support) =>
            Kit(job, reaction, support, new Tactic("firebolt"));
        yield return ("NoMercy", Four(Spell(Knight, null, "focus")), "Cannons");
        yield return ("NoFocus", Four(Spell(Knight, "recover", "")), "Cannons");
        yield return ("Bare", Four(Spell(Knight, null, "")), "Cannons");
        yield return ("MageGun", Four(Spell(Mage, "recover", "focus")), "Cannons");
        yield return ("Wide", Wide(Gun), "Volley");
        yield return ("Cover", Wide(Spell(Knight, "recover", "cover")), "Volley");
        yield return ("WideMage", Wide(Blast), "Volley");
        yield return ("WideGuild", Party((0, Tank), (3, Medic), (2, Knives), (5, Blast)), "Guild");
        yield return ("WideWatch", Wide(Delay), "Watch");
        yield return ("WideSword", Wide(Sword), "Rush");
        yield return ("ManyHands", Wide(Spell(Knight, "counter", "focus")), "Volley");
        yield return ("Fast", Wide(Spell(Knight, "recover", "standard")), "Volley");
        yield return ("Flank", Wide(Spell(Thief, "recover", "focus")), "Volley");
        var bail = Juggler with { Orders = [new("smoke", BelowPercent, Threshold: 50), Juggler.Orders[1]] };
        yield return ("Bail", Wide(bail), "Smoke");
        yield return ("OneSwap", OneSwap, "Smoke");
        yield return ("NoSwap", Wide(Juggler with { Orders = [Juggler.Orders[1]] }), "Smoke");
        yield return ("NoSnare", Wide(Juggler with { Reaction = null }), "Smoke");
        for (int i = 0; i < 6; i++)
            yield return ($"Drop{i + 1}", WithMedic(Clever with { Orders = Clever.Orders.RemoveAt(i) }), "Clever");
        yield return ("Three", WithMedic(Clever with { Orders = [Clever.Orders[1], Clever.Orders[4], Clever.Orders[5]] }), "Clever");
        yield return ("Plain", WithMedic(Kit(Cleric, "stop", "", new("purify"), new("mend", BelowPercent, Threshold: 75))), "Clever");
        yield return ("Healer", WithMedic(Kit(Cleric, "stop", "triage", new("purify"), new("mend", BelowPercent, Threshold: 75))), "Clever");
        yield return ("NoStop", WithMedic(Clever with { Reaction = null }), "Clever");
        yield return ("NoShare", Party((1, Tank), (4, Rebel with { Reaction = null }), (0, Patient), (3, Battery)), "Backfire");
        yield return ("NoLens", Party((0, Flag), (1, Flag), (2, Flag), (4, Gun with { Supports = [] })), "Council");

        yield return ("JustOnce", Party((0, Juggler), (2, Juggler), (3, Juggler with { Orders = [Juggler.Orders[1]] }), (5, Juggler with { Orders = [Juggler.Orders[1]] })), "Smoke");
        yield return ("CenterCover", Four(Spell(Knight, "recover", "cover")), "Volley");
        yield return ("NoFlag", Party((0, Flag with { Supports = [] }), (1, Flag with { Supports = [] }), (2, Flag with { Supports = [] }), (4, Gun)), "Council");
        yield return ("NoRally", Party((0, Flag with { Reaction = null }), (1, Flag with { Reaction = null }), (2, Flag with { Reaction = null }), (4, Gun)), "Council");
        yield return ("Flurry", Four(Kit(Chronomancer, "counter", "standard", new Tactic("flare", Target: Selector.LowestHealth))), "Watch");
        yield return ("Spread", Four(Kit(Chronomancer, "counter", "standard", new Tactic("firebolt"))), "Watch");
        static Company WithMedic(Build healer) => Party((1, Tank), (4, healer), (3, Tempo), (5, Battery));
    }
    internal static IEnumerable<(string Name, Company Team, string Baseline)> Pairs()
    {
        (string name, Build kit)[] builds =
        [
            ("Tank",Tank), ("Sword",Sword), ("Medic",Medic), ("Seer",Seer), ("Battery",Battery),
            ("Blast",Blast), ("Flag",Flag), ("Knives",Knives), ("Tempo",Tempo), ("Ward",Ward),
            ("Delay",Delay), ("Gun",Gun), ("Clock",Clock), ("Juggler",Juggler), ("Rebel",Rebel),
            ("Patient",Patient), ("Clever",Clever)
        ];
        foreach (var a in builds)
            foreach (var b in builds)
                yield return ($"{a.name}-{b.name}", Party((1, a.kit), (4, b.kit)), "");
    }

    private static readonly (string, Build)[] Partners =
        [("Sword", Sword), ("Tank", Tank), ("Blast", Blast), ("Battery", Battery), ("Knives", Knives), ("Clock", Clock)];

    internal static IEnumerable<(string Name, Company Team, string Baseline)> Sight()
    {
        foreach (var (name, front) in Partners)
            foreach (bool sight in new[] { false, true })
                foreach (int threshold in new[] { 30, 50, 70 })
                    foreach (var (action, job) in new[] { ("mend", Cleric), ("future", Chronomancer), ("sanctuary", Cleric) })
                    {
                        var rescuer = Reader(action, job, threshold, sight);
                        yield return ($"{name}-{action}-{threshold}-{sight}", Party((1, front), (4, rescuer)), "");
                    }
    }

    // Give each of six rules a chance to matter with fewer allies to cover a miss.
    internal static IEnumerable<(string Name, Company Team, string Baseline)> Orders(bool subsets = false)
    {
        var plan = Kit(Cleric, "stop", "sight",
            new("mend", BelowPercent, Threshold: 30),
            new("purify", PoisonStacks, Threshold: 4),
            new("sanctuary", LethalWithinSecond),
            new("mend", BelowPercent, Threshold: 50, Foresight: true),
            new("purify"),
            new("mend", BelowPercent, Threshold: 75));
        foreach (var (name, front) in Partners)
            for (int i = 0; i < (subsets ? 64 : 7); i++)
            {
                var healer = plan with
                {
                    Orders = [.. plan.Orders.Where((_, n) =>
                subsets ? (i & (1 << n)) != 0 : n + 1 != i)]
                };
                var label = subsets ? $"Mask{i}" : $"Drop{i}";
                yield return ($"{name}-{label}", Party((1, front), (4, healer)), "");
            }
    }

    internal static IEnumerable<(string Name, Company Team, string Baseline)> Slots()
    {
        var supports = Catalog.Skills.Where(s => s.Slot == Slot.Support).Select(s => s.Id).Prepend("");
        var reactions = Catalog.Skills.Where(s => s.Slot == Slot.Reaction).Select(s => s.Id).Prepend(null);
        foreach (var (name, front) in new[] { ("Sword", Sword), ("Battery", Battery), ("Delay", Delay) })
            foreach (var support in supports)
                foreach (var reaction in reactions)
                {
                    var actor = front with { Reaction = reaction, Supports = support == "" ? [] : [support] };
                    yield return ($"{name}/{support}/{reaction}", Party((1, actor), (4, Medic)), "");
                }
    }

    internal static IEnumerable<(string Name, Company Team, string Baseline)> Clocks()
    {
        var plan = Kit(Chronomancer, "stop", "sight",
            new("future", LethalWithinSecond),
            new("stitch", Preparing),
            new("echo", Unhastened, Threshold: 2),
            new("future", BelowPercent, Threshold: 45, Foresight: true),
            new("stitch"),
            new("echo", Unhastened, Threshold: 1));
        for (int i = 0; i < 64; i++)
        {
            var caster = plan with { Orders = [.. plan.Orders.Where((_, n) => (i & (1 << n)) != 0)] };
            yield return ($"Clockwork{i}", Party((1, Tank), (4, caster), (0, Sword), (2, Sword)), "Ward");
        }
    }

    internal static IEnumerable<(string Name, Company Team, string Baseline)> Positions()
    {
        for (int tank = 0; tank < 6; tank++)
            for (int rebel = 0; rebel < 6; rebel++)
                for (int patient = 0; patient < 6; patient++)
                    for (int battery = 0; battery < 6; battery++)
                    {
                        int[] cells = [tank, rebel, patient, battery];
                        if (cells.Distinct().Count() != 4) continue;
                        yield return ($"Backfire{string.Concat(cells)}",
                            Party((tank, Tank), (rebel, Rebel), (patient, Patient), (battery, Battery)), "");
                    }
    }

    // Cannons hits the busier square and breaks a tie to the left.
    // Give each outer column a role and exclude Knights from the answer.
    internal static IEnumerable<(string Name, Company Team, string Baseline)> Counters()
    {
        static Build Attack(Job job, string reaction, string support) =>
            Kit(job, reaction, support, new Tactic("firebolt"));
        (string label, Build build)[] roles =
        [
            ("Blast", Blast), ("Stop", Attack(Mage,"stop","focus")),
            ("Rally", Attack(Mage,"rally-to-me","focus")), ("Wall", Attack(Mage,"stop","cover")),
            ("Cover", CoverMage), ("Mercy", Attack(Mage,"recover","focus")),
            ("Foil", Attack(Mage,"interpose","focus")), ("Rebel", Attack(Thief,"counter","focus")),
            ("Rush", TimeThief), ("Cloak", Attack(Thief,"rally-to-me","cover")),
            ("Cleric", Attack(Cleric,"recover","cover")), ("Guard", Attack(Cleric,"stop","cover")),
            ("Chrono", Attack(Chronomancer,"stop","cover")), ("Delay", Delay),
            ("Standard", Flag), ("Boost", Runner)
        ];
        foreach (var a in roles)
            foreach (var b in roles)
                yield return ($"{a.label}+{b.label}", Party((0, a.build), (3, a.build), (2, b.build), (5, b.build)), "");
    }

    // A second pool removes both Knights and Aether Rupture, including on
    // support units. Keep the same outer columns and seeds.
    internal static IEnumerable<(string Name, Company Team, string Baseline)> Singles()
    {
        static Build Volley(Job job, string reaction, Selector target) =>
            Kit(job, reaction, "cover", new Tactic("flare", Target: target));
        static Build Cut(string reaction) =>
            Kit(Thief, reaction, "cover", new Tactic("cut", Target: Selector.LowestHealth));
        (string label, Build build)[] roles =
        [
            ("Fire", Battery), ("Ice", Volley(Mage, "stop", Selector.LowestHealth)),
            ("Snow", Volley(Mage, "stop", Selector.NextReady)),
            ("Mercy", Volley(Mage, "recover", Selector.LowestHealth)),
            ("Spirit", Volley(Mage, "rally-to-me", Selector.LowestHealth)),
            ("Delay", Volley(Chronomancer, "stop", Selector.NextReady)),
            ("Knives", Volley(Thief, "stop", Selector.LowestHealth)),
            ("Cross", Kit(Thief, "stop", "cover", new Tactic("crosscut"))),
            ("Bleed", Cut("counter")), ("Slice", Cut("stop")), ("Fury", Cut("rally-to-me")),
            ("Haste", Runner), ("Medic", Medic), ("Ward", Ward), ("Flag", Flag),
            ("Caltrops", Knives with { Supports = ["cover"] })
        ];
        foreach (var a in roles)
        foreach (var b in roles)
            yield return ($"{a.label}~{b.label}", Party((0, a.build), (3, a.build), (2, b.build), (5, b.build)), "");
    }
}
