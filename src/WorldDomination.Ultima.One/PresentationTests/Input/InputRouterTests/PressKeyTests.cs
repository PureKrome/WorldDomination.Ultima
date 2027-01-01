using WorldDomination.Ultima.One.PresentationTests.Frames.FrameComposerTests;
using static WorldDomination.Ultima.One.PresentationTests.Panels.SidePanelTests.SidePanelFixture;

namespace WorldDomination.Ultima.One.PresentationTests.Input.InputRouterTests;

/// <summary>
/// <para>
/// The overlay key and the overlay's pause as the router and runner see them (U1-11): it is caught before every mode's key table, GEN's name
/// entry types it instead, and the game's idle "Pass" does not advance while the overlay is open.
/// </para>
/// <para>Host-neutral key routing: each program's key table, the BIOS type-ahead and the Alt/Ctrl pass-through.</para>
/// <para>The side panel beside the frame: when each part shows, the F11 and F12 toggles, the layout, and what it draws.</para>
/// </summary>
public sealed class PressKeyTests : InputRouterTestsBase
{
    [Fact]
    public void PressKey_GivenOutWithTheOverlayClosed_ShouldHandleTheOverlayKeyAndNeverReachTheUnknownCommandHandler()
    {
        // Arrange.
        using var harness = new OverlayHarness();
        harness.StartOut(SyntheticScenes.Out(SyntheticScenes.Record(39, 39)));

        // Act. The key-down arrives before the poll has opened the overlay; and a shifted press types ~.
        bool plain = harness.Router.PressKey(InputRouterOverlayFixture.K(HostKey.Oem3));
        bool shifted = harness.Router.PressKey(InputRouterOverlayFixture.K(HostKey.Oem3, HostModifiers.Shift));

        // Assert. Handled means the host drops the character that would reach OUT as "Huh?".
        plain.ShouldBeTrue();
        shifted.ShouldBeTrue();
        harness.Out!.MessageRows.ShouldNotContain("Huh?");
    }

    [Fact]
    public void PressKey_GivenTheOverlayIsOpen_ShouldSendEveryKeyAndCharacterToTheOverlayNotTheGame()
    {
        // Arrange.
        using var harness = new OverlayHarness();
        harness.StartOut(SyntheticScenes.Out(SyntheticScenes.Record(39, 39)));
        var before = harness.Out!.Position;
        harness.Router.PressOverlayKey();

        // Act.
        bool arrow = harness.Router.PressKey(InputRouterOverlayFixture.K(HostKey.Left));
        bool text = harness.Router.PressText('a', HostModifiers.None);
        bool altKey = harness.Router.PressKey(InputRouterOverlayFixture.K(HostKey.Right, HostModifiers.Alt));

        // Assert.
        arrow.ShouldBeTrue();
        text.ShouldBeTrue();
        altKey.ShouldBeTrue();
        harness.Out.Position.ShouldBe(before);
        harness.Overlay.Selected.ShouldBe(0);
    }

    [Fact]
    public void PressKey_GivenTheOverlayIsOpenAndAltF4_ShouldStillPassToTheHostToCloseTheWindow()
    {
        // Arrange.
        using var harness = new OverlayHarness();
        harness.Router.PressOverlayKey();

        // Act.
        bool handled = harness.Router.PressKey(InputRouterOverlayFixture.K(HostKey.F4, HostModifiers.Alt));

        // Assert.
        handled.ShouldBeFalse();
    }

    [Fact]
    public void PressKey_GivenTheGameIsLoading_ShouldSkipTheWaitOnAnyKey()
    {
        // Arrange.
        var (host, router) = Routed();

        // Act.
        bool handled = router.PressKey(K(HostKey.A));

        // Assert.
        handled.ShouldBeTrue();
        host.Skips.ShouldBe(1);
    }

    [Theory]
    [InlineData(HostKey.ShiftKey)]
    [InlineData(HostKey.ControlKey)]
    [InlineData(HostKey.Menu)]
    [InlineData(HostKey.CapsLock)]
    [InlineData(HostKey.NumLock)]
    [InlineData(HostKey.Scroll)]
    [InlineData(HostKey.LWin)]
    [InlineData(HostKey.RWin)]
    [InlineData(HostKey.None)]
    public void PressKey_GivenTheGameIsLoadingAndALoneModifierKey_ShouldNotSkipTheWait(HostKey key)
    {
        // Arrange.
        var (host, router) = Routed();

        // Act.
        bool handled = router.PressKey(K(key));

        // Assert. Swallowed, but DOS delivers nothing.
        handled.ShouldBeTrue();
        host.Skips.ShouldBe(0);
    }

