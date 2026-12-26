using Godot;
using TickTockTactics;
using TickTockTactics.Workshop;

public partial class Practice
{
    private void Abilities()
    {
        Text(492, 345, "Job training", 29, Ivory, true);
        Text(1080, 344, $"{Person.Remaining(school)} / {Person.Points[school]} job points", 18, Mint);
        foreach (var job in Enum.GetValues<Job>())
            Button(485 + (int)job * 148, 373, 144, job.ToString(), () => school = job, school == job);
        bool fullKit = Catalog.Skills.Count(s => s.School == school) >= 4;
        var primary = Catalog.Profile(Kit.Primary);
        int y = fullKit ? 429 : 445;
        foreach (var skill in Catalog.Skills.Where(s => s.School == school))
        {
            bool equipped = Kit.Actives.Contains(skill.Id) || Kit.Reaction == skill.Id || Kit.Supports.Contains(skill.Id);
            if (fullKit)
            {
                var area = new Rect2(488, y - 5, 510, 58);
                buttons.Add((area, () => { }, skill.Label));
                if (area.HasPoint(mouse)) DrawRect(area, Slate);
            }
            Text(496, y + 19, skill.Label, 20, fullKit ? Mint : Ivory);
            var basic = primary.Basic;
            var mismatch = skill.CompatibilityIssue(primary);
            if (mismatch != null)
                Text(636, y + 19, $"Needs {skill.RequiredBasic}   /   {basic.Name} is {basic.Target}", 15, Gold);
            var detail = skill.Reaction?.On is Trigger.Opportunity or Trigger.EnemyMoved && Kit.IsHerald ? "Reaction    /    No benefit here. Heralds have no basic attack." : $"{skill.Slot}    /    {skill.EffectText}";
            Text(496, y + 46, detail, Sans.GetStringSize(detail, fontSize: 16).X > 500 ? 14 : 16, Muted);
            if (skill.Cost > 0)
                Button(1010, y, 159, Person.Knows(skill) ? $"Refund {skill.Cost} JP" : $"Learn {skill.Cost} JP", () =>
                {
                    if (!Person.Knows(skill) && Person.Remaining(school) < skill.Cost) message = "Refund another skill first.";
                    else UpdatePerson(Person.Train(skill));
                });
            else Text(1040, y + 25, "Starter", 17, Muted);
            Button(1185, y, 178, equipped ? "Remove" : mismatch != null ? "Incompatible" : "Equip", () =>
            {
                if (!equipped && mismatch != null) message = mismatch;
                else if (!equipped && !Person.Knows(skill)) message = "Learn this ability first.";
                else if (!equipped && Kit.EquipIssue(skill) is string issue) message = issue;
                else if (!equipped && skill.Slot == Slot.Active && Kit.Actives.Length == 3) message = "Remove one active before adding another.";
                else Revise(Kit.Toggle(skill));
            }, equipped);
            y += fullKit ? 62 : 78;
        }
        if (fullKit)
        {
            Text(496, 762, "Hover a skill for details. Reactions refresh on every turn, including forfeits.", 16, Muted);
            return;
        }
        Text(496, 710, "Actives need a matching job. Reactions and supports travel between all jobs.", 17, Ivory);
        Text(496, 747, "Reactions start ready and refresh every turn, even on a forfeit.", 16, Muted);
    }

    private void StandardPanel()
    {
        Text(490, 349, "Plant the Flag!", 30, Ivory, true);
        Text(490, 389, "Every turn, raise or renew the standard. The Herald has no attack or editable orders.", 17, Muted);
        Text(490, 421, "A damaging Hit lowers the flag. Blocked Hits and Poison leave it flying.", 17, Muted);
        Text(490, 473, "WHILE RAISED", 15, Gold);
        for (int i = 0; i < 3; i++)
        {
            int y = 492 + i * 56;
            if (i >= Kit.Supports.Length)
            {
                Button(490, y, 265, "Choose a support", () => page = 1);
                continue;
            }
            var skill = Catalog.Skill(Kit.Supports[i]);
            Button(490, y, 265, skill.Label, () => { school = skill.School; page = 1; },
                tip: Definitions.ContainsKey(skill.Label) ? skill.Label : null);
            Text(778, y + 26, skill.Id switch
            {
                "sight" => "No benefit without authored tactics.",
                "hood" => "Opening only. Planting ends Stealth and never renews it.",
                "fort" => "Stores damage but the Herald has no attack to spend it.",
                _ => skill.EffectText
            }, 16, Ivory);
        }
        Text(490, 702, "EVEN WHEN LOWERED", 15, Gold);
        Text(490, 742, "Your reaction and personal trait remain available, even before the first planting.", 17, Ivory);
    }

