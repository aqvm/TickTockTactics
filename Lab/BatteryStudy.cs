using TickTockTactics;
using TickTockTactics.Workshop;

// Mutate deployed copies only. Some probes deliberately remove an innate or
// substitute a synthetic spell to separate targeting, damage and hit count.
internal static class BatteryStudy
{
    private static IEnumerable<(string Name, Func<Unit, Unit> Change)> Variants()
    {
        // Bit mask for the full factorial on both Mages. 1 Mastery, 2 Opportunist, 4 Cover, 8 Battery.
        for (int i = 0; i < 16; i++)
        {
            int mask = i;
            yield return (i == 0 ? "stock" : $"remove{mask}", u => !u.ArcaneMastery ? u : u with
            {
                ArcaneMastery = (mask & 1) == 0,
                Reaction = (mask & 2) == 0 ? u.Reaction : null,
                Standard = (mask & 4) == 0 ? u.Standard : StandardSupport.None,
                Loadout = (mask & 8) == 0 ? u.Loadout : [null, null, null, null]
            });
        }
        foreach (var reaction in new[] { "recover", "interpose", "stop" })
            yield return (reaction, u => u.ArcaneMastery ? u with { Reaction = Catalog.Skill(reaction).Reaction } : u);
        yield return ("noInterpose", u => u.Id == 1 ? u with { Reaction = null } : u);
        yield return ("noMercy", u => u.Id == 2 ? u with { Reaction = null } : u);
        yield return ("noSteel", u => u with { TemperedSteel = false });
        yield return ("noTriage", u => u with { DivineTriage = false });
        yield return ("noMend", u => u.Id == 2 ? u with { Loadout = u.Loadout.SetItem(1, null) } : u);
        yield return ("noFormation", u => u.Id == 1 ? u with { Loadout = u.Loadout.SetItem(0, null) } : u);
        yield return ("noCrosscut", u => u.Id == 1 ? u with { Loadout = u.Loadout.SetItem(1, null) } : u);
        yield return ("plainCleric", u => u.Id == 2 ? u with { Loadout = [null,null,null,null], Reaction = null, DivineTriage = false } : u);
        yield return ("plainKnight", u => u.Id == 1 ? u with { Loadout = [null,null,null,null], Reaction = null, TemperedSteel = false } : u);
        yield return ("noReactions", u => u with { Reaction = null });
        yield return ("oneCounter", u => u.Id == 5 ? u with { Reaction = null } : u);
        yield return ("oneMastery", u => u.Id == 5 ? u with { ArcaneMastery = false } : u);
        yield return ("oneSpell", u => u.Id == 5 ? u with { Loadout = [null,null,null,null] } : u);
        yield return ("lateSpell", u => u.ArcaneMastery ? u with { Loadout = [null,null,null,u.Loadout[0]] } : u);
        yield return ("stagger", u => u.Id == 5 ? u with { Loadout = [null,u.Loadout[0],null,null] } : u);
        foreach (int power in new[] { 100, 125 })
            yield return ($"single{power}", u => !u.ArcaneMastery ? u : u with
            {
                Loadout = [new("Single", Target.Ranged,
                    [new(EffectKind.Damage, Type: DamageType.Magical, PowerPercent: power)]), null, null, null]
            });
        yield return ("magesBack", u => u.Id == 5 ? u with { Cell = new(0, Rank.Back) } : u);
        yield return ("magesFront", u => u.Id == 6 ? u with { Cell = new(2, Rank.Front) } : u);
        yield return ("reverseIds", u => u with { Id = 7 - u.Id });
        yield return ("mageFirst", u => u with { Id = u.Id == 5 ? 1 : u.Id == 1 ? 5 : u.Id });
        yield return ("clericFirst", u => u with { Id = u.Id == 2 ? 1 : u.Id == 1 ? 2 : u.Id });
    }