    [Fact]
    public void PressKey_GivenLoadingHasFinished_ShouldGiveTheLauncherTheDosKey()
    {
        // Arrange. The fizzle starts once the castle file is read; a key then stops the intro.
        var (host, router) = Routed();
        host.Launcher.Start(new byte[32_000]);
        host.Launcher.Phase.ShouldNotBe(LauncherPhase.Loading);

        // Act.
        bool handled = router.PressKey(K(HostKey.Space));

        // Assert.
        handled.ShouldBeTrue();
        host.Skips.ShouldBe(0);
    }

    [Fact]
    public void PressKey_GivenAltF4_ShouldLeaveItToTheHost()
    {
        // Arrange.
        var (host, router) = Routed();

        // Act.
        bool handled = router.PressKey(K(HostKey.F4, Alt));

        // Assert.
        handled.ShouldBeFalse();
        host.Skips.ShouldBe(0);
    }

    [Fact]
    public void PressKey_GivenGenControlKeys_ShouldHandleThemAndRedraw()
    {
        // Arrange.
        var (host, router) = Routed(h => h.Gen = SyntheticScenes.Gen(VideoAdapter.Ega, _scratch));

        // Act.
        bool handled = router.PressKey(K(HostKey.Down));

        // Assert. Down on the main menu moves nothing, but the key is consumed.
        handled.ShouldBeTrue();
    }

    [Theory]
    [InlineData(HostKey.A, HostModifiers.None)]
    [InlineData(HostKey.Enter, Ctrl)]
    [InlineData(HostKey.F1, HostModifiers.None)]
    public void PressKey_GivenGenAndAnyOtherKey_ShouldLeaveItToTheHost(HostKey key, HostModifiers modifiers)
    {
        // Arrange.
        var (_, router) = Routed(h => h.Gen = SyntheticScenes.Gen(VideoAdapter.Ega, _scratch));

        // Act and assert. Printable letters arrive as text instead.
        router.PressKey(K(key, modifiers)).ShouldBeFalse();
    }

    [Theory]
    [InlineData(HostKey.Right)]
    [InlineData(HostKey.Left)]
    [InlineData(HostKey.Up)]
    [InlineData(HostKey.Down)]
    [InlineData(HostKey.Space)]
    public void PressKey_GivenOutCommandKeys_ShouldDispatchThemAndRedraw(HostKey key)
    {
        // Arrange.
        var (host, router) = Routed(h => h.Out = Overworld());

        // Act.
        bool handled = router.PressKey(K(key));

        // Assert. The timer ticks run first, then the command.
        handled.ShouldBeTrue();
        host.Advances.ShouldBe(1);
        host.Redraws.ShouldBe(1);
    }

    [Fact]
    public void PressKey_GivenAnArrowKeyInOut_ShouldMoveTheWalker()
    {
        // Arrange.
        var (host, router) = Routed(h => h.Out = Overworld());
        var before = host.Out!.Position;

        // Act.
        router.PressKey(K(HostKey.Right));

        // Assert.
        host.Out.Position.ShouldNotBe(before);
    }

    [Theory]
    [InlineData(HostKey.G)]
    [InlineData(HostKey.H)]
    [InlineData(HostKey.N)]
    [InlineData(HostKey.D1)]
    [InlineData(HostKey.F1)]
    [InlineData(HostKey.I)]
    [InlineData(HostKey.K)]
    [InlineData(HostKey.O)]
    [InlineData(HostKey.U)]
    public void PressKey_GivenPrintableKeysInOut_ShouldLeaveThemForTheTextEvent(HostKey key)
    {
        // Arrange.
        var (host, router) = Routed(h => h.Out = Overworld());

        // Act.
        bool handled = router.PressKey(K(key));

        // Assert. Not a command key here: nothing advances, nothing draws.
        handled.ShouldBeFalse();
        host.Advances.ShouldBe(0);
        host.Redraws.ShouldBe(0);
    }

