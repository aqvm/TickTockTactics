using Godot;
using TickTockTactics;
using TickTockTactics.Workshop;

public partial class Practice
{
    private ExpeditionRun? run;
    private (Company Company, int Member, uint Seed, Job School, int Preset) home;
    private readonly List<(int Ticks, int Survivors, Outcome Result)> results = [];
    private (int Id, int Slot)? fieldPress, fieldPick;
    private readonly List<(Rect2 Area, int Id, int Slot)> fieldSlots = [];

    private void Embark()
    {
        try { StartRun(new(BellFoundry.Route, company, 42)); }
        catch (InvalidOperationException e) { message = e.Message; return; }
    }

    private void StartRun(ExpeditionRun journey)
    {
        run = journey;
        home = (company, member, seed, school, preset);
        results.Clear();
        SelectMember(company.Members.IndexOf(company.Members.First(m => m.Position != null)));
        PlanWave();
    }

    private void PlanWave()
    {
        company = run!.Party;
        seed = run.WaveSeed;
        ClearField();
    }

    private void ClearField()
    {
        fieldPress = fieldPick = null;
        picked = pressed = -1;
        fieldSlots.Clear();
        buttons.Clear();
        glossary.Clear();
        hover = null;
        dragging = false;
    }

    private void Leave()
    {
        (company, member, seed, school, preset) = home;
        bool drill = Practicing;
        run = null;
        if (drill)
        {
            onMap = true;
            message = "";
            ClearField();
            return;
        }
        if (trip != null)
        {
            company = campaign!.Roster;
            trip = null;
            onMap = true;
            message = "Expedition ended. Earned job points retained.";
            ClearField();
            return;
        }
        message = "Returned from the Foundry. Workshop loadouts restored.";
        ClearField();
    }

    private void FightWave()
    {
        var fight = trip?.Fight() ?? run!.Fight();
        if (trip != null)
        {
            campaign = trip.Progress;
            SaveProgress();
        }
        setup = fight.Input;
        ClearField();
        Begin(fight);
    }

    private string AdvanceLabel => run == null ? "Edit rotation    [R]" : Tick < End ? "Skip to end    [R]" :
        Practicing ? "Revise plan    [R]" : run.Stage == JourneyStage.Victory ? "Next wave    [R]" : "Results    [R]";

    private void Advance()
    {
        if (run == null) { Edit(); return; }
        if (Tick < End) { Seek(End); return; }
        if (Practicing)
        {
            Edit();
            run = new(run.Route, run.Party, run.Seed);
            PlanWave();
            return;
        }
        var last = replay!.Frames[^1];
        results.Add((End, last.Units.Count(u => Actor(u.Id).Side == Side.Company && u.Hp > 0), replay.Result));
        Edit();
        ClearField();
        if (run.Stage != JourneyStage.Victory) return;
        run.Continue();
        PlanWave();
    }

    private bool HandleFieldSlot(InputEventMouseButton mb)
    {
        if (replay != null || run?.Stage != JourneyStage.Planning) return false;
        var hit = fieldSlots.FindIndex(s => s.Area.HasPoint(mb.Position));
        if (mb.Pressed)
        {
            fieldPress = null;
            if (hit < 0 || pinnedCards.Any(a => a.HasPoint(mb.Position))) return false;
            glossary.Clear();
            var slot = fieldSlots[hit];
            fieldPress = (slot.Id, slot.Slot);
            SelectMember(company.Members.IndexOf(company.Members.Single(m => m.Id == slot.Id)));
            return true;
        }
        if (fieldPress is not { } start) return false;
        fieldPress = null;
        if (hit < 0 || fieldSlots[hit].Id != start.Id) return true;
        int end = fieldSlots[hit].Slot;
        if (end == start.Slot)
        {
            if (fieldPick is not { } old || old.Id != start.Id || old == start)
            {
                fieldPick = fieldPick == start ? null : start;
                return true;
            }
            start = old;
        }
        run.Swap(start.Id, start.Slot, end);
        company = run.Party;
        fieldPick = null;
        return true;
    }

