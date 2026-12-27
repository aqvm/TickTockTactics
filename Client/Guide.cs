using Godot;
using TickTockTactics;
using static TickTockTactics.BellTolls;

public partial class Practice
{
    private static readonly Dictionary<string, (string First, string Second, string Next)> Definitions = new()
    {
        ["Temporal Strikes"] = ("Damaging Hits remove 5 Readiness each.",
            "Redirected shares and Poison do not count.", "Speed"),
        ["Temporal Pulse"] = ("Ranged magical Hit for 100% Power.",
            "A Chronomancer removes 5 Readiness on damage.", "Temporal Strikes"),
        ["Hasten"] = ("Other allies gain half their Power as Speed.",
            "Ends on each ally’s next turn. Does not stack.", "Speed"),
        ["Future Focus"] = ("Halve damage to yourself and one other ally.",
            "Ends on your next turn or a damaging Hit on you.", "Hit"),
        ["A Stitch in Time"] = ("Cast twice in a row without taking damage.",
            "Block the next 9 damage instances across the party.", "Stitch wards"),
        ["Stitch wards"] = ("Shared wards prevent deaths first, then damage.",
            "Use all nine before beginning another Stitch.", "A Stitch in Time"),
        ["Time Stop"] = ("A lethal magical Hit freezes another ally",
            "for 1.05s instead of hurting them.", "Stasis"),
        ["Stasis"] = ("Cannot act, react, gain Readiness or be affected.",
            "Keeps its cell. The unit’s timers pause.", "Time Stop"),
        ["Foresight"] = ("Test now and until your next turn. Units with",
            "predictive orders stay passive in this future.", "Prescience"),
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
        ["Opportunist"] = ("After damage leaves a foe below 30% HP,",
            "use a legal basic attack. Can spend Steel.", "Tempered Steel"),
        ["Smoke Bomb"] = ("Swap with the ally directly behind you.",
            "Both hide. One bomb per fighter per battle.", "Stealth"),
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
            "25% HP, heal them for 150. Starts ready.", "Divine Triage"),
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
        ["Prescience"] = ("Unlock Foresight on each tactical condition.",
            "In the tutorial this adds a predictive Mend order.", "Foresight"),
        ["Mend"] = ("Restore up to 300 HP to an ally immediately.",
            "With foresight, prioritize the first predicted death.", "Speed"),
        ["Strike"] = ("Physical melee. Tutorial 150, workshop 200.",
            "When screened, a failed fallback costs a turn.", "Formation"),
        ["Light bolt"] = ("Ranged magic. Tutorial 50, workshop 100.",
            "If no rule applies, the Cleric uses this attack.", "Speed"),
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