    [Theory]
    [InlineData(HostKey.D4, HostKey.D6)]
    [InlineData(HostKey.NumPad8, HostKey.NumPad2)]
    public void PressKey_GivenOutDigitAttackShortcuts_ShouldBeginAnAttackAndAimingShouldConsumeTheNextKey(HostKey first, HostKey second)
    {
        // Arrange. A walker with no ranged weapon refuses at once, so the first key ends there.
        var (host, router) = Routed(h => h.Out = Overworld());

        // Act.
        bool handled = router.PressKey(K(first));
        bool again = router.PressKey(K(second));

        // Assert.
        handled.ShouldBeTrue();
        again.ShouldBeTrue();
        host.Redraws.ShouldBe(2);
    }

    [Fact]
    public void PressKey_GivenAShiftedDigitInOut_ShouldNotBeAnAttackShortcut()
    {
        // Arrange.
        var (host, router) = Routed(h => h.Out = Overworld());

        // Act.
        bool handled = router.PressKey(K(HostKey.D4, Shift));

        // Assert. Shift+4 is a printable "$": text, not a command.
        handled.ShouldBeFalse();
        host.Advances.ShouldBe(0);
    }

    [Fact]
    public void PressKey_GivenAShiftedArrowInOut_ShouldRunTheAdvanceButNotMove()
    {
        // Arrange. The key counts as a command key (letter), but only the bare arrow moves.
        var (host, router) = Routed(h => h.Out = Overworld());
        var before = host.Out!.Position;

        // Act.
        bool handled = router.PressKey(K(HostKey.Right, Shift));

        // Assert.
        handled.ShouldBeFalse();
        host.Advances.ShouldBe(1);
        host.Out.Position.ShouldBe(before);
    }

    [Theory]
    [InlineData(HostKey.Right, Alt)]
    [InlineData(HostKey.Right, Ctrl)]
    [InlineData(HostKey.A, Ctrl)]
    [InlineData(HostKey.Space, Alt)]
    [InlineData(HostKey.Q, Ctrl)]
    public void PressKey_GivenAltOrCtrlInOut_ShouldPassThroughToTheHost(HostKey key, HostModifiers modifiers)
    {
        // Arrange.
        var (host, router) = Routed(h => h.Out = Overworld());

        // Act.
        bool handled = router.PressKey(K(key, modifiers));

        // Assert.
        handled.ShouldBeFalse();
        host.Advances.ShouldBe(0);
        host.Redraws.ShouldBe(0);
    }

    [Fact]
    public void PressKey_GivenThePlayerIsDeadInOut_ShouldReturnFalseAfterTheAdvance()
    {
        // Arrange. One hit point of hunger: starve the walker, then press a command key.
        var (host, router) = Routed(h => h.Out = SyntheticScenes.Out(SyntheticScenes.Record(39, 39, hits: 0)));
        host.Out!.IsDead.ShouldBeTrue();

        // Act.
        bool handled = router.PressKey(K(HostKey.Right));

        // Assert.
        handled.ShouldBeFalse();
        host.Advances.ShouldBe(1);
    }

    [Fact]
    public void PressKey_GivenOutIsAnimating_ShouldKeepTheKeyUntilTheAnimationEnds()
    {
        // Arrange. A kill draws the projectile; DOS takes no key until it ends.
        var (host, router) = Routed(h => h.Out = ShootingWalker());
        var session = host.Out!;
        _ = session.BeginAttack(OutDirection.East);
        session.IsAnimating.ShouldBeTrue();
        var before = session.Position;

        // Act.
        bool typed = router.PressKey(K(HostKey.Down));
        bool text = router.PressText('~', HostModifiers.None);
        session.Position.ShouldBe(before);
        int redraws = host.Redraws;
        while (session.IsAnimating)
        {
            session.AdvanceDosTimerTick();
        }

        router.DrainOutTypeAhead(session);

        // Assert. Both are consumed at once and read in order once the wait ends.
        typed.ShouldBeTrue();
        text.ShouldBeTrue();
        redraws.ShouldBe(0);
        session.Position.ShouldNotBe(before);
        host.Redraws.ShouldBeGreaterThanOrEqualTo(1);
    }

    [Theory]
    [InlineData(HostKey.C)]
    [InlineData(HostKey.E)]
    [InlineData(HostKey.F)]
    [InlineData(HostKey.A)]
    public void PressKey_GivenOtherOutCommandKeys_ShouldDispatchThemAndRedraw(HostKey key)
    {
        // Arrange.
        var (host, router) = Routed(h => h.Out = Overworld());

        // Act.
        bool handled = router.PressKey(K(key));

        // Assert. Q is covered by its own test: it shows the save-failure dialog instead of redrawing.
        handled.ShouldBeTrue();
        host.Redraws.ShouldBe(1);
        host.SaveError.ShouldBeNull();
    }

