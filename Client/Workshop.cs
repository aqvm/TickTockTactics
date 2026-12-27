using Godot;
using TickTockTactics;
using TickTockTactics.Workshop;

public partial class Practice
{
    private bool lab;
    // A null encounter selects the trial-only rival company.
    private Encounter? encounter = Encounter.Bell;
    private bool grotto => encounter == Encounter.Grotto;
    private bool barrage => encounter == Encounter.Barrage;
    private bool sands => encounter == Encounter.Sands;
    private bool ninth => encounter == Encounter.NinthBell;
    private (string Title, string Goal, string Hint) Briefing => (lab ? encounter : Encounter.Bell) switch
    {
        null => ("Cannons", "Four Knights with ranged magic. Can you survive the first volley?",
            "Four Knights with Aether Rupture. Try splitting your formation between the outer columns."),
        Encounter.NinthBell => ("The Ninth Bell", "Interrupt the Chronomage or break through nine shared wards.",
            "Damage the Chronomage between casts. A fast volley can break nine wards."),
        Encounter.Sands => ("The Shifting Sands", "Watch the Dancer swap ranks. The Magus punishes crowded lanes.",
            "The Dancer trades places every other turn. Try Spell Snare and spread out against the Magus."),
        Encounter.Barrage => ("Arrow Storm", "Volley hits everyone. Take Cover! avoids only the first Hit.",
            "Volley hits everyone. Double volley strikes twice. Watch the flag and Take Cover!"),
        Encounter.Grotto => ("Fungal Grotto", "Defeat both foes. Poison deals 20 damage per stack every 3s.",
            "Spore darts stack Poison. Root crush deals 550 damage. Try Purify or stop the Sporecap."),
        _ => ("The Bell Tolls", "Defeat both sentries. Act at 100 Readiness. Faster units go first.",
            "Try a Thief in front with Smoke Bomb and an ally directly behind.")
    };
    private bool unreadableSave;
    private bool? pickPrimary;
    private Company company = Company.Start();
    private int member, page, preset;
    private Job school;
    private Recruit Person => company.Members[member];
    private Build Kit => Person.Current;
    private string message = "";
    private readonly LineEdit input = new();
    private Action<string>? submit;
    private bool testing => OS.GetCmdlineUserArgs().Contains("--smoke");
    private string FilePath => ProjectSettings.GlobalizePath(testing ? "user://smoke.json" : "user://workshop.json");

    private void InitWorkshop()
    {
        input.Visible = false;
        input.Position = new(462, 432);
        input.Size = new(510, 54);
        input.AddThemeFontSizeOverride("font_size", 24);
        input.TextSubmitted += value =>
        {
            if (string.IsNullOrWhiteSpace(value)) return;
            input.Hide();
            submit?.Invoke(value.Trim());
        };
        input.GuiInput += ev =>
        {
            if (ev is InputEventKey { Pressed: true, Keycode: Key.Escape }) input.Hide();
        };
        AddChild(input);
        if (!testing && System.IO.File.Exists(FilePath)) LoadCompany();
    }

    private void Ask(string prompt, string value, Action<string> accept)
    {
        submit = accept;
        input.PlaceholderText = prompt;
        input.MaxLength = 12;
        input.Text = value;
        input.Show();
        input.GrabFocus();
        input.SelectAll();
    }

    private void LoadCompany()
    {
        try
        {
            company = Storage.Load(FilePath);
            unreadableSave = false;
            SelectMember(0);
            message = "Company loaded.";
        }
        catch (Exception)
        {
            unreadableSave = System.IO.File.Exists(FilePath);
            message = "Could not read this save. Current characters kept.";
        }
    }

    private void SaveCompany()
    {
        if (unreadableSave)
        {
            message = "Existing save could not be read. Move it aside or repair and reload before saving.";
            return;
        }
        try
        {
            Storage.Save(FilePath, company);
            message = "Saved all four recruits, positions and named builds.";
        }
        catch (Exception e) { message = "Save failed. Check folder access."; GD.PrintErr(e.Message); }
    }

    private void OpenLab()
    {
        glossary.Clear();
        moving = 0;
        lab = true;
        school = Kit.Primary;
    }

    private void SelectMember(int index)
    {
        member = index;
        preset = 0;
        school = Kit.Primary;
        message = "";
    }

    private void UpdatePerson(Recruit r)
    {
        company = company.Update(r);
        message = "";
    }

    private void Revise(Build b) => UpdatePerson(Person with { Current = b });

