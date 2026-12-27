using Godot;
using TickTockTactics;
using System.Collections.Immutable;
using static TickTockTactics.BellTolls;

public partial class Practice
{
    private (string Label, string Term) Explain(Instruction i) => i switch
    {
        Instruction.Predict => ("Would die   /   Mend", "Prescience"),
        Instruction.MendHalf => ("Ally below 50%   /   Mend", "Mend"),
        Instruction.MendWounded => ("Ally wounded   /   Mend", "Mend"),
        Instruction.MendAlways => ("Always   /   Mend", "Mend"),
        _ => ($"Enemy   /   {Actor(selected).Basic.Name}", Actor(selected).Basic.Name)
    };

    private void Change(ImmutableArray<Instruction> rules) =>
        SetPlan(selected == Cleric ? plan with { ClericOrders = rules } : plan with { KnightOrders = rules });

    private void Support()
    {
        var rules = plan.ClericOrders.RemoveAll(i => i == Instruction.Predict);
        if (!plan.Premonition && rules.Length < 6) rules = rules.Insert(0, Instruction.Predict);
        SetPlan(plan with { Premonition = !plan.Premonition, ClericOrders = rules });
    }

    private void Orders()
    {
        var cleric = selected == Cleric;
        var rules = cleric ? plan.ClericOrders : plan.KnightOrders;
        Instruction[] options = cleric
            ? [Instruction.MendHalf, Instruction.MendWounded,
                Instruction.MendAlways, Instruction.Attack]
            : [Instruction.Attack];
        if (cleric && plan.Premonition) options = [.. options, Instruction.Predict];

        Text(860, 166, "COMPANY    /    ORDERS", 15, Gold);
        Text(860, 211, NameOf(selected), 34, Ivory, true);
        Button(1162, 169, 205, moving == 0 ? "Move unit" : "Choose a cell", () =>
            moving = moving == 0 ? selected : 0, moving != 0, "Formation");
        if (cleric) Button(860, 233, 507, plan.Premonition ? "Support    /    Prescience equipped" :
            "Support    /    Equip Prescience", Support, false, "Prescience");
        else Button(860, 233, 507, "Basic attack    /    Strike", () => Pin("Strike"), tip: "Strike");
        Text(860, 308, "First matching order wins. Click a rule to cycle it.", 17, Muted);
        for (int i = 0; i < rules.Length; i++)
        {
            int j = i, y = 327 + j * 49;
            var (label, term) = Explain(rules[j]);
            Button(860, y, 350, $"{j + 1}.    {label}", () =>
            {
                int next = (Array.IndexOf(options, rules[j]) + 1) % options.Length;
                Change(rules.SetItem(j, options[next]));
            }, tip: term);
            if (j > 0) Button(1218, y, 65, "Up", () => Change(rules.RemoveAt(j).Insert(j - 1, rules[j])));
            Button(1291, y, 76, "Drop", () => Change(rules.RemoveAt(j)));
        }
        if (rules.Length < 6)
            Button(860, 327 + rules.Length * 49, 507, "+   Add order", () => Change(rules.Add(options[0])));
        var basic = cleric ? "Light bolt" : "Strike if reachable, else forfeit";
        Text(860, 657, $"Fallback    /    {basic}", 16, Ivory);
        Text(860, 693, "Select an ally on the board to edit their plan.", 16, Muted);
    }