    [Fact]
    public void PressKey_GivenQuitInTheOverworldWithoutASaveSlot_ShouldReportTheSaveErrorToTheHost()
    {
        // Arrange. The synthetic session has no storage behind it, so the save cannot be written.
        var (host, router) = Routed(h => h.Out = Overworld());

        // Act.
        bool handled = router.PressKey(K(HostKey.Q));

        // Assert.
        handled.ShouldBeTrue();
        host.SaveError.ShouldNotBeNullOrWhiteSpace();
        host.Out!.MessageRows.ShouldContain("Save failed.");
        host.Redraws.ShouldBe(0);
    }

    [Fact]
    public void PressKey_GivenOutIsAiming_ShouldFinishTheAttackOnADirectionAndIgnoreOtherKeys()
    {
        // Arrange.
        var (host, router) = Routed(h => h.Out = ShootingWalker());
        router.PressKey(K(HostKey.A));
        host.Out!.IsAiming.ShouldBeTrue();

        // Act.
        bool ignored = router.PressKey(K(HostKey.F1));
        bool stillAiming = host.Out.IsAiming;
        bool handled = router.PressKey(K(HostKey.Right));

        // Assert. Function keys do not cancel the aim; an arrow answers it.
        ignored.ShouldBeFalse();
        stillAiming.ShouldBeTrue();
        handled.ShouldBeTrue();
        host.Out.IsAiming.ShouldBeFalse();
    }

    [Theory]
    [InlineData(HostKey.Escape)]
    [InlineData(HostKey.Enter)]
    [InlineData(HostKey.Back)]
    [InlineData(HostKey.Q)]
    public void PressKey_GivenOutIsAiming_ShouldEndTheAimOnCancelKeys(HostKey key)
    {
        // Arrange.
        var (host, router) = Routed(h => h.Out = ShootingWalker());
        router.PressKey(K(HostKey.A));

        // Act.
        router.PressKey(K(key));

        // Assert.
        host.Out!.IsAiming.ShouldBeFalse();
    }

    [Fact]
    public void PressKey_GivenAnOutInteraction_ShouldRouteRepliesAndNotPlainKeys()
    {
        // Arrange. Z)tats opens a screen that waits for a reply.
        var (host, router) = Routed(h => h.Out = Overworld());
        router.PressText('z', HostModifiers.None);
        host.Out!.IsInteracting.ShouldBeTrue();

        // Act.
        bool arrow = router.PressKey(K(HostKey.Left));
        bool letter = router.PressKey(K(HostKey.A));
        bool escape = router.PressKey(K(HostKey.Escape));

        // Assert. Arrow keys are replies (01-04); a letter arrives as text instead.
        arrow.ShouldBeTrue();
        letter.ShouldBeFalse();
        escape.ShouldBeTrue();
    }

    [Theory]
    [InlineData(HostKey.Up)]
    [InlineData(HostKey.Left)]
    [InlineData(HostKey.Right)]
    [InlineData(HostKey.Down)]
    [InlineData(HostKey.Space)]
    [InlineData(HostKey.I)]
    [InlineData(HostKey.K)]
    [InlineData(HostKey.A)]
    [InlineData(HostKey.O)]
    [InlineData(HostKey.U)]
    [InlineData(HostKey.C)]
    [InlineData(HostKey.D4)]
    public void PressKey_GivenOutIsInADungeon_ShouldNavigateOnCommandKeys(HostKey key)
    {
        // Arrange. I, K, O, U arrive as key-downs only in a dungeon.
        var (host, router) = Dungeon();

        // Act.
        bool handled = router.PressKey(K(key));

        // Assert.
        handled.ShouldBeTrue();
        host.Redraws.ShouldBe(1);
    }

    [Fact]
    public void PressKey_GivenTheDungeonIsTurning_ShouldChangeTheFacing()
    {
        // Arrange.
        var (host, router) = Dungeon();
        string before = host.Out!.DungeonFacingLabel!;

        // Act.
        router.PressKey(K(HostKey.Left));

        // Assert.
        host.Out.DungeonFacingLabel.ShouldNotBe(before);
    }

