using TickTockTactics;
using TickTockTactics.Workshop;

internal static class ExpeditionStudy
{
    // Hold recruit identities and formation constant. Vary only starting jobs,
    // using their free starter skills. No spending or replanning during a run.
    private static IEnumerable<Company> Lineups(Campaign fresh, Company roster, int index = 0)
    {
        if (index == roster.Members.Length)
        {
            yield return roster;
            yield break;
        }
        var recruit = roster.Members[index];
        if (recruit.Position == null)
        {
            foreach (var team in Lineups(fresh, roster, index+1)) yield return team;
            yield break;
        }
        foreach (var job in Enum.GetValues<Job>().Where(fresh.Available))
        {
            var next = roster.Update(recruit with { Current = Build.Start(job).Rotate() });
            foreach (var team in Lineups(fresh, next, index+1)) yield return team;
        }
    }

    public static void Run()
    {
        var fresh = Campaign.Start();
        var teams = Lineups(fresh, fresh.Roster).ToArray();
        foreach (var contract in Contracts.All)
        {
            var losses = new int[contract.Route.Waves.Length];
            int timeouts = 0;
            List<double> durations = [];
            foreach (var roster in teams)
            {
                var trip = (fresh with { Roster = roster }).Depart(contract);
                int ticks = 0;
                while (true)
                {
                    var fight = trip.Fight();
                    ticks += fight.Frames[^1].Tick;
                    if (fight.Result == Outcome.Timeout) timeouts++;
                    if (trip.Run.Stage != JourneyStage.Victory) break;
                    trip.Run.Continue();
                }
                if (trip.Run.Stage == JourneyStage.Complete)
                    durations.Add(ticks * 3.0 / Battle.TicksPerSecond);
                else losses[trip.Run.Index]++;
            }
            durations.Sort();
            int n = durations.Count;
            string times = n == 0 ? "no clears" :
                $"median {(durations[(n-1)/2]+durations[n/2])/2:F2}s, longest {durations[^1]:F2}s";
            Console.WriteLine($"{contract.Route.Name}    {n}/{teams.Length} clears    losses by wave [{string.Join(", ",losses)}]    {timeouts} timeouts    {times}");
        }
    }
}
