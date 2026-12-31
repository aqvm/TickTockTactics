using TickTockTactics;
using TickTockTactics.Workshop;
using static Teams;

if (args is ["expeditions"])
{
    ExpeditionStudy.Run();
    return 0;
}

if (args is [var study, var start, var count] && study is "battery" or "opportunist" &&
    uint.TryParse(start, out var firstSeed) && int.TryParse(count, out var samplesPerRival) &&
    samplesPerRival > 0 && (long)firstSeed + samplesPerRival - 1 <= uint.MaxValue)
{
    if (study == "battery") BatteryStudy.Run(firstSeed, samplesPerRival);
    else BatteryStudy.OtherTeams(firstSeed, samplesPerRival);
    return 0;
}

bool rotating = args.FirstOrDefault() == "--rotations";
if (rotating) args = args[1..];
if (!rotating && args.FirstOrDefault() is "beats" or "timing")
{
    Console.Error.WriteLine("Use --rotations with beats or timing and a sample count.");
    return 1;
}

static Battle Match(Company home, string opponent, uint seed)
{
    if (Enum.TryParse<Encounter>(opponent, out var encounter)) return home.Battle(encounter) with { Seed = seed };
    return Duel(home, opponent, seed);
}

// Counterfactual probes only. Never feed these altered stat lines back into play.
var probes = new Dictionary<string, (int Hp, int Power)>
{
    ["Power180"] = (1500, 180),
    ["Power160"] = (1500, 160),
    ["Power140"] = (1500, 140),
    ["Power120"] = (1500, 120),
    ["Health800"] = (800, 200),
    ["Both"] = (800, 160)
};

Battle Trial(string name, Company home, string opponent, uint seed)
{
    var battle = Match(home, opponent, seed);
    if (rotating) battle = battle.WithRotations();
    if (!probes.TryGetValue(name, out var stats)) return battle;
    return battle with
    {
        Units = [.. battle.Units.Select(u => u.Side == Side.Company
        ? u with { MaxHp = stats.Hp, Power = stats.Power } : u)]
    };
}

static IEnumerable<(string, Company, string)> Beats()
{
    foreach (var name in new[] { "Opening", "Guild", "Ward", "Volley", "Citadel" })
    {
        var team = (name == "Opening" ? Opening : All[name]).Rotate();
        foreach (var r in team.Members.Where(r => r.Current.Actives.Length >= 2))
        {
            HashSet<string> seen = [];
            foreach (int a in Enumerable.Range(0, 4))
            foreach (int b in Enumerable.Range(0, 4))
            foreach (int c in Enumerable.Range(0, 4))
            {
                if (a == b || a == c || b == c) continue;
                int[] order = [a, b, c, 6 - a - b - c];
                var kit = r.Current with { Slots = [.. order.Select(i => r.Current.Slots[i])] };
                if (seen.Add(string.Join("/", kit.Slots)))
                    yield return ($"{name}-{r.Id}-{string.Concat(order.Select(i => i+1))}", team.Update(r with { Current = kit }), name);
            }
        }
    }
}

static IEnumerable<(string, Company, string)> TimingOrders()
{
    var team = Timing.Rotate();
    var caster = team.Members[1];
    var late = caster.Current.Swap(0, 1).Swap(1, 3);
    yield return ("Late", team.Update(caster with { Current = late }), "");
    yield return ("Early", team.Update(caster with { Current = late.Swap(0, 3) }), "");
}

var pools = new Dictionary<string, Func<IEnumerable<(string Name, Company Team, string Baseline)>>>
{
    ["beats"] = Beats,
    ["timing"] = TimingOrders,
    ["league"] = () => All.Select(k => (k.Key, k.Value, k.Key)),
    ["probes"] = () => probes.Keys.Select(name => (name, All["Cannons"], "Cannons")),
    ["duoorders"] = Trials.DuoOrders,
    ["lesson"] = () => Trials.Windows().Where(t => t.Name.StartsWith("Battery-Flag-Mage-", StringComparison.Ordinal)),
    ["windows"] = Trials.Windows,
    ["offense"] = Trials.Offense,
    ["variants"] = Trials.Variants,
    ["slots"] = Trials.Slots,
    ["subsets"] = () => Trials.Orders(true),
    ["orders"] = () => Trials.Orders(),
    ["sight"] = Trials.Sight,
    ["pairs"] = Trials.Pairs,
    ["positions"] = Trials.Positions,
    ["counters"] = Trials.Counters,
    ["singles"] = Trials.Singles,
    ["clocks"] = Trials.Clocks
};