    private void Footer()
    {
        if (replay == null)
        {
            Text(48, 780, "Watch who acts next", 29, Gold, true);
            Text(48, 815, "Choose when to heal. If no rule matches, your Cleric attacks and spends the turn.", 18, Ivory);
            Text(48, 854, "Hover a keyword for details. Right-click or F1 pins it. Enter follows a link. Esc goes back.", 16, Muted);
            Button(1184, 784, 208, "Reset plan", () => { SetPlan(PracticePlan.Initial); selected = Cleric; });
            return;
        }

        Text(52, 760, $"TICK   {Tick}     /     {TimeAt(Tick)}", 17, Gold);
        Text(1004, 760, "Drag to scrub    /    Arrow keys step one tick", 16, Muted);
        DrawRect(new(54, 784, 1332, 5), Rim);
        float x = 54 + 1332 * (float)cursor / End;
        DrawRect(new(54, 784, x - 54, 5), Gold);
        foreach (var e in replay.Events.Where(e => e.Tick <= Tick && e.Kind is EventKind.Death or EventKind.Heal))
            DrawCircle(new(54 + 1332f * e.Tick / End, 786), 5, e.Kind == EventKind.Heal ? Mint : Red);
        DrawCircle(new(x, 786), 8, Ivory);
        buttons.Add((new(45, 769, 1350, 36), () =>
        {
            dragging = true;
            Seek(Math.Round((mouse.X - 54) / 1332 * End));
        }, null));
        Button(50, 820, 164, playing ? "Pause" : Tick == End ? "Replay" : "Play", Toggle, true);
        Button(224, 820, 90, "-1 tick", () => Seek(Tick - 1));
        Button(324, 820, 90, "+1 tick", () => Seek(Tick + 1));
        Button(424, 820, 110, $"{speed:0.##}x", () => speed = speed switch { 1 => 2, 2 => 3, 3 => 5, 5 => .5f, _ => 1 });
        Button(548, 820, 204, "Previous decision", () => Seek(Decisions().Where(e => e.Tick < Tick)
            .Select(e => e.Tick).DefaultIfEmpty(0).Max()));
        Button(762, 820, 185, "Next decision", () => Seek(Decisions().Where(e => e.Tick > Tick)
            .Select(e => e.Tick).DefaultIfEmpty(End).Min()));
        if (Tick != End) Button(960, 820, 178, "Skip to result", () => Seek(End));
        if (Tick == End)
            Text(1040, 851, replay.Result switch { Outcome.CompanyWon => "Victory", Outcome.Timeout => "Time expired",
                _ => "Defeat" }, 32, replay.Result == Outcome.CompanyWon ? Mint : Red, true);
    }

    private IEnumerable<Entry> Decisions() => replay!.Events.Where(e => e.Kind is EventKind.Chosen or EventKind.Forfeit && e.Actor == selected);

    private Entry? inspected;
    private int logOffset;

    private void ExplainDamage(Entry e)
    {
        var d = e.Detail!;
        Text(860, 168, "DAMAGE BREAKDOWN", 15, Gold);
        Button(1200, 144, 167, "Decisions", () => inspected = null);
        Text(860, 216, $"{e.Action}   /   {NameOf(e.Actor)} → {NameOf(e.Target)}", 19, Ivory);
        string delivery = d.Hit ? $"Hit   /   Attack {e.Attack}" : "damage over time";
        if (e.Weapon != null) delivery = e.Weapon + (e.CausedBy != null ? " (reaction)" : "");
        string basis = d.PowerPercent == 0 ? "" :
            $"   /   {d.PowerPercent * d.Effectiveness / 100m:0.##}% of {Actor(e.Actor).Power} Power";
        string formula = $"{d.Type} {delivery}{basis}   /   {TimeAt(e.Tick)}";
        Text(860, 254, formula, Math.Clamp((int)(505 * 17 / Sans.GetStringSize(formula, fontSize: 17).X), 11, 17), Mint);
        string steel = d.SteelBonus > 0 ? $"    Steel +{d.SteelBonus}" : "";
        string boost = d.Empowered ? "    Interpose +20%" : "";
        string rally = d.Rally == 1m ? "" : $"    Rally ×{d.Rally:0.####}";
        string spell = e.Chain ? "    Chain ×½" : e.Focused ? "    Focal Point ×2" : "";
        if (e.Feedback > 0) spell += $"    Feedback +{e.Feedback}%";
        string raw = $"Damage {d.Raw}{steel}{boost}{rally}{spell}";
        Text(860, 287, raw, Math.Clamp((int)(500 * 16 / Sans.GetStringSize(raw, fontSize: 16).X), 11, 16), Ivory);
        Text(860, 320, $"{(d.Redirected ? "Redirected" : "Target")} share    {d.Share}{(d.Backstab ? "    /    Backstab +50%" : "")}", 17, Ivory);
        string mitigated = d.PercentBlocked + d.ArmorBlocked + d.Capped == 0 ? "No damage prevented" :
            $"Formation −{d.PercentBlocked}    Plate Armor −{d.ArmorBlocked}" +
            (d.Capped > 0 ? $"    Sanctuary −{d.Capped}" : "");
        if (d.FocusBlocked > 0 || d.Prevented > 0)
        {
            var parts = new List<string>();
            if (d.PercentBlocked > 0) parts.Add($"Formation −{d.PercentBlocked}");
            if (d.FocusBlocked > 0) parts.Add($"Future Focus −{d.FocusBlocked}");
            if (d.ArmorBlocked > 0) parts.Add($"Armor −{d.ArmorBlocked}");
            if (d.Capped > 0) parts.Add($"Sanctuary −{d.Capped}");
            if (d.Prevented > 0) parts.Add($"{d.Prevention} −{d.Prevented}");
            mitigated = string.Join("   ", parts);
        }
        Text(860, 353, mitigated, Math.Clamp((int)(505 * 17 / Sans.GetStringSize(mitigated, fontSize: 17).X), 11, 17), Ivory);
        if (d.Piercing)
            Text(860, 381, "Melee bypassed Formation and Plate Armor", 16, Mint);
        if (d.Banked > 0)
            Text(860, 381, $"Tempered Steel counted {d.Banked} prevented damage", 16, Mint);
        Text(860, 421, $"{e.Amount} damage    /    {e.Before} → {e.After} HP", 23, Gold);
    }

