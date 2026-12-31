using Godot;
using TickTockTactics;
using TickTockTactics.Workshop;

public partial class Practice
{
    private static readonly Dictionary<string, (string First, string Second, string Next)> Definitions = new()
    {
        ["Rotation"] = ("Equip in Abilities. Swap slots in Rotation.",
            "Test formation to fight. T shows action history.", "Fallback"),
        ["Fallback"] = ("No target? Try the job basic, then forfeit.",
            "Either way, advance and refresh reactions.", "Prescience"),
        ["Temporal Strikes"] = ("Damaging Hits remove 5 Readiness each.",
            "Redirected shares and Poison do not count.", "Speed"),
        ["Temporal Pulse"] = ("Ranged magical Hit for 100% Power.",
            "A Chronomancer removes 5 Readiness on damage.", "Temporal Strikes"),
        ["Hasten"] = ("Other allies gain half their Power as Speed.",
            "Ends on each ally’s next turn. Does not stack.", "Speed"),
        ["Future Focus"] = ("Halve damage to yourself and one other ally.",
            "Ends on your next turn or a damaging Hit on you.", "Hit"),
        ["A Stitch in Time"] = ("Adds a second turn unless hurt before it.",
            "Block the next 9 damage instances across the party.", "Stitch wards"),
        ["Stitch wards"] = ("Shared wards prevent deaths first, then damage.",
            "Use all nine before beginning another Stitch.", "A Stitch in Time"),
        ["Time Stop"] = ("A lethal magical Hit freezes another ally",
            "for 1.05s instead of hurting them.", "Stasis"),
        ["Stasis"] = ("Cannot act, react, gain Readiness or be affected.",
            "Keeps its cell. The unit’s timers pause.", "Time Stop"),
        ["Foresight"] = ("Compare futures until your next turn. Other",
            "seers stay passive. Ties use earlier slots.", "Prescience"),
        ["Power"] = ("Basic attacks normally deal 100% Power.",
            "Spells use your Power but keep their own reach.", "Arcane Battery"),
        ["Magic Bolt"] = ("Ranged spell dealing 100% Power.",
            "A Mage chains it to another enemy.", "Arcane Mastery"),
        ["Arcane Mastery"] = ("Single-target magical attacks chain once at",
            "50% to the nearest other foe, even in Stealth.", "Arcane Battery"),
        ["Arcane Battery"] = ("Five magical attacks at 25% Power each.",
            "Stop if the target dies. Each attack can chain.", "Arcane Mastery"),
        ["Aether Rupture"] = ("Hit a 2×2 area for 50% Power as magic damage.",
            "Includes hidden enemies. Area Hits cannot chain.", "Focal Point"),
        ["Focal Point"] = ("Double magic area damage on one random foe.",
            "A lone target always gets the bonus.", "Aether Rupture"),
        ["Spell Snare"] = ("Basic attack against a moving enemy in reach.",
            "Only the initiator provokes. Smoke hides both.", "Smoke Bomb"),
        ["Feedback"] = ("Until next turn, each damage instance banks 25%.",
            "Spend it on the next magic attack or volley.", "Arcane Battery"),
        ["Passing Step"] = ("Swap ranks with an ally, then attack.",
            "The Dancer attempts this every other turn.", "Spell Snare"),
        ["Chakram"] = ("A ranged attack dealing 100 physical damage.",
            "The Dancer can throw from either rank.", "Passing Step"),
        ["Stealth"] = ("Enemies cannot pick you. Area Hits still land.",
            "Ends on a turn, reaction or losing your last ally.", "Smoke Bomb"),
        ["Hooded Figure"] = ("Start hidden if you have a living ally.",
            "Even a Herald starts hidden before planting.", "Stealth"),
        ["Backstab"] = ("+50% Hit damage against each enemy that has",
            "never singled you out for an attack this fight.", "Stealth"),
        ["Opportunist"] = ("When a foe drops from ≥30% to below 30% HP,",
            "make a 25% basic attack. Can spend Steel.", "Tempered Steel"),
        ["Smoke Bomb"] = ("Swap with the ally directly behind you.",
            "Both hide. Return to the front to reuse.", "Stealth"),
        ["Exploit Opening"] = ("Melee ignores Formation and Plate Armor.",
            "Ranged grants 5 Speed until your next turn.", "Dagger"),
        ["Dagger"] = ("Deal 100 physical damage in melee.",
            "Use a throwing knife if melee cannot reach.", "Throwing Knife"),
        ["Throwing Knife"] = ("Deal 100 physical damage at range.",
            "Crosscut still requires melee reach.", "Crosscut"),
        ["Caltrops"] = ("Hit the enemy front row for 40 physical damage.",
            "−5 Speed for 3 turns. Refreshes without stacking.", "Purify"),
        ["Plant the Flag!"] = ("Every turn, enable all equipped supports.",
            "A Hit that deals damage lowers the standard.", "Defend the Standard!"),
        ["Defend the Standard!"] = ("Other allies gain 10% Speed per bearer.",
            "Changes future gain, preserving Readiness.", "Speed"),
        ["Lead by Example"] = ("On acting, give adjacent allies 5 Readiness.",
            "Includes the first planting and every renewal.", "Plant the Flag!"),
        ["Take Cover!"] = ("Avoid the first area Hit before your next turn.",
            "A second Hit can still connect.", "Double volley"),
        ["Rally to Me!"] = ("Ally falls: +5% max and current HP, damage, Speed.",
            "Bearer falls: +10% even if spent. Bonuses multiply.", "Speed"),
        ["Volley"] = ("Deal 120 physical damage to every enemy.",
            "Each target checks its own defenses.", "Take Cover!"),
        ["Double volley"] = ("Two area Hits of 70 physical damage each.",
            "Take Cover! avoids one Hit.", "Take Cover!"),
        ["Benediction"] = ("Restore HP to another ally to grant 10 Readiness.",
            "Once per recipient per action, including reactions.", "Mercy"),
        ["Mercy"] = ("When damage leaves another ally alive below",
            "25% HP, heal them for 75. Starts ready.", "Divine Triage"),
        ["Divine Triage"] = ("Heal 50% more when the recipient is below",
            "half HP. Round halves up, even on reactions.", "Benediction"),
        ["Sanctuary"] = ("The next Hit deals at most 25% of max HP.",
            "A small or blocked Hit also spends the ward.", "Hit"),
        ["Purify"] = ("Remove one debuff. Prefer longest remaining,",
            "then most stacks, then most recent application.", "Poison"),
        ["Poison"] = ("20 magical damage per stack every 3s for 15s.",
            "Stacks refresh duration. Bypasses Hit defenses.", "Purify"),
        ["Spore dart"] = ("80 physical damage and 2 stacks of Poison.",
            "Reapplication keeps the next pulse on schedule.", "Poison"),
        ["Root crush"] = ("550 physical damage in melee.",
            "A single heavy Hit every 10 seconds.", "Sanctuary"),
        ["Plate Armor"] = ("Prevent 50 damage per physical Hit after other",
            "mitigation. Magic and non-Hit damage bypass it.", "Hit"),
        ["Hit"] = ("A direct impact, even if it deals zero damage.",
            "Damage over time does not count as a Hit.", "Plate Armor"),
        ["Shield Bash"] = ("Deal 150 physical damage in melee. Remove 25",
            "Readiness even if the Hit deals no damage.", "Speed"),
        ["Crosscut"] = ("Requires a melee basic attack. Strike the same",
            "target twice with it at 75% damage per attack.", "Hit"),
        ["Defensive Formation"] = ("Adjacent allies take 15% less for 3 Hits. You",
            "gain 15% per adjacent ally for your next 3 Hits.", "Hit"),
        ["Interpose"] = ("Split a Hit against an adjacent ally. You each",
            "deal +20% on your next offensive action.", "Hit"),
        ["Tempered Steel"] = ("Add 25% of damage prevented to your next",
            "attack, even if it comes from a reaction.", "Plate Armor"),
        ["Prescience"] = ("Choose the best unspent slot for your job.",
            "The chosen slot is spent until the cycle ends.", "Foresight"),
        ["Mend"] = ("Restore up to 300 HP to an ally immediately.",
            "Targets the lowest wounded HP percentage.", "Speed"),
        ["Strike"] = ("Physical melee. Deals 100% Power.",
            "When screened, a failed fallback costs a turn.", "Formation"),
        ["Light bolt"] = ("Ranged magic. Deals 100% Power.",
            "The Cleric also uses it when a skill fails.", "Speed"),
        ["Formation"] = ("Front units screen allies directly behind them.",
            "Melee targets the nearest lane, left on ties.", "Speed"),
        ["Speed"] = ("Gain Speed in Readiness per 3s. Act at 100.",
            "Faster units resolve first on a shared tick.", "Priority"),
        ["Priority"] = ("Speed ties use a seeded draw.",
            "Each unit chooses on its own turn.", "Speed"),
        ["Bell strike"] = ("A melee blow for 400 damage.", "Speed 33. First blow at 9 seconds.", "Speed"),
        ["Guard's blow"] = ("A melee blow for 400 damage.", "The guard acts every 3.75 seconds.", "Speed")
    };

