using System.Collections.Immutable;

namespace TickTockTactics.Workshop;

public enum Job { Knight, Cleric, Herald, Mage, Thief, Chronomancer }
public enum Slot { Active, Reaction, Support }
public sealed record Modifier(int Health = 0, int Speed = 0, int Opening = 0, bool Forecast = false, int Armor = 0, bool Steel = false, bool Benediction = false, bool Triage = false, StandardSupport Standard = StandardSupport.None,
    bool Backstab = false, bool Hooded = false, bool Mastery = false, bool Focus = false, bool Temporal = false);
public sealed record Profession(Job Id, int Health, int Speed, int Power, Ability Basic, Modifier Innate, Ability? Alternate = null)
{
    public Ability? BasicFor(Target reach) => Basic.Target == reach ? Basic : Alternate?.Target == reach ? Alternate : null;
}
public sealed record Trait(string Id, string Label, int Cost, Modifier Bonus);
public sealed record Skill(string Id, string Label, Job School, int Cost, Slot Slot,
    Ability? Action = null, Reaction? Reaction = null, Modifier? Support = null, bool UsesBasic = false, string? Description = null)
{
    // A technique's authored delivery is also its requirement. Never copy reach from the job.
    public Target? RequiredBasic => UsesBasic ? Action!.Target : null;

    public string? CompatibilityIssue(Profession job) =>
        RequiredBasic is { } required && job.BasicFor(required) == null
            ? $"{Label} requires a {required.ToString().ToLowerInvariant()} basic attack. {job.Basic.Name} is {job.Basic.Target.ToString().ToLowerInvariant()}."
            : null;

    public Ability Resolve(Profession job)
    {
        if (Action is null) throw new InvalidOperationException($"{Label} is not an active ability.");
        if (CompatibilityIssue(job) is string issue) throw new InvalidOperationException(issue);
        return UsesBasic ? Action with { Effects = job.BasicFor(Action.Target)!.Effects } : Action;
    }

    public string EffectText => Description ?? (Action is { } a ? $"{a.Target} / {a.Effects[0].Kind} {a.Effects[0].Amount}" :
        Reaction is { } r ? $"On {r.On.ToString().ToLowerInvariant()} / {r.Effect!.Kind} {r.Effect.Amount} {(r.TargetSelf ? "self" : "source")}" :
        Support!.Forecast ? "Gain Foresight" : $"+{Support.Health} maximum HP");
}

public static class Catalog
{
    private static Ability Hit(string name, int amount, Target reach = Target.Melee, DamageType type = DamageType.Physical) =>
        new(name, reach, [new(EffectKind.Damage, amount, Type: type)]);

    private static Ability Basic(string name, Target reach = Target.Melee, DamageType type = DamageType.Physical) =>
        new(name, reach, [new(EffectKind.Damage, Type: type, PowerPercent: 100)]);

