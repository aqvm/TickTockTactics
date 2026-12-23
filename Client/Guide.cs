using Godot;
using TickTockTactics;
using static TickTockTactics.BellTolls;

public partial class Practice
{
    private static readonly Dictionary<string, (string First, string Second, string Next)> Definitions = new()
    {
        ["Premonition"] = ("Predict lethal damage up to one second ahead.",
            "Equipping adds a top Mend rule if space allows.", "Mend"),
        ["Mend"] = ("Restore up to 30 HP to an ally immediately.",
            "With foresight, prioritize the first predicted death.", "Speed"),
        ["Strike"] = ("Deal 15 melee damage to a reachable enemy.",
            "When screened, use Throw as the fallback.", "Formation"),
        ["Light bolt"] = ("Deal 5 ranged damage, even from the back.",
            "If no rule applies, the Cleric uses this attack.", "Speed"),
        ["Throw"] = ("Deal 4 damage to a foe in either rank.",
            "A screened Knight uses this as a fallback.", "Formation"),
        ["Formation"] = ("Front units screen allies directly behind them.",
            "Melee targets the nearest lane, left on ties.", "Speed"),
        ["Speed"] = ("Gain Speed each tick. A turn costs 1,200.",
            "Faster units resolve first on a shared tick.", "Priority"),
        ["Priority"] = ("At equal Speed, the earlier rule resolves first.",
            "Fallback goes last. Exact ties use a seeded draw.", "Speed"),
        ["Bell strike"] = ("A melee blow for 40 damage.", "The keeper acts every 3 seconds.", "Speed"),
        ["Guard's blow"] = ("A melee blow for 40 damage.", "The guard acts every 1.25 seconds.", "Speed")
    };

    private void Pin(string term)
    {
        if (glossary.Contains(term))
            glossary.RemoveRange(glossary.IndexOf(term), glossary.Count - glossary.IndexOf(term));
        glossary.Add(term);
        if (glossary.Count > 4) glossary.RemoveAt(0);
    }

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