    private void ExplainHealing(Entry e)
    {
        var d = e.Healing!;
        Text(860, 168, "HEALING BREAKDOWN", 15, Gold);
        Button(1200, 144, 167, "Decisions", () => inspected = null);
        Text(860, 216, $"{e.Action}   /   {NameOf(e.Actor)} → {NameOf(e.Target)}", 19, Ivory);
        Text(860, 254, $"{TimeAt(e.Tick)}    /    {(e.CausedBy == null ? "Action" : "Reaction")}", 17, Mint);
        Text(860, 289, d.Triage ? $"Base {d.Base}    Divine Triage +50%    →    {e.Amount}" :
            $"Base healing    {d.Base}", 17, Ivory);
        int restored = e.After!.Value - e.Before!.Value;
        Text(860, 325, $"Restored {restored} HP    /    Excess {e.Amount - restored}", 17, Ivory);
        if (d.Readiness > 0) Text(860, 360, $"Benediction    +{d.Readiness} Readiness", 17, Mint);
        Text(860, 414, $"{e.Before} → {e.After} HP", 23, Gold);
    }

    private void ExplainRally(Entry e, Entry[] history)
    {
        Text(860, 168, "RALLY TO ME!", 15, Gold);
        Button(1200, 144, 167, "Decisions", () => inspected = null);
        string trigger = e.Actor == e.Target ? $"{NameOf(e.Actor)} fell    /    Final rally" :
            $"{NameOf(e.Target)} fell    /    {NameOf(e.Actor)} rallied the company";
        Text(860, 212, trigger, 18, Ivory);
        Text(860, 248, $"+{e.Amount}% max HP, damage and Speed for the battle", 17, Mint);
        Text(860, 278, "At the moment of the rally, before any later Hits", 16, Muted);
        int y = 311;
        foreach (var gain in history.Where(g => g.Kind == EventKind.RallyGain && g.ActionId == e.ActionId))
        {
            var d = gain.Bonus!;
            Text(860, y, $"{NameOf(gain.Target)}    {gain.Before} → {gain.After}/{d.MaxHp} HP (+{gain.Amount})    Speed {d.Speed}    Rally ×{d.Multiplier:0.####}", 15, Ivory);
            y += 26;
        }
    }

    private void Inspect()
    {
        var history = replay!.Events.Where(e => e.Tick <= Tick).ToArray();
        if (inspected?.Kind == EventKind.Rally) ExplainRally(inspected, history);
        else if (inspected?.Healing != null) ExplainHealing(inspected);
        else if (inspected != null) ExplainDamage(inspected);
        else InspectDecision(history);
        BattleLog(history);
    }