    private (Company Team, Encounter? Foe, int Through, Dictionary<int, int[]> Counts)? lastTrial;

    // Only count the part of the replay the player reached. Key by the exact
    // immutable company so even a formation change invalidates the numbers.
    private void RememberOrders(Recording recording, int through)
    {
        var counts = company.Members.Where(r => r.Position != null)
            .ToDictionary(r => r.Id, r => new int[r.Current.Orders.Length + 1]);
        foreach (var e in recording.Events)
        {
            if (e.Tick > through) break;
            if (e.Kind == EventKind.Chosen && counts.TryGetValue(e.Actor, out var uses))
                uses[e.Rule]++;
        }
        lastTrial = (company, encounter, through, counts);
    }

    private void Tactics()
    {
        int[]? counts = null;
        if (lastTrial is { } previous && ReferenceEquals(previous.Team, company) && previous.Foe == encounter &&
            previous.Counts.TryGetValue(Person.Id, out counts))
            Text(835, 343, $"Uses through {TimeAt(previous.Through)}    /    Fallback ×{counts[0]}", 15, Mint);
        Text(490, 344, "First matching order wins", 26, Ivory, true);
        if (Kit.Orders.Length < 6)
            Button(1160, 315, 205, "+  Add order", () =>
            {
                if (Kit.Actives.IsEmpty) message = "Equip an active first.";
                else Revise(Kit with { Orders = Kit.Orders.Add(new(Kit.Actives[0])) });
            });
        Text(490, 390, "ACTION", 14, Gold);
        Text(660, 390, "TARGET", 14, Gold);
        Text(828, 390, "CONDITION", 14, Gold);
        bool prescient = Person.Stats().Forecast;
        Text(1051, 390, "THRESHOLD", 14, Gold);
        if (prescient) Text(1192, 390, "SIGHT", 14, Gold);
        for (int i = 0; i < Kit.Orders.Length; i++)
        {
            int index = i, y = 406 + i * 48;
            var rule = Kit.Orders[i];
            // Invalid saved drafts still need an editable order list.
            var ability = Catalog.Skill(rule.Action).Action!;
            void Replace(Tactic t) => Revise(Kit with { Orders = Kit.Orders.SetItem(index, t) });
            var label = ability.Exploit ? "Exploit" : ability.Target == Target.Formation ? "Formation" : ability.Name;
            string uses = counts == null ? "" : $"  ×{counts[i + 1]}";
            Button(488, y, 160, $"{i + 1}. {label}{uses}", () =>
            {
                if (!Kit.Actives.IsEmpty) Replace(rule with { Action = Next(rule.Action, Kit.Actives.ToArray()), Target = Selector.Default, When = Condition.Always, Threshold = 50, Foresight = false });
            });
            Selector[] targets = [Selector.Default, Selector.LowestHealth, Selector.HighestHealth, Selector.NextReady];
            if (ability.Target == Target.Square) targets = [Selector.Default, Selector.Fewest, Selector.LowestHealth, Selector.HighestHealth, Selector.Left, Selector.Right];
            if (ability.Target is Target.Formation or Target.Behind or Target.FrontEnemies or Target.Self) targets = [Selector.Default];
            if (ability.Target == Target.Ally) targets = [.. targets, Selector.Self];
            Button(655, y, 162, rule.Target switch
            {
                Selector.Default => ability.Target switch
                {
                    Target.Formation => "Self + adjacent",
                    Target.FrontEnemies => "Front rank",
                    Target.Behind => "Ally behind",
                    Target.Square => "Most enemies",
                    Target.OtherAlly => "Other ally",
                    Target.Self when rule.Action == "echo" => "All others",
                    Target.Basic => "Basic reach",
                    _ => ability.Target.ToString()
                },
                Selector.Left => "Left 2×2",
                Selector.Right => "Right 2×2",
                Selector.Fewest => "Fewest enemies",
                Selector.LowestHealth => "Lowest HP %",
                Selector.HighestHealth => "Highest HP %",
                Selector.NextReady => "Acts soonest",
                _ => "Self"
            }, () => Replace(rule with { Target = Next(rule.Target, targets) }));
            Condition[] conditions = [Condition.Always, Condition.BelowPercent, Condition.BasicUnavailable, Condition.GaugeAtLeast];
            if (ability.Target == Target.Formation) conditions = [Condition.Always, Condition.Unprotected, Condition.BelowPercent, Condition.BasicUnavailable];
            if (ability.Effects.Any(e => e.Kind == EffectKind.Sanctuary))
                conditions = [.. conditions, Condition.WithoutSanctuary];
            conditions = [.. conditions, Condition.PoisonStacks, Condition.Slowed];
            if (ability.Target == Target.FrontEnemies) conditions = [.. conditions, Condition.NotSlowed];
            if (Kit.Primary == Job.Thief && ability.Target is Target.Basic or Target.Melee or Target.Ranged or Target.FrontEnemies)
                conditions = [.. conditions, Condition.Backstab];
            if (ability.Target == Target.Square) conditions = [.. conditions, Condition.AreaCount];
            if (Kit.Actives.Contains("feedback") && ability.Target != Target.Self)
                conditions = [.. conditions, Condition.FeedbackAtLeast];
            if (ability.Target == Target.Behind) conditions = [Condition.Always, Condition.BelowPercent];
            if (Kit.Actives.Contains("stitch")) conditions = [.. conditions, Condition.Preparing];
            if (rule.Action == "echo") conditions = [.. conditions, Condition.Unhastened];
            if (prescient) conditions = [.. conditions, Condition.LethalWithinSecond];
            Button(824, y, 197, rule.When switch
            {
                Condition.BelowPercent => ability.Target == Target.Behind ? "Own HP below" : "HP below",
                Condition.Backstab => "Can Backstab",
                Condition.Slowed => "Has Caltrops",
                Condition.NotSlowed => "No Caltrops",
                Condition.GaugeAtLeast => "Readiness ≥",
                Condition.PoisonStacks => "Poison stacks ≥",
                Condition.WithoutSanctuary => "No Sanctuary",
                Condition.Unprotected => "No protection",
                Condition.LethalWithinSecond => "Would die",
                Condition.Preparing => "Stitch begun",
                Condition.Unhastened => "Unhastened allies ≥",
                Condition.AreaCount => "Enemies in area ≥",
                Condition.FeedbackAtLeast => "Feedback ≥",
                Condition.BasicUnavailable => "Basic out of reach",
                _ => "Always"
            }, () =>
            {
                var next = Next(rule.When, conditions);
                int threshold = next switch
                {
                    Condition.AreaCount => 3,
                    Condition.Unhastened => 1,
                    Condition.FeedbackAtLeast => 100,
                    Condition.PoisonStacks => 1,
                    _ when rule.When is Condition.PoisonStacks or Condition.AreaCount or Condition.Unhastened or Condition.FeedbackAtLeast => 50,
                    _ => rule.Threshold
                };
                Replace(rule with { When = next, Threshold = threshold });
            });
            if (rule.When is Condition.BelowPercent or Condition.GaugeAtLeast or Condition.PoisonStacks or Condition.AreaCount or Condition.Unhastened or Condition.FeedbackAtLeast)
            {
                int step = rule.When switch { Condition.PoisonStacks or Condition.AreaCount or Condition.Unhastened => 1, Condition.FeedbackAtLeast => 25, _ => 5 };
                int limit = rule.When switch { Condition.AreaCount => 4, Condition.Unhastened => 3, Condition.FeedbackAtLeast => 1000, _ => 100 };
                Button(1030, y, 42, "-", () => Replace(rule with { Threshold = Math.Max(rule.When == Condition.FeedbackAtLeast ? 25 : 1, rule.Threshold - step) }));
                Text(1081, y + 26, rule.When is not (Condition.BelowPercent or Condition.FeedbackAtLeast) ? $"{rule.Threshold}" : $"{rule.Threshold}%", 17, Mint);
                Button(1140, y, 42, "+", () => Replace(rule with { Threshold = Math.Min(limit, rule.Threshold + step) }));
            }
            bool lethal = rule.When == Condition.LethalWithinSecond;
            bool showSight = prescient || rule.Foresight || lethal;
            if (showSight) Button(1189, y, 56, lethal || rule.Foresight ? "On" : "Off", () =>
            {
                if (lethal) Replace(rule with { When = Condition.Always, Foresight = false });
                else Replace(rule with { Foresight = !rule.Foresight });
            }, lethal || rule.Foresight, "Foresight");
            if (i > 0) Button(showSight ? 1250 : 1197, y, showSight ? 45 : 76, "Up", () => Revise(Kit with
                { Orders = Kit.Orders.RemoveAt(index).Insert(index - 1, rule) }));
            Button(showSight ? 1300 : 1280, y, showSight ? 66 : 86, "Drop", () => Revise(Kit with { Orders = Kit.Orders.RemoveAt(index) }));
        }
        Text(490, 724, $"Fallback   /   {(Kit.Primary == Job.Thief ? "Dagger or Throwing Knife" : Catalog.Profile(Kit.Primary).Basic.Name)}    •    Forfeit if no legal target", 17, Mint);
        Text(490, 757, prescient ? "Sight tests the condition now and until your next turn. All seers stay passive in the forecast." : Kit.Actives.Contains("firebolt") ? "Each 2×2 area spans two lanes. Fewest enemies skips empty areas. Ties favor the left." : "Click a field to cycle it. Targets are limited by the action's reach.", 16, Muted);
    }