    private void Deploy()
    {
        try { setup = encounter is { } foe ? company.Battle(foe) : Teams.Duel(company, "Cannons"); Begin(); }
        catch (InvalidOperationException e) { message = e.Message; }
    }

    private static T Next<T>(T current, T[] options) =>
        options[(Array.IndexOf(options, current) + 1) % options.Length];

    // The company and its recruits are immutable. Retain even unsaved edits
    // while experimenting, with no disk controls in the sample workshop.
    private (Company Original, Encounter? Foe, int Member, int Page)? original;
    private int sampleIndex;
    private static class Samples
    {
        internal static readonly (string Name, Company Team)[] List =
        [
            ("Council", Teams.All["Council"]), ("Backfire", Teams.All["Backfire"]),
            ("Smoke", Teams.All["Smoke"]), ("One swap", Teams.OneSwap), ("Two knights", Teams.Duo),
            ("Early ward", Teams.EarlyWard), ("Early Mend", Teams.EarlyMend),
            ("Time thieves", Teams.TimeThieves), ("Fast friends", Teams.RelayRace),
            ("Switch point", Teams.Breakpoint),
            .. Teams.All.Where(p => p.Key is not ("Council" or "Backfire" or "Smoke")).Select(p => (p.Key, p.Value))
        ];
    }

    private void Sample(int index)
    {
        if (original == null)
        {
            original = (company, encounter, member, page);
            encounter = Encounter.NinthBell;
        }
        var list = Samples.List;
        sampleIndex = (index + list.Length) % list.Length;
        company = list[sampleIndex].Team;
        page = 2;
        bool ward = company == Teams.EarlyWard;
        bool heal = company == Teams.EarlyMend;
        if (ward || heal) encounter = ward ? Encounter.Bell : Encounter.Sands;
        if (company == Teams.TimeThieves || company == Teams.RelayRace) encounter = null;
        bool lesson = company == Teams.Breakpoint;
        if (lesson) encounter = Encounter.Sands;
        SelectMember(lesson ? 2 : ward || heal ? 1 : 0);
        message = list[sampleIndex].Name switch
        {
            "Council" => "Only Oswin attacks. Watch his Speed change when a Herald falls.",
            "Backfire" => "Try The Shifting Sands. Test once, then move Mathilde to Front 3 and compare who survives.",
            "Smoke" => "Watch the second swap spend the last bomb in a lane. Compare the next team.",
            "One swap" => "Only the front pair brought Smoke Bomb. The rear pair brought Caltrops and Opportunist.",
            "Time thieves" => "The Knights never target anyone directly. Watch for Backstab on Aether Rupture.",
            "Fast friends" => "Two Thieves only cast Hasten. Can the Mages win the damage race?",
            "Switch point" => "When should Agnes stop attacking the group? Try adjusting her first threshold after a fight.",
            "Ward" => "Compare Stitch first with Hasten first. Do the Knights ever leave time to start a Stitch?",
            _ when ward || heal => "Test once, then turn Sight off on Benedict’s order. Which enemy lives longer?",
            _ => "Experiment freely. Return restores your company, including unsaved changes."
        };
    }

    private void RestoreCompany()
    {
        if (original is not { } saved) return;
        original = null;
        company = saved.Original;
        encounter = saved.Foe;
        page = saved.Page;
        SelectMember(saved.Member);
    }

