using WorldDomination.Ultima.Two.Presentation;

namespace WorldDomination.Ultima.Two.PresentationTests;

/// <summary>D)escend, I)gnite, K)limb and X)-it on the maps 0-3 (docs/ultima2/exe/ULTIMAII-dungeon-engine.md, "Level changes, I and X").</summary>
public sealed partial class GameSessionTests
{
    [Theory]
    [InlineData('D', "CMD: DESCEND-WHAT?", true)]
    [InlineData('K', "CMD: KLIMB-WHAT?", false)]
    [InlineData('I', "CMD: IGNITE TORCH", false)]
    [InlineData('X', "CMD: X-IT WHAT?", true)]
    public void Press_ADungeonLetterInTheWorld_SaysItAndBeepsOnlyWhenTheOriginalDoes(char letter, string line, bool beeps)
    {
        // Arrange: a torch, so that I would have one to use.
        var session = StartedWorld(edit: bytes => bytes[Torches] = 1);
        var heard = Listen(session);

        // Act.
        PressAndAdvance(session, BiosKeys.Character(letter));

        // Assert.
        Window(session).ShouldContain(line);
        heard.SelectMany(action => action).Contains("Beep").ShouldBe(beeps);
        session.World!.ToPlayerRecord().ToBytes()[Torches].ShouldBe((byte)1);
        session.World.ToPlayerRecord().ToBytes()[LastKey].ShouldBe((byte)letter);
    }

    [Fact]
    public void Press_XAboardAHorse_LeavesItOnTheCellAndGoesOnFoot()
    {
        // Arrange: board the horse under the player.
        var session = StartedOn(HorseTile);
        byte onFoot = session.World!.AvatarTile;
        PressAndAdvance(session, BiosKeys.Character('B'));
        byte mounted = session.World.AvatarTile;

        // Act.
        PressAndAdvance(session, BiosKeys.Character('X'));

        // Assert.
        mounted.ShouldNotBe(onFoot);
        session.World.AvatarTile.ShouldBe(onFoot);
        session.World.Map.TileAt(session.World.X, session.World.Y).ShouldBe(HorseTile);
        Window(session).ShouldContain("CMD: X-IT");
    }
}