            await Capture("setup");
            void Check(bool ok)
            {
                if (!ok) throw new InvalidOperationException("Practice check failed");
            }
            Click(new(1230, 66), false);
            Check(replay?.Result == Outcome.OppositionWon);
            Seek(60);
            await Capture("loss");
            Edit();
            await Capture("orders");
            Click(new(1010, 250), false);
            Check(plan.Premonition);
            await Capture("seer");
            Click(new(978, 349), true);
            await Capture("pinned");
            Click(new(200, 290), false);
            Check(glossary.Count == 2);
            await Capture("nested");
            Begin();
            Check(replay?.Result == Outcome.CompanyWon);
            Seek(43);
            await Capture("prediction");
            Seek(End);
            await Capture("win");
            Edit();
            SetPlan(PracticePlan.Initial);
            await Capture("retry");
            Click(new(980, 347), false);
            Begin();
            Check(replay?.Result == Outcome.CompanyWon && replay.ForecastCount == 0);
            Seek(50);
            await Capture("wounded");
            Click(new(366, 843), false);
            Check(Tick == 51);
            Click(new(466, 843), false);
            Check(speed == 2);
            Click(new(1240, 67), false);
            await Capture("edit");
            Click(new(1230, 192), false);
            await Capture("move");
            Click(new(200, 646), false);
            Check(plan.ClericCell == new Cell(0, Rank.Back));
            SetPlan(PracticePlan.Initial);
            Support();
            Change(plan.ClericOrders.Add(Instruction.Predict));
            Support();
            Check(!plan.ClericOrders.Contains(Instruction.Predict));
            await Capture("tutorial");
            Click(new(900, 40), false);
            Check(lab);
            await Capture("career");
            async System.Threading.Tasks.Task Tap(int x, int y)
            {
                Click(new(x, y), false);
                await Capture("step");
            }
            await Tap(1000, 604);
            await Capture("jobs");
            await Tap(480, 488);
            Check(Kit.Secondary == TickTockTactics.Workshop.Job.Mage);
            await Tap(780, 268);
            await Tap(970, 393);
            await Tap(1060, 509);
            await Tap(1260, 509);
            Check(Kit.Actives.Contains("firebolt"));
            await Capture("training");
            await Tap(1010, 262);
            await Tap(1190, 333);
            await Tap(540, 426);
            await Tap(908, 426);
            await Tap(908, 426);
            Check(Kit.Orders[0].When == Condition.BasicUnavailable);
            await Capture("tactics");
            await Tap(1280, 267);
            await Tap(900, 590);
            Check(Person.Position == new Cell(1, Rank.Back));
            await Capture("lineup");
            UpdatePerson(Person.Save("Screened"));
            await Tap(1025, 57);
            company = TickTockTactics.Workshop.Company.Start();
            await Tap(880, 57);
            Check(Person.Presets.ContainsKey("Screened"));
            await Tap(1260, 57);
            Check(replay != null && replay.Events.Any(e => e.Action == "Aether Rupture" && e.Kind == EventKind.Damage));
            Seek(31);
            await Capture("labfight");
            Edit();
            Check(lab);
            company = TickTockTactics.Workshop.Company.Start();
            SelectMember(0);
            page = 1;
            await Capture("knight");
            Click(new(550, 698), true);
            await Capture("steelTip");
            Click(new(200, 290), false);
            Check(glossary.SequenceEqual(new[] { "Tempered Steel", "Plate Armor" }));
            await Capture("steelArmor");
            glossary.Clear();
            for (int i = 1; i <= 4; i++)
            {
                int y = 429 + 62 * i + 18;
                await Tap(1050, y);
                await Tap(1250, y);
            }
            Check(Kit.Actives.Length == 3 && Kit.Supports.Contains("fort") && Kit.Reaction == "interpose");
            await Capture("knightKit");
            await Tap(1010, 260);
            await Tap(1200, 330);
            await Tap(540, 426);
            await Tap(540, 426);
            await Tap(908, 426);
            await Tap(1200, 330);
            await Tap(540, 474);
            Check(Kit.Orders[0].When == Condition.Unprotected && Kit.Orders[1].Action == "crosscut");
            await Tap(1280, 267);
            await Tap(535, 160);
            await Tap(1140, 432);
            await Tap(190, 160);
            Check(company.Members[1].Position == new Cell(2, Rank.Front));
            await Capture("knightFormation");
            await Tap(1260, 57);
            Check(replay != null && replay.Events.Any(e => e.Kind == EventKind.Protection)
                && replay.Events.Any(e => e.Action == "Crosscut") && replay.Events.Any(e => e.Action == "Interpose"));
            Seek(60);
            await Capture("knightReplay");
            await Tap(1100, 640);
            Check(inspected is { Amount: 120, Detail: { Redirected: true, Share: 200, PercentBlocked: 30, ArmorBlocked: 50 } });
            await Capture("knightDamage");
            Edit();
            await Capture("afterKnight");
            await Tap(520, 264);
            await Tap(600, 604);
            await Capture("jobCompatibility");
            await Tap(480, 488);
            Check(!Kit.Actives.Contains("crosscut") && message.Contains("Crosscut"));
            await Tap(1000, 604);
            await Tap(480, 298);
            await Tap(780, 268);
            await Tap(1250, 509);
            Check(!Kit.Actives.Contains("crosscut") && message.Contains("Magic Bolt"));
            await Tap(1250, 449);
            Check(Kit.Actives.Contains("slam"));
            await Tap(1010, 262);
            Check(Kit.Orders.Any(t => t.Action == "crosscut"));
            await Tap(1320, 426);
            await Tap(1320, 426);
            await Tap(1200, 330);
            await Tap(540, 426);
            await Tap(780, 268);
            Check(Kit.Orders.Single().Action == "slam" && !Person.Issues().Any());
            await Capture("mageKnight");
            await Tap(1260, 57);
            Check(replay != null && replay.Events.Any(e => e.Kind == EventKind.ReadinessLost && e.Actor == 1));
            Edit();
            company = TickTockTactics.Workshop.Company.Start();
            SelectMember(1);
            page = 1;
            await Capture("cleric");
            for (int i = 1; i <= 4; i++)
            {
                await Tap(1050, 447 + i * 62);
                await Tap(1250, 447 + i * 62);
            }
            Check(Kit.Reaction == "recover" && Kit.Supports.Contains("triage") && Kit.Actives.Length == 3);
            await Tap(1180, 833);
            await Capture("clericKit");
            await Tap(1010, 262);
            await Tap(1200, 330);
            await Tap(540, 474);
            Check(Kit.Orders[1].Action == "purify");
            await Tap(1260, 57);
            Check(grotto && replay != null && replay.Events.Any(e => e.Kind == EventKind.Purified));
            Seek(23);
            await Capture("grotto");
            Seek(27);
            await Capture("purify");
            var heal = replay!.Events.First(e => e.Healing?.Triage == true);
            Seek(heal.Tick);
            inspected = heal;
            await Capture("triage");
            Edit();
            company = TickTockTactics.Workshop.Company.Start();
            SelectMember(2);
            page = 1;
            await Capture("herald");
            for (int i = 1; i <= 3; i++)
            {
                await Tap(1050, 447 + i * 62);
                await Tap(1250, 447 + i * 62);
            }
            await Tap(1180, 833);
            Check(barrage && Kit.Supports.Length == 3 && Kit.Reaction == "rally-to-me");
            await Capture("heraldKit");
            await Tap(1010, 262);
            await Capture("standard");
            await Tap(1280, 267);
            await Tap(540, 590);
            await Tap(1025, 57);
            company = TickTockTactics.Workshop.Company.Start();
            await Tap(880, 57);
            Check(company.Members[2].Current.Supports.Length == 3);
            await Tap(1260, 57);
            Check(replay != null && replay.Events.Any(e => e.Kind == EventKind.Avoided && e.Target == 5)
                && replay.Events.Any(e => e.Kind == EventKind.Interrupted && e.Target == 5));
            Seek(34);
            await Capture("volley");
            await Tap(160, 625);
            await Capture("heraldRaised");
            Seek(65);
            await Capture("heraldLowered");
            Edit();
            company = company.Place(2, null);
            SelectMember(2);
            page = 1;
            await Capture("testRally");
            await Tap(1250, 568);
            Check(!Kit.Supports.Contains("cover"));
            await Tap(1260, 57);
            var farewell = replay!.Events.First(e => e.Kind == EventKind.Rally && e.Amount == 10);
            Seek(farewell.Tick);
            await Capture("beforeRally");
            await Tap(1070, 640);
            Check(inspected == farewell);
            await Capture("rally");
            Edit();
            company = TickTockTactics.Workshop.Company.Start();
            encounter = TickTockTactics.Workshop.Encounter.Bell;
            SelectMember(0);
            page = 0;
            await Capture("beforeThief");
            await Tap(600, 604);
            await Tap(480, 550);
            Check(Kit.Primary == TickTockTactics.Workshop.Job.Thief);
            await Tap(780, 268);
            for (int i = 1; i <= 4; i++)
            {
                await Tap(1050, 447 + i * 62);
                await Tap(1250, 447 + i * 62);
            }
            Check(Kit.Supports.Contains("hood") && Kit.Reaction == "counter" && Kit.Actives.Length == 3);
            await Capture("thiefKit");
            await Tap(1010, 262);
            await Tap(1190, 333);
            await Tap(540, 426);
            await Tap(1190, 333);
            Check(Kit.Orders[0].Action == "smoke" && Kit.Orders[1].Action == "cut");
            await Capture("thiefOrders");
            await Tap(1260, 57);
            Seek(20);
            Check(replay!.Frames[20].Units.Count(s => s.Stealth) == 2 && PositionAt(Actor(1)).Rank == Rank.Back);
            await Capture("smokeSwap");
            Seek(40);
            var knife = replay.Events.First(e => e.Kind == EventKind.Damage && e.Actor == 1 && e.Tick == 40);
            Check(knife.Weapon == "Throwing Knife" && knife.Detail!.Backstab);
            inspected = knife;
            await Capture("knife");
            Seek(0);
            Check(PositionAt(Actor(1)).Rank == Rank.Front);
            Edit();
            company = TickTockTactics.Workshop.Company.Start().Place(6, new(0, Rank.Back)).Place(5, new(2, Rank.Back));
            SelectMember(3);
            page = 1;
            encounter = TickTockTactics.Workshop.Encounter.Barrage;
            await Capture("beforeMage");
            await Tap(1180, 833);
            for (int i = 1; i <= 4; i++)
            {
                await Tap(1050, 447 + i * 62);
                await Tap(1250, 447 + i * 62);
            }
            Check(sands && Kit.Supports.Contains("focus") && Kit.Reaction == "snare");
            await Capture("mageKit");
            await Tap(1010, 262);
            await Tap(1190, 333);
            await Tap(540, 426);
            for (int i = 0; i < 6; i++) await Tap(910, 426);
            Check(Kit.Orders[0].When == Condition.AreaCount && Kit.Orders[0].Threshold == 3);
            await Tap(1190, 333);
            await Capture("mageOrders");
            await Tap(1260, 57);
            Check(replay!.Events.Any(e => e.Kind == EventKind.Reaction && e.Action == "Spell Snare" && e.Target == 8));
            Seek(24);
            selected = 6;
            await Capture("snare");
            var focused = replay.Events.First(e => e.Kind == EventKind.Damage && e.Focused);
            Seek(focused.Tick);
            inspected = focused;
            await Capture("sands");
            // Three enemies can remain in one square throughout this fight.
            // Use a second loadout so the Battery path is exercised independently.
            Edit();
            await Capture("mageRetry");
            await Tap(1320, 426);
            Check(Kit.Orders.Single().Action == "flare");
            await Tap(1260, 57);
            var chain = replay!.Events.First(e => e.Actor == 6 && e.Kind == EventKind.Damage &&
                e.Action == "Arcane Battery" && e.Chain);
            Seek(chain.Tick);
            inspected = chain;
            await Capture("battery");
            Edit();
            company = TickTockTactics.Workshop.Company.Start();
            SelectMember(1);
            page = 0;
            await Capture("beforeChrono");
            await Tap(600, 604);
            await Tap(490, 612);
            await Tap(780, 268);
            for (int i = 1; i <= 4; i++)
            {
                await Tap(1050, 447 + i * 62);
                await Tap(1250, 447 + i * 62);
            }
            await Tap(1180, 833);
            Check(ninth && Kit.Supports.Contains("sight") && Kit.Reaction == "stop");
            await Capture("chronoKit");
            await Tap(1010, 262);
            if (Kit.Orders.Length > 0) await Tap(1330, 426);
            await Tap(1190, 333);
            await Tap(540, 426);
            await Tap(910, 426);
            await Tap(1210, 426);
            await Tap(1190, 333);
            await Tap(540, 474);
            await Tap(540, 474);
            await Tap(1190, 333);
            Check(Kit.Orders[0].Foresight && Kit.Orders[1].Action == "stitch");
            await Capture("chronoOrders");
            await Tap(1260, 57);
            Check(replay!.ForecastCount > 0 && replay.Events.Any(e => e.Kind == EventKind.Stitched));
            Seek(replay.Events.First(e => e.Kind == EventKind.Stitched).Tick);
            selected = 2;
            await Capture("ninth");
            Edit();
            var beforeTrial = company;
            await Capture("beforeTrial");
            await Tap(551, 60);
            Check(original != null && Kit.IsHerald);
            await Capture("trial");
            foreach (var (name, moment) in new[] { ("council", 90), ("backfire", 60), ("smokeLoop", 40), ("oneSwap", 40), ("twoKnights", 90) })
            {
                await Tap(1260, 57);
                Seek(moment);
                await Capture(name);
                if (name == "twoKnights") Check(replay!.Result == Outcome.OppositionWon);
                if (name == "smokeLoop") Check(replay!.Events.Count(e => e.Kind == EventKind.Swap) == 4 &&
                    replay.Result != Outcome.Timeout);
                Edit();
                if (name == "backfire")
                {
                    company = company.Place(1, new(2, Rank.Front));
                    encounter = TickTockTactics.Workshop.Encounter.Sands;
                    Deploy();
                    Check(replay!.Result == Outcome.CompanyWon);
                    selected = 2;
                    Seek(140);
                    await Capture("sacrifice");
                    Seek(143);
                    await Capture("revenge");
                    Edit();
                    encounter = TickTockTactics.Workshop.Encounter.NinthBell;
                }
                await Capture("step");
                await Tap(1050, 60);
            }
            foreach (bool ward in new[] { true, false })
            {
                Check(Kit.Orders[0].Foresight);
                await Tap(1260, 57);
                Seek(ward ? 54 : 49);
                selected = 2;
                Check((replay!.Result == Outcome.CompanyWon) == !ward);
                await Capture(ward ? "earlyWard" : "earlyMend");
                Edit();
                await Capture("step");
                Check(lastTrial?.Counts[2][1] > 0);
                await Capture("usage");
                await Tap(1210, 426);
                Check(!Kit.Orders[0].Foresight);
                await Tap(1260, 57);
                Check((replay!.Result == Outcome.CompanyWon) == ward);
                Edit();
                await Capture("step");
                if (ward) await Tap(1050, 60);
            }
            foreach (var name in new[] { "timeThieves", "fastFriends" })
            {
                await Tap(1050, 60);
                Check(encounter == null);
                await Tap(1260, 57);
                Check(replay!.Result == Outcome.CompanyWon);
                Seek(name == "timeThieves" ? 30 : 60);
                await Capture(name);
                Edit();
                await Capture("step");
            }
            await Tap(1050, 60);
            Check(sands && Person.Id == 5 && Kit.Orders[0].Threshold == 2);
            await Tap(1260, 57);
            Check(replay!.Result == Outcome.OppositionWon);
            Edit();
            await Capture("switchPoint");
            await Tap(1158, 426);
            Check(Kit.Orders[0].Threshold == 3);
            await Tap(1260, 57);
            Check(replay!.Result == Outcome.CompanyWon);
            Seek(84);
            selected = 5;
            await Capture("switchWin");
            Edit();
            await Capture("step");
            await Tap(710, 60);
            Check(original == null && ReferenceEquals(beforeTrial, company) && ninth && Kit.Primary == TickTockTactics.Workshop.Job.Chronomancer);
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