    [Theory]
    [InlineData(HostKey.Left, HostModifiers.None, 1)]
    [InlineData(HostKey.Right, HostModifiers.None, 2)]
    [InlineData(HostKey.Up, HostModifiers.None, 3)]
    [InlineData(HostKey.Down, HostModifiers.None, 4)]
    [InlineData(HostKey.Space, HostModifiers.None, ' ')]
    [InlineData(HostKey.Escape, HostModifiers.None, 0x1b)]
    [InlineData(HostKey.Enter, HostModifiers.None, 0x0d)]
    [InlineData(HostKey.Back, HostModifiers.None, 0x08)]
    [InlineData(HostKey.F1, HostModifiers.None, 0xc9)]
    [InlineData(HostKey.F10, HostModifiers.None, 0xd2)]
    [InlineData(HostKey.A, HostModifiers.None, 'A')]
    [InlineData(HostKey.Z, Shift, 'Z')]
    [InlineData(HostKey.D0, HostModifiers.None, '0')]
    [InlineData(HostKey.D9, HostModifiers.None, '9')]
    [InlineData(HostKey.D5, Shift, 0xff)]
    [InlineData(HostKey.NumPad0, HostModifiers.None, '0')]
    [InlineData(HostKey.NumPad9, HostModifiers.None, '9')]
    [InlineData(HostKey.F11, HostModifiers.None, 0xff)]
    [InlineData(HostKey.Tab, HostModifiers.None, 0xff)]
    public void PressKey_GivenSpaceIsRunning_ShouldQueueTheDosByte(HostKey key, HostModifiers modifiers, int expected)
    {
        // Arrange.
        var (_, router) = Space();

        // Act.
        bool handled = router.PressKey(K(key, modifiers));

        // Assert.
        handled.ShouldBeTrue();
        router.ReadSpaceKey().ShouldBe((byte)expected);
        router.ReadSpaceKey().ShouldBe((byte)0);
    }

    [Theory]
    [InlineData(HostKey.ShiftKey)]
    [InlineData(HostKey.ControlKey)]
    [InlineData(HostKey.Menu)]
    public void PressKey_GivenSpaceAndALoneModifierKey_ShouldQueueNothing(HostKey key)
    {
        // Arrange.
        var (_, router) = Space();

        // Act.
        bool handled = router.PressKey(K(key));

        // Assert.
        handled.ShouldBeTrue();
        router.ReadSpaceKey().ShouldBe((byte)0);
    }

    [Fact]
    public void PressKey_GivenSpaceAndAltOrCtrl_ShouldConsumeTheKeyButNotQueueIt()
    {
        // Arrange.
        var (_, router) = Space();

        // Act.
        bool alt = router.PressKey(K(HostKey.A, Alt));
        bool ctrl = router.PressKey(K(HostKey.A, Ctrl));

        // Assert. The program is busy, so the key never reaches the host.
        alt.ShouldBeTrue();
        ctrl.ShouldBeTrue();
        router.ReadSpaceKey().ShouldBe((byte)0);
    }

    [Fact]
    public void PressKey_GivenSpaceFailedToLoad_ShouldDropKeys()
    {
        // Arrange.
        var (host, router) = Space();
        host.SpaceLoadFailed = true;

        // Act.
        router.PressKey(K(HostKey.A));

        // Assert.
        router.ReadSpaceKey().ShouldBe((byte)0);
    }

    [Fact]
    public void PressKey_GivenTheSpaceKeyQueueIsFull_ShouldDropTheSixteenthKey()
    {
        // Arrange.
        var (_, router) = Space();

        // Act.
        for (int i = 0; i < 16; i++)
        {
            router.PressKey(K(HostKey.A));
        }

        // Assert.
        int count = 0;
        while (router.ReadSpaceKey() != 0)
        {
            count++;
        }

        count.ShouldBe(15);
    }

    [Fact]
    public void PressKey_GivenTheMondainIntro_ShouldOnlyAdvanceOnSpaceOrEnter()
    {
        // Arrange.
        var (host, router) = Mondain(intro: true);
        var intro = host.MondainIntro!;
        var page = intro.Page;

        // Act.
        bool ignored = router.PressKey(K(HostKey.A));
        int quietRedraws = host.Redraws;
        bool handled = router.PressKey(K(HostKey.Space, Shift));

        // Assert.
        ignored.ShouldBeTrue();
        handled.ShouldBeTrue();
        quietRedraws.ShouldBe(0);
        host.Redraws.ShouldBe(1);
        host.PollRestarts.ShouldBe(1);
        intro.Page.ShouldNotBe(page);
    }

