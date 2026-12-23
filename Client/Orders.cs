using Godot;
using TickTockTactics;
using System.Collections.Immutable;
using static TickTockTactics.BellTolls;

public partial class Practice
{
    private (string Label, string Term) Explain(Instruction i) => i switch
    {
        Instruction.Predict => ("Lethal in 1s   /   Mend", "Premonition"),
        Instruction.MendHalf => ("Ally below 50%   /   Mend", "Mend"),
        Instruction.MendWounded => ("Ally wounded   /   Mend", "Mend"),
        Instruction.MendAlways => ("Always   /   Mend", "Mend"),
        Instruction.Finish => ("Foe below 10%   /   Throw", "Throw"),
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
            : [Instruction.Finish, Instruction.Attack];
        if (cleric && plan.Premonition) options = [.. options, Instruction.Predict];

        Text(860, 166, "COMPANY    /    ORDERS", 15, Gold);
        Text(860, 211, NameOf(selected), 34, Ivory, true);
        Button(1162, 169, 205, moving == 0 ? "Move unit" : "Choose a cell", () =>
            moving = moving == 0 ? selected : 0, moving != 0, "Formation");
        if (cleric) Button(860, 233, 507, plan.Premonition ? "Support    /    Premonition equipped" :
            "Support    /    Equip Premonition", Support, false, "Premonition");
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
        var basic = cleric ? "Light bolt" : "Strike or Throw if screened";
        Text(860, 657, $"Fallback    /    {basic}", 16, Ivory);
        Text(860, 693, "Select an ally on the board to edit their plan.", 16, Muted);
    }

    private void Footer()
    {
        if (replay == null)
        {
            Text(48, 780, "Read the gauges", 29, Gold, true);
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
        Button(424, 820, 110, $"{speed:0.##}x", () => speed = speed switch { 1 => 2, 2 => .25f, .25f => .5f, _ => 1 });
        Button(548, 820, 204, "Previous decision", () => Seek(Decisions().Where(e => e.Tick < Tick)
            .Select(e => e.Tick).DefaultIfEmpty(0).Max()));
        Button(762, 820, 185, "Next decision", () => Seek(Decisions().Where(e => e.Tick > Tick)
            .Select(e => e.Tick).DefaultIfEmpty(End).Min()));
        if (Tick == End)
            Text(1040, 851, replay.Result switch { Outcome.CompanyWon => "Victory", Outcome.Timeout => "Time expired",
                _ => "Defeat" }, 32, replay.Result == Outcome.CompanyWon ? Mint : Red, true);
    }

    private IEnumerable<Entry> Decisions() => replay!.Events.Where(e => e.Kind == EventKind.Chosen && e.Actor == selected);

    private void Inspect()
    {
        bool friend = Actor(selected).Side == Side.Company;
        var history = replay!.Events.Where(e => e.Tick <= Tick).ToArray();
        Text(860, 167, friend ? "DECISION INSPECTOR" : "OBSERVED ACTIONS", 15, Gold);
        Text(860, 208, NameOf(selected), 32, Ivory, true);
        var last = history.LastOrDefault(e => e.Actor == selected &&
            e.Kind == EventKind.Chosen);
        if (last != null)
        {
            string label = $"{last.Action}   >   {NameOf(last.Target)}";
            Text(860, 250, $"{TimeAt(last.Tick)}    {label}", 20, Mint);
            if (friend)
            {
                var reason = last.Rule == 0 ? "Fallback" : $"Rule {last.Rule}";
                Text(860, 280, $"{reason}   /   {last.Reason}", 17, Ivory);
                int y = 305;
                foreach (var e in history.Where(e => e.Actor == selected && e.Tick == last.Tick &&
                    e.Kind == EventKind.Skipped))
                {
                    Text(860, y, $"#{e.Rule}  Skip {e.Action}    /    {e.Reason}", 15, Muted);
                    y += 20;
                }
                if (last.Forecast is { } f) Text(860, y,
                    $"Predicted death of {NameOf(f.Victim)} at {TimeAt(f.Tick)}", 16, Gold);
            }
            var failed = history.FirstOrDefault(e => e.ActionId == last.ActionId && e.Kind == EventKind.Cancelled);
            if (failed != null) Text(860, 430, $"Cancelled   /   {failed.Reason}", 16, Red);
            else if (!friend || history.Count(e => e.Actor == selected && e.Tick == last.Tick &&
                         e.Kind == EventKind.Skipped) <= 4) ShowOrder(history, last);
        }
        else Text(860, 254, "Filling the opening gauge", 18, Muted);
        Text(860, 475, "BATTLE LOG    /    CLICK TO REVISIT", 14, Gold);
        int row = 0;
        foreach (var e in history.Where(e => e.Kind is EventKind.Heal or EventKind.Damage or EventKind.Cancelled
                     or EventKind.Death).TakeLast(5))
        {
            string description = e.Kind switch
            {
                EventKind.Cancelled => $"{e.Action} failed    /    {e.Reason}",
                EventKind.Death => $"{NameOf(e.Target)} fell to {e.Action}",
                _ => $"{e.Action} > {NameOf(e.Target)}    {e.Before} to {e.After} HP"
            };
            Button(860, 490 + 43 * row++, 507, $"{TimeAt(e.Tick)}    {description}", () =>
            {
                Seek(e.Tick);
                selected = e.Actor;
            }, tip: Definitions.ContainsKey(e.Action) ? e.Action : null, h: 38);
        }
    }

    private void ShowOrder(Entry[] history, Entry choice)
    {
        var turns = history.Where(e => e.Kind == EventKind.Chosen && e.Tick == choice.Tick).ToArray();
        Text(860, 394, $"Resolution order at {TimeAt(choice.Tick)}", 15, Gold);
        float x = 860;
        foreach (var turn in turns)
        {
            var u = Actor(turn.Actor);
            var label = $"{turn.Sequence}. {u.Name} ({u.Speed})";
            Text(x, 426, label, 14, turn.Actor == selected ? Mint : Muted);
            x += Sans.GetStringSize(label, fontSize: 14).X + 16;
        }
    }
}
