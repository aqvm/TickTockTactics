using Godot;
using TickTockTactics;
using static TickTockTactics.BellTolls;

public partial class Practice
{
    private static Rect2 Tile(Side side, Cell cell)
    {
        int row = (side, cell.Rank) switch
        {
            (Side.Opposition, Rank.Back) => 0,
            (Side.Opposition, Rank.Front) => 1,
            (Side.Company, Rank.Front) => 2,
            _ => 3
        };
        return new(112 + cell.Lane * 226, 145 + row * 138 + (row >= 2 ? 20 : 0), 216, 126);
    }

    private void Board()
    {
        Box(new(48, 130, 758, 592), Panel, Rim);
        foreach (Side side in Enum.GetValues<Side>())
        foreach (Rank rank in Enum.GetValues<Rank>())
        for (int lane = 0; lane < 3; lane++)
        {
            var cell = new Cell(lane, rank);
            var r = Tile(side, cell);
            var u = setup.Units.FirstOrDefault(x => x.Side == side && x.Cell == cell);
            bool friendly = side == Side.Company;
            var color = friendly ? Mint : Red;
            if (lane == 0) Text(54, r.Position.Y + 68, rank == Rank.Front ? "FRONT" : "BACK", 12, color);
            bool canPlace = moving != 0 && friendly;
            bool hot = r.HasPoint(mouse) && (u != null || canPlace);
            Box(r, u == null ? Ink : Ink.Lerp(color, .10f),
                hot || selected == u?.Id ? Gold : canPlace ? Mint : Rim);
            if (u == null)
            {
                DrawCircle(r.GetCenter(), 6, canPlace ? Mint : Rim, false, 1.5f);
                DrawLine(r.GetCenter() + Vector2.Left * 14, r.GetCenter() + Vector2.Right * 14, Rim);
                if (canPlace) buttons.Add((r, () => SetPlan(plan.Place(moving, cell)), null));
                continue;
            }
            buttons.Add((r, () =>
            {
                if (canPlace) SetPlan(plan.Place(moving, cell));
                else if (friendly || replay != null)
                {
                    selected = u.Id;
                    moving = 0;
                }
                else Pin("Formation");
            }, null));
            var s = replay?.Frames[Tick].Units.Single(x => x.Id == u.Id);
            int hp = s?.Hp ?? u.MaxHp;
            var p = r.Position;
            var flash = replay?.Events.LastOrDefault(e => e.Target == u.Id && e.Tick <= Tick &&
                cursor - e.Tick < 10 && e.Kind is EventKind.Damage or EventKind.Heal);
            float age = flash == null ? 1 : (float)(cursor - flash.Tick) / 10;
            var tint = flash?.Kind == EventKind.Heal ? Mint : Red;
            if (flash != null) DrawRect(r.Grow(-2), new Color(tint, .32f * (1 - age)));
            float bounce = flash == null ? 0 : MathF.Sin(age * Mathf.Pi) * 5;
            Portrait(p + new Vector2(38 + 6 * MathF.Sin(age * 6.28f), 49 + bounce), u.Id,
                hp == 0 ? Rim : color);
            Text(p.X + 76, p.Y + 32, u.Name, 21, hp == 0 ? Muted : Ivory, true);
            Text(p.X + 76, p.Y + 57, hp == 0 ? "Fallen" : $"{hp} / {u.MaxHp} HP", 16, color);
            DrawRect(new(p.X + 76, p.Y + 67, 122, 5), Rim);
            DrawRect(new(p.X + 76, p.Y + 67, 122f * hp / u.MaxHp, 5), color);
            var gauge = s?.Gauge ?? u.OpeningGauge;
            var left = Math.Max(0, (Battle.FullGauge - gauge + u.Speed - 1) / u.Speed);
            var caption = replay == null ? $"Speed {u.Speed}   /   {TimeAt(left)}" :
                hp == 0 ? "" : $"Speed {u.Speed}    Next {TimeAt(Tick + left)}";
            Text(p.X + 12, p.Y + 102, caption, 15, Muted);
            if (hp > 0)
            {
                DrawRect(new(p.X + 12, p.Y + 113, 192, 4), Rim);
                DrawRect(new(p.X + 12, p.Y + 113, 192f * gauge / Battle.FullGauge, 4), Gold);
            }
            if (flash != null)
                Text(p.X + 14, p.Y + 70 - 50 * age, $"{flash.After - flash.Before:+0;-0;0}", 24, Ivory);
        }
        DrawLine(new(112, 425), new(780, 425), Rim);
        for (int i = 0; i < 3; i++) DrawCircle(new(220 + 226 * i, 425), 4, Gold);
        if (replay != null) DrawImpacts();
    }

    private void DrawImpacts()
    {
        foreach (var e in replay!.Events.Where(e => e.Tick <= Tick && cursor - e.Tick < 6 &&
                     e.Kind is EventKind.Heal or EventKind.Damage && e.Target != e.Actor))
        {
            var actor = Actor(e.Actor);
            var target = Actor(e.Target!.Value);
            var from = Tile(actor.Side, actor.Cell).Position + new Vector2(38, 49);
            var to = Tile(target.Side, target.Cell).Position + new Vector2(38, 49);
            var direction = from.DirectionTo(to);
            var color = e.Kind == EventKind.Heal ? Mint : actor.Side == Side.Company ? Gold : Red;
            float fade = 1 - (float)(cursor - e.Tick) / 6;
            DrawLine(from + direction * 32, to - direction * 32, new Color(color, fade), 3, true);
            DrawArc(to, 32 + 10 * (1 - fade), 0, Mathf.Tau, 48, new Color(color, fade), 3, true);
        }
    }

    // Four heraldic silhouettes, drawn in local coordinates so they scale with the board.
    private void Portrait(Vector2 center, int id, Color c)
    {
        DrawSetTransform(center);
        void Shape(Color color, params Vector2[] points) => DrawColoredPolygon(points, color);
        DrawCircle(Vector2.Zero, 31, Ink);
        DrawArc(Vector2.Zero, 31, 0, Mathf.Tau, 48, c, 1.5f, true);
        if (id == Keeper)
        {
            DrawCircle(new(0, -18), 6, Gold, false, 3);
            DrawCircle(new(0, 14), 5, Gold);
            Shape(c, new(-21, 13), new(-15, 5), new(-12, -9), new(0, -17),
                new(12, -9), new(15, 5), new(21, 13));
            DrawLine(new(-15, 7), new(15, 7), Ink, 3);
        }
        else if (id == Cleric)
        {
            Shape(c, new(0, -25), new(18, -5), new(22, 18), new(0, 24), new(-22, 18), new(-18, -5));
            Shape(Ink, new(0, -15), new(14, 4), new(0, 18), new(-14, 4));
            DrawLine(new(0, -6), new(0, 11), Gold, 3);
            DrawLine(new(-6, 1), new(6, 1), Gold, 3);
        }
        else
        {
            Shape(c, new(-17, -13), new(0, -21), new(17, -13), new(15, 12), new(0, 23), new(-15, 12));
            if (id == Knight)
            {
                DrawLine(new(-15, -3), new(15, -3), Ink, 5);
                DrawLine(new(0, -3), new(0, 19), Ink, 5);
                DrawLine(new(0, -22), new(0, -9), Gold, 4);
            }
            else
                Shape(Ink, new(-12, -8), new(0, -1), new(12, -8), new(10, 4), new(0, 12), new(-10, 4));
        }
        DrawSetTransform(Vector2.Zero);
    }
}
