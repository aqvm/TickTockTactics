using Godot;
using TickTockTactics.Workshop;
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

    private Cell PositionAt(Unit u) => replay?.Frames[Tick].Units.Single(s => s.Id == u.Id).Cell ?? u.Cell;

    private void Board()
    {
        Box(new(48, 130, 758, 592), Panel, Rim);
        foreach (Side side in Enum.GetValues<Side>())
        foreach (Rank rank in Enum.GetValues<Rank>())
        for (int lane = 0; lane < 3; lane++)
        {
            var cell = new Cell(lane, rank);
            var r = Tile(side, cell);
            var u = setup.Units.FirstOrDefault(x => x.Side == side && PositionAt(x) == cell);
            bool friendly = side == Side.Company;
            var color = friendly ? Mint : Red;
            if (lane == 0) Text(54, r.Position.Y + 68, rank == Rank.Front ? "FRONT" : "BACK", 12, color);
            bool hot = r.HasPoint(mouse) && u != null;
            Box(r, u == null ? Ink : Ink.Lerp(color, .10f),
                hot || selected == u?.Id ? Gold : Rim);
            if (u == null)
            {
                DrawCircle(r.GetCenter(), 6, Rim, false, 1.5f);
                DrawLine(r.GetCenter() + Vector2.Left * 14, r.GetCenter() + Vector2.Right * 14, Rim);
                continue;
            }
            buttons.Add((r, () =>
            {
                inspected = null;
                selected = u.Id;
            }, null));
            var s = replay?.Frames[Tick].Units.Single(x => x.Id == u.Id);
            int maxHp = s?.MaxHp ?? u.MaxHp;
            int hp = s?.Hp ?? maxHp;
            int rate = s?.Speed ?? u.Speed;
            var p = r.Position;
            var flash = replay?.Events.LastOrDefault(e => e.Target == u.Id && e.Tick <= Tick && (inspected == null || inspected.ActionId == e.ActionId) &&
                cursor - e.Tick < 10 && e.Kind is EventKind.Damage or EventKind.Heal);
            float age = flash == null ? 1 : (float)(cursor - flash.Tick) / 10;
            var tint = flash?.Kind == EventKind.Heal ? Mint : Red;
            if (flash != null) DrawRect(r.Grow(-2), new Color(tint, .32f * (1 - age)));
            float bounce = flash == null ? 0 : MathF.Sin(age * Mathf.Pi) * 5;
            // Recruits can change jobs. The two tutorial IDs double as the
            // shield and mitre artwork keys, independent of recruit identity.
            int portrait = u.Benediction ? Cleric : u.PhysicalArmor > 0 ? Knight : u.Id;
            Portrait(p + new Vector2(38 + 6 * MathF.Sin(age * 6.28f), 49 + bounce), portrait,
                hp == 0 ? Rim : color, u.StandardBearer, s?.FlagRaised == true, u.Hooded, u.Backstab, u.ArcaneMastery, u.TemporalStrikes);
            if (s?.Collecting == true || s?.Feedback > 0)
                DrawArc(p + new Vector2(38, 49), 34, -.5f * Mathf.Pi, -.5f * Mathf.Pi + Mathf.Tau * Math.Min(1, (s.Feedback + 5) / 100f), 40, Gold, 3, true);
            if (s?.Frozen > 0) DrawRect(r.Grow(-2), new Color("77ddff44"));
            if (s?.Preparing == true) Text(p.X + 74, p.Y + 14, "Stitching", 12, Gold);
            else if (s?.Hasten > 0) Text(p.X + 74, p.Y + 14, $"+{s.Hasten} SPD", 12, Mint);
            if (s?.Stealth == true)
            {
                DrawDashedLine(p + new Vector2(8, 4), p + new Vector2(208, 4), Gold, 2, 7);
                Text(p.X + 14, p.Y + 16, "Hidden", 13, Gold);
            }
            Text(p.X + 76, p.Y + 32, u.Name, Math.Clamp((int)(118 * 21 / title.GetStringSize(u.Name, fontSize: 21).X), 12, 21), hp == 0 ? Muted : Ivory, true);
            Text(p.X + 76, p.Y + 57, hp == 0 ? "Fallen" : $"{hp} / {maxHp} HP", maxHp >= 1000 ? 14 : 16, color);
            DrawRect(new(p.X + 76, p.Y + 67, 122, 5), Rim);
            DrawRect(new(p.X + 76, p.Y + 67, 122f * hp / maxHp, 5), color);
            var gauge = s?.Gauge ?? u.OpeningGauge;
            var left = Math.Max(1, (Battle.FullGauge - gauge + rate - 1) / rate);
            var caption = replay == null ? $"Speed {u.Speed} ({Battle.FullGauge * SecondsPerTick / u.Speed:F2}s)" :
                hp == 0 ? "" : s?.Frozen > 0 ? $"Stasis    {TimeAt(s.Frozen)}" : $"Ready {Battle.Readiness(gauge):0.#}    Next {TimeAt(Tick + left)}";
            Text(p.X + 12, p.Y + 104, caption, 14, Muted);
            if (hp > 0)
            {
                DrawRect(new(p.X + 12, p.Y + 113, 192, 4), Rim);
                DrawRect(new(p.X + 12, p.Y + 113, 192f * Math.Min(gauge, Battle.FullGauge) / Battle.FullGauge, 4), Gold);
            }
            if (s != null && hp > 0)
            {
                if (s.Poison is { } poison) Text(p.X + 8, p.Y + 87, $"Poison ×{poison.Stacks}", 12, Red);
                if (s.Slow != null || s.Haste)
                    Text(p.X + 152, p.Y + 16, s.Slow != null && s.Haste ? "±5 SPD" : s.Haste ? "+5 SPD" : "−5 SPD", 12, s.Slow != null ? Red : Mint);
                if (s.ExposurePercent != 100) Text(p.X + 78, p.Y + 87, s.ExposurePercent < 100 ? "Braced ×¼" : "Vent ×2", 12, Mint);
                if (s.ChargePercent != 100) Text(p.X + 150, p.Y + 87, "Stoke ×2", 12, Gold);
                if (s.HitsLeft > 0) Text(p.X + 80, p.Y + 87, $"−{s.Protection}% ×{s.HitsLeft}", 12, Mint);
                if (s.Sanctuary) Text(p.X + 142, p.Y + 87, "Sanctuary", 12, Gold);
            }
            if (u.Reaction != null && hp > 0) DrawCircle(p + new Vector2(202, 95), 5, s?.ReactionReady == false ? Rim : Gold);
            if (flash != null)
            {
                var delta = replay!.Events.Where(e => e.Kind == flash.Kind && e.ActionId == flash.ActionId &&
                    e.Target == u.Id).Sum(e => e.After - e.Before);
                var label = $"{delta:+0;-0;0}";
                float y = p.Y + 64 - 42 * age;
                DrawRect(new(p.X + 11, y - 20, 54, 26), Ink);
                DrawString(Sans, new(p.X + 11, y), label, HorizontalAlignment.Center, 54, 20, Ivory);
            }
        }
        DrawLine(new(112, 425), new(780, 425), Rim);
        for (int i = 0; i < 3; i++) DrawCircle(new(220 + 226 * i, 425), 4, Gold);
        if (replay != null)
        {
            var frame = replay.Frames[Tick];
            if (frame.EnemyStitches > 0) Wards(178, frame.EnemyStitches);
            if (frame.CompanyStitches > 0) Wards(610, frame.CompanyStitches);
            void Wards(int y, int count)
            {
                Text(54, y - 18, "WARDS", 12, Gold);
                Text(54, y + 3, $"×{count}", 20, Gold);
            }
            var area = inspected ?? replay.Events.LastOrDefault(e =>
                e.Kind == EventKind.Chosen && e.AreaStart != null && e.Tick <= Tick && Tick - e.Tick < 6);
            if (area?.AreaStart is int start)
            {
                var side = Actor(area.Actor).Side == Side.Company ? Side.Opposition : Side.Company;
                var rect = Tile(side, new(start, Rank.Front)).Merge(Tile(side, new(start + 1, Rank.Back)));
                DrawRect(rect.Grow(4), side == Side.Company ? Red : Gold, false, 2);
            }
            DrawImpacts();
        }
    }

    private void DrawImpacts()
    {
        foreach (var e in replay!.Events.Where(e => e.Tick <= Tick && cursor - e.Tick < 6 &&
                     (inspected == null || inspected.ActionId == e.ActionId) &&
                     e.Kind is EventKind.Heal or EventKind.Damage && e.Target != e.Actor).DistinctBy(e => (e.ActionId, e.Target, e.Chain)))
        {
            var actor = Actor(e.Actor);
            var target = Actor(e.Target!.Value);
            var origin = e.Chain && replay.Events.FirstOrDefault(x => x.ActionId == e.ActionId &&
                x.Kind is EventKind.Chosen or EventKind.Reaction or EventKind.FollowUp && x.Target != null)?.Target is int primary
                ? Actor(primary) : actor;
            var from = Tile(origin.Side, PositionAt(origin)).Position + new Vector2(38, 49);
            var to = Tile(target.Side, PositionAt(target)).Position + new Vector2(38, 49);
            var direction = from.DirectionTo(to);
            var color = e.Chain ? new Color("bb9dff") : e.Kind == EventKind.Heal ? Mint : actor.Side == Side.Company ? Gold : Red;
            float fade = 1 - (float)(cursor - e.Tick) / 6;
            if (e.Chain && from.Y == to.Y && from != to)
            {
                // Route sideways chains through the gutter above the health labels.
                float y = from.Y - 53;
                DrawPolyline([from + Vector2.Up * 32, new(from.X, y), new(to.X, y), to + Vector2.Up * 32],
                    new Color(color, fade), 2, true);
            }
            else if (e.Detail?.Hit != false && e.AreaStart == null && from != to) DrawLine(from + direction * 32, to - direction * 32, new Color(color, fade), 3, true);
            DrawArc(to, 32 + 10 * (1 - fade), 0, Mathf.Tau, 48, new Color(color, fade), e.Focused ? 5 : 3, true);
        }
    }

    // Heraldic silhouettes, drawn in local coordinates so they scale with the board.
    private void Portrait(Vector2 center, int id, Color c, bool herald = false, bool raised = false, bool hood = false, bool thief = false, bool mage = false, bool chrono = false)
    {
        DrawSetTransform(center);
        void Shape(Color color, params Vector2[] points) => DrawColoredPolygon(points, color);
        DrawCircle(Vector2.Zero, 31, Ink);
        DrawArc(Vector2.Zero, 31, 0, Mathf.Tau, 48, c, 1.5f, true);
        if (hood)
        {
            Shape(c, new(-24, 15), new(-15, -11), new(0, -24), new(15, -11), new(24, 15), new(0, 23));
            Shape(Ink, new(-14, 9), new(-10, -4), new(0, -12), new(10, -4), new(14, 9), new(0, 19));
            foreach (int sign in new[] { -1, 1 })
                DrawLine(new(sign * 8, 0), new(sign * 3, 2), Gold, 2, true);
            if (herald)
            {
                DrawLine(new(14, -23), new(14, 18), Ivory, 2);
                Shape(raised ? Gold : c, new(14, -22), new(28, -16), new(14, -10));
            }
        }
        else if (chrono)
        {
            foreach (int sign in new[] { -1, 1 })
            {
                DrawLine(new(-16, 20 * sign), new(16, 20 * sign), c, 3, true);
                Shape(c, new(-13, 16 * sign), new(13, 16 * sign), new(0, 0));
                Shape(Ink, new(-8, 14 * sign), new(8, 14 * sign), new(0, 4 * sign));
            }
            Shape(Gold, new(-9, 15), new(9, 15), new(0, 8));
            DrawCircle(Vector2.Zero, 3, Gold);
        }
        else if (mage)
        {
            DrawArc(Vector2.Zero, 17, 0, Mathf.Tau, 40, c, 1.5f, true);
            Shape(c, new(0,-26), new(5,-6), new(22,0), new(5,6), new(0,26), new(-5,6), new(-22,0), new(-5,-6));
            Shape(Ink, new(0,-11), new(5,0), new(0,11), new(-5,0));
            DrawCircle(Vector2.Zero, 3, Gold);
            foreach (int sign in new[] { -1, 1 })
                DrawCircle(new(12 * sign, -12 * sign), 3, Gold);
        }
        else if (run != null && id is 20 or 21)
        {
            // A press with a glowing billet under the hammer.
            DrawRect(new(-6, -23, 12, 10), c);
            Shape(c, new(-19,-14), new(19,-14), new(19,-4), new(11,3), new(-11,3), new(-19,-4));
            DrawRect(new(-10, 7, 20, 4), Gold);
            Shape(c, new(-19,13), new(19,13), new(12,20), new(-12,20));
        }
        else if (run != null && id == 22)
        {
            Shape(c, new(-17,7), new(-11,-11), new(-5,-3), new(3,-24), new(16,0), new(14,13), new(0,21), new(-11,17));
            Shape(Gold, new(-8,11), new(3,-5), new(8,11), new(0,18));
        }
        else if ((sands || ActiveContract == Contracts.Sands) && id == 8)
        {
            DrawCircle(Vector2.Zero, 19, c, false, 4, true);
            DrawArc(Vector2.Zero, 24, 0, Mathf.Pi, 24, Gold, 2, true);
            Shape(Gold, new(-5,0), new(0,-12), new(5,0), new(0,12));
        }
        else if (thief)
        {
            foreach (int sign in new[] { -1, 1 })
            {
                DrawLine(new(-sign * 17, 18), new(-sign * 9, 10), Gold, 4);
                DrawLine(new(-sign * 15, 4), new(-sign * 3, 16), Gold, 3);
                Shape(c, new(-sign * 12, 6), new(sign * 18, -19), new(-sign * 5, 13));
            }
        }
        else if (herald)
        {
            var cloth = raised ? Gold : c;
            DrawLine(new(-11, -19), new(-11, 20), Ivory, 3);
            DrawCircle(new(-11, -20), 3, Gold);
            if (raised)
            {
                Shape(cloth, new(-9, -16), new(21, -16), new(13, -5), new(21, 6), new(-9, 6));
                Shape(Ink, new(2, -11), new(7, -5), new(2, 1), new(-3, -5));
            }
            else Shape(cloth, new(-9, -8), new(4, -3), new(6, 18), new(-2, 13), new(-9, 19));
        }
        else if (run == null && barrage && id is Guard or Keeper)
        {
            DrawArc(new(-9, 0), 21, -Mathf.Pi / 2, Mathf.Pi / 2, 30, c, 3, true);
            DrawLine(new(-9,-21), new(-9,21), c, 1);
            foreach (var y in id == Guard ? new[] { 0 } : new[] { -6, 6 })
            {
                DrawLine(new(-20,y), new(17,y), Gold, 2);
                Shape(Gold, new(15,y-4), new(23,y), new(15,y+4));
            }
        }
        else if ((run == null && grotto || ActiveContract == Contracts.GardenTrial) && id == Keeper)
        {
            Shape(c, new(-23, 1), new(-19, -9), new(-10, -18), new(0, -21), new(10, -18),
                new(19, -9), new(23, 1), new(12, 5), new(-12, 5));
            Shape(c, new(-5, 7), new(5, 7), new(9, 19), new(0, 22), new(-9, 19));
            DrawCircle(new(-11, -5), 3, Ink);
            DrawCircle(new(2, -12), 4, Ink);
            DrawCircle(new(12, -4), 2, Ink);
        }
        else if ((run == null && grotto || ActiveContract == Contracts.GardenTrial) && id == Guard)
        {
            Shape(c, new(-20, -19), new(-7, -11), new(0, -23), new(7, -11), new(20, -19),
                new(10, 4), new(18, 18), new(5, 12), new(0, 23), new(-5, 12), new(-18, 18), new(-10, 4));
            DrawLine(new(-10, -4), new(-3, 0), Ink, 4);
            DrawLine(new(10, -4), new(3, 0), Ink, 4);
        }
        else if (id == Keeper)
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