    private void Pin(string term)
    {
        if (glossary.Contains(term))
            glossary.RemoveRange(glossary.IndexOf(term), glossary.Count - glossary.IndexOf(term));
        glossary.Add(term);
        if (glossary.Count > 4) glossary.RemoveAt(0);
    }

    private readonly List<Rect2> pinnedCards = [];

    private void Tooltip()
    {
        bool pinned = glossary.Count > 0;
        string[] terms = pinned ? [.. glossary] : [hover!];
        for (int i = 0; i < terms.Length; i++)
        {
            var term = terms[i];
            var info = Definitions[term];
            int x = 138 + i * 24, y = 154 + i * 123;
            var card = new Rect2(x, y, 525, 178);
            Box(card, Ink, Gold);
            Text(x + 19, y + 36, term, 25, Gold, true);
            Text(x + 19, y + 70, info.First, 17, Ivory);
            Text(x + 19, y + 98, info.Second, 17, Muted);
            if (pinned)
            {
                pinnedCards.Add(card);
                int depth = i;
                buttons.Add((card, () => { }, null));
                Button(x + 18, y + 119, 250, $"Explore   /   {info.Next}", () => Pin(info.Next));
                Button(x + 441, y + 12, 68, "Back", () => glossary.RemoveRange(depth, glossary.Count - depth));
            }
            else Text(x + 19, y + 147, $"Right-click to pin and explore {info.Next}", 16, Mint);
        }
    }