    private void ExpeditionView(ExpeditionRun journey)
    {
        fieldSlots.Clear();
        if (saveProblem != "") Text(675, 38, saveProblem, 15, Red);
        Text(48, 40, (Practicing ? "P R A C T I C E     /     " : "E X P E D I T I O N     /     ") + journey.Route.Name.ToUpperInvariant(), 15, Gold);
        if (journey.Stage != JourneyStage.Planning)
        {
            bool won = journey.Stage == JourneyStage.Complete;
            Text(48, 125, won ? journey.Route.Name + " cleared" : "The company retreats", 52, won ? Mint : Red, true);
            Text(48, 176, $"{results.Sum(r => r.Ticks) * SecondsPerTick:0.0}s of combat at normal speed    /    {Rewards()}", 18, Muted);
            for (int i = 0; i < results.Count; i++)
            {
                var (ticks, alive, outcome) = results[i];
                float y = 226 + i * 98;
                Box(new(48, y, 1344, 84), Panel, Rim);
                Text(74, y+51, $"0{i+1}", 20, Gold);
                Text(145, y+52, journey.Route.Waves[i].Name, 29, Ivory, true);
                Text(680, y+50, TimeAt(ticks), 19, Muted);
                Text(885, y+50, $"{alive} standing", 19, Ivory);
                bool clear = outcome == Outcome.CompanyWon;
                Text(1190, y+50, clear ? "Cleared" : outcome == Outcome.Timeout ? "Timed out" : "Defeated", 19, clear ? Mint : Red);
            }
            Button(48, 678, 245, trip == null ? "Return to workshop" : "Company hall", Leave, true);
            Button(309, 678, 245, "Start from wave 1", () => { var contract = trip?.Contract; Leave(); if (contract == null) Embark(); else Travel(contract); });
            return;
        }

        Text(48, 97, Practicing ? journey.Current.Name : $"{journey.Index+1} / {journey.Route.Waves.Length}    {journey.Current.Name}", 39, Ivory, true);
        Text(48, 138, journey.Current.Brief, 20, Mint);
        if (Prior is { Attempts: > 0 } notes)
        {
            Button(814, 52, 166, "Field journal", () => { reading = true; message = ""; ClearField(); });
            if (notes.Fits(company))
                Button(635, 52, 164, "Recall win", () => { journey.Recall(notes); PlanWave(); });
        }
        Button(995, 52, 165, Practicing ? "End practice" : "Withdraw", Leave);
        Button(1174, 52, 218, Practicing ? "Practice fight" : "Fight wave " + (journey.Index+1), FightWave, true);
        int n = 0;
        foreach (var u in journey.Current.Enemies)
        {
            var lane = new[] { "left", "center", "right" }[u.Cell.Lane];
            Text(48 + 336*n++, 179, $"{u.Name}  ·  {u.Cell.Rank} {lane}  ·  {u.MaxHp} HP  ·  {u.Speed} SPD", 14, Red);
        }

        Text(48, 221, "FORMATION    /    Choose a row name, then a cell", 15, Gold);
        Text(510, 221, "ROTATIONS    /    Drag or click two slots in a row to swap    /    Right-click a skill for details", 15, Gold);
        foreach (var rank in Enum.GetValues<Rank>())
        {
            int y = 241 + 92*(int)rank;
            Text(48, y+45, rank.ToString(), 15, Muted);
            for (int lane = 0; lane < 3; lane++)
            {
                var cell = new Cell(lane, rank);
                var occupant = company.Members.FirstOrDefault(r => r.Position == cell);
                Button(102+128*lane, y, 121, occupant?.Name ?? "+", () =>
                {
                    journey.Place(Person.Id, cell);
                    company = journey.Party;
                    fieldPick = null;
                }, Person.Position == cell, h: 82);
            }
        }

        int row = 0;
        foreach (var r in company.Members.Where(m => m.Position != null))
        {
            int y = 241 + row++ * 46;
            Button(510, y, 134, r.Name, () => { SelectMember(company.Members.IndexOf(r)); fieldPick = null; }, r.Id == Person.Id, h: 36);
            if (r.Current.IsHerald)
            {
                Text(668, y+24, "Plant the Flag!    /    Automatic every turn", 17, Mint);
                continue;
            }
            for (int i = 0; i < 4; i++)
            {
                var id = r.Current.Slots[i];
                var name = id == null ? Catalog.Profile(r.Current.Primary).Basic.Name : Catalog.Skill(id).Label;
                int x = 652 + i*187;
                Button(x, y, 179, name, () => { }, fieldPick == (r.Id,i) || fieldPress == (r.Id,i),
                    Definitions.ContainsKey(name) ? name : null, 36);
                fieldSlots.Add((new(x, y, 179, 36), r.Id, i));
            }
        }
        Box(new(48, 438, 1344, 350), Panel, Rim);
        OpeningTimeline();
        Text(48, 830, "Everyone returns at full health for each wave. Formation and slot order carry over. Jobs and equipped skills stay locked.", 17, Ivory);
        Text(48, 863, Practicing ? "Practice only. Press R after playback to revise and retry. No campaign changes or rewards." : trip != null ? "Defeat or withdrawal ends the attempt. Earned job points are retained." : "Defeat or withdrawal ends the expedition. Start again from wave 1 at any time. Workshop trial only, no rewards.", 16, Muted);
        hover = buttons.LastOrDefault(b => b.Area.HasPoint(mouse)).Tip;
        if (glossary.Count > 0) Tooltip();
    }
}
