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
public enum EffectKind { Interrupt, Heal, Damage }
public sealed record Effect(EffectKind Kind, int Amount = 0, int BonusRoll = 0);
public sealed record Ability(string Name, Target Target, int CastTicks, int RecoveryTicks,
    ImmutableArray<Effect> Effects);

public sealed record Order(Ability? Ability, Condition When = Condition.Always, int Threshold = 0)
{
    public static Order Wait { get; } = new(Ability: null);
}

public sealed record Unit(int Id, string Name, Side Side, Cell Cell, int MaxHp,
    Ability Basic, ImmutableArray<Order> Orders, bool Premonition = false);

public sealed record Battle(ImmutableArray<Unit> Units, uint Seed, int EndTick = 1800)
{
    public const int TicksPerSecond = 20;
    public const string RulesVersion = "1";
    public const string RandomVersion = "lcg32-v1";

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
                unit.Orders.Length > 6 || string.IsNullOrWhiteSpace(unit.Name))
                throw new ArgumentException($"Invalid deployment for unit {unit.Id}.");

            ValidateAbility(unit.Basic);
            foreach (var order in unit.Orders)
            {
                if (!Enum.IsDefined(order.When) ||
                    order.When == Condition.BelowPercent && order.Threshold is < 1 or > 100 ||
                    order.When == Condition.LethalWithinSecond && !unit.Premonition ||
                    order.Ability is null && order.When != Condition.Always)
                    throw new ArgumentException($"Invalid order for {unit.Name}.");
                if (order.Ability is { } action) ValidateAbility(action);
            }
        }
    }

    private static void ValidateAbility(Ability a)
    {
        if (string.IsNullOrWhiteSpace(a.Name) || !Enum.IsDefined(a.Target) ||
            a.CastTicks is < 1 or > 1800 || a.RecoveryTicks is < 0 or > 1800 ||
            a.Effects.IsDefaultOrEmpty || a.Effects.Any(e => !Enum.IsDefined(e.Kind) ||
                e.Amount < 0 || e.BonusRoll < 0 || e.Amount > int.MaxValue - e.BonusRoll))
            throw new ArgumentException($"Invalid ability {a.Name}.");
    }
}

public enum EventKind { Skipped, Wait, Cast, Cancelled, Interrupted, Heal, Damage, Death }
public enum Outcome { CompanyWon, OppositionWon, Timeout, ObservationEnded }
public sealed record Prediction(int Tick, int Source, int Victim, string Cause);

// Rule 0 is the free fallback. Cast IDs link impacts and deaths to the original decision.
public sealed record Entry(int Tick, EventKind Kind, int Actor, int Rule, string Action,
    int? Target = null, int? CastId = null, int? Due = null, string? Reason = null,
    Prediction? Forecast = null, int? Before = null, int? After = null, int? Amount = null,
    int? CausedBy = null);

public sealed record Cast(int Id, int Actor, int Rule, Ability Ability, int Target, int Due);
public sealed record Status(int Id, int Hp, int ReadyAt, Cast? Pending, int? KilledByCast = null);
public sealed record Frame(int Tick, ImmutableArray<Status> Units);
public sealed record Recording(Battle Input, Outcome Result, ImmutableArray<Frame> Frames,
    ImmutableArray<Entry> Events, uint FinalRandomState, int ForecastCount)
{
    public string Version => Battle.RulesVersion;
    public string RandomAlgorithm => Battle.RandomVersion;
}
