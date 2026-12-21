using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.DomainTests.Overworld;

namespace WorldDomination.Ultima.Two.DomainTests.Commands;

/// <summary>A started world with every cell 0x08, a player at (x, y) and helpers to place tiles; the player record is edited in place.</summary>
internal sealed class CommandWorld
{
    public CommandWorld(byte map = 0, byte x = 20, byte y = 20, byte era = 2)
    {
        var fixture = new WorldFixture();
        fixture.AddMapSet(era, map);
        State = fixture.Start(era, map, x, y);
    }

    public OverworldState State { get; }

    public byte[] Record => State.PlayerBytes;

    /// <summary>Writes a tile and rebuilds the view, so <see cref="OverworldState.TerrainUnderPlayer"/> follows the tile under the player.</summary>
    public CommandWorld Tile(byte x, byte y, byte tile)
    {
        State.Map.SetTile(x, y, tile);
        State.RefreshView();
        return this;
    }

    /// <summary>Sets the terrain under the player: the view value is <c>(tile &gt;&gt; 1) and 0xfe</c>, so tile <c>2 * view</c> gives <paramref name="view"/>.</summary>
    public CommandWorld Terrain(byte view) => Tile(State.X, State.Y, (byte)(view * 2));
}
