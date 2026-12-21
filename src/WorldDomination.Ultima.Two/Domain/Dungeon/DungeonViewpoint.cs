namespace WorldDomination.Ultima.Two.Domain.Dungeon;

/// <summary>
/// What the renderer reads of the game state: the level <c>[25]</c>, the position <c>[0]</c>, <c>[1]</c> and the facing step <c>[2]</c>, <c>[3]</c> (each a signed byte, 1, 0 or
/// -1; the engine rotates it at <c>2920-2974</c>).
/// </summary>
/// <param name="Level">The level, 0 to 15.</param>
/// <param name="X">The x position.</param>
/// <param name="Y">The y position.</param>
/// <param name="FacingX">The facing step in x.</param>
/// <param name="FacingY">The facing step in y.</param>
public readonly record struct DungeonViewpoint(byte Level, byte X, byte Y, sbyte FacingX, sbyte FacingY);