    [Fact]
    public void PressKey_GivenTheMondainIntroAndEnter_ShouldAlsoAdvanceTheIntro()
    {
        // Arrange.
        var (host, router) = Mondain(intro: true);
        var page = host.MondainIntro!.Page;

        // Act.
        router.PressKey(K(HostKey.Enter));

        // Assert.
        host.MondainIntro.Page.ShouldNotBe(page);
    }

    [Theory]
    [InlineData(HostKey.Right, Alt)]
    [InlineData(HostKey.Space, Ctrl)]
    public void PressKey_GivenMondainAndAltOrCtrl_ShouldConsumeTheKeyWithoutACommand(HostKey key, HostModifiers modifiers)
    {
        // Arrange.
        var (host, router) = Mondain();

        // Act.
        bool handled = router.PressKey(K(key, modifiers));

        // Assert.
        handled.ShouldBeTrue();
        host.Redraws.ShouldBe(0);
        host.Flashes.ShouldBe(0);
    }

    [Theory]
    [InlineData(HostKey.Right)]
    [InlineData(HostKey.Space)]
    [InlineData(HostKey.G)]
    [InlineData(HostKey.I)]
    [InlineData(HostKey.N)]
    public void PressKey_GivenMondainCommands_ShouldFinishWithAFlashPollRestartAndRedraw(HostKey key)
    {
        // Arrange.
        var (host, router) = Mondain();

        // Act.
        router.PressKey(K(key));

        // Assert.
        host.Flashes.ShouldBe(1);
        host.PollRestarts.ShouldBe(1);
        host.Redraws.ShouldBe(1);
        router.MondainPrompt.ShouldBe(HostKey.None);
    }

    [Theory]
    [InlineData(HostKey.B, "Board?")]
    [InlineData(HostKey.D, "Drop?")]
    [InlineData(HostKey.E, "Enter?")]
    [InlineData(HostKey.F, "Fire?")]
    [InlineData(HostKey.H, "Hyperjump?")]
    [InlineData(HostKey.K, "Klimb?")]
    [InlineData(HostKey.O, "Open?")]
    [InlineData(HostKey.Q, "Quit...is not allowed!")]
    [InlineData(HostKey.S, "Steal...he's watching,", "That would be foolish!")]
    [InlineData(HostKey.T, "Transact...Mondain will", "not negotiate!")]
    [InlineData(HostKey.U, "Unlock?")]
    [InlineData(HostKey.V, "View?")]
    [InlineData(HostKey.X, "Xit?")]
    public void PressKey_GivenMondainRefusals_ShouldAddADistinctRefusalLine(HostKey key, params string[] expected)
    {
        // Arrange.
        var (host, router) = Mondain();

        // Act.
        router.PressKey(K(key));

        // Assert.
        host.Mondain!.Messages.ShouldBe(expected);
        host.Redraws.ShouldBe(1);
    }

    [Fact]
    public void PressKey_GivenEachMondainRefusalKey_ShouldShowItsOwnText()
    {
        // Arrange.
        var lines = new HashSet<string>();
        foreach (var key in new[] { HostKey.B, HostKey.D, HostKey.E, HostKey.F, HostKey.H, HostKey.K, HostKey.O, HostKey.Q,
            HostKey.S, HostKey.T, HostKey.U, HostKey.V, HostKey.X })
        {
            var (host, router) = Mondain();

            // Act.
            router.PressKey(K(key));
            lines.Add(string.Join("|", host.Mondain!.Messages));
        }

        // Assert.
        lines.Count.ShouldBe(13);
    }

    [Theory]
    [InlineData(HostKey.F1)]
    [InlineData(HostKey.Tab)]
    [InlineData(HostKey.D5)]
    [InlineData(HostKey.NumPad5)]
    [InlineData(HostKey.Multiply)]
    [InlineData(HostKey.Oem1)]
    [InlineData(HostKey.Escape)]
    public void PressKey_GivenAnUnrecognisedMondainKeystroke_ShouldPrintHuh(HostKey key)
    {
        // Arrange.
        var (host, router) = Mondain();
        var huh = Mondain();
        huh.Router.PressKey(K(HostKey.Tab));

        // Act.
        router.PressKey(K(key));

        // Assert.
        host.Mondain!.Messages.ShouldBe(huh.Host.Mondain!.Messages);
        host.Redraws.ShouldBe(1);
    }