if (args is ["trace", var roster, var enemy, var input] && uint.TryParse(input, out var traceSeed))
{
    var team = pools.Values.SelectMany(make => make()).FirstOrDefault(v => v.Name == roster).Team;
    if (team == null || !(All.ContainsKey(enemy) || Enum.GetNames<Encounter>().Contains(enemy)))
    {
        Console.Error.WriteLine("Unknown team or opponent.");
        return 1;
    }
    var run = Simulation.Run(Trial(roster, team, enemy, traceSeed));
    foreach (var e in run.Events.Where(e => e.Kind != EventKind.Skipped))
        Console.WriteLine($"{e.Tick,4}  {e.Actor,2} {e.Kind,-14} {e.Action,-20} → {e.Target,2} {e.Amount,4} {e.After,4} {e.Reason} {e.Forecast}");
    Console.WriteLine(run.Result);
    return 0;
}

string mode = args.Length == 2 ? args[0] : "league";
int samples = 4;
if (args.Length > 2 || !pools.TryGetValue(mode, out var cases) ||
    args.Length > 0 && (!int.TryParse(args[^1], out samples) || samples <= 0))
{
    Console.Error.WriteLine("Lab battery|opportunist <first seed> <sample count>");
    Console.Error.WriteLine($"Lab [--rotations] [{string.Join("|", pools.Keys)}] <sample count> or Lab trace <team> <opponent> <seed>");
    return 1;
}
IEnumerable<string> opponents = Enum.GetNames<Encounter>();
if (mode == "timing") opponents = ["Cannons"];
if (mode == "beats") opponents = ["Sands", "NinthBell", "Battery", "Cannons"];
if (mode == "lesson") opponents = ["Sands"];
if (mode == "windows") opponents = ["Sands", "NinthBell"];
if (mode is "counters" or "singles") opponents = ["Cannons"];
if (mode is "offense" or "league" or "variants" or "clocks" or "probes") opponents = opponents.Concat(All.Keys);
Console.WriteLine("team,enemy,seed,result,ticks,survivors,hp,actions,forfeits,wards,interruptions,forecast,rule6,basics,misses,reactions");
Parallel.ForEach(cases(), new ParallelOptions { MaxDegreeOfParallelism = 4 }, pair =>
{
    foreach (var opponent in opponents.Where(n => n != pair.Baseline))
        for (uint i = 0; i < samples; i++)
        {
            uint seed = 42 + i;
            var r = Simulation.Run(Trial(pair.Name, pair.Team, opponent, seed));
            var last = r.Frames[^1];
            var home = r.Input.Units.Where(u => u.Side == Side.Company).Select(u => u.Id).ToHashSet();
            var live = last.Units.Where(s => home.Contains(s.Id) && s.Hp > 0).ToArray();
            int Count(EventKind kind) => r.Events.Count(e => e.Kind == kind && home.Contains(e.Actor));
            int sixth = r.Events.Count(e => e.Kind == EventKind.Chosen && e.Rule == 6 && home.Contains(e.Actor));
            var mine = r.Events.Where(e => home.Contains(e.Actor)).ToArray();
            int basics = mine.Count(e => e.Kind == EventKind.Chosen && e.Rule == 0 &&
                !r.Input.Units.Single(u => u.Id == e.Actor).StandardBearer && (e.Slot != 0 || !rotating));
            int misses = mine.Count(e => e.Kind == EventKind.Chosen && e.Rule == 0 && e.Slot > 0 &&
                e.Scheduled != r.Input.Units.Single(u => u.Id == e.Actor).Basic.Name);
            int reactions = mine.Count(e => e.Kind is EventKind.Reaction or EventKind.Rally);
            Console.WriteLine($"{pair.Name},{opponent},{seed},{r.Result},{last.Tick},{live.Length},{live.Sum(s => s.Hp)}," +
                $"{Count(EventKind.Chosen)},{Count(EventKind.Forfeit)},{Count(EventKind.Stitched)}," +
                $"{Count(EventKind.Unraveled)},{r.ForecastCount},{sixth},{basics},{misses},{reactions}");
        }
});
return 0;