    private void WorkshopView()
    {
        Text(46, 42, original == null ? "T I C K   T O C K     /     C O M P A N Y" : $"T R I A L    {sampleIndex + 1:D2}    /    {Samples.List.Length:D2}", 14, Gold);
        if (original == null)
        {
            Text(44, 94, "Character workshop", 43, Ivory, true);
            Button(480, 38, 154, "Try teams", () => Sample(0));
            Button(645, 38, 152, "Bell tutorial", () => { lab = false; selected = BellTolls.Cleric; });
            Button(809, 38, 142, "Reload", LoadCompany);
            Button(963, 38, 182, "Save company", SaveCompany);
        }
        else
        {
            Text(44, 94, $"Trial   /   {Samples.List[sampleIndex].Name}", 40, Ivory, true);
            Button(645, 38, 152, "Return", RestoreCompany);
            Button(809, 38, 142, "Previous", () => Sample(sampleIndex - 1));
            Button(963, 38, 182, "Next team", () => Sample(sampleIndex + 1));
        }
        Button(1157, 38, 235, "Test formation", Deploy, true);

        for (int i = 0; i < company.Members.Length; i++)
        {
            int index = i;
            var r = company.Members[i];
            float x = 48 + 338 * i;
            var area = new Rect2(x, 123, 330, 94);
            Box(area, member == i ? Slate : Panel, member == i ? Gold : area.HasPoint(mouse) ? Muted : Rim);
            int portrait = r.Current.Primary switch
            {
                Job.Knight => BellTolls.Knight, Job.Cleric => BellTolls.Cleric, _ => r.Id
            };
            Portrait(new(x + 48, 170), portrait, r.Position == null ? Muted : Mint, r.Current.IsHerald, hood: r.Current.Supports.Contains("hood"), thief: r.Current.Primary == Job.Thief, mage: r.Current.Primary == Job.Mage, chrono: r.Current.Primary == Job.Chronomancer);
            Text(x + 96, 161, r.Name, 24, Ivory, true);
            Text(x + 96, 193, $"{r.Current.Primary}   /   {PlaceLabel(r)}", 15, r.Position == null ? Muted : Mint);
            buttons.Add((area, () => SelectMember(index), null));
        }

        Summary();
        string[] pages = ["Career", "Abilities", Kit.IsHerald ? "Standard" : "Tactics", "Formation"];
        for (int i = 0; i < pages.Length; i++)
        {
            int index = i;
            Button(466 + i * 234, 246, 224, pages[i], () => { page = index; message = ""; }, page == i);
        }
        Box(new(466, 301, 926, 483), Panel, Rim);
        switch (page)
        {
            case 0: Career(); break;
            case 1: Abilities(); break;
            case 2: if (Kit.IsHerald) StandardPanel(); else Tactics(); break;
            case 3: Formation(); break;
        }
        string? issue = Person.Issues().FirstOrDefault();
        Text(48, 829, message != "" ? message : issue ?? Briefing.Hint,
            18, message != "" ? Gold : issue == null ? Muted : Red);
        Button(1075, 813, 317, $"Encounter   /   {Briefing.Title}   >", () =>
        {
            encounter = encounter is not { } foe ? Encounter.Bell :
                original != null && ninth ? null : Next(foe, Enum.GetValues<Encounter>());
            message = "";
        });
        Text(48, 864, original != null ? "Trial edits last until you change teams or return. Your company save stays untouched." : "Save company writes the entire workshop to disk. Reload replaces unsaved changes.", 15, Muted);
        if (pickPrimary is bool primary) ChooseJob(primary);
        else if (!input.Visible)
        {
            hover = buttons.LastOrDefault(b => b.Area.HasPoint(mouse)).Tip;
            if (glossary.Count > 0 || hover != null) Tooltip();
        }
        if (input.Visible)
        {
            DrawRect(new(0, 0, 1440, 900), new Color(Ink, .88f));
            Text(462, 403, input.PlaceholderText, 30, Gold, true);
            Text(462, 522, "Enter to confirm     /     Esc to cancel", 18, Ivory);
        }
    }

    private void ChooseJob(bool primary)
    {
        buttons.Clear();
        DrawRect(new(0, 0, 1440, 900), new Color(Ink, .90f));
        Box(new(352, 156, 736, 596), Panel, Rim);
        Text(384, 213, primary ? "Choose a primary" : "Choose a secondary", 33, Ivory, true);
        Button(904, 179, 150, "Cancel", () => pickPrimary = null);
        Text(384, 260, primary ? "Primary sets HP, Speed, innate and basic attack." :
            "Borrow learned actives at full effectiveness.", 17, Mint);
        string[] Removed(Build next) => Kit.Actives.Concat(Kit.Supports).Except(next.Actives.Concat(next.Supports))
            .Select(id => Catalog.Skill(id).Label).ToArray();
        void ChangeJobs(Build next)
        {
            var removed = Removed(next);
            Revise(next);
            if (next.IsHerald) message = "Herald replaces actives, orders and the secondary job. Saved builds are unchanged.";
            else if (removed.Length > 0) message = $"Unequipped {string.Join(", ", removed)}. Review your orders in Tactics.";
            pickPrimary = null;
        }
        foreach (var job in Catalog.Jobs)
        {
            int y = 284 + (int)job.Id * 62;
            if (!primary && job.Id == Job.Herald)
            {
                Text(392, y + 26, "Herald supports and reactions are available to every job.", 16, Muted);
                continue;
            }
            if (!primary && job.Id == Kit.Primary)
            {
                Text(392, y + 26, $"{job.Id} is your primary", 17, Muted);
                continue;
            }
            var next = primary ? Kit.Equip(job.Id, Kit.Secondary) : Kit.Equip(Kit.Primary, job.Id);
            var lost = Removed(next);
            if (lost.Length > 0) Text(638, y + 46, $"Removes {string.Join(", ", lost)}", 14, Gold);
            Button(384, y, 226, job.Id.ToString(), () =>
            {
                ChangeJobs(next);
                school = job.Id;
            }, job.Id == (primary ? Kit.Primary : Kit.Secondary));
            Text(638, y + 26, next.IsHerald ? $"{job.Health} HP   /   {job.Speed} Speed   /   Clears orders and secondary" : primary ? $"{job.Health} HP    /    {job.Speed} Speed    /    {(job.Alternate != null ? "Dagger + Throwing Knife" : $"{job.Basic.Name} ({job.Basic.Target})")}" :
                string.Join("   ·   ", Catalog.Skills.Where(s => s.School == job.Id && s.Slot == Slot.Active)
                    .Select(s => s.Label)), 16, Ivory);
        }
        if (!primary) Button(384, 671, 226, "None", () =>
        {
            ChangeJobs(Kit.Equip(Kit.Primary, null));
        });
    }

