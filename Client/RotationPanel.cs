using Godot;
using TickTockTactics;
using TickTockTactics.Workshop;

public partial class Practice
{
    private int picked = -1, pressed = -1;
    private bool showHistory;
    private Company? previewFor;
    private uint previewSeed;
    private Recording? preview;
    private string? problem;
    private const int WindowTicks = 200;
    private static Rect2 Card(int index) => new(68 + index * 329, 357, 317, 76);
    private static int AtCard(Vector2 p) => Enumerable.Range(0, 4).FirstOrDefault(i => Card(i).HasPoint(p), -1);

    private bool HandleSlot(InputEventMouseButton button)
    {
        int index = AtCard(button.Position);
        if (button.Pressed)
        {
            pressed = -1;
            if (replay != null || page != 2 || pickPrimary != null || Kit.IsHerald || index < 0 ||
                pinnedCards.Any(r => r.HasPoint(button.Position))) return false;
            glossary.Clear();
            pressed = index;
            return true;
        }
        if (pressed < 0) return false;
        int source = pressed;
        pressed = -1;
        if (index < 0) return true;
        if (source == index && (picked < 0 || picked == index))
        {
            picked = picked == index ? -1 : index;
            return true;
        }
        Revise(Kit.Swap(source == index ? picked : source, index));
        picked = -1;
        return true;
    }

    private static string TargetHint(string? id) => id switch
    {
        null => "Basic  /  job weapon",
        "mend" => "Lowest HP %  /  wounded",
        "purify" => "Lowest HP %  /  afflicted",
        "sanctuary" => "Lowest HP %  /  unguarded",
        "slam" or "crosscut" => "Melee  /  nearest lane",
        "firebolt" => "Most targets  /  2 × 2",
        "flare" or "cut" => "Lowest enemy HP %",
        "future" => "Lowest HP %  /  partner",
        "echo" => "Other allies  /  missing Hasten",
        "formation" => "Adjacent allies + self",
        "feedback" => "Self  /  bank spell damage",
        "caltrops" => "Enemy front rank",
        "smoke" => "Ally directly behind",
        "stitch" => "Party  /  adds a follow-up",
        _ => "Automatic"
    };

    private void OpeningTimeline()
    {
        if (!ReferenceEquals(company, previewFor) || previewSeed != seed)
        {
            previewFor = company;
            previewSeed = seed;
            preview = null;
            problem = null;
            try
            {
                var friends = company.Members.Where(r => r.Position != null).Select(r => r.Deploy()).ToArray();
                if (friends.Length > 0) preview = Rotations.Preview(friends, WindowTicks, seed);
                else problem = "Place recruits in Formation to preview.";
            }
            catch (InvalidOperationException e) { problem = e.Message; }
        }
        Text(68, 475, "Opening timeline", 26, Ivory, true);
        Text(305, 473, "Friendly effects only    /    No incoming attacks or Prescience    /    Hover a beat for details", 16, Muted);
        if (preview == null) { Text(68, 540, problem ?? "", 18, Gold); return; }
        DrawTimeline(preview, false);
    }

    private void RotationPanel()
    {
        Text(68, 337, Kit.IsHerald ? "The Herald renews the flag every turn. Choose three supports in Abilities." :
            "Drag to swap or click two slots.   /   Repeat after four.   /   An unavailable skill becomes a basic and spends its slot.", 18, Ivory);
        var profile = Catalog.Profile(Kit.Primary);
        for (int i = 0; i < 4; i++)
        {
            var id = Kit.Slots[i];
            var name = id == null ? profile.Basic.Name : Catalog.Skill(id).Label;
            var area = Card(i);
            float x = area.Position.X;
            bool active = picked == i || pressed == i;
            Box(area, active ? Rim : Slate, active || area.HasPoint(mouse) ? Gold : Rim);
            Text(x + 14, 388, $"{i+1:D2}", 16, Gold);
            Text(x + 54, 388, name, 20, id == null ? Ivory : Mint);
            Text(x + 54, 416, Kit.IsHerald ? "Automatic" : TargetHint(id), 15, Muted);
            if (Definitions.ContainsKey(name)) buttons.Add((area, () => { }, name));
        }

        OpeningTimeline();
        if (pressed >= 0)
        {
            var skill = Kit.Slots[pressed];
            Box(new(mouse.X + 8, mouse.Y + 10, 249, 40), Ink, Gold);
            Text(mouse.X + 21, mouse.Y + 36, skill == null ? profile.Basic.Name : Catalog.Skill(skill).Label, 18, Ivory);
        }
    }