    public static readonly ImmutableArray<Profession> Jobs = [
        new(Job.Knight, 1500, 67, 200, Basic("Strike"), new(Armor: 50)),
        new(Job.Cleric, 1050, 75, 100, Basic("Light bolt", Target.Ranged, DamageType.Magical), new(Benediction: true)),
        new(Job.Herald, 950, 80, 100, new("Plant the Flag!", Target.Self, [new(EffectKind.PlantFlag)]), new()),
        new(Job.Mage, 800, 70, 160, Basic("Magic Bolt", Target.Ranged, DamageType.Magical), new(Mastery: true)),
        new(Job.Thief, 850, 100, 100, Basic("Dagger"), new(Backstab: true), Basic("Throwing Knife", Target.Ranged)),
        new(Job.Chronomancer, 900, 60, 80, Basic("Temporal Pulse", Target.Ranged, DamageType.Magical), new(Temporal: true))
    ];
    public static readonly ImmutableArray<Trait> Traits = [
        new("plain", "Plain", 0, new()),
        new("sturdy", "Sturdy", 4, new(Health: 50)),
        new("early", "Early", 8, new(Opening: 400)),
        new("swift", "Swift", 12, new(Speed: 5))
    ];
    public static readonly ImmutableArray<Skill> Skills = [
        // Retain the prototype's "slam" and "fort" IDs for existing saves.
        new("slam", "Shield Bash", Job.Knight, 0, Slot.Active,
            new("Shield Bash", Target.Melee, [new(EffectKind.Damage, 150), new(EffectKind.ReduceReadiness, 25)]),
            Description: "Melee / 150 physical damage and −25 Readiness."),
        new("crosscut", "Crosscut", Job.Knight, 1, Slot.Active,
            new("Crosscut", Target.Melee, [], Attacks: 2, Effectiveness: 75), UsesBasic: true,
            Description: "Two melee basic attacks at 75% damage each."),
        new("formation", "Defensive Formation", Job.Knight, 1, Slot.Active,
            new("Defensive Formation", Target.Formation, [new(EffectKind.Formation, 15)]),
            Description: "−15% per adjacent ally for 3 Hits."),
        new("interpose", "Interpose", Job.Knight, 1, Slot.Reaction,
            Reaction: new("Interpose", Trigger.AdjacentHit),
            Description: "Split a Hit. +20% next offensive action."),
        new("fort", "Tempered Steel", Job.Knight, 1, Slot.Support, Support: new(Steel: true),
            Description: "Bank 25% prevented for your next attack or counter."),
        new("mend", "Mend", Job.Cleric, 0, Slot.Active, BellTolls.Mend, Description: "Restore 300 HP to an ally or yourself."),
        new("purify", "Purify", Job.Cleric, 1, Slot.Active,
            new("Purify", Target.Ally, [new(EffectKind.Purify)]),
            Description: "Remove all stacks of one harmful effect."),
        new("sanctuary", "Sanctuary", Job.Cleric, 1, Slot.Active,
            new("Sanctuary", Target.Ally, [new(EffectKind.Sanctuary)]),
            Description: "Cap the next Hit at 25% of max HP."),
        // Preserve the former Recover slot in workshop saves.
        new("recover", "Mercy", Job.Cleric, 1, Slot.Reaction,
            Reaction: new("Mercy", Trigger.AllyInDanger, new(EffectKind.Heal, 150)),
            Description: "Heal 150 if damage leaves an ally below 25%."),
        new("triage", "Divine Triage", Job.Cleric, 1, Slot.Support,
            Support: new(Triage: true), Description: "+50% healing on recipients below half HP."),
        new("standard", "Defend the Standard!", Job.Herald, 0, Slot.Support,
            Support: new(Standard: StandardSupport.Defend), Description: "Other allies gain 10% Speed."),
        new("lead", "Lead by Example", Job.Herald, 1, Slot.Support,
            Support: new(Standard: StandardSupport.Lead), Description: "Act to give adjacent allies 5 Readiness."),
        new("cover", "Take Cover!", Job.Herald, 1, Slot.Support,
            Support: new(Standard: StandardSupport.Cover), Description: "Avoid the first area Hit each turn."),
        new("rally-to-me", "Rally to Me!", Job.Herald, 1, Slot.Reaction,
            Reaction: new("Rally to Me!", Trigger.Fallen), Description: "Ally falls +5% HP, damage, Speed. You fall +10%."),
        // Retain the prototype spell IDs in existing training, orders and presets.
        new("flare", "Arcane Battery", Job.Mage, 0, Slot.Active,
            new("Arcane Battery", Target.Ranged,
                [new(EffectKind.Damage, Type: DamageType.Magical, PowerPercent: 25)], Attacks: 5),
            Description: "Five magical attacks at 25% Power each."),
        new("firebolt", "Aether Rupture", Job.Mage, 1, Slot.Active,
            new("Aether Rupture", Target.Square,
                [new(EffectKind.Damage, Type: DamageType.Magical, PowerPercent: 50)]),
            Description: "Hit a 2×2 area for 50% Power as magic damage."),
        new("feedback", "Feedback", Job.Mage, 1, Slot.Active,
            new("Feedback", Target.Self, [new(EffectKind.Feedback)]),
            Description: "Each damage instance adds 25% to your next spell."),
        new("snare", "Spell Snare", Job.Mage, 1, Slot.Reaction,
            Reaction: new("Spell Snare", Trigger.EnemyMoved),
            Description: "Use a basic attack against an enemy who moves."),
        new("focus", "Focal Point", Job.Mage, 1, Slot.Support, Support: new(Focus: true),
            Description: "Magical area attacks deal double to one random foe."),
        // Preserve the Slice and Counter slots in older loadouts.
        new("cut", "Exploit Opening", Job.Thief, 0, Slot.Active,
            new("Exploit Opening", Target.Basic, [], Exploit: true),
            Description: "Basic attack. Pierce defenses or gain 5 Speed."),
        new("smoke", "Smoke Bomb", Job.Thief, 1, Slot.Active,
            new("Smoke Bomb", Target.Behind, [new(EffectKind.SwapAndHide)]),
            Description: "Once per battle. Swap with the ally behind you. Both hide."),
        new("caltrops", "Caltrops", Job.Thief, 1, Slot.Active,
            new("Caltrops", Target.FrontEnemies, [new(EffectKind.Damage, 40, SlowTurns: 3)]),
            Description: "Enemy front row. 40 damage, −5 Speed for 3 turns."),
        new("counter", "Opportunist", Job.Thief, 1, Slot.Reaction,
            Reaction: new("Opportunist", Trigger.Opportunity),
            Description: "Attack an enemy left alive below 30% HP."),
        new("hood", "Hooded Figure", Job.Thief, 1, Slot.Support, Support: new(Hooded: true),
            Description: "Start in Stealth while you have an ally."),
        // Retain the prototype Echo and Premonition slots for saved builds.
        new("echo", "Hasten", Job.Chronomancer, 0, Slot.Active,
            new("Hasten", Target.Self, [new(EffectKind.Hasten)]),
            Description: "Other allies gain half their Power as Speed for a turn."),
        new("future", "Future Focus", Job.Chronomancer, 1, Slot.Active,
            new("Future Focus", Target.OtherAlly, [new(EffectKind.FutureFocus)]),
            Description: "Halve damage to you and one ally until your turn."),
        new("stitch", "A Stitch in Time", Job.Chronomancer, 1, Slot.Active,
            new("A Stitch in Time", Target.Self, [new(EffectKind.Stitch)]),
            Description: "Two uninterrupted casts prevent 9 damage instances."),
        new("stop", "Time Stop", Job.Chronomancer, 1, Slot.Reaction,
            Reaction: new("Time Stop", Trigger.LethalMagic),
            Description: "Freeze another ally to avert a lethal magical Hit."),
        new("sight", "Prescience", Job.Chronomancer, 1, Slot.Support, Support: new(Forecast: true),
            Description: "Test conditions through the start of your next turn."),
    ];

    public static Profession Profile(Job job) => Jobs.Single(j => j.Id == job);
    public static Skill Skill(string id) => Skills.Single(s => s.Id == id);
    public static Skill Starter(Job job) => Skills.Single(s => s.School == job && s.Cost == 0);
    public static Trait Trait(string id) => Traits.Single(t => t.Id == id);
}
