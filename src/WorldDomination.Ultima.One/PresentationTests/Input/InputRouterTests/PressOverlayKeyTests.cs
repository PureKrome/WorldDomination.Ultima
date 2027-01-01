using WorldDomination.Ultima.One.PresentationTests.Frames.FrameComposerTests;
using static WorldDomination.Ultima.One.PresentationTests.Input.InputRouterTests.InputRouterOverlayFixture;

namespace WorldDomination.Ultima.One.PresentationTests.Input.InputRouterTests;

/// <summary>
/// The overlay key and the overlay's pause as the router and runner see them (U1-11): it is caught before every mode's key table, GEN's name
/// entry types it instead, and the game's idle "Pass" does not advance while the overlay is open.
/// </summary>
public sealed class PressOverlayKeyTests
{
    [Fact]
    public void PressOverlayKey_GivenOut_ShouldOpenThePausedOverlayWithoutAnUnknownCommand()
    {
        // Arrange.
        using var harness = new OverlayHarness();
        harness.StartOut(SyntheticScenes.Out(SyntheticScenes.Record(39, 39)));
        var session = harness.Out!;

        // Act. The host sees the key-down (Oem3 whatever the layout types), then the text event only when the key was not handled.
        bool opened = harness.Router.PressOverlayKey();
        Type(harness.Router, HostKey.Oem3, '`');

        // Assert.
        opened.ShouldBeTrue();
        harness.Overlay.IsOpen.ShouldBeTrue();
        harness.Runner.IsPaused.ShouldBeTrue();
        session.MessageRows.ShouldNotContain("Huh?");
        session.CommandLine.ShouldNotBe("Huh?");
    }

    [Fact]
    public void PressOverlayKey_GivenTheOverlayIsOpen_ShouldCloseAndResume()
    {
        // Arrange.
        using var harness = new OverlayHarness();
        harness.Router.PressOverlayKey();

        // Act.
        bool closed = harness.Router.PressOverlayKey();

        // Assert.
        closed.ShouldBeTrue();
        harness.Overlay.IsOpen.ShouldBeFalse();
        harness.Runner.IsPaused.ShouldBeFalse();
    }

    [Fact]
    public void PressOverlayKey_GivenLoading_ShouldOpenAndNotSkipOrCountTheLoadingWait()
    {
        // Arrange.
        using var harness = new OverlayHarness();
        harness.Runner.StartLoading();
        harness.Step(TimeSpan.FromSeconds(2));

        // Act.
        harness.Router.PressOverlayKey();
        harness.Router.PressKey(K(HostKey.Space));
        harness.Step(TimeSpan.FromHours(1));
        harness.Router.PressOverlayKey();
        harness.Step(TimeSpan.FromSeconds(0.9));
        int early = harness.Launcher.Phase == LauncherPhase.Loading ? 0 : 1;
        harness.Step(TimeSpan.FromSeconds(0.2));

        // Assert. The hour spent open is not counted, and the key pressed in the overlay did not skip the loading screen.
        harness.Skips.ShouldBe(0);
        early.ShouldBe(0);
        harness.Launcher.Phase.ShouldNotBe(LauncherPhase.Loading);
    }

    [Fact]
    public void PressOverlayKey_GivenTheGenMainMenu_ShouldOpen()
    {
        // Arrange.
        using var harness = new OverlayHarness();
        harness.Scene.Gen = SyntheticScenes.Gen(VideoAdapter.Ega, harness.Scratch);

        // Act.
        bool opened = harness.Router.PressOverlayKey();

        // Assert.
        opened.ShouldBeTrue();
        harness.Router.OverlayKeyIsText.ShouldBeFalse();
    }

    [Fact]
    public void PressOverlayKey_GivenGenNameEntry_ShouldTypeTheCharacterInsteadOfOpening()
    {
        // Arrange.
        using var harness = new OverlayHarness();
        harness.Scene.Gen = ToNameEntry(harness.Scratch);

        // Act. The poll declines, the key-down is not handled, so the character arrives as text and is typed.
        bool opened = harness.Router.PressOverlayKey();
        Type(harness.Router, HostKey.Oem3, '`');
        Type(harness.Router, HostKey.Oem3, '~');
        harness.Router.TryPollGenKey(out char first).ShouldBeTrue();
        harness.Router.DeliverGenKey(first);

        // Assert.
        opened.ShouldBeFalse();
        harness.Router.OverlayKeyIsText.ShouldBeTrue();
        harness.Overlay.IsOpen.ShouldBeFalse();
        harness.Runner.IsPaused.ShouldBeFalse();
        harness.Gen!.Creation.Name.ShouldBe("`");
    }

