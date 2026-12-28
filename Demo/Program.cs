using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using TickTockTactics;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
var runs = new[] { Simulation.Run(BellTolls.Create(false)), Simulation.Run(BellTolls.Create(true)) };

if (args is ["--json"])
{
    Console.WriteLine(JsonSerializer.Serialize(runs, new JsonSerializerOptions
    {
        Converters = { new JsonStringEnumConverter() }
    }));
    return;
}

Console.WriteLine("THE BELL TOLLS   /   20 ticks per second   /   seed " + runs[0].Input.Seed);
foreach (var run in runs)
{
    var names = run.Input.Units.ToDictionary(u => u.Id, u => u.Name);
    Console.WriteLine(run == runs[0] ? "\n01   Reactive   /   Mend below 50%" :
        "\n02   Prescience   /   Mend on predicted death, then below 50%");
    Console.WriteLine("Tick   Time    Actor        Rule   Action");
    foreach (var e in run.Events)
    {
        if (!args.Contains("--all") && e.Kind == EventKind.Skipped)
            continue;

        string target = e.Target is int id ? " -> " + names[id] : "";
        string label = e.Action + target;
        string detail = e.Kind switch
        {
            EventKind.Chosen => $"#{e.Sequence}  {label}   {e.Reason}",
            EventKind.Reaction => $"{label}   {e.Reason}",
            EventKind.Forfeit => $"Turn forfeited. {e.Reason}",
            EventKind.Cancelled => $"{label} fizzles. {e.Reason}",
            EventKind.Skipped => $"Skip {label}. {e.Reason}",
            EventKind.Death => $"{names[e.Target!.Value]} dies",
            _ => $"{label}   {e.Kind} {e.Amount}   {e.Before} -> {e.After} HP"
        };
        Console.WriteLine($"{e.Tick,4}   {(decimal)e.Tick / Battle.TicksPerSecond,4:F2}s   {names[e.Actor],-12} #{e.Rule,-4}  {detail}");
        if (e.Forecast is { } p)
            Console.WriteLine($"               Forecast     {names[p.Source]} kills {names[p.Victim]} with {p.Cause} at tick {p.Tick}");
    }
}

int KnightHp(Recording run, int tick) => run.Frames[tick].Units.Single(u => u.Id == BellTolls.Knight).Hp;
Console.WriteLine("\nKNIGHT HP        Reactive     Prescience");
foreach (int tick in new[] { 0, 20, 25, 40, 50, 60 })
    Console.WriteLine($"Tick {tick,2}          {KnightHp(runs[0], tick),8}    {KnightHp(runs[1], tick),10}");
Console.WriteLine("\nObservation ends at 3.00s. Survival is the objective of this exercise.");
