using TickTockTactics;
using TickTockTactics.Workshop;
using static Teams;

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
    if (!probes.TryGetValue(name, out var stats)) return battle;
    return battle with
    {
        Units = [.. battle.Units.Select(u => u.Side == Side.Company
        ? u with { MaxHp = stats.Hp, Power = stats.Power } : u)]
    };
}

var pools = new Dictionary<string, Func<IEnumerable<(string Name, Company Team, string Baseline)>>>
{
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
    Console.Error.WriteLine($"Lab [{string.Join("|", pools.Keys)}] <sample count> or Lab trace <team> <opponent> <seed>");
    return 1;
}
IEnumerable<string> opponents = Enum.GetNames<Encounter>();
if (mode == "lesson") opponents = ["Sands"];
if (mode == "windows") opponents = ["Sands", "NinthBell"];
if (mode is "counters" or "singles") opponents = ["Cannons"];
if (mode is "offense" or "league" or "variants" or "clocks" or "probes") opponents = opponents.Concat(All.Keys);
Console.WriteLine("team,enemy,seed,result,ticks,survivors,hp,actions,forfeits,wards,interruptions,forecast,rule6");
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
            Console.WriteLine($"{pair.Name},{opponent},{seed},{r.Result},{last.Tick},{live.Length},{live.Sum(s => s.Hp)}," +
                $"{Count(EventKind.Chosen)},{Count(EventKind.Forfeit)},{Count(EventKind.Stitched)}," +
                $"{Count(EventKind.Unraveled)},{r.ForecastCount},{sixth}");
        }
});
return 0;