    [Theory]
    [InlineData(HostKey.ShiftKey)]
    [InlineData(HostKey.CapsLock)]
    [InlineData(HostKey.Home)]
    public void PressKey_GivenMondainNonKeystrokes_ShouldIgnoreThem(HostKey key)
    {
        // Arrange.
        var (host, router) = Mondain();

        // Act.
        bool handled = router.PressKey(K(key));

        // Assert.
        handled.ShouldBeTrue();
        host.Redraws.ShouldBe(0);
    }

    [Theory]
    [InlineData(HostKey.D4)]
    [InlineData(HostKey.NumPad6)]
    public void PressKey_GivenAMondainBareDigit_ShouldActAsAnAttackAlias(HostKey key)
    {
        // Arrange.
        var (host, router) = Mondain();

        // Act.
        router.PressKey(K(key));

        // Assert.
        host.Flashes.ShouldBe(1);
    }

    [Fact]
    public void PressKey_GivenAMondainShiftedDigit_ShouldNotActAsAnAttackAlias()
    {
        // Arrange.
        var (host, router) = Mondain();

        // Act.
        router.PressKey(K(HostKey.D4, Shift));

        // Assert. It falls to the typed-key table and prints the unrecognised line, which still finishes a command.
        host.Mondain!.Messages.ShouldBe(["Huh?"]);
        host.Redraws.ShouldBe(1);
    }

    [Fact]
    public void PressKey_GivenMondainReady_ShouldOpenThePromptAndCancelOnAnUnknownReply()
    {
        // Arrange.
        var (host, router) = Mondain();

        // Act.
        router.PressKey(K(HostKey.R));
        var open = router.MondainPrompt;
        int redraws = host.Redraws;
        router.PressKey(K(HostKey.W));
        var equipment = router.MondainEquipment;
        router.PressKey(K(HostKey.Escape));

        // Assert. R asks for a class (W, A or S), W opens the weapon list, Escape picks nothing and closes.
        open.ShouldBe(HostKey.R);
        redraws.ShouldBe(1);
        equipment.ShouldBe(MondainEquipment.Weapon);
        router.MondainPrompt.ShouldBe(HostKey.None);
        router.MondainEquipment.ShouldBeNull();
        host.Flashes.ShouldBe(1);
    }

    [Theory]
    [InlineData(HostKey.W, MondainEquipment.Weapon)]
    [InlineData(HostKey.A, MondainEquipment.Armour)]
    [InlineData(HostKey.S, MondainEquipment.Spell)]
    public void PressKey_GivenMondainReadyClass_ShouldOpenTheMatchingList(HostKey key, MondainEquipment expected)
    {
        // Arrange.
        var (_, router) = Mondain();
        router.PressKey(K(HostKey.R));

        // Act.
        router.PressKey(K(key));

        // Assert.
        router.MondainEquipment.ShouldBe(expected);
    }

    [Fact]
    public void PressKey_GivenMondainReadyClassAndAnArrow_ShouldCancelAndIgnoreOtherKeys()
    {
        // Arrange.
        var (host, router) = Mondain();
        router.PressKey(K(HostKey.R));

        // Act.
        router.PressKey(K(HostKey.F1));
        var stillOpen = router.MondainPrompt;
        router.PressKey(K(HostKey.Left));

        // Assert.
        stillOpen.ShouldBe(HostKey.R);
        router.MondainPrompt.ShouldBe(HostKey.None);
        host.Flashes.ShouldBe(1);
    }

    [Theory]
    [InlineData(HostKey.A)]
    [InlineData(HostKey.Space)]
    [InlineData(HostKey.Left)]
    public void PressKey_GivenTheMondainEquipmentList_ShouldFinishTheReadyCommandOnAnyReply(HostKey reply)
    {
        // Arrange.
        var (host, router) = Mondain();
        router.PressKey(K(HostKey.R));
        router.PressKey(K(HostKey.W));

        // Act.
        router.PressKey(K(HostKey.F1));
        var open = router.MondainEquipment;
        router.PressKey(K(reply));

        // Assert. A function key is no reply; a letter, Space or an arrow is.
        open.ShouldBe(MondainEquipment.Weapon);
        router.MondainPrompt.ShouldBe(HostKey.None);
        host.Flashes.ShouldBe(1);
    }