    [Fact]
    public void PressOverlayKey_GivenOtherGenCreationSteps_ShouldOpen()
    {
        // Arrange. The name field is the only free text; the race, sex and class steps are single keys.
        using var harness = new OverlayHarness();
        var gen = SyntheticScenes.Gen(VideoAdapter.Ega, harness.Scratch);
        gen.PressKey('a');
        harness.Scene.Gen = gen;

        // Act.
        bool allocation = harness.Router.OverlayKeyIsText;

        // Assert.
        allocation.ShouldBeFalse();
        harness.Router.PressOverlayKey().ShouldBeTrue();
    }

    [Fact]
    public void PressOverlayKey_GivenGenNameEntryWhileOpen_ShouldCloseIt()
    {
        // Arrange. Opened earlier (an overlay can only be open when the key was not text), then a key that ends in name entry.
        using var harness = new OverlayHarness();
        harness.Router.PressOverlayKey();
        harness.Scene.Gen = ToNameEntry(harness.Scratch);

        // Act.
        bool closed = harness.Router.PressOverlayKey();

        // Assert.
        closed.ShouldBeTrue();
        harness.Overlay.IsOpen.ShouldBeFalse();
    }

    [Fact]
    public void PressOverlayKey_GivenOutUnderAGenSession_ShouldNotCountAsNameEntry()
    {
        // Arrange. OUT runs under the finished GEN session, whose screen is not Creation; but the router must look at OUT first.
        using var harness = new OverlayHarness();
        harness.Scene.Gen = ToNameEntry(harness.Scratch);
        harness.Scene.Out = SyntheticScenes.Out(SyntheticScenes.Record(39, 39));

        // Act.
        bool text = harness.Router.OverlayKeyIsText;

        // Assert.
        text.ShouldBeFalse();
        harness.Router.PressOverlayKey().ShouldBeTrue();
    }

    [Fact]
    public void PressOverlayKey_GivenSpace_ShouldOpenAndFreezeTheFlightPollClock()
    {
        // Arrange.
        using var harness = new OverlayHarness();
        harness.Scene.Gen = SyntheticScenes.Gen(VideoAdapter.Ega, harness.Scratch);
        harness.Scene.Out = FrameComposerTestsBase.Shuttle();
        harness.Scene.Out.PendingSpaceDeparture.ShouldNotBeNull();

        // Act.
        bool opened = harness.Router.PressOverlayKey();
        bool keyHandled = harness.Router.PressKey(K(HostKey.Space));
        harness.Router.PressOverlayKey();

        // Assert. While open the space bar went to the overlay, not to SPACE's key queue.
        opened.ShouldBeTrue();
        keyHandled.ShouldBeTrue();
        harness.Router.ReadSpaceKey().ShouldBe((byte)0);
        harness.Runner.IsPaused.ShouldBeFalse();
    }

    [Fact]
    public void PressOverlayKey_GivenMondain_ShouldOpenAndFreezeThePollClock()
    {
        // Arrange.
        using var harness = new OverlayHarness();
        harness.Scene.Gen = SyntheticScenes.Gen(VideoAdapter.Ega, harness.Scratch);
        var outSession = FrameComposerTestsBase.TimeMachine();
        var assets = MondainAssets.Load(VideoAdapter.Ega, (_, limit) => new byte[limit]);
        harness.Scene.Out = outSession;
        harness.Scene.Mondain = MondainSession.StartAt(
            outSession.PendingMondainDeparture.ShouldNotBeNull(), assets.Arena, DateTimeOffset.UnixEpoch);

        // Act.
        bool opened = harness.Router.PressOverlayKey();
        bool paused = harness.Runner.IsPaused;
        bool swallowed = harness.Router.PressKey(K(HostKey.Oem3));

        // Assert.
        opened.ShouldBeTrue();
        paused.ShouldBeTrue();
        swallowed.ShouldBeTrue();
    }

    [Fact]
    public void PressOverlayKey_GivenNoOverlay_ShouldDoNothing()
    {
        // Arrange.
        using var harness = new OverlayHarness();
        harness.Router.Overlay = null;

        // Act.
        bool opened = harness.Router.PressOverlayKey();

        // Assert.
        opened.ShouldBeFalse();
        harness.Runner.IsPaused.ShouldBeFalse();
    }
}