    private void Formation()
    {
        Text(490, 346, "Deploy two to four recruits", 27, Ivory, true);
        Button(1100, 316, 252, "Move to bench", () => company = company.Place(Person.Id, null));
        bool lead = Kit.Supports.Contains("lead");
        bool interpose = Kit.Reaction == "interpose";
        bool formation = Kit.Actives.Contains("formation");
        int adjacent = 0;
        for (int i = 0; i < 6; i++)
        {
            Cell cell = new(i % 3, i < 3 ? Rank.Front : Rank.Back);
            var r = company.Members.FirstOrDefault(m => m.Position == cell);
            var box = new Rect2(490 + 295 * cell.Lane, i < 3 ? 389 : 528, 280, 128);
            bool covered = (interpose || formation || lead) && Person.Position is Cell origin && origin.Adjacent(cell);
            if (covered && r != null) adjacent++;
            Box(box, r == null ? Ink : Slate, r == Person ? Gold : covered || box.HasPoint(mouse) ? Mint : Rim);
            var p = box.Position;
            Text(p.X + 14, p.Y + 26, $"{cell.Rank}  {cell.Lane + 1}", 15, Muted);
            if (covered) Text(p.X + 160, p.Y + 26, "Adjacent", 15, Mint);
            Text(p.X + 14, p.Y + 66, r?.Name ?? "Empty", 23, r == null ? Muted : Ivory, true);
            if (r != null)
            {
                bool blocked = Catalog.Profile(r.Current.Primary).Basic.Target == Target.Melee && i >= 3 &&
                    company.Members.Any(m => m.Position == new Cell(cell.Lane, Rank.Front));
                Text(p.X + 14, p.Y + 103, blocked ? r.Current.Primary == Job.Thief ? "Throwing Knife" : "Melee screened" : r.Current.Primary.ToString(), 17, blocked && r.Current.Primary != Job.Thief ? Red : Mint);
            }
            buttons.Add((box, () => { company = company.Place(Person.Id, cell); message = ""; }, null));
        }
        Text(490, 701, $"Place {Person.Name} by clicking a cell. Occupants swap places.", 18, Ivory);
        string preview = formation ? $"Formation    −{15 * adjacent}% self    /    −15% to each adjacent ally" : "";
        if (lead) preview += $"    Lead by Example    +5 Readiness to {adjacent} adjacent";
        if (interpose) preview += $"    Interpose covers {adjacent} {(adjacent == 1 ? "ally" : "allies")}";
        Text(490, 742, preview.Length > 0 ? preview.Trim() :
            "A screened Thief can throw a knife. Smoke Bomb needs an ally directly behind its user.", 16, Muted);
    }
}
