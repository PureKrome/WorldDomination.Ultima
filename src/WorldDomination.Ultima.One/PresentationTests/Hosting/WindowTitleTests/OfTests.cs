namespace WorldDomination.Ultima.One.PresentationTests.Hosting.WindowTitleTests;

/// <summary>The window title follows the live scene (#181, #184): launcher, GEN, every OUT zone, and SPACE or MONDAIN trips.</summary>
public sealed class OfTests
{
    [Fact]
    public void Of_GivenTheLauncherIntro_ShouldBeTheAppName()
    {
        // Arrange.
        var scene = new FrameScene(new LauncherSession(VideoAdapter.Ega));

        // Act.
        string title = WindowTitle.Of(scene);

        // Assert.
        title.ShouldBe("WorldDomination Ultima I");
    }

    [Fact]
    public void Of_GivenOutOnTheOverworldThenInADungeonThenOutAgain_ShouldFollowTheZone()
    {
        // Arrange.
        using var harness = new OverlayHarness();
        byte[] record = SyntheticScenes.Record(48, 11);
        SyntheticScenes.Word(record, 0x32, 0);
        var session = SyntheticScenes.Out(record);
        harness.StartOut(session);
        string overworld = WindowTitle.Of(harness.Scene);

        // Act.
        _ = session.EnterDungeon();
        string dungeon = WindowTitle.Of(harness.Scene);
        _ = session.NavigateDungeon(DungeonCommand.Climb);
        string back = WindowTitle.Of(harness.Scene);

        // Assert.
        session.Zone.ShouldBe(OutZone.Overworld);
        overworld.ShouldBe(WindowTitle.For(WindowTitle.Overworld));
        dungeon.ShouldBe(WindowTitle.For(WindowTitle.Dungeon));
        back.ShouldBe(WindowTitle.For(WindowTitle.Overworld));
    }

    [Fact]
    public void Of_GivenGenBeforeOut_ShouldNameTheGenScreen()
    {
        // Arrange.
        using var harness = new OverlayHarness();
        harness.Scene.Gen = SyntheticScenes.Gen(VideoAdapter.Ega, harness.Scratch);

        // Act.
        string title = WindowTitle.Of(harness.Scene);

        // Assert. GEN opens on its main menu; no adapter or slot is named.
        harness.Scene.Gen.Screen.ShouldBe(GenScreen.MainMenu);
        title.ShouldBe("WorldDomination Ultima I - Main Menu");
    }
}
