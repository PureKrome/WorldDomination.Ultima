using WorldDomination.Ultima.Two.Domain.Saves;
using WorldDomination.Ultima.Two.Domain.Text;
using WorldDomination.Ultima.Two.Presentation;

namespace WorldDomination.Ultima.Two.PresentationTests;

// U2-H4 (#303): the explored cells of a tower or dungeon are written when the Avatar leaves it and when the game closes, not only with the PLAYER save.
public sealed partial class GameSessionTests
{
    // The sidecar as it is on disk, or null when there is no file yet.
    private PlayerSidecar? SidecarOnDisk(GameSession session)
    {
        string path = Path.Combine(_sidecarFolder!, "PLAYER.json");
        if (!File.Exists(path))
        {
            return null;
        }

        PlayerSidecar.Parse(File.ReadAllBytes(path), session.World!.ToPlayerRecord().Name, out var sidecar).ShouldBe(SidecarStatus.Usable);
        return sidecar;
    }

    private static bool CellOnDisk(PlayerSidecar? sidecar, GameSession session) =>
        sidecar is not null && sidecar.IsMapCellSeen(DungeonMapKey, 0, session.World!.X, session.World.Y);

    [Fact]
    public void Explored_WhileInTheDungeon_IsNotWrittenYet_ButLeavingByTheLadderWritesIt()
    {
        // Arrange.
        var session = WithSidecar(() => InTheDungeon(edit: bytes => bytes[Torches] = 1));
        SetCell(session, 5, 5, LadderUp);
        PressAndAdvance(session, BiosKeys.Character('I'));
        byte x = session.World!.X, y = session.World.Y;
        CellOnDisk(SidecarOnDisk(session), session).ShouldBeFalse();

        // Act.
        PressAndAdvance(session, BiosKeys.Character('K'));

        // Assert.
        session.World.MapNumber.ShouldBe((byte)0);
        var saved = SidecarOnDisk(session);
        saved.ShouldNotBeNull();
        saved.IsMapCellSeen(DungeonMapKey, 0, x, y).ShouldBeTrue();
    }

    [Fact]
    public void Explored_WhenTheAvatarDiesInTheDungeon_IsWritten()
    {
        // Arrange: lit on level 1 and the trap kills, as in the plain trap death test; level 0 was explored by the I turn.
        byte[] script = [.. Enumerable.Repeat((byte)0xff, 186), 0x00, 0xff];
        var session = WithSidecar(() => InTheDungeon(random: new RandomScript(script), edit: bytes => bytes[Torches] = 1));
        SetCell(session, 5, 5, LadderDown);
        PressAndAdvance(session, BiosKeys.Character('I'));
        PressAndAdvance(session, BiosKeys.Character('D'));
        CellOnDisk(SidecarOnDisk(session), session).ShouldBeFalse();

        // Act.
        PressAndAdvance(session, BiosKeys.Up);

        // Assert.
        session.TextRow(TextScreen.ScrollTopRow + 2).ShouldStartWith("A IS DEAD!");
        CellOnDisk(SidecarOnDisk(session), session).ShouldBeTrue();
    }

    [Fact]
    public void SaveExplored_WritesOnlyWhatChangedSinceTheLastWrite()
    {
        // Arrange.
        var session = WithSidecar(() => InTheDungeon(edit: bytes => bytes[Torches] = 1));
        PressAndAdvance(session, BiosKeys.Character('I'));
        CellOnDisk(SidecarOnDisk(session), session).ShouldBeFalse();

        // Act: the game closes in the dungeon.
        session.SaveExplored();

        // Assert: written, and a second close with no new cells does not write again.
        CellOnDisk(SidecarOnDisk(session), session).ShouldBeTrue();
        File.Delete(Path.Combine(_sidecarFolder!, "PLAYER.json"));
        session.SaveExplored();
        SidecarOnDisk(session).ShouldBeNull();
    }

    [Fact]
    public void SaveExplored_BeforeAnyWorld_OrWithoutASidecarFile_DoesNothing()
    {
        // Act and assert: no world yet.
        NewSession(null).SaveExplored();

        // A session whose player file has no sidecar still marks cells for the run and writes nothing.
        var session = InTheDungeon(edit: bytes => bytes[Torches] = 1);
        PressAndAdvance(session, BiosKeys.Character('I'));
        session.SaveExplored();
    }

    [Fact]
    public void SaveExplored_WhenTheSidecarCannotBeWritten_DoesNotThrow()
    {
        // Arrange: a folder where the file must go is a directory of that name.
        var session = WithSidecar(() => InTheDungeon(edit: bytes => bytes[Torches] = 1));
        Directory.CreateDirectory(Path.Combine(_sidecarFolder!, "PLAYER.json"));
        PressAndAdvance(session, BiosKeys.Character('I'));

        // Act and assert.
        Should.NotThrow(session.SaveExplored);
        _sidecarFile!.SidecarProblem.ShouldNotBeNull();
    }
}
