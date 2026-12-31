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
            if (campaign?.Available(job) == false)
                DrawString(Sans, new(485 + (int)job * 148, 398), $"{job} (locked)", HorizontalAlignment.Center, 144, 12, Muted);
            else Button(485 + (int)job * 148, 373, 144, job.ToString(), () => school = job, school == job);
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
                    if (!Person.Knows(skill) && Person.Remaining(school) < skill.Cost) message = campaign == null ? "Refund another skill first." : $"Win a wave as a {school} or refund a skill.";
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
            buttons.Add((box, () => { if (campaign != null && r == null && Person.Position == null && company.Members.Count(m => m.Position != null) >= 4)
                    message = "Four deployed. Select an occupied cell to replace someone.";
                else { company = company.Place(Person.Id, cell); message = ""; } }, null));
        }
        Text(490, 701, $"Place {Person.Name} by clicking a cell. Occupants swap places.", 18, Ivory);
        string preview = formation ? $"Formation    −{15 * adjacent}% self    /    −15% to each adjacent ally" : "";
        if (lead) preview += $"    Lead by Example    +5 Readiness to {adjacent} adjacent";
        if (interpose) preview += $"    Interpose covers {adjacent} {(adjacent == 1 ? "ally" : "allies")}";
        Text(490, 742, preview.Length > 0 ? preview.Trim() :
            "A screened Thief can throw a knife. Smoke Bomb needs an ally directly behind its user.", 16, Muted);
    }
}
