using System.Collections.Immutable;

namespace TickTockTactics;

public enum Side { Company, Opposition }
public enum Rank { Front, Back }
public readonly record struct Cell(int Lane, Rank Rank)
{
    public bool Adjacent(Cell other) =>
        Math.Abs(Lane - other.Lane) + Math.Abs((int)Rank - (int)other.Rank) == 1;
}

public enum Target { Melee, Ranged, Ally, AdjacentAlly, Formation, Self, AllEnemies, FrontEnemies, Behind, Basic, Square, Partner, OtherAlly, LeadingRank }
public enum Condition { Always, BelowPercent, LethalWithinSecond, BasicUnavailable, GaugeAtLeast, Unprotected, PoisonStacks, WithoutSanctuary, Backstab, Slowed, NotSlowed, AreaCount, FeedbackAtLeast, OddTurn, Preparing, Unhastened }
public enum Selector { Default, LowestHealth, HighestHealth, NextReady, Self, Fewest, Left, Right }
public enum Trigger { Damaged, Healed, AdjacentHit, AllyInDanger, Fallen, Opportunity, EnemyMoved, LethalMagic }
public sealed record Reaction(string Name, Trigger On, Effect? Effect = null, bool TargetSelf = false);
public enum DamageType { Physical, Magical }
public enum EffectKind { Heal, Damage, ReduceReadiness, Formation, Poison, Purify, Sanctuary, PlantFlag, SwapAndHide, Feedback, Swap, Displace, UseBasic, Hasten, FutureFocus, Stitch, HitExposure, ChargeAttack }
public sealed record Effect(EffectKind Kind, int Amount = 0, int BonusRoll = 0, DamageType Type = DamageType.Physical, bool Hit = true, int SlowTurns = 0, int PowerPercent = 0);
public sealed record Ability(string Name, Target Target, ImmutableArray<Effect> Effects, int Attacks = 1, int Effectiveness = 100, bool Exploit = false);

public sealed record Order(Ability Ability, Condition When = Condition.Always, int Threshold = 0, Selector Select = Selector.Default, bool Foresight = false)
{
    // Keep the serialized legacy lethal condition readable in existing saves.
    public bool Predictive => Foresight || When == Condition.LethalWithinSecond;
}

[Flags]
public enum StandardSupport { None = 0, Defend = 1, Lead = 2, Cover = 4 }

public enum ForecastPriority { Damage, Execution, Protection, Recovery, Delay }

public sealed record Unit(int Id, string Name, Side Side, Cell Cell, int MaxHp, int Speed,
    Ability Basic, ImmutableArray<Order> Orders, bool Premonition = false, int OpeningGauge = 0, Reaction? Reaction = null,
    int PhysicalArmor = 0, bool TemperedSteel = false, bool Benediction = false, bool DivineTriage = false,
    StandardSupport Standard = StandardSupport.None, Ability? AlternateBasic = null,
    bool Backstab = false, bool Hooded = false, int Power = 100, bool ArcaneMastery = false, bool FocalPoint = false, bool TemporalStrikes = false)
{
    public ForecastPriority Priority { get; init; }
    // Null slots use the job basic. The comparison mode ignores the loadout.
    public ImmutableArray<Ability?> Loadout { get; init; } = [];
    public bool Rotating { get; init; }
    public bool StandardBearer => !Basic.Effects.IsDefaultOrEmpty && Basic.Effects is [{ Kind: EffectKind.PlantFlag }];
    public double Interval => (double)Battle.FullGauge / Speed / Battle.TicksPerSecond;
}

public sealed record Battle(ImmutableArray<Unit> Units, uint Seed, int EndTick = 1800)
{
    public const int TicksPerSecond = 20;
    // One fixed-point step is 1/20 Readiness. Retain overflow between turns.
    public const int FullGauge = 100 * TicksPerSecond;
    public static decimal Readiness(int gauge) => (decimal)gauge / TicksPerSecond;
    public const string RulesVersion = "14";
    public const string RandomVersion = "splitmix32-v1";