    // Same opponents on both arms. Change home Opportunists only.
    internal static void OtherTeams(uint start, int samples)
    {
        Console.WriteLine("team,rival,seed,stock,removed");
        var cases = from team in Teams.All
                    where team.Value.Members.Any(m => m.Current.Reaction == "counter")
                    from rival in Teams.All.Keys where team.Key != rival select (team, rival);
        Parallel.ForEach(cases, new ParallelOptions { MaxDegreeOfParallelism = 4 }, pair =>
        {
            var stock = Teams.Duel(pair.team.Value, pair.rival).WithRotations();
            var removed = stock with { Units = [.. stock.Units.Select(u =>
                u.Side == Side.Company && u.Reaction?.On == Trigger.Opportunity ? u with { Reaction = null } : u)] };
            for (int i = 0; i < samples; i++)
            {
                uint seed = start + (uint)i;
                Outcome Result(Battle b) => Simulation.Run(b with { Seed = seed }).Result;
                Console.WriteLine($"{pair.team.Key},{pair.rival},{seed},{Result(stock)},{Result(removed)}");
            }
        });
    }

    internal static void Run(uint start, int samples)
    {
        Console.WriteLine("variant,rival,seed,result,end,firstKill,firstLoss,spell,bolt,counter,chain,counterChain,mageDamage,totalDamage,counters,avoids,mercy,interpose,opener,counterKills,kills,firstCounterKill,mageTurns,repeatTarget");
        var cases = from v in Variants() from rival in Teams.All.Keys where rival != "Battery" select (v, rival);
        Parallel.ForEach(cases, new ParallelOptions { MaxDegreeOfParallelism = 4 }, pair =>
        {
            var battle = Teams.Duel(Teams.All["Battery"], pair.rival).WithRotations();
            battle = battle with { Units = [.. battle.Units.Select(u => u.Side == Side.Company ? pair.v.Change(u) : u)] };
            var home = battle.Units.Where(u => u.Side == Side.Company).Select(u => u.Id).ToHashSet();
            var mages = battle.Units.Where(u => home.Contains(u.Id) && u.Priority == ForecastPriority.Damage)
                .Select(u => u.Id).ToHashSet();
            for (int i = 0; i < samples; i++)
            {
                uint seed = start + (uint)i;
                var r = Simulation.Run(battle with { Seed = seed });
                var hits = r.Events.Where(e => home.Contains(e.Actor) && e.Kind == EventKind.Damage).ToArray();
                var magic = hits.Where(e => mages.Contains(e.Actor)).ToArray();
                // Overkill appears in Amount. Measure health actually lost.
                static int Loss(Entry e) => e.Before!.Value - e.After!.Value;
                var deaths = r.Events.Where(e => e.Kind == EventKind.Death && e.Target is int id && !home.Contains(id)).ToArray();
                int executions = deaths.Count(e => e.Action == "Opportunist");
                int first = deaths.FirstOrDefault()?.Action == "Opportunist" ? 1 : 0;
                int turns = r.Events.Count(e => e.Kind == EventKind.Chosen && mages.Contains(e.Actor));
                int repeat = r.Events.Where(e => e.Kind == EventKind.Reaction && e.Action == "Opportunist" && mages.Contains(e.Actor))
                    .GroupBy(e => (e.Tick, e.Target)).Count(g => g.Select(e => e.Actor).Distinct().Count() > 1);
                int Sum(Func<Entry, bool> keep) => magic.Where(keep).Sum(Loss);
                int Count(string name) => r.Events.Count(e => home.Contains(e.Actor) && e.Kind == EventKind.Reaction && e.Action == name);
                int Death(bool friendly) => r.Events.FirstOrDefault(e => e.Kind == EventKind.Death &&
                    e.Target is int id && home.Contains(id) == friendly)?.Tick ?? -1;
                int avoid = r.Events.Count(e => e.Kind == EventKind.Avoided && e.Target is int id && home.Contains(id));
                int opener = r.Events.FirstOrDefault(e => e.Kind == EventKind.Chosen && !home.Contains(e.Actor) && e.Target is int id && home.Contains(id))?.Target ?? -1;
                Console.WriteLine($"{pair.v.Name},{pair.rival},{seed},{r.Result},{r.Frames[^1].Tick},{Death(false)},{Death(true)}," +
                    $"{Sum(e => e.Action is "Arcane Battery" or "Single")},{Sum(e => e.Action == "Magic Bolt")},{Sum(e => e.Action == "Opportunist")}," +
                    $"{Sum(e => e.Chain)},{Sum(e => e.Chain && e.Action == "Opportunist")},{Sum(_ => true)},{hits.Sum(Loss)}," +
                    $"{Count("Opportunist")},{avoid},{Count("Mercy")},{Count("Interpose")},{opener},{executions},{deaths.Length},{first},{turns},{repeat}");
            }
        });
    }
}
