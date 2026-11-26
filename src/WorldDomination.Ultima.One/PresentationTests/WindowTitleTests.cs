using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Presentation;

namespace WorldDomination.Ultima.One.PresentationTests;

/// <summary>The window title follows the live scene (#181, #184): launcher, GEN, every OUT zone, and SPACE or MONDAIN trips.</summary>
public sealed class WindowTitleTests
{
    [Theory]
    [InlineData(OutZone.Overworld, "WorldDomination Ultima I - Overworld")]
    [InlineData(OutZone.Town, "WorldDomination Ultima I - Town")]
    [InlineData(OutZone.Castle, "WorldDomination Ultima I - Castle")]
    [InlineData(OutZone.Dungeon, "WorldDomination Ultima I - Dungeon")]
    public void ZoneStage_EachZone_HasItsOwnTitle(OutZone zone, string title) =>
        WindowTitle.For(WindowTitle.ZoneStage(zone)).ShouldBe(title);

    [Fact]
    public void Of_LauncherIntro_IsTheAppName()
    {
        // Arrange.
        var scene = new FrameScene(new LauncherSession(VideoAdapter.Ega));

        // Act.
        string title = WindowTitle.Of(scene);

        // Assert.
        title.ShouldBe("WorldDomination Ultima I");
    }

    [Fact]
    public void Of_OutOnTheOverworldThenInADungeonThenOutAgain_FollowsTheZone()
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
        _ = session.NavigateDungeon(Domain.Out.Dungeons.DungeonCommand.Climb);
        string back = WindowTitle.Of(harness.Scene);

        // Assert.
        session.Zone.ShouldBe(OutZone.Overworld);
        overworld.ShouldBe(WindowTitle.For(WindowTitle.Overworld));
        dungeon.ShouldBe(WindowTitle.For(WindowTitle.Dungeon));
        back.ShouldBe(WindowTitle.For(WindowTitle.Overworld));
    }

    [Fact]
    public void Of_GenBeforeOut_NamesTheGenScreen()
    {
        // Arrange.
        using var harness = new OverlayHarness();
        harness.Scene.Gen = SyntheticScenes.Gen(VideoAdapter.Ega, harness.Scratch);

        // Act.
        string title = WindowTitle.Of(harness.Scene);

        // Assert. GEN opens on its main menu; no adapter or slot is named.
        harness.Scene.Gen.Screen.ShouldBe(Domain.Gen.GenScreen.MainMenu);
        title.ShouldBe("WorldDomination Ultima I - Main Menu");
    }
}