    private void HistoryPanel()
    {
        Box(new(48, 130, 1344, 592), Panel, Rim);
        Text(68, 177, "Action history", 30, Ivory, true);
        Text(310, 175, "Click a beat to pause there.   /   T returns to the board.   /   Drag the scrubber to move through time.", 17, Muted);
        DrawTimeline(replay!, true);
    }

    private void DrawTimeline(Recording recording, bool history)
    {
        int start = history ? Math.Max(0, Tick - WindowTicks) : 0;
        int through = history ? Tick : WindowTicks;
        float top = history ? 235 : 520;
        float X(int t) => 260 + (t - start) * 5.35f;
        var rows = recording.Input.Units.Where(u => history || u.Side == Side.Company).OrderBy(u => u.Side).ToArray();
        float bottom = top + rows.Length * 48;
        for (int t = start; t <= start + WindowTicks; t += 40)
        {
            Text(X(t) - 18, top - 10, TimeAt(t), 14, Muted);
            DrawLine(new(X(t), top), new(X(t), bottom), Rim);
        }
        string? detail = null;
        for (int i = 0; i < rows.Length; i++)
        {
            var u = rows[i];
            float y = top + i * 48;
            bool friend = u.Side == Side.Company;
            if (friend && !history && Person.Id == u.Id) DrawRect(new(60, y, 1318, 46), new Color(Mint, .07f));
            Text(70, y + 29, u.Name, 17, friend ? Ivory : Red);
            DrawLine(new(249, y + 23), new(1352, y + 23), Rim);
            var beats = recording.Events.Where(e => e.Actor == u.Id && e.Tick >= start && e.Tick <= through &&
                         e.Kind is EventKind.Chosen or EventKind.Forfeit).ToArray();
            for (int j = 0; j < beats.Length; j++)
            {
                var e = beats[j];
                float x = X(e.Tick);
                bool lost = e.Kind == EventKind.Forfeit;
                bool miss = e.Rule == 0 && e.Slot > 0 && e.Scheduled != u.Basic.Name;
                var tone = lost || miss ? Red : e.Rule == 0 && !(u.Rotating && e.Slot == 0) ? Gold : Mint;
                var label = !friend ? "•" : e.Slot > 0 ? e.Slot.ToString() : u.StandardBearer ? "F" : "+";
                var area = new Rect2(x - 15, y + 6, 30, 34);
                bool hot = area.HasPoint(mouse);
                Box(area, hot ? Ivory : tone, Ink);
                DrawString(Sans, new(x - 14, y + 29), label, HorizontalAlignment.Center, 28, 17, Ink);
                float edge = j + 1 == beats.Length ? 1376 : X(beats[j+1].Tick) - 18;
                string caption = lost ? "Miss" : e.Slot == 0 && u.Rotating ? "Finish" : e.Action;
                var shortName = caption.Split(' ')[0] switch
                {
                    "A" => "Stitch", "Defensive" => "Formation", "Arcane" => "Battery", "Aether" => "Rupture",
                    "Shield" => "Bash", "Plant" => "Flag", "Future" => "Focus", var word => word
                };
                if (edge - x - 20 >= Sans.GetStringSize(shortName, fontSize: 13).X)
                    DrawString(Sans, new(x + 20, y + 28), shortName, HorizontalAlignment.Left, -1, 13, tone);
                if (history) buttons.Add((area, () => { selected = u.Id; Seek(e.Tick); }, null));
                else buttons.Add((area, () => SelectMember(company.Members.IndexOf(company.Members.Single(m => m.Id == u.Id))), null));
                if (!hot) continue;
                var action = lost ? $"{e.Scheduled} → forfeit" : miss ? $"{e.Scheduled} → {e.Action}" :
                    e.Slot == 0 && u.Rotating ? "Finish Stitch" : e.Action;
                detail = $"{TimeAt(e.Tick)}    /    {u.Name}    /    {action}    /    Speed {e.InitiativeSpeed}    /    #{e.Sequence} at this tick";
            }
        }
        if (history) DrawLine(new(X(Tick), top), new(X(Tick), bottom), Ivory, 2);
        float foot = history ? 661 : 742;
        Text(68, foot, detail ?? "Mint   Active           Gold   Basic or automatic           Coral   Fallback or forfeit           +   Finish Stitch           F   Flag", 16, Ivory);
        var actor = rows.FirstOrDefault(u => u.Id == (history ? selected : Person.Id));
        Text(68, foot + 26, actor != null && !actor.StandardBearer && (history ? actor.Premonition : Kit.Supports.Contains("sight"))
            && actor.Side == Side.Company ? "Prescience    /    " + Rotations.Priorities(actor) + "    /    ties follow slot order"
            : history ? "Only observed turns are shown." : "Assumes a stationary target, full health and no disruption. Reactions and enemy timing can change the plan.", 15, Muted);
    }
}
