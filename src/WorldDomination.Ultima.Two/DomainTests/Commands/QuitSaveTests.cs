using WorldDomination.Ultima.Two.Domain.Commands;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.DomainTests.Overworld;

namespace WorldDomination.Ultima.Two.DomainTests.Commands;

public sealed class QuitSaveTests
{
    // PLAYER offsets: [5a], [5b] the saved position and [5d] the last key.
    private const int SavedX = 0x24;
    private const int SavedY = 0x25;
    private const int LastKey = 0x27;

    [Fact]
    public void Run_OnFootOnEarth_WritesTheMapMonstersAndPlayerAndGoesOn()
    {
        // Arrange.
        var fixture = new WorldFixture();
        fixture.AddMapSet(2, 0);
        var state = fixture.Start(x: 12, y: 13);
        state.Map.SetTile(0, 0, 0x77);
        state.Monsters[0, 4] = 9;

        // Act.
        var result = QuitSaveCommand.Run(state);

        // Assert.
        result.ShouldBe(new QuitSaveResult("QUIT OR SAVE GAME.\nONE MOMENT PLEASE!", CommandEnd.Completed));
        fixture.Store.Files["MAPX20"][0].ShouldBe((byte)0x77);
        fixture.Store.Files["MONX20"][4].ShouldBe((byte)9);
        fixture.Store.Files["PLAYER"][SavedX].ShouldBe((byte)12);
        fixture.Store.Files["PLAYER"][SavedY].ShouldBe((byte)13);
        fixture.Store.Files["PLAYER"][LastKey].ShouldBe((byte)'Q');
    }

    // The order of the tests: the map first, then the planet, then the avatar.
    [Theory]
    [InlineData(1, 3, 0x22, "ONLY OUTDOORS!")]
    [InlineData(0, 3, 0x22, "ONLY ON EARTH!")]
    [InlineData(0, 0, 0x22, "ONLY ON FOOT!")]
    [InlineData(0, 0, 0x77, "ONLY ON FOOT!")]
    public void Run_Refused_BeepsAndWritesNothing(byte map, byte destination, byte avatar, string line)
    {
        // Arrange.
        var fixture = new WorldFixture();
        fixture.AddMapSet(2, map);
        var state = fixture.Start(map: map);
        state.Destination = destination;
        state.AvatarTile = avatar;
        var before = fixture.Store.Files.ToDictionary(file => file.Key, file => file.Value.ToArray());

        // Act.
        var result = QuitSaveCommand.Run(state);

        // Assert.
        result.ShouldBe(new QuitSaveResult("QUIT OR SAVE GAME.\n" + line, CommandEnd.Beeped));
        foreach (var (name, bytes) in before)
        {
            fixture.Store.Files[name].ShouldBe(bytes);
        }
    }

    [Fact]
    public void Run_FileCannotBeWritten_ReportsIt()
    {
        // Arrange.
        var fixture = new WorldFixture();
        fixture.AddMapSet(2, 0);
        var state = fixture.Start();
        fixture.Store.Remove("MONX20");

        // Act.
        var result = QuitSaveCommand.Run(state);

        // Assert.
        result.Fault.ShouldBe(new OverworldFault(OverworldFaultKind.FileUnwritable, "MONX20"));
    }
}