    private async void Smoke()
    {
        try
        {
            async System.Threading.Tasks.Task Capture(string name)
            {
                QueueRedraw();
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                if (DisplayServer.GetName() == "headless") return;
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                var path = "user://" + name + ".png";
                if (GetViewport().GetTexture().GetImage().SavePng(path) != Error.Ok)
                    throw new InvalidOperationException(path);
            }

            void Check(bool ok, string stage)
            {
                if (!ok) throw new InvalidOperationException(stage);
            }
            await Capture("rotation");
            Check(preview != null, "Preview: " + problem);
            var first = Kit.Slots[0];
            void Mouse(int slot, bool down)
            {
                using var button = new InputEventMouseButton
                {
                    ButtonIndex = MouseButton.Left, Position = Card(slot).GetCenter(), Pressed = down
                };
                _Input(button);
            }
            Mouse(0, true);
            Mouse(3, false);
            await Capture("swapped");
            Check(Kit.Slots[3] == first && Kit.Slots[0] == null, "Drag");
            SaveCompany();
            Mouse(3, true);
            Mouse(3, false);
            Mouse(0, true);
            Mouse(0, false);
            Check(Kit.Slots[0] == first, "Click swap");
            LoadCompany();
            Check(Kit.Slots[3] == first, "Saved rotation");
            Click(new(780, 265), false);
            await Capture("skills");
            Check(page == 1, "Abilities");
            Click(new(1290, 266), false);
            await Capture("formation");
            Check(page == 3, "Formation");
            foreach (var foe in Enum.GetValues<Encounter>())
            {
                encounter = foe;
                Deploy();
                Check(replay != null, "Deploy " + foe);
                Seek(End);
                Edit();
            }
            Sample(0);
            await Capture("puzzle");
            Deploy();
            Check(replay?.Result == Outcome.OppositionWon, "Puzzle loss");
            Edit();
            Revise(Kit.Swap(0, 3));
            Deploy();
            Check(replay?.Result == Outcome.CompanyWon, "Puzzle win");
            Edit();
            Sample(4);
            await Capture("sample");
            Click(new(1230, 66), false);
            Check(replay != null, "Launch");
            Seek(Math.Min(150, End));
            await Capture("review");
            showHistory = true;
            await Capture("history");
            Seek(End);
            Edit();
            RestoreCompany();
            Check(Kit.Slots[3] == first, "Restoration");
            foreach (var opponent in Teams.All.Keys)
            {
                encounter = null;
                rival = opponent;
                Deploy();
                Check(replay != null, opponent);
                Edit();
            }
            company = Teams.Opening.Rotate();
            var before = company;
            seed = 42;
            SelectMember(0);
            await Capture("entry");
            Click(new(1210, 95), false);
            await Capture("foundry");
            Check(run != null && fieldSlots.Count > 0, "Embark");
            void Field(int i, bool down)
            {
                using var button = new InputEventMouseButton
                {
                    ButtonIndex = MouseButton.Left, Pressed = down, Position = fieldSlots[i].Area.GetCenter()
                };
                _Input(button);
            }
            var savedSlots = Kit.Slots;
            Field(0, true);
            Field(2, false);
            Check(Kit.Slots[2] == savedSlots[0], "Field drag");
            Field(0, true); Field(0, false); Field(2, true); Field(2, false);
            Check(Kit.Slots.SequenceEqual(savedSlots), "Field click");
            var pos = Person.Position!.Value;
            Click(new(115 + 128*((pos.Lane+1)%3), 255), false);
            Check(Person.Position != pos, "Field move");
            Click(new(115 + 128*pos.Lane, 255 + 92*(int)pos.Rank), false);
            for (int wave = 0; wave < 4; wave++)
            {
                Check(run!.Index == wave, "Progress");
                FightWave();
                if (wave == 3)
                {
                    selected = 20;
                    Seek(60);
                    await Capture("bellmaker");
                }
                Advance();
                Check(Tick == End && replay != null, "Skip");
                Advance();
            }
            await Capture("foundry-results");
            Check(run!.Stage == JourneyStage.Complete, "Clear");
            Leave();
            Check(ReferenceEquals(before, company), "Workshop restored");
            Sample(0);
            Sample(Array.FindIndex(Samples.List, t => t.Name == "Relay"));
            var trial = company;
            Embark();
            run!.Swap(1, 0, 2);
            Leave();
            Check(ReferenceEquals(company, trial) && seed == 45, "Withdrawal");
            foreach (int change in new[] { 0, 1, 2 })
            {
                Embark();
                for (int wave = 0; wave < 4; wave++)
                {
                    if (wave == 3 && change == 1) run!.Swap(company.Members.Single(m => m.Name == "Agnes").Id, 0, 2);
                    if (wave == 3 && change == 2) run!.Place(company.Members.Single(m => m.Name == "Mathilde").Id, new(0, Rank.Back));
                    FightWave();
                    Advance();
                    Advance();
                }
                Check(run!.Stage == (change == 0 ? JourneyStage.Defeat : JourneyStage.Complete), "Relay adjustment");
                Leave();
            }
            RestoreCompany();
            await Capture("workshop-entry");
            Click(new(530,100), false);
            Check(Samples.List[sampleIndex].Name == "Relay", "Direct Relay");
            RestoreCompany();
            var lab = company;
            Storage.SaveCampaign(CampaignPath, Campaign.Start());
            await Capture("campaign-entry");
            Click(new(1010,100), false);
            await Capture("company-hall");
            Check(onMap && company.Members.Length == 6, "Campaign");
            Click(new(1190,65), false);
            await Capture("campaign-roster");
            Click(new(1250,175), false);
            Check(member == 5, "Reserve selected");
            Click(new(1210,55), false);
            await Capture("contracts");
            Click(new(1250,410), false);
            for (int wave = 0; wave < 3; wave++)
            {
                FightWave();
                Advance();
                Advance();
            }
            Check(trip?.Run.Stage == JourneyStage.Defeat, "Garden starter defeat");
            Leave();
            ExitCampaign();
            OpenCampaign();
            await Capture("garden-loss");
            Click(new(1020,410), false);
            await Capture("journal-loss");
            Check(journalIndex == 2 && journal == Contracts.GardenTrial, "Journal after loss");
            Click(new(162,637), false);
            var snapshot = System.IO.File.ReadAllText(CampaignPath);
            for (int attempt = 0; attempt < 2; attempt++)
            {
                Check(Practicing && run!.WaveSeed == 44, "Practice seed");
                FightWave();
                Advance();
                Advance();
            }
            Leave();
            Check(snapshot == System.IO.File.ReadAllText(CampaignPath), "Practice isolation");
            CloseNotes();
            SelectMember(1);
            var purify = Catalog.Skill("purify");
            UpdatePerson(Person.Train(purify) with { Current = Kit.Toggle(purify).Rotate() });
            ToMap();
            Travel(Contracts.GardenTrial);
            for (int wave = 0; wave < 3; wave++)
            {
                FightWave();
                Check(replay?.Result == Outcome.CompanyWon, "Purify route");
                Advance();
                Advance();
            }
            Leave();
            SelectMember(1);
            UpdatePerson(Person.Train(purify) with { Current = Kit.Toggle(purify).Rotate() });
            ToMap();
            await Capture("garden-win");
            Click(new(812,410), false);
            for (int wave = 0; wave < 3; wave++)
            {
                await Capture("sands-" + wave);
                Click(new(1260,65), false);
                Check(replay?.Result == Outcome.CompanyWon, "Sands " + wave);
                Advance();
                Advance();
            }
            await Capture("campaign-rewards");
            Check(trip!.Unlocked && saveProblem == "", "Sands reward");
            Click(new(126,696), false);
            await Capture("hall-cleared");
            Click(new(556,410), false);
            await Capture("journal-win");
            Click(new(178,628), false);
            await Capture("practice-sands");
            Click(new(140,256), false);
            Check(!Prior!.LastWin.All(p => company.Members.Single(m => m.Id == p.Id).Position == p.Cell), "Change field plan");
            Click(new(710,70), false);
            Check(Prior!.LastWin.All(p => company.Members.Single(m => m.Id == p.Id).Position == p.Cell), "Recall plan");
            FightWave();
            Check(replay?.Result == Outcome.CompanyWon, "Rehearse win");
            Advance();
            Advance();
            Leave();
            CloseNotes();
            await Capture("hall-cleared");
            Click(new(118,580), false);
            await Capture("training");
            Click(new(1070,505), false);
            Check(Person.Learned.Contains("crosscut"), "Training");
            ToMap();
            ExitCampaign();
            Check(ReferenceEquals(lab, company), "Campaign isolation");
            OpenCampaign();
            Check(campaign!.Available(Job.Thief) && Person.Learned.Contains("crosscut"), "Saved campaign");
            UpdatePerson(Person.Train(Catalog.Skill("crosscut")));
            ToMap();
            foreach (int index in new[] { 1, 3 })
            {
                await Capture("hall-unlocked");
                Click(new(90 + index%3*452, 583 + index/3*108), false);
                await Capture("switch-training");
                Click(new(550, 260), false);
                await Capture("switch-career");
                Click(new(560, 605), false);
                await Capture("switch-job");
                Click(new(450, 550), false);
                Check(Kit.Primary == Job.Thief && member == index, "Assign unlocked job");
                ToMap();
            }
            await Capture("second-contract");
            Click(new(358, 410), false);
            for (int wave = 0; wave < 4; wave++)
            {
                FightWave();
                Check(replay?.Result == Outcome.CompanyWon, "Unlocked job route " + wave);
                Advance();
                Advance();
            }
            Check(trip!.Unlocked && campaign.Victories.Length == 2, "Both jobs unlocked");
            Leave();
            await Capture("milestone-four");
            OpenJournal(Contracts.GardenTrial);
            await Capture("journal-garden");
            CloseNotes();
            Check(Contracts.All.All(campaign.Cleared), "Full completion");
            ExitCampaign();
            GD.Print("PRACTICE PASS");
            GetTree().Quit();
        }
        catch (Exception e)
        {
            GD.PrintErr(e);
            GetTree().Quit(1);
        }
    }
}