    private void InspectDecision(Entry[] history)
    {
        bool friend = Actor(selected).Side == Side.Company;
        Text(860, 167, friend ? "DECISION INSPECTOR" : "OBSERVED ACTIONS", 15, Gold);
        Text(860, 197, NameOf(selected), 26, Ivory, true);
        var status = replay!.Frames[Tick].Units.Single(u => u.Id == selected);
        List<string> effects = [];
        var frame = replay.Frames[Tick];
        int wards = friend ? frame.CompanyStitches : frame.EnemyStitches;
        if (wards > 0) effects.Add($"Stitch ×{wards}");
        if (status.Frozen > 0) effects.Add($"Stasis {TimeAt(status.Frozen)}");
        if (status.Preparing) effects.Add("Stitch begun");
        if (status.Hasten > 0) effects.Add($"Hasten +{status.Hasten}");
        if (status.LinkedAlly is int ally) effects.Add($"Focus with {NameOf(ally)}");
        else if (frame.Units.Any(u => u.LinkedAlly == selected)) effects.Add("Future Focus");
        if (status.Collecting) effects.Add("Gathering Feedback");
        if (status.Feedback > 0) effects.Add($"Feedback +{status.Feedback}%");
        if (status.SmokeSpent) effects.Add("Smoke spent");
        if (status.Stealth) effects.Add("Stealth");
        if (status.Haste) effects.Add("+5 Speed");
        if (status.Slow is { } slow) effects.Add($"Caltrops −5 ×{slow.Turns}");
        if (Actor(selected).Backstab && status.Hp > 0)
        {
            var openings = replay.Frames[Tick].Units.Where(s => s.Hp > 0 && Actor(s.Id).Side != Actor(selected).Side
                && !status.TargetedBy.Contains(s.Id)).Select(s => NameOf(s.Id));
            effects.Add("Backstab on " + string.Join(", ", openings.DefaultIfEmpty("none")));
        }
        if (Actor(selected).StandardBearer) effects.Add(status.FlagRaised ? "Flag raised" : "Flag lowered");
        if (Actor(selected).Standard.HasFlag(StandardSupport.Cover) && (!Actor(selected).StandardBearer || status.FlagRaised))
            effects.Add(status.CoverSpent ? "Cover spent" : "Cover ready");
        if (status.Poison is { } p) effects.Add($"Poison ×{p.Stacks} ({TimeAt(p.Expires - Tick)})");
        if (status.Sanctuary) effects.Add("Sanctuary");
        if (status.HitsLeft > 0) effects.Add($"−{status.Protection}% × {status.HitsLeft}");
        if (status.Empowered) effects.Add("+20% next offense");
        if (status.Prevented > 0) effects.Add($"Steel +{status.StoredDamage}");
        string info = $"Speed {status.Speed}   Power {Actor(selected).Power}" + (status.Rally == 1m ? "" : $"   Rally ×{status.Rally:0.####}");
        Text(1110, 196, info, status.Rally == 1m ? 14 : 12, Mint);
        string line = string.Join("  /  ", effects);
        Text(860, 220, line, Math.Clamp((int)(505 * 15 / Math.Max(1, Sans.GetStringSize(line, fontSize: 15).X)), 11, 15), Gold);
        var last = history.LastOrDefault(e => e.Actor == selected &&
            e.Kind is EventKind.Chosen or EventKind.Forfeit);
        if (last != null)
        {
            string label = last.Kind == EventKind.Forfeit ? "Turn forfeited" : Actor(selected).StandardBearer ? last.Action : $"{last.Action}   >   {(last.AreaStart is int lane ? lane == 0 ? "Left 2×2" : "Right 2×2" : last.Target == null ? last.Action == "Caltrops" ? "Front rank" : "All enemies" : NameOf(last.Target))}";
            Text(860, 250, $"{TimeAt(last.Tick)}    {label}", 20, Mint);
            if (friend)
            {
                var reason = last.Rule == 0 ? "Fallback" : $"Rule {last.Rule}";
                Text(860, 280, Actor(selected).StandardBearer ? "Automatic    /    Raise or renew every turn" :
                    $"{reason}   /   {last.Reason}", 17, Ivory);
                if (Actor(selected).StandardBearer)
                {
                    var flag = history.LastOrDefault(x => x.Kind == EventKind.Interrupted && x.Target == selected && x.ActionId > last.ActionId);
                    if (flag != null) Text(860, 311, $"Interrupted by {flag.Action} at {TimeAt(flag.Tick)}", 16, Red);
                    if (status.FlagRaised && Actor(selected).Standard.HasFlag(StandardSupport.Defend))
                        Text(860, 311, "Other allies gain 10% Speed", 16, Mint);
                    var gains = history.Where(x => x.Kind == EventKind.ReadinessGained && x.ActionId == last.ActionId);
                    if (gains.Any()) Text(860, 338, $"Granted 5 Readiness to {string.Join(", ", gains.Select(x => NameOf(x.Target)))}", 15, Ivory);
                }
                int y = 305;
                foreach (var e in history.Where(e => e.Actor == selected && e.Tick == last.Tick &&
                    e.Kind == EventKind.Skipped))
                {
                    if (e.Rule == 0) continue;
                    Text(860, y, $"#{e.Rule}  Skip {e.Action}    /    {e.Reason}", 15, Muted);
                    y += 20;
                }
                if (last.Forecast is { } f) Text(860, y,
                    f.Evidence == null ? $"Predicted death of {NameOf(f.Victim)} at {TimeAt(f.Tick)}" :
                    $"Foresight    {NameOf(f.Victim)}   /   {f.Evidence} at {TimeAt(f.Tick)}", 16, Gold);
            }
            if (!friend || history.Count(e => e.Actor == selected && e.Tick == last.Tick &&
                         e.Kind == EventKind.Skipped) <= (last.Forecast == null ? 4 : 3)) ShowOrder(history, last);
        }
        else Text(860, 254, "Building Readiness", 18, Muted);
        if (friend && Actor(selected).Reaction is { } rx)
        {
            bool ready = status.Hp > 0 && status.Frozen == 0 && status.ReactionReady;
            Text(1158, 164, $"{rx.Name}  /  {(status.Hp == 0 ? "Fallen" : status.Frozen > 0 ? "Frozen" : ready ? "Ready" : "Spent")}", 16, ready ? Gold : Muted);
        }
    }

