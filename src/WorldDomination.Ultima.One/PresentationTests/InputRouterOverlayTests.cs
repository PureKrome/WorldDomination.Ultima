using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Mondain;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Presentation;

namespace WorldDomination.Ultima.One.PresentationTests;

/// <summary>
/// The overlay key and the overlay's pause as the router and runner see them (U1-11): it is caught before every mode's key table, GEN's name
/// entry types it instead, and the game's idle "Pass" does not advance while the overlay is open.
/// </summary>
public sealed class InputRouterOverlayTests
{
    private static HostKeyEvent K(HostKey key, HostModifiers modifiers = HostModifiers.None) => new(key, modifiers);

    private static GenSession ToNameEntry(DirectoryInfo scratch)
    {
        var gen = SyntheticScenes.Gen(VideoAdapter.Ega, scratch);
        gen.PressKey('a');
        while (gen.Creation.PointsRemaining > 0)
        {
            if (!gen.PressKey(GenCreation.Right))
            {
                gen.PressKey(GenCreation.Down);
            }
        }

        foreach (char key in " AAA")
        {
            gen.PressKey(key);
        }

        gen.Creation.Step.ShouldBe(GenCreationStep.Name);
        return gen;
    }

    // What the host does with one press: the key-down first (a handled key makes no character), then the text event.
    private static void Type(InputRouter router, HostKey key, char character)
    {
        if (!router.PressKey(K(key)))
        {
            router.PressText(character, HostModifiers.None);
        }
    }

    [Fact]
    public void PressOverlayKey_Out_OpensThePausedOverlayWithoutAnUnknownCommand()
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
    public void PressKey_OutWithTheOverlayClosed_TheOverlayKeyIsHandledAndNeverReachesTheUnknownCommandHandler()
    {
        // Arrange.
        using var harness = new OverlayHarness();
        harness.StartOut(SyntheticScenes.Out(SyntheticScenes.Record(39, 39)));

        // Act. The key-down arrives before the poll has opened the overlay; and a shifted press types ~.
        bool plain = harness.Router.PressKey(K(HostKey.Oem3));
        bool shifted = harness.Router.PressKey(K(HostKey.Oem3, HostModifiers.Shift));

        // Assert. Handled means the host drops the character that would reach OUT as "Huh?".
        plain.ShouldBeTrue();
        shifted.ShouldBeTrue();
        harness.Out!.MessageRows.ShouldNotContain("Huh?");
    }

    [Fact]
    public void PressText_OutWithoutTheOverlay_AnUnknownCharacterStillReachesTheUnknownCommandHandler()
    {
        // Arrange. The control case: with no overlay configured nothing intercepts the key, so the tilde is OUT's to read.
        using var harness = new OverlayHarness();
        harness.StartOut(SyntheticScenes.Out(SyntheticScenes.Record(39, 39)));
        harness.Router.Overlay = null;

        // Act.
        bool keyHandled = harness.Router.PressKey(K(HostKey.Oem3));
        harness.Router.PressText('~', HostModifiers.None);

        // Assert.
        keyHandled.ShouldBeFalse();
        harness.Router.PressOverlayKey().ShouldBeFalse();
        harness.Out!.MessageRows.ShouldContain("Huh?");
    }

    [Fact]
    public void PressKey_WhileOpen_EveryKeyAndCharacterGoesToTheOverlayNotTheGame()
    {
        // Arrange.
        using var harness = new OverlayHarness();
        harness.StartOut(SyntheticScenes.Out(SyntheticScenes.Record(39, 39)));
        var before = harness.Out!.Position;
        harness.Router.PressOverlayKey();

        // Act.
        bool arrow = harness.Router.PressKey(K(HostKey.Left));
        bool text = harness.Router.PressText('a', HostModifiers.None);
        bool altKey = harness.Router.PressKey(K(HostKey.Right, HostModifiers.Alt));

        // Assert.
        arrow.ShouldBeTrue();
        text.ShouldBeTrue();
        altKey.ShouldBeTrue();
        harness.Out.Position.ShouldBe(before);
        harness.Overlay.Selected.ShouldBe(0);
    }

    [Fact]
    public void PressKey_WhileOpen_AltF4StillPassesToTheHostToCloseTheWindow()
    {
        // Arrange.
        using var harness = new OverlayHarness();
        harness.Router.PressOverlayKey();

        // Act.
        bool handled = harness.Router.PressKey(K(HostKey.F4, HostModifiers.Alt));

        // Assert.
        handled.ShouldBeFalse();
    }

    [Fact]
    public void PressOverlayKey_WhileOpen_ClosesAndResumes()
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
    public void PressOverlayKey_Loading_OpensAndTheLoadingWaitIsNotSkippedOrCounted()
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
    public void PressOverlayKey_GenMainMenu_Opens()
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
    public void PressOverlayKey_GenNameEntry_TypesTheCharacterInsteadOfOpening()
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
    public void PressOverlayKey_GenOtherCreationSteps_Opens()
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
    public void PressOverlayKey_GenNameEntryWhileOpen_ClosesIt()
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
    public void PressOverlayKey_OutUnderGenSession_IsNotNameEntry()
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
    public void PressOverlayKey_Space_OpensAndFreezesTheFlightPollClock()
    {
        // Arrange.
        using var harness = new OverlayHarness();
        harness.Scene.Gen = SyntheticScenes.Gen(VideoAdapter.Ega, harness.Scratch);
        harness.Scene.Out = FrameComposerTests.Shuttle();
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
    public void PressOverlayKey_Mondain_OpensAndFreezesThePollClock()
    {
        // Arrange.
        using var harness = new OverlayHarness();
        harness.Scene.Gen = SyntheticScenes.Gen(VideoAdapter.Ega, harness.Scratch);
        var outSession = FrameComposerTests.TimeMachine();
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
    public void PressOverlayKey_WithNoOverlay_DoesNothing()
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

    [Fact]
    public void Advance_OutIdle_1499PollsPlusTimeOpenPlusOnePollGivesExactlyOnePass()
    {
        // Arrange. OUT polls once every 3 BIOS ticks (NoKeyWait) and passes on the 1,500th empty poll: tick 4,500.
        const long PollTicks = 3, PollsBeforePass = 1499;
        using var harness = new OverlayHarness();
        harness.StartOut(SyntheticScenes.Out(SyntheticScenes.Record(39, 39)));
        var session = harness.Out!;
        while (harness.Runner.ProcessedOutTicks < PollsBeforePass * PollTicks)
        {
            harness.Step(TimeSpan.FromMilliseconds(10));
        }

        int passesBefore = session.MessageRows.Count(row => row == "Pass");

        // Act. The overlay is open for an hour and a half; the clocks and the poll counter stand still.
        harness.Router.PressOverlayKey();
        harness.Step(TimeSpan.FromHours(1.5));
        long ticksWhileOpen = harness.Runner.ProcessedOutTicks;
        harness.Router.PressOverlayKey();
        harness.Step(TimeSpan.Zero);
        int passesAfterResume = session.MessageRows.Count(row => row == "Pass");
        while (harness.Runner.ProcessedOutTicks < (PollsBeforePass + 1) * PollTicks)
        {
            harness.Step(TimeSpan.FromMilliseconds(10));
        }

        // Assert. One poll after closing is the 1,500th: exactly one Pass.
        passesBefore.ShouldBe(0);
        ticksWhileOpen.ShouldBe(PollsBeforePass * PollTicks);
        passesAfterResume.ShouldBe(0);
        session.MessageRows.Count(row => row == "Pass").ShouldBe(1);
    }
}