    internal void Validate()
    {
        if (EndTick is < 1 or > 1800 || Units.IsDefaultOrEmpty ||
            Units.Select(u => u.Id).Distinct().Count() != Units.Length ||
            Units.Select(u => (u.Side, u.Cell)).Distinct().Count() != Units.Length ||
            Units.Select(u => u.Side).Distinct().Count() != 2)
            throw new ArgumentException("Expected two teams, unique IDs and cells, and 1–1800 ticks.");

        foreach (var unit in Units)
        {
            if (unit.Cell.Lane is < 0 or > 2 || !Enum.IsDefined(unit.Cell.Rank) ||
                !Enum.IsDefined(unit.Side) || unit.Power <= 0 || unit.MaxHp <= 0 || unit.PhysicalArmor < 0 || unit.Orders.IsDefault ||
                unit.Speed is < 1 or > FullGauge || unit.OpeningGauge is < 0 or > FullGauge ||
                unit.Basic.Target is not (Target.Melee or Target.Ranged or Target.AllEnemies or Target.LeadingRank or Target.Self) || unit.Orders.Length > 6 || string.IsNullOrWhiteSpace(unit.Name))
                throw new ArgumentException($"Invalid deployment for unit {unit.Id}.");

            if (unit.Rotating)
            {
                if (!unit.Orders.IsEmpty || unit.Loadout.IsDefault || unit.Loadout.Length != 4 ||
                    !unit.Loadout.Contains(null) || unit.StandardBearer)
                    throw new ArgumentException("A rotation needs four slots including a basic.");
                HashSet<string> seen = [];
                foreach (var action in unit.Loadout.OfType<Ability>())
                {
                    if (!seen.Add(action.Name)) throw new ArgumentException("Repeated active.");
                    ValidateAbility(action);
                }
            }
            if (unit.Basic.Target == Target.Self)
            {
                if (!unit.Orders.IsEmpty || !unit.StandardBearer || unit.Basic.Attacks != 1)
                    throw new ArgumentException("A standard bearer only plants the flag.");
                ValidateAbility(unit.Basic);
            }
            else ValidateAttack(unit.Basic);
            if (unit.AlternateBasic is { } alternate)
            {
                if (unit.Basic.Target != Target.Melee || alternate.Target != Target.Ranged)
                    throw new ArgumentException("A second basic attack must be a ranged alternative to melee.");
                ValidateAttack(alternate);
            }
            if (unit.Reaction is { } reaction)
            {
                if (!Enum.IsDefined(reaction.On)) throw new ArgumentException("Unknown reaction trigger.");
                if (reaction.On is not (Trigger.AdjacentHit or Trigger.Fallen or Trigger.Opportunity or Trigger.EnemyMoved or Trigger.LethalMagic))
                    ValidateAbility(new(reaction.Name, Target.Ally, [reaction.Effect ?? throw new ArgumentException("Missing effect.")]));
            }
            foreach (var order in unit.Orders)
            {
                if (!Enum.IsDefined(order.When) || !Enum.IsDefined(order.Select) ||
                    order.Select == Selector.Self && order.Ability?.Target != Target.Ally ||
                    order.When is Condition.BelowPercent or Condition.GaugeAtLeast or Condition.PoisonStacks && order.Threshold is < 1 or > 100 ||
                    order.When == Condition.AreaCount && (order.Ability?.Target != Target.Square || order.Threshold is < 1 or > 4) ||
                    order.When == Condition.FeedbackAtLeast && order.Threshold < 1 ||
                    order.Select is Selector.Left or Selector.Right or Selector.Fewest && order.Ability?.Target != Target.Square ||
                    order.Predictive && !unit.Premonition ||
                    order.When == Condition.Unhastened && order.Threshold is < 1 or > 3 ||
                    order.Ability is null)
                    throw new ArgumentException($"Invalid order for {unit.Name}.");
                if (order.Ability.Target == Target.Basic && unit.Basic.Target is not (Target.Melee or Target.Ranged))
                    throw new ArgumentException("A basic technique requires a single-target attack.");
                ValidateAbility(order.Ability);
            }
        }
    }

    private static void ValidateAttack(Ability attack)
    {
        ValidateAbility(attack);
        if (!attack.Effects.Any(e => e.Kind == EffectKind.Damage && (e.Amount > 0 || e.PowerPercent > 0)))
            throw new ArgumentException("A basic attack must deal damage.");
    }

    private static void ValidateAbility(Ability a)
    {
        // An adaptive technique inherits the chosen weapon only once its target is known.
        if (a.Target == Target.Basic)
        {
            if (!a.Effects.IsDefault && a.Effects.IsEmpty && !string.IsNullOrWhiteSpace(a.Name) &&
                a.Attacks == 1 && a.Effectiveness == 100) return;
            throw new ArgumentException("Adaptive techniques inherit all attacks and effects.");
        }
        if (a.Exploit || a.Attacks is < 1 or > 16 || a.Effectiveness is < 1 or > 100 ||
            string.IsNullOrWhiteSpace(a.Name) || !Enum.IsDefined(a.Target) ||
            a.Effects.IsDefaultOrEmpty ||
            a.Target is Target.AllEnemies or Target.FrontEnemies or Target.LeadingRank or Target.Square && a.Effects.Any(e => e.Kind != EffectKind.Damage || !e.Hit) ||
            a.Effects.Any(e => e.Kind == EffectKind.PlantFlag && a.Target != Target.Self) || a.Effects.Any(e => !Enum.IsDefined(e.Kind) || !Enum.IsDefined(e.Type) ||
                e.Kind == EffectKind.SwapAndHide && a.Target != Target.Behind ||
                e.Kind is EffectKind.Swap or EffectKind.UseBasic && a.Target != Target.Partner ||
                e.Kind == EffectKind.Displace && a.Target is not (Target.Ranged or Target.Melee) ||
                e.Kind == EffectKind.FutureFocus && a.Target != Target.OtherAlly ||
                e.Kind is EffectKind.Feedback or EffectKind.Stitch or EffectKind.Hasten or EffectKind.HitExposure or EffectKind.ChargeAttack && a.Target != Target.Self ||
                e.Kind is EffectKind.HitExposure or EffectKind.ChargeAttack && e.Amount is < 1 or > 500 ||
                e.PowerPercent is < 0 or > 1000 || e.PowerPercent > 0 && (e.Kind != EffectKind.Damage || e.Amount != 0) ||
                e.SlowTurns < 0 || e.SlowTurns > 0 && (e.Kind != EffectKind.Damage || !e.Hit) ||
                e.Kind == EffectKind.Poison && e.Amount is < 1 or > 100 ||
                e.Kind == EffectKind.Formation && e.Amount is < 1 or > 33 ||
                e.Kind == EffectKind.ReduceReadiness && e.Amount > 100 ||
                e.Amount < 0 || e.BonusRoll < 0 || e.Amount > int.MaxValue - e.BonusRoll))
            throw new ArgumentException($"Invalid ability {a.Name}.");
    }
}

