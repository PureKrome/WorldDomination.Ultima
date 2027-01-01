namespace WorldDomination.Ultima.Two.PresentationTests.Session.GameSessionTests;

public sealed class SaveExploredTests : GameSessionTestsBase
{
    [Fact]
    public void SaveExplored_GivenAnEarlierWrite_ShouldWriteOnlyWhatChangedSinceThen()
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
    public void SaveExplored_GivenNoWorldOrNoSidecarFile_ShouldDoNothing()
    {
        // Act and assert: no world yet.
        NewSession(null).SaveExplored();

        // A session whose player file has no sidecar still marks cells for the run and writes nothing.
        var session = InTheDungeon(edit: bytes => bytes[Torches] = 1);
        PressAndAdvance(session, BiosKeys.Character('I'));
        session.SaveExplored();
    }

    [Fact]
    public void SaveExplored_GivenTheSidecarCannotBeWritten_ShouldNotThrow()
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
