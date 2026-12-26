using Godot;
using TickTockTactics;
using System.Collections.Immutable;
using static TickTockTactics.BellTolls;

public partial class Practice : Node2D
{
    private PracticePlan plan = PracticePlan.Initial;
    private Battle setup = PracticePlan.Initial.Build();
    private Recording? replay;
    private double cursor;
    private int Tick => (int)cursor;
    private bool playing, dragging;
    private float speed = 1;
    private int selected = Cleric;
    private int moving;
    private readonly List<(Rect2 Area, Action Activate, string? Tip)> buttons = [];
    private readonly List<string> glossary = [];
    private string? hover;
    private Vector2 mouse;
    private int End => replay?.Frames[^1].Tick ?? 0;
    private Unit Actor(int id) => setup.Units.Single(u => u.Id == id);
    private string NameOf(int? id) => id == null ? "" : Actor(id.Value).Name;
    private const double SecondsPerTick = 3.0 / Battle.TicksPerSecond;
    private static string TimeAt(int tick) => $"{tick * SecondsPerTick:0.00}s";

    public override void _Ready()
    {
        InitWorkshop();
        if (OS.GetCmdlineUserArgs().Contains("--smoke")) Smoke();
    }

    private void Begin()
    {
        inspected = null;
        logOffset = 0;
        replay = Simulation.Run(setup);
        cursor = 0;
        moving = 0;
        selected = lab ? setup.Units.First(u => u.Side == Side.Company).Id : Cleric;
        playing = true;
        glossary.Clear();
    }

    private void Edit()
    {
        if (lab && replay != null) RememberOrders(replay, Tick);
        playing = false;
        replay = null;
        cursor = 0;
        selected = Cleric;
        if (lab) { setup = plan.Build(); message = "Practice finished. Revise the plan and try again."; }
        glossary.Clear();
    }

    private void SetPlan(PracticePlan next)
    {
        plan = next;
        setup = plan.Build();
        moving = 0;
    }

    private void Toggle()
    {
        inspected = null;
        logOffset = 0;
        if (Tick == End) cursor = 0;
        playing = !playing;
    }

    private void Seek(double next)
    {
        inspected = null;
        logOffset = 0;
        playing = false;
        cursor = Math.Clamp(next, 0, End);
    }

    public override void _Process(double delta)
    {
        if (playing)
        {
            cursor = Math.Min(End, cursor + delta / SecondsPerTick * speed);
            if (Tick == End) playing = false;
        }
        mouse = GetLocalMousePosition();
        if (dragging) Seek(Math.Round((mouse.X - 54) / 1332 * End));
        QueueRedraw();
    }

    private void Click(Vector2 point, bool pin)
    {
        var hit = buttons.LastOrDefault(b => b.Area.HasPoint(point));
        if (pin)
        {
            if (hit.Tip != null) Pin(hit.Tip);
        }
        else if (hit.Activate != null)
        {
            if (lab && replay == null && glossary.Count > 0 && !pinnedCards.Any(area => area.HasPoint(point))) glossary.Clear();
            hit.Activate();
        }
        else glossary.Clear();
    }

    public override void _Input(InputEvent ev)
    {
        if (lab && replay == null)
        {
            if (input.Visible) return;
            if (ev is InputEventKey { Pressed: true, Keycode: Key.Escape }) pickPrimary = null;
        }
        if (ev is InputEventMouseButton mb)
        {
            if (mb.Pressed && mb.ButtonIndex is MouseButton.Left or MouseButton.Right)
            {
                mouse = mb.Position;
                Click(mouse, mb.ButtonIndex == MouseButton.Right);
            }
            if (!mb.Pressed) dragging = false;
        }
        if (ev is not InputEventKey { Pressed: true } key) return;
        if (key.Keycode == Key.Escape)
        {
            if (glossary.Count > 0) glossary.RemoveAt(glossary.Count - 1);
            else moving = 0;
            return;
        }
        if (key.Keycode == Key.F1) Pin(hover ?? "Formation");
        if (glossary.Count > 0 && key.Keycode is Key.Enter or Key.KpEnter)
        {
            Pin(Definitions[glossary[^1]].Next);
            return;
        }
        if (lab && replay == null) return;
        if (replay == null)
        {
            if (key.Keycode == Key.Space && !key.Echo) Begin();
            return;
        }
        switch (key.Keycode)
        {
            case Key.Space when !key.Echo: Toggle(); break;
            case Key.Left: Seek(Tick - 1); break;
            case Key.Right: Seek(Tick + 1); break;
            case Key.Home: Seek(0); break;
            case Key.End: Seek(End); break;
            case Key.R when !key.Echo: Edit(); break;
        }
    }

    private static readonly Color Ink = new("0b121c"), Panel = new("121e2c"), Rim = new("304153"),
        Gold = new("f5c779"), Ivory = new("f4ecda"), Mint = new("72dfc5"), Red = new("f68f79"),
        Muted = new("a3b6c5"), Slate = new("1b2c40");
    private readonly SystemFont title = new() { FontNames = ["Georgia", "Cambria", "serif"] };
    private Font Sans => ThemeDB.FallbackFont;

    private void Text(float x, float y, string text, int size, Color color, bool serif = false) =>
        DrawString(serif ? title : Sans, new(x, y), text, HorizontalAlignment.Left, -1, size, color);

    private void Box(Rect2 r, Color fill, Color edge)
    {
        DrawRect(r, fill);
        DrawRect(r, edge, false, 1);
    }

    private void Button(float x, float y, float w, string label, Action click, bool primary = false,
        string? tip = null, float h = 40)
    {
        var area = new Rect2(x, y, w, h);
        bool hot = area.HasPoint(mouse);
        Box(area, primary ? (hot ? Ivory : Gold) : (hot ? Rim : Slate), hot || primary ? Gold : Rim);
        DrawString(Sans, new(x, y + h / 2 + 6), label, HorizontalAlignment.Center, w, Math.Clamp((int)((w - 8) * 17 / Math.Max(1, Sans.GetStringSize(label, fontSize: 17).X)), 11, 17),
            primary ? Ink : tip == null ? Ivory : Mint);
        buttons.Add((area, click, tip));
    }

    public override void _Draw()
    {
        pinnedCards.Clear();
        buttons.Clear();
        DrawRect(new(0, 0, 1440, 900), Ink);
        if (lab && replay == null) { WorkshopView(); return; }
        Text(48, 43, "T I C K   T O C K     /     T A C T I C S", 14, Gold);
        Text(46, 98, Briefing.Title, lab && sands ? 38 : 46, Ivory, true);
        int number = lab && encounter.HasValue ? (int)encounter.Value + 1 : 1;
        Text(440, 55, lab && encounter == null ? "TRIAL    /    RIVAL COMPANY" : $"PRACTICE    /    {number:D2}", 15, Mint);
        Text(440, 86, Briefing.Goal, 18, Ivory);
        if (replay == null) Button(836, 21, 277, "Character workshop", OpenLab);
        if (replay == null) Button(1154, 42, 238, "Begin battle    [Space]", Begin, true, h: 54);
        else Button(1154, 42, 238, "Revise orders    [R]", Edit, true, h: 54);
        Board();
        Box(new(836, 130, 556, 592), Panel, Rim);
        if (replay == null) Orders(); else Inspect();
        Footer();
        hover = buttons.LastOrDefault(b => b.Area.HasPoint(mouse)).Tip;
        if (glossary.Count > 0 || hover != null) Tooltip();
    }
}