    [Fact]
    public void PressKey_GivenMondainZtats_ShouldPageOnSpaceOrEnterThenResume()
    {
        // Arrange.
        var (host, router) = Mondain();
        router.PressKey(K(HostKey.Z));
        var stats = router.MondainStats.ShouldNotBeNull();
        int flashes = host.Flashes;

        // Act.
        router.PressKey(K(HostKey.A));
        int page = router.MondainStatsPage;
        for (int i = 0; i < stats.Pages.Count; i++)
        {
            router.PressKey(K(i % 2 == 0 ? HostKey.Space : HostKey.Enter));
        }

        // Assert. Other keys do nothing; after the last page the screens close and the poll clock restarts.
        page.ShouldBe(0);
        router.MondainStats.ShouldBeNull();
        flashes.ShouldBe(1);
        host.PollRestarts.ShouldBeGreaterThanOrEqualTo(2);
    }

    [Fact]
    public void PressKey_GivenMondainIsDefeated_ShouldIgnoreKeys()
    {
        // Arrange. Drive the encounter to its outcome with a noisy arena as the composer tests do.
        var outSession = FrameComposerTestsBase.TimeMachine(hits: 1);
        var assets = MondainAssets.Load(VideoAdapter.Ega, (name, limit) =>
        {
            var bytes = new byte[limit];
            new Random(name.Length * 7 + (int)VideoAdapter.Ega).NextBytes(bytes);
            return bytes;
        });
        var encounter = MondainSession.StartAt(
            outSession.PendingMondainDeparture.ShouldNotBeNull(), assets.Arena, DateTimeOffset.UnixEpoch);
        var rnd = new Random(35);
        for (int i = 0; i < 3000 && encounter.Outcome is null; i++)
        {
            _ = rnd.Next(4) switch
            {
                0 => encounter.Move(OutDirection.North),
                1 => encounter.Move(OutDirection.East),
                2 => encounter.Attack(OutDirection.East),
                _ => encounter.Pass()
            };
        }

        encounter.Outcome.ShouldNotBeNull();
        var (host, router) = Routed(h =>
        {
            h.Out = outSession;
            h.Mondain = encounter;
        });

        // Act.
        bool handled = router.PressKey(K(HostKey.Space));

        // Assert.
        handled.ShouldBeTrue();
        host.Redraws.ShouldBe(0);
    }

    [Theory]
    [InlineData(HostKey.F11)]
    [InlineData(HostKey.F12)]
    public void PressKey_GivenF11OrF12PressedTwice_ShouldHideThenShowItsPartAndRedraw(HostKey key)
    {
        // Arrange.
        var (harness, panel) = Panel(BothOn);
        using var scope = harness;
        harness.StartOut(InDungeon());
        int redraws = harness.Redraws;

        // Act.
        bool first = harness.Router.PressKey(new HostKeyEvent(key));
        bool hidden = key == SidePanel.MapKey ? !panel.ShowsMap : !panel.ShowsQuests;
        bool second = harness.Router.PressKey(new HostKeyEvent(key));

        // Assert.
        first.ShouldBeTrue();
        second.ShouldBeTrue();
        hidden.ShouldBeTrue();
        panel.ShowsMap.ShouldBeTrue();
        panel.ShowsQuests.ShouldBeTrue();
        harness.Redraws.ShouldBe(redraws + 2);
    }

    [Fact]
    public void PressKey_GivenBothPartsHidden_ShouldTakeNoRoom()
    {
        // Arrange.
        var (harness, panel) = Panel(BothOn);
        using var scope = harness;
        harness.StartOut(InDungeon());

        // Act.
        _ = harness.Router.PressKey(new HostKeyEvent(SidePanel.MapKey));
        _ = harness.Router.PressKey(new HostKeyEvent(SidePanel.QuestKey));

        // Assert.
        panel.IsVisible.ShouldBeFalse();
    }

    [Fact]
    public void PressKey_GivenTheOverlayIsOpen_ShouldGoToTheOverlay()
    {
        // Arrange.
        var (harness, panel) = Panel(BothOn);
        using var scope = harness;
        harness.StartOut(InDungeon());
        harness.Overlay.Open();

        // Act.
        _ = harness.Router.PressKey(new HostKeyEvent(SidePanel.MapKey));

        // Assert.
        panel.MapHidden.ShouldBeFalse();
    }
}
