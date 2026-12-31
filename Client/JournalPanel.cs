using Godot;
using TickTockTactics;
using TickTockTactics.Workshop;

public partial class Practice
{
    private Contract? journal;
    private int journalIndex;
    private bool reading;
    private bool Practicing => journal != null && run != null;
    private Contract? ActiveContract => trip?.Contract ?? journal;
    private WaveNotes? Prior => ActiveContract is { } c
        ? campaign!.Notes(c, Practicing ? journalIndex : run!.Index) : null;

    private void OpenJournal(Contract contract)
    {
        journal = contract;
        journalIndex = Enumerable.Range(0, contract.Route.Waves.Length)
            .LastOrDefault(i => campaign!.Discovered(contract, i));
        message = "";
        ClearField();
    }

    private void CloseNotes()
    {
        if (run == null) journal = null;
        reading = false;
        message = "";
        ClearField();
    }

    private void Rehearse()
    {
        ExpeditionRun practice;
        try { practice = campaign!.Practice(journal!, journalIndex); }
        catch (InvalidOperationException e) { message = e.Message; return; }
        onMap = false;
        StartRun(practice);
    }

    private void JournalView()
    {
        var contract = ActiveContract!;
        var route = contract.Route;
        int index = trip?.Run.Index ?? journalIndex;
        var notes = campaign!.Notes(contract, index);
        Text(48, 45, "F I E L D   J O U R N A L     /     " + route.Name.ToUpperInvariant(), 15, Gold);
        Text(48, 106, "Campaign observations", 42, Ivory, true);
        Button(1140, 52, 252, run == null ? "Back to hall" : "Back to plan", CloseNotes);
        Text(48, 154, "Only actions performed in campaign fights appear here. Future turns and unused abilities remain hidden.", 18, Muted);
        for (int n = 0; n < route.Waves.Length; n++)
        {
            int wave = n;
            int y = 200 + wave*90;
            if (!campaign.Discovered(contract, wave))
                Text(60, y+40, $"0{wave+1}     Unexplored", 18, Muted);
            else if (run != null && index != wave)
                Text(60, y+40, $"0{wave+1}     {route.Waves[wave].Name}", 18, Muted);
            else
                Button(48, y, 330, $"0{wave+1}    {route.Waves[wave].Name}", () =>
                {
                    if (run == null) { journalIndex = wave; message = ""; }
                }, index == n, h:64);
        }
        Box(new(410, 191, 982, 552), Panel, Rim);
        if (!campaign.Discovered(contract, index))
        {
            Text(444, 265, "No sightings yet", 31, Ivory, true);
            Text(444, 315, "Fight a wave to record it here and open it for practice, even if you lose.", 18, Mint);
            return;
        }

        Text(442, 244, route.Waves[index].Name, 32, Ivory, true);
        Text(1035, 241, $"Wins  {notes.Wins}    /    Attempts  {notes.Attempts}", 17, Mint);
        Text(442, 286, route.Waves[index].Brief, 17, Muted);
        Text(442, 333, "ENEMY ACTIONS OBSERVED", 15, Gold);
        int row = 0;
        foreach (var enemy in route.Waves[index].Enemies)
        {
            int y = 369 + row++*32;
            Text(442, y, enemy.Name, 17, Ivory);
            string seen = string.Join("    /    ", notes.Seen.Where(s => s.Enemy == enemy.Id).Select(s => s.Action));
            Text(625, y, seen.Length == 0 ? "No actions observed" : seen, 16, Mint);
        }

        Text(442, 508, "LAST WINNING PLAN", 15, Gold);
        if (notes.Wins == 0) Text(442, 555, "No winning plan recorded yet.", 18, Muted);
        row = 0;
        foreach (var p in notes.LastWin)
        {
            var recruit = company.Members.Single(m => m.Id == p.Id);
            int y = 539 + row++*52;
            Text(442, y, recruit.Name, 17, Ivory);
            Text(590, y, $"{p.Kit.Primary}  /  {p.Cell.Rank} {p.Cell.Lane+1}", 15, Muted);
            var extras = p.Kit.Supports.Append(p.Kit.Reaction).OfType<string>().Select(id => Catalog.Skill(id).Label);
            string secondary = p.Kit.Secondary is Job other ? $"Secondary {other}    " : "";
            Text(590, y+19, secondary + string.Join("   ·   ", extras), 13, Muted);
            var basic = Catalog.Profile(p.Kit.Primary).Basic.Name;
            string order = p.Kit.IsHerald ? "Plant the Flag!" :
                string.Join("   ›   ", p.Kit.Slots.Select(id => id == null ? basic : Catalog.Skill(id).Label));
            Text(810, y, order, Math.Clamp((int)(545*16/Sans.GetStringSize(order,fontSize:16).X), 11, 16), Mint);
        }
        if (run == null)
        {
            Button(48, 613, 330, "Practice this wave", Rehearse, true, h:54);
            Text(48, 704, "Unlimited attempts. No rewards.", 16, Muted);
            Text(48, 730, "Uses your current deployed party.", 16, Muted);
        }
        if (message != "") Text(48, 809, message, 17, Red);
        else if (notes.Wins > 0)
            Text(48, 809, notes.Fits(company) ? "Use Recall win on the planning screen to restore these positions and slots." :
                "Recall needs the same recruits, jobs, skills, supports and reactions as the winning party.", 17, Gold);
    }
}
