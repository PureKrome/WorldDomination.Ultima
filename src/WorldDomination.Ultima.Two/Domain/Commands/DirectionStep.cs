using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Talk;

namespace WorldDomination.Ultima.Two.Domain.Commands;

/// <summary>What the direction read <c>2362</c> leaves behind: the step <c>[19]</c>, <c>[1a]</c> and the word it prints (<c>23b3-23dc</c>).</summary>
internal static class DirectionStep
{
    /// <summary>The step of the direction: <c>dx</c> is <c>[19]</c>, <c>dy</c> is <c>[1a]</c>.</summary>
    public static (int Dx, int Dy) Of(Direction direction) => direction switch
    {
        Direction.North => (0, -1),
        Direction.South => (0, 1),
        Direction.East => (1, 0),
        _ => (-1, 0)
    };

    /// <summary>The direction word <c>2362</c> prints.</summary>
    public static string Word(Direction direction) => direction switch
    {
        Direction.North => TalkTexts.North,
        Direction.South => TalkTexts.South,
        Direction.East => TalkTexts.East,
        _ => TalkTexts.West
    };
}