    private static string PlaceLabel(Recruit r) => r.Position is Cell cell ? $"{cell.Rank} {cell.Lane + 1}" : "Bench";

    private void Summary()
    {
        var stats = Person.Stats();
        Box(new(48, 246, 394, 538), Panel, Rim);
        Text(70, 284, "CURRENT BUILD", 15, Gold);
        Text(70, 329, Kit.Primary.ToString(), 31, Ivory, true);
        Text(70, 357, Kit.IsHerald ? "Standard Bearer    /    Automatic" : $"Secondary    /    {Kit.Secondary?.ToString() ?? "None"}", 17, Muted);
        Text(70, 399, $"HP  {stats.Hp}      Speed  {stats.Speed} ({Battle.FullGauge * SecondsPerTick / stats.Speed:F2}s)", 19, Mint);
        buttons.Add((new(66, 408, 120, 33), () => Pin("Power"), "Power"));
        Text(70, 433, $"Power  {stats.Power}      Opening Readiness  {Battle.Readiness(stats.Opening):0.##}", 16, Muted);
        string SlotName(string? id) => id == null ? "None" : Catalog.Skill(id).Label;
        if (Kit.IsHerald)
        {
            Text(70, 468, $"SUPPORTS   {Kit.Supports.Length} / 3", 14, Gold);
            for (int i = 0; i < 3; i++)
                Text(70, 496 + i * 27, $"{i + 1}    {SlotName(Kit.Supports.ElementAtOrDefault(i))}", 17, Ivory);
        }
        else
        {
            Text(70, 481, $"ACTIVE   {Kit.Actives.Length} / 3", 14, Gold);
            var activeNames = string.Join("  ·  ", Kit.Actives.Select(id => Catalog.Skill(id).Label));
            Text(70, 513, activeNames, Math.Clamp((int)(346 * 17 / Math.Max(1, Sans.GetStringSize(activeNames, fontSize: 17).X)), 11, 17), Ivory);
            Text(70, 553, $"Support     /    {SlotName(Kit.Supports.FirstOrDefault())}", 17, Ivory);
        }
        Text(70, 585, $"Reaction    /    {SlotName(Kit.Reaction)}", 17, Ivory);

        var names = Person.Presets.Keys.Order(StringComparer.Ordinal).ToArray();
        preset = Math.Clamp(preset, 0, Math.Max(0, names.Length - 1));
        Button(70, 628, 346, names.Length == 0 ? "No saved builds" : $"{names[preset]}     {preset + 1} / {names.Length}   >",
            () => { if (names.Length > 0) preset = (preset + 1) % names.Length; });
        Button(70, 683, 170, "Save build", () => Ask("Build name (reuse to replace)", "", name =>
        {
            UpdatePerson(Person.Save(name));
            preset = Array.IndexOf(Person.Presets.Keys.Order(StringComparer.Ordinal).ToArray(), name);
            message = "Build stored. Save company to keep it on disk.";
        }));
        Button(251, 683, 165, "Apply build", () =>
        {
            if (names.Length > 0) { Revise(Person.Presets[names[preset]]); school = Kit.Primary; }
        });
        Text(70, 758, "Builds include slots and orders.", 15, Muted);
    }

