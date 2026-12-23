using System.Collections.Immutable;

namespace TickTockTactics;

public enum Side { Company, Opposition }
public enum Rank { Front, Back }
public readonly record struct Cell(int Lane, Rank Rank)
{
    public bool Adjacent(Cell other) =>
        Math.Abs(Lane - other.Lane) + Math.Abs((int)Rank - (int)other.Rank) == 1;
}

public enum Target { Melee, Ranged, Ally, AdjacentAlly }
public enum Condition { Always, BelowPercent, LethalWithinSecond }
public enum EffectKind { Heal, Damage }
public sealed record Effect(EffectKind Kind, int Amount = 0, int BonusRoll = 0);
public sealed record Ability(string Name, Target Target, ImmutableArray<Effect> Effects);

public sealed record Order(Ability Ability, Condition When = Condition.Always, int Threshold = 0);

public sealed record Unit(int Id, string Name, Side Side, Cell Cell, int MaxHp, int Speed,
    Ability Basic, ImmutableArray<Order> Orders, bool Premonition = false, int OpeningGauge = 0, Ability? ScreenedBasic = null);

public sealed record Battle(ImmutableArray<Unit> Units, uint Seed, int EndTick = 1800)
{
    public const int TicksPerSecond = 20;
    public const int FullGauge = 1200;
    public const string RulesVersion = "2";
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
                !Enum.IsDefined(unit.Side) || unit.MaxHp <= 0 || unit.Orders.IsDefault ||
                unit.Speed is < 1 or > FullGauge || unit.OpeningGauge is < 0 or > FullGauge ||
                unit.Basic.Target is not (Target.Melee or Target.Ranged) || unit.Orders.Length > 6 || string.IsNullOrWhiteSpace(unit.Name))
                throw new ArgumentException($"Invalid deployment for unit {unit.Id}.");

            ValidateAttack(unit.Basic);
            if (unit.Basic.Target == Target.Melee && unit.ScreenedBasic?.Target != Target.Ranged)
                throw new ArgumentException("Melee units need a backup attack when screened.");
            if (unit.ScreenedBasic != null) ValidateAttack(unit.ScreenedBasic);
            foreach (var order in unit.Orders)
            {
                if (!Enum.IsDefined(order.When) ||
                    order.When == Condition.BelowPercent && order.Threshold is < 1 or > 100 ||
                    order.When == Condition.LethalWithinSecond && !unit.Premonition ||
                    order.Ability is null)
                    throw new ArgumentException($"Invalid order for {unit.Name}.");
                ValidateAbility(order.Ability);
            }
        }
    }

    private static void ValidateAttack(Ability attack)
    {
        ValidateAbility(attack);
        if (!attack.Effects.Any(e => e.Kind == EffectKind.Damage && e.Amount > 0))
            throw new ArgumentException("A basic attack must deal damage.");
    }

    private static void ValidateAbility(Ability a)
    {
        if (string.IsNullOrWhiteSpace(a.Name) || !Enum.IsDefined(a.Target) ||
            a.Effects.IsDefaultOrEmpty || a.Effects.Any(e => !Enum.IsDefined(e.Kind) ||
                e.Amount < 0 || e.BonusRoll < 0 || e.Amount > int.MaxValue - e.BonusRoll))
            throw new ArgumentException($"Invalid ability {a.Name}.");
    }
}

public enum EventKind { Skipped, Chosen, Cancelled, Heal, Damage, Death }
public enum Outcome { CompanyWon, OppositionWon, Timeout, ObservationEnded }
public sealed record Prediction(int Tick, int Source, int Victim, string Cause);

// Rule 0 is the free fallback. Action IDs link impacts and deaths to the original decision.
public sealed record Entry(int Tick, EventKind Kind, int Actor, int Rule, string Action,
    int? Target = null, int? ActionId = null, int? Sequence = null, string? Reason = null,
    Prediction? Forecast = null, int? Before = null, int? After = null, int? Amount = null,
    int? CausedBy = null);

public sealed record Status(int Id, int Hp, int Gauge, int? KilledBy = null);
public sealed record Frame(int Tick, ImmutableArray<Status> Units);
public sealed record Recording(Battle Input, Outcome Result, ImmutableArray<Frame> Frames,
    ImmutableArray<Entry> Events, uint FinalRandomState, int ForecastCount)
{
    public string Version => Battle.RulesVersion;
    public string RandomAlgorithm => Battle.RandomVersion;
}
