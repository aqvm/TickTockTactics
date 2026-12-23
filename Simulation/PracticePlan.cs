using System.Collections.Immutable;

namespace TickTockTactics;

public enum Instruction { MendHalf, MendWounded, Predict, Attack, MendAlways, Finish }

public sealed record PracticePlan(Cell KnightCell, Cell ClericCell, bool Premonition,
    ImmutableArray<Instruction> KnightOrders, ImmutableArray<Instruction> ClericOrders)
{
    public static PracticePlan Initial => new(new(1, Rank.Front), new(1, Rank.Back),
        false, [], [Instruction.MendHalf]);

    public PracticePlan Place(int id, Cell destination)
    {
        return id switch
        {
            BellTolls.Knight => this with { KnightCell = destination,
                ClericCell = destination == ClericCell ? KnightCell : ClericCell },
            BellTolls.Cleric => this with { ClericCell = destination,
                KnightCell = destination == KnightCell ? ClericCell : KnightCell },
            _ => throw new ArgumentOutOfRangeException(nameof(id))
        };
    }

    public Battle Build()
    {
        var b = BellTolls.Create(false);
        var knight = b.Units[0] with { Cell = KnightCell, Orders = Compile(KnightOrders, true) };
        var cleric = b.Units[1] with { Cell = ClericCell, Orders = Compile(ClericOrders, false),
            Premonition = Premonition };
        return new([knight, cleric, b.Units[2], b.Units[3]], b.Seed);
    }

    private ImmutableArray<Order> Compile(ImmutableArray<Instruction> rules, bool knight) =>
        [.. rules.Select(i => i switch
        {
            Instruction.Attack => new Order(knight ? BellTolls.Strike : BellTolls.Bolt),
            Instruction.Finish when knight => new Order(BellTolls.Throw, Condition.BelowPercent, 10),
            Instruction.Predict when !knight && Premonition => new Order(BellTolls.Mend, Condition.LethalWithinSecond),
            Instruction.MendHalf when !knight => new Order(BellTolls.Mend, Condition.BelowPercent, 50),
            Instruction.MendWounded when !knight => new Order(BellTolls.Mend, Condition.BelowPercent, 100),
            Instruction.MendAlways when !knight => new Order(BellTolls.Mend),
            _ => throw new ArgumentException($"Unavailable order {i}")
        })];
}