    private void Career()
    {
        var a = Person.Aptitude;
        var job = Catalog.Profile(Kit.Primary);
        Text(494, 343, "Identity", 28, Ivory, true);
        Button(700, 316, 184, "Rename", () => Ask("Recruit name", Person.Name, name => UpdatePerson(Person with { Name = name })));
        Button(1050, 316, 308, "Roll balanced aptitudes", () => UpdatePerson(Person with { Aptitude = Aptitude.Sample(Random.Shared) }));
        void Tune(int x, string name, int value, int limit, Func<int, Aptitude> change)
        {
            Text(x, 405, $"{name}   {value:+0;-0;0}%", 18, Mint);
            Button(x + 222, 376, 56, "-", () => UpdatePerson(Person with { Aptitude = change(Math.Max(-limit, value - 1)) }));
            Button(x + 288, 376, 56, "+", () => UpdatePerson(Person with { Aptitude = change(Math.Min(limit, value + 1)) }));
        }
        Tune(496, "HP aptitude", a.Hp, 10, n => a with { Hp = n });
        Tune(940, "Speed aptitude", a.Speed, 5, n => a with { Speed = n });
        var trait = Catalog.Trait(a.Trait);
        Button(496, 442, 246, $"Trait    /    {trait.Label}   >", () =>
            UpdatePerson(Person with { Aptitude = a with { Trait = Next(trait, Catalog.Traits.ToArray()).Id } }));
        Text(762, 469, $"{Bonus(trait.Bonus)}    /    cost {trait.Cost}      Total budget  {a.Cost:+0;-0;0}", 17, Muted);
        Text(496, 510, "Balanced rolls aim for zero. Speed costs twice as much as HP. Manual edits are free.", 16, Muted);
        Text(496, 564, "Jobs", 28, Ivory, true);
        Button(496, 584, 399, $"Primary    /    {Kit.Primary}    >", () => pickPrimary = true);
        if (Kit.IsHerald)
        {
            Text(922, 610, "No secondary job", 18, Muted);
            Text(496, 670, "Standard Bearer   /   Three support slots and one reaction from any job.", 18, Mint);
            Text(496, 710, "Plant the Flag! replaces attacks and orders. See Standard for details.", 18, Ivory);
            Text(496, 751, "Changing jobs keeps the first support. Save this build to restore all three.", 16, Muted);
            return;
        }
        Button(916, 584, 442, $"Secondary    /    {Kit.Secondary?.ToString() ?? "None"}    >", () =>
            pickPrimary = false);
        if (job.Innate.Temporal) buttons.Add((new(790, 645, 565, 33), () => Pin("Temporal Strikes"), "Temporal Strikes"));
        if (job.Innate.Mastery) buttons.Add((new(790, 645, 565, 33), () => Pin("Arcane Mastery"), "Arcane Mastery"));
        if (job.Innate.Backstab) buttons.Add((new(790, 645, 565, 33), () => Pin("Backstab"), "Backstab"));
        if (job.Innate.Benediction) buttons.Add((new(790, 645, 565, 33), () => Pin("Benediction"), "Benediction"));
        if (job.Innate.Armor > 0) buttons.Add((new(790, 645, 565, 33), () => Pin("Plate Armor"), "Plate Armor"));
        Text(496, 670, $"Base   {job.Health} HP    /    {job.Speed} Speed       Innate   {Bonus(job.Innate)}", 18, Mint);
        Text(496, 710, job.Alternate != null ? "Fallback   Dagger in melee or Throwing Knife at range   /   100 physical damage" : $"Fallback   {job.Basic.Name}   /   {job.Basic.Target}   /   {job.Power} {job.Basic.Effects[0].Type} damage", 18, Ivory);
        Text(496, 751, "Changing schools removes incompatible actives. Review flagged orders before deploying.", 16, Muted);
    }

    private static string Bonus(Modifier m) => m.Temporal ? "Temporal Strikes  /  −5 Readiness per damaging Hit" : m.Mastery ? "Arcane Mastery  /  Chain magic at 50%" : m.Backstab ? "Backstab  +50% against unaware enemies" : m.Benediction ? "Benediction  +10 Readiness on ally heal" : m.Armor > 0 ? $"Plate Armor  −{m.Armor} per physical Hit" : m.Speed > 0 ? $"+{m.Speed} Speed" :
        m.Health > 0 ? $"+{m.Health} HP" : m.Opening > 0 ? $"+{Battle.Readiness(m.Opening):0.##} initial Readiness" : "No bonus";
}