    private void BattleLog(Entry[] history)
    {
        var log = history.Where(e => e.Kind is EventKind.Heal or EventKind.Damage or EventKind.Cancelled
            or EventKind.Death or EventKind.Forfeit or EventKind.Protection or EventKind.Delayed
            or EventKind.Poisoned or EventKind.Purified or EventKind.Expired or EventKind.Sanctuary
            or EventKind.Stitched or EventKind.Prevented or EventKind.Preparing or EventKind.Unraveled
            or EventKind.Linked or EventKind.LinkBroken or EventKind.Hastened or EventKind.Frozen or EventKind.Thawed
            or EventKind.Feedback or EventKind.Move or EventKind.Swap or EventKind.Revealed or EventKind.Slowed or EventKind.Haste
            or EventKind.Avoided or EventKind.Planted or EventKind.Interrupted or EventKind.Rally
            or EventKind.ReadinessGained or EventKind.ReadinessLost || e.Kind == EventKind.Reaction && e.Amount != null).ToArray();
        Text(860, 475, "BATTLE LOG    /    CLICK TO INSPECT", 14, Gold);
        if (log.Length > logOffset + 5)
            Button(1160, 451, 99, "Earlier", () => { playing = false; logOffset += 5; }, h: 30);
        if (logOffset > 0)
            Button(1265, 451, 102, "Later", () => logOffset -= 5, h: 30);
        int row = 0;
        foreach (var e in log.Take(log.Length - logOffset).TakeLast(5))
        {
            string description = e.Kind switch
            {
                EventKind.Preparing => $"{NameOf(e.Actor)} begins A Stitch in Time",
                EventKind.Unraveled => $"{NameOf(e.Actor)} lost the Stitch",
                EventKind.Stitched => $"{NameOf(e.Actor)} completed Stitch   /   9 wards",
                EventKind.Prevented => $"Stitch protected {NameOf(e.Target)}   /   {e.Amount} left",
                EventKind.Linked => $"Future Focus    {NameOf(e.Actor)} + {NameOf(e.Target)}",
                EventKind.LinkBroken => $"{NameOf(e.Target)} lost Future Focus",
                EventKind.Hastened => $"Hasten → {NameOf(e.Target)}   +{e.Amount} Speed",
                EventKind.Frozen => $"Time Stop saved {NameOf(e.Target)}",
                EventKind.Thawed => $"{NameOf(e.Target)} left Stasis",
                EventKind.Feedback => $"{NameOf(e.Actor)}    Feedback +{e.Amount}%",
                EventKind.Move => $"{e.Action} displaced {NameOf(e.Target)}",
                EventKind.Swap when e.Action != "Smoke Bomb" => $"{e.Action}    {NameOf(e.Actor)} ↔ {NameOf(e.Target)}",
                EventKind.Swap => $"Smoke Bomb    {NameOf(e.Actor)} ↔ {NameOf(e.Target)}    Both hidden",
                EventKind.Revealed => $"{NameOf(e.Actor)} left Stealth    /    {e.Reason}",
                EventKind.Slowed => $"Caltrops → {NameOf(e.Target)}    −5 Speed for {e.Amount} turns",
                EventKind.Haste => $"{NameOf(e.Actor)}    +5 Speed until next turn",
                EventKind.Planted => $"{NameOf(e.Actor)}    {e.Reason} the standard",
                EventKind.Interrupted => $"{NameOf(e.Target)}    Flag lowered by {e.Action}",
                EventKind.Avoided => $"{NameOf(e.Target)}    Take Cover! avoided a Hit",
                EventKind.Rally => $"{NameOf(e.Actor)}    Rally to Me!   +{e.Amount}%    /    {e.Reason}",
                EventKind.Delayed => $"{NameOf(e.Actor)} delayed / Readiness below 100",
                EventKind.Poisoned => $"{NameOf(e.Target)}    Poison ×{e.Amount}",
                EventKind.Purified => $"Purify → {NameOf(e.Target)}    −{e.Amount} {e.Reason}",
                EventKind.Expired => $"{e.Action} expired on {NameOf(e.Target)}",
                EventKind.Sanctuary => $"Sanctuary → {NameOf(e.Target)}    Next Hit capped",
                EventKind.Heal when e.Healing?.Triage == true => $"{e.Action} + Triage → {NameOf(e.Target)}   {e.Before} to {e.After} HP",
                EventKind.ReadinessGained => $"{e.Action} → {NameOf(e.Target)}   +{Battle.Readiness(e.Amount!.Value)} Readiness",
                EventKind.ReadinessLost => $"{e.Action} → {NameOf(e.Target)}  {Battle.Readiness(e.Before!.Value):0.##} → {Battle.Readiness(e.After!.Value):0.##}",
                EventKind.Protection => $"{NameOf(e.Target)}   −{e.Amount}% for 3 Hits",
                EventKind.Reaction => $"{NameOf(e.Actor)} protects {NameOf(e.Target)}   /   +20% each",
                EventKind.Damage => $"{e.Action}{(e.Action is "Crosscut" or "Arcane Battery" ? $" #{e.Attack}" : "")}{(e.Chain ? " · Chain" : e.Focused ? " · Focus" : "")} → {NameOf(e.Target)}   {e.Before} to {e.After} HP",
                EventKind.Forfeit => $"{NameOf(e.Actor)} forfeits / no target",
                EventKind.Cancelled => $"{e.Action} failed    /    {e.Reason}",
                EventKind.Death => $"{NameOf(e.Target)} fell to {e.Action}",
                _ => $"{e.Action} > {NameOf(e.Target)}    {e.Before} to {e.After} HP"
            };
            Button(860, 490 + 43 * row++, 507, $"{TimeAt(e.Tick)}    {description}", () =>
            {
                Seek(e.Tick);
                selected = e.Actor;
                if (e.Kind is EventKind.Damage or EventKind.Heal or EventKind.Rally) inspected = e;
                else if (e.Kind is EventKind.Avoided or EventKind.Interrupted or EventKind.LinkBroken or EventKind.Frozen) selected = e.Target!.Value;
            }, tip: Definitions.ContainsKey(e.Action) ? e.Action : null, h: 38);
        }
    }

    private void ShowOrder(Entry[] history, Entry choice)
    {
        var turns = history.Where(e => e.Kind is EventKind.Chosen or EventKind.Forfeit && e.Tick == choice.Tick).ToArray();
        Text(860, 394, $"Resolution order at {TimeAt(choice.Tick)}", 15, Gold);
        float x = 860;
        int line = 419;
        foreach (var turn in turns)
        {
            var u = Actor(turn.Actor);
            var label = $"{turn.Sequence}. {u.Name} ({turn.InitiativeSpeed})";
            if (x + Sans.GetStringSize(label, fontSize: 14).X > 1365) { x = 860; line += 21; }
            Text(x, line, label, 14, turn.Actor == selected ? Mint : Muted);
            x += Sans.GetStringSize(label, fontSize: 14).X + 16;
        }
    }
}