public enum EventKind { Skipped, Chosen, Forfeit, Reaction, Cancelled, Heal, Damage, Death, ReadinessLost, Protection, Delayed, ReadinessGained, Poisoned, Purified, Sanctuary, Expired, Planted, Interrupted, Avoided, Rally, RallyGain, Swap, Revealed, Slowed, Haste, Feedback, Move, FollowUp, Hastened, Linked, LinkBroken, Preparing, Unraveled, Stitched, Prevented, Frozen, Thawed }
public enum Outcome { CompanyWon, OppositionWon, Timeout, ObservationEnded }
public sealed record Prediction(int Tick, int Source, int Victim, string Cause, string? Evidence = null);

// Rule 0 is the free fallback. Action IDs link impacts and deaths to the original decision.
public sealed record Entry(int Tick, EventKind Kind, int Actor, int Rule, string Action,
    int? Target = null, int? ActionId = null, int? Sequence = null, string? Reason = null,
    Prediction? Forecast = null, int? Before = null, int? After = null, int? Amount = null,
    int? CausedBy = null, int? Attack = null, DamageDetail? Detail = null, HealDetail? Healing = null, int? InitiativeSpeed = null, RallyDetail? Bonus = null,
    string? Weapon = null, int? AreaStart = null, int Feedback = 0, bool Chain = false, bool Focused = false, int Slot = 0, string? Scheduled = null, string? Vision = null, int ChargePercent = 100);

public sealed record RallyDetail(int MaxHp, int Speed, decimal Multiplier);

public sealed record HealDetail(int Base, bool Triage, int Readiness);

public sealed record DamageDetail(DamageType Type, bool Hit, int Raw, int Share, int PercentBlocked,
    int ArmorBlocked, int SteelBonus, bool Empowered, bool Redirected, int Capped = 0, decimal Rally = 1m, int Banked = 0, bool Backstab = false, bool Piercing = false,
    int PowerPercent = 0, int Effectiveness = 100, int FocusBlocked = 0, int Prevented = 0, string? Prevention = null,
    int ExposurePercent = 100, int ChargePercent = 100);

public sealed record Status(int Id, int Hp, int Gauge, bool ReactionReady, int? KilledBy = null,
    int Protection = 0, int HitsLeft = 0, bool Empowered = false, int Prevented = 0, bool Sanctuary = false)
{
    public Cell Cell { get; init; }
    public int ExposurePercent { get; init; } = 100;
    public int ChargePercent { get; init; } = 100;
    public int Frozen { get; init; }
    public int Hasten { get; init; }
    public int? LinkedAlly { get; init; }
    public int SpentSlots { get; init; }
    public bool Preparing { get; init; }
    public int TurnsTaken { get; init; }
    public bool Collecting { get; init; }
    public int Feedback { get; init; }
    public bool SmokeSpent { get; init; }
    public bool Stealth { get; init; }
    public bool Haste { get; init; }
    public ImmutableHashSet<int> TargetedBy { get; init; } = [];
    public Affliction? Slow => Ailments.FirstOrDefault(a => a.Name == "Caltrops");
    public int MaxHp { get; init; }
    public int Speed { get; init; }
    public decimal Rally { get; init; } = 1m;
    public bool FlagRaised { get; init; }
    public bool CoverSpent { get; init; }
    public ImmutableList<Affliction> Ailments { get; init; } = [];
    public Affliction? Poison => Ailments.FirstOrDefault(a => a.Name == "Poison");
    public decimal Readiness => Battle.Readiness(Gauge);
    public int StoredDamage => Prevented / 4;
}
public sealed record Frame(int Tick, ImmutableArray<Status> Units, int CompanyStitches = 0, int EnemyStitches = 0);
public sealed record Recording(Battle Input, Outcome Result, ImmutableArray<Frame> Frames,
    ImmutableArray<Entry> Events, uint FinalRandomState, int ForecastCount)
{
    public string Version => Battle.RulesVersion;
    public string RandomAlgorithm => Battle.RandomVersion;
}
