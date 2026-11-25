using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Mondain;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Presentation;

namespace WorldDomination.Ultima.One.PresentationTests;

/// <summary>Host-neutral key routing: each program's key table, the BIOS type-ahead and the Alt/Ctrl pass-through.</summary>
public sealed class InputRouterTests : IDisposable
{
    private const HostModifiers Shift = HostModifiers.Shift, Ctrl = HostModifiers.Control, Alt = HostModifiers.Alt;
    private readonly DirectoryInfo _scratch = Directory.CreateTempSubdirectory("u1-presentation-input-");

    public void Dispose() => _scratch.Delete(recursive: true);

    private sealed class FakeHost : IInputHost
    {
        public LauncherSession Launcher { get; init; } = new(VideoAdapter.Ega);

        public GenSession? Gen { get; set; }

        public OutSession? Out { get; set; }

        public MondainSession? Mondain { get; set; }

        public MondainIntro? MondainIntro { get; set; }

        public bool SpaceLoadFailed { get; set; }

        public long? MondainEndingTicks { get; set; }

        public int Skips, Redraws, Advances, OutStarts, GenChanges, PollRestarts, Flashes, EndingRestarts;

        public string? SaveError { get; private set; }

        public void SkipLoading() => Skips++;

        public void AdvanceOut(OutSession session) => Advances++;

        public void Redraw() => Redraws++;

        public void StartOut(GenSession gen, OutHandoff handoff) => OutStarts++;

        public void GenChanged(GenSession gen) => GenChanges++;

        public void ShowOutSaveError(string problem) => SaveError = problem;

        public void RestartMondainPollClock() => PollRestarts++;

        public void StartMondainFlash(MondainSession encounter) => Flashes++;

        public void RestartMondainEndingClock() => EndingRestarts++;
    }

    private static HostKeyEvent K(HostKey key, HostModifiers modifiers = HostModifiers.None) => new(key, modifiers);

    private (FakeHost Host, InputRouter Router) Routed(Action<FakeHost>? setup = null)
    {
        var host = new FakeHost();
        setup?.Invoke(host);
        if (host.Out is not null && host.Gen is null)
        {
            host.Gen = SyntheticScenes.Gen(VideoAdapter.Ega, _scratch); // OUT only ever runs under a GEN session.
        }

        return (host, new InputRouter(host));
    }

    private static OutSession Overworld() => SyntheticScenes.Out(SyntheticScenes.Record(39, 39));

    // Table tests: the launcher.

    [Fact]
    public void PressKey_Loading_AnyKeySkipsTheWait()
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
    public void PressKey_Loading_ALoneModifierDoesNotSkip(HostKey key)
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
    public void PressKey_AfterLoading_GivesTheLauncherTheDosKey()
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

    [Theory]
    [InlineData(HostKey.Left, HostModifiers.None, 0, 0x4b)]
    [InlineData(HostKey.Right, HostModifiers.None, 0, 0x4d)]
    [InlineData(HostKey.Up, HostModifiers.None, 0, 0x48)]
    [InlineData(HostKey.Down, HostModifiers.None, 0, 0x50)]
    [InlineData(HostKey.F1, HostModifiers.None, 0, 0x3b)]
    [InlineData(HostKey.F10, HostModifiers.None, 0, 0x44)]
    [InlineData(HostKey.Left, Shift, 0, 0x4b)]
    [InlineData(HostKey.Left, Ctrl, 0, 0xff)]
    [InlineData(HostKey.Right, Alt, 0, 0xff)]
    [InlineData(HostKey.F1, Shift, 0, 0xff)]
    [InlineData(HostKey.F5, Ctrl, 0, 0xff)]
    [InlineData(HostKey.F11, HostModifiers.None, 0, 0xff)]
    [InlineData(HostKey.F12, HostModifiers.None, 0, 0xff)]
    [InlineData(HostKey.Home, HostModifiers.None, 0, 0xff)]
    [InlineData(HostKey.End, HostModifiers.None, 0, 0xff)]
    [InlineData(HostKey.PageUp, HostModifiers.None, 0, 0xff)]
    [InlineData(HostKey.PageDown, HostModifiers.None, 0, 0xff)]
    [InlineData(HostKey.Insert, HostModifiers.None, 0, 0xff)]
    [InlineData(HostKey.Delete, HostModifiers.None, 0, 0xff)]
    [InlineData(HostKey.A, HostModifiers.None, 1, 0)]
    [InlineData(HostKey.A, Shift, 1, 0)]
    [InlineData(HostKey.Space, HostModifiers.None, 1, 0)]
    [InlineData(HostKey.A, Alt, 0, 0xff)]
    [InlineData(HostKey.A, Ctrl, 1, 0)]
    public void ToDosKey_MapsFunctionKeysArrowsAndModifiers(HostKey key, HostModifiers modifiers, int ascii, int scan)
    {
        // Act.
        var dos = InputRouter.ToDosKey(K(key, modifiers));

        // Assert. A zero ASCII byte marks an extended pair.
        dos.ShouldBe(new DosKey((byte)ascii, (byte)scan));
    }

    [Theory]
    [InlineData(HostKey.ShiftKey)]
    [InlineData(HostKey.ControlKey)]
    [InlineData(HostKey.Menu)]
    [InlineData(HostKey.None)]
    public void ToDosKey_ALoneModifier_DeliversNothing(HostKey key) => InputRouter.ToDosKey(K(key)).ShouldBeNull();

    [Fact]
    public void PressKey_AltF4_IsLeftToTheHost()
    {
        // Arrange.
        var (host, router) = Routed();

        // Act.
        bool handled = router.PressKey(K(HostKey.F4, Alt));

        // Assert.
        handled.ShouldBeFalse();
        host.Skips.ShouldBe(0);
    }

    // Table tests: GEN.

    [Theory]
    [InlineData(HostKey.Left, GenCreation.Left)]
    [InlineData(HostKey.Right, GenCreation.Right)]
    [InlineData(HostKey.Up, GenCreation.Up)]
    [InlineData(HostKey.Down, GenCreation.Down)]
    [InlineData(HostKey.Enter, '\r')]
    [InlineData(HostKey.Escape, '\u001b')]
    [InlineData(HostKey.Back, '\b')]
    public void ToGenControl_MapsTheControlKeys(HostKey key, char expected) =>
        InputRouter.ToGenControl(K(key)).ShouldBe(expected);

    [Theory]
    [InlineData(HostKey.A, HostModifiers.None)]
    [InlineData(HostKey.Enter, Shift)]
    [InlineData(HostKey.Left, Ctrl)]
    [InlineData(HostKey.Escape, Alt)]
    [InlineData(HostKey.F1, HostModifiers.None)]
    public void ToGenControl_AnythingElseIsNotAControl(HostKey key, HostModifiers modifiers) =>
        InputRouter.ToGenControl(K(key, modifiers)).ShouldBeNull();

    [Fact]
    public void PressKey_Gen_ControlKeysAreHandledAndRedraw()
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
    public void PressKey_Gen_OtherKeysAreLeftToTheHost(HostKey key, HostModifiers modifiers)
    {
        // Arrange.
        var (_, router) = Routed(h => h.Gen = SyntheticScenes.Gen(VideoAdapter.Ega, _scratch));

        // Act and assert. Printable letters arrive as text instead.
        router.PressKey(K(key, modifiers)).ShouldBeFalse();
    }

    [Fact]
    public void PressText_Gen_EncodesToCodePage437AndPressesTheKey()
    {
        // Arrange. "A" on the main menu starts character creation (a free slot) and the title updates.
        var (host, router) = Routed(h => h.Gen = SyntheticScenes.Gen(VideoAdapter.Ega, _scratch));

        // Act.
        bool handled = router.PressText('A', HostModifiers.None);
        router.TryPollGenKey(out char key).ShouldBeTrue(); // The key wait polls it, as GameRunner does on its GEN ticks.
        router.DeliverGenKey(key);

        // Assert.
        handled.ShouldBeTrue();
        host.Gen!.Screen.ShouldNotBe(GenScreen.MainMenu);
        host.GenChanges.ShouldBe(1);
        host.Redraws.ShouldBe(1);
    }

    [Theory]
    [InlineData('é')] // Present in code page 437 (0x82).
    [InlineData('░')] // A box shade character, also present.
    public void PressText_Gen_CharactersInCodePage437AreConsumed(char character)
    {
        // Arrange.
        var (_, router) = Routed(h => h.Gen = SyntheticScenes.Gen(VideoAdapter.Ega, _scratch));

        // Act and assert.
        router.PressText(character, HostModifiers.None).ShouldBeTrue();
    }

    [Theory]
    [InlineData('中')] // No code page 437 byte: swallowed.
    [InlineData('\u0007')] // A control character.
    [InlineData('\ud83d')] // A lone surrogate.
    public void PressText_Gen_UnencodableOrControlCharactersAreSwallowedWithoutAKey(char character)
    {
        // Arrange.
        var (host, router) = Routed(h => h.Gen = SyntheticScenes.Gen(VideoAdapter.Ega, _scratch));

        // Act.
        bool handled = router.PressText(character, HostModifiers.None);

        // Assert.
        handled.ShouldBeTrue();
        host.Redraws.ShouldBe(0);
    }

    [Fact]
    public void PressText_BeforeGen_IsLeftToTheHost()
    {
        // Arrange.
        var (_, router) = Routed();

        // Act and assert.
        router.PressText('A', HostModifiers.None).ShouldBeFalse();
    }

    // Table tests: OUT.

    [Theory]
    [InlineData(HostKey.Right)]
    [InlineData(HostKey.Left)]
    [InlineData(HostKey.Up)]
    [InlineData(HostKey.Down)]
    [InlineData(HostKey.Space)]
    public void PressKey_Out_CommandKeysAreDispatchedAndRedraw(HostKey key)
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
    public void PressKey_OutArrow_MovesTheWalker()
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
    public void PressKey_OutPrintableKeys_AreLeftForTheTextEvent(HostKey key)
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
    public void PressKey_OutDigitAttackShortcuts_BeginAnAttackAndAimingConsumesTheNextKey(HostKey first, HostKey second)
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
    public void PressKey_OutShiftedDigit_IsNotAnAttackShortcut()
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
    public void PressKey_OutShiftedArrow_RunsTheAdvanceButDoesNotMove()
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

    [Fact]
    public void PressText_Out_RoutesPrintableTextToTheCommandLine()
    {
        // Arrange.
        var (host, router) = Routed(h => h.Out = Overworld());

        // Act. "Z" is the Ztats command; "~" is no command (Huh?).
        bool handled = router.PressText('~', HostModifiers.None);

        // Assert.
        handled.ShouldBeTrue();
        host.Advances.ShouldBe(1);
        host.Out!.CommandLine.ShouldBe("Huh?");
        host.Redraws.ShouldBe(1);
    }

    [Fact]
    public void PressText_OutNoise_TogglesTheSound()
    {
        // Arrange.
        var (host, router) = Routed(h => h.Out = Overworld());
        string before = host.Out!.CommandLine;

        // Act.
        router.PressText('n', HostModifiers.None);

        // Assert.
        host.Out.CommandLine.ShouldNotBe(before);
        host.Redraws.ShouldBe(1);
    }

    [Theory]
    [InlineData(HostKey.Right, Alt)]
    [InlineData(HostKey.Right, Ctrl)]
    [InlineData(HostKey.A, Ctrl)]
    [InlineData(HostKey.Space, Alt)]
    [InlineData(HostKey.Q, Ctrl)]
    public void PressKey_OutAltOrCtrl_PassesThroughToTheHost(HostKey key, HostModifiers modifiers)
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

    [Theory]
    [InlineData(Alt)]
    [InlineData(Ctrl)]
    public void PressText_OutAltOrCtrl_PassesThroughToTheHost(HostModifiers modifiers)
    {
        // Arrange.
        var (host, router) = Routed(h => h.Out = Overworld());

        // Act.
        bool handled = router.PressText('n', modifiers);

        // Assert.
        handled.ShouldBeFalse();
        host.Redraws.ShouldBe(0);
    }

    [Fact]
    public void PressText_GenWithAltOrCtrl_StillTypes()
    {
        // Arrange. The pass-through applies to OUT only.
        var (host, router) = Routed(h => h.Gen = SyntheticScenes.Gen(VideoAdapter.Ega, _scratch));

        // Act.
        bool handled = router.PressText('A', Ctrl);
        router.TryPollGenKey(out char key).ShouldBeTrue();
        router.DeliverGenKey(key);

        // Assert.
        handled.ShouldBeTrue();
        host.GenChanges.ShouldBe(1);
    }

    [Fact]
    public void PressKey_OutDead_ReturnsFalseAfterTheAdvance()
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

    // Type-ahead while an attack animates.

    [Fact]
    public void PressKey_OutWhileAnimating_KeepsTheKeyUntilTheAnimationEnds()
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

    [Fact]
    public void PressText_OutWhileAnimating_IsReadAfterTheAnimationEnds()
    {
        // Arrange.
        var (host, router) = Routed(h => h.Out = ShootingWalker());
        var session = host.Out!;
        _ = session.BeginAttack(OutDirection.East);
        session.IsAnimating.ShouldBeTrue();

        // Act.
        bool handled = router.PressText('~', HostModifiers.None);
        int during = host.Redraws;
        while (session.IsAnimating)
        {
            session.AdvanceDosTimerTick();
        }

        router.DrainOutTypeAhead(session);

        // Assert. The unknown-key line (Huh?) is only printed once DOS reads the key.
        handled.ShouldBeTrue();
        during.ShouldBe(0);
        host.Redraws.ShouldBe(1);
    }

    [Fact]
    public void ClearOutTypeAhead_ForgetsTheTypedAheadKeys()
    {
        // Arrange.
        var (host, router) = Routed(h => h.Out = ShootingWalker());
        var session = host.Out!;
        _ = session.BeginAttack(OutDirection.East);
        var before = session.Position;
        router.PressKey(K(HostKey.Down));

        // Act.
        router.ClearOutTypeAhead();
        while (session.IsAnimating)
        {
            session.AdvanceDosTimerTick();
        }

        router.DrainOutTypeAhead(session);

        // Assert.
        session.Position.ShouldBe(before);
    }

    private static OutSession ShootingWalker()
    {
        byte[] record = SyntheticScenes.Record(57, 22);
        SyntheticScenes.Word(record, 0x38, 1); // A readied weapon with range.
        SyntheticScenes.Word(record, 0xaa, 2);
        SyntheticScenes.Word(record, 0xc4, 19);
        SyntheticScenes.Word(record, 0xc8, 58);
        SyntheticScenes.Word(record, 0xca, 22);
        SyntheticScenes.Word(record, 0xcc, 1);
        return SyntheticScenes.Out(record);
    }


    // OUT command branches.

    [Theory]
    [InlineData(HostKey.C)]
    [InlineData(HostKey.E)]
    [InlineData(HostKey.F)]
    [InlineData(HostKey.A)]
    public void PressKey_OutOtherCommandKeys_AreDispatchedAndRedraw(HostKey key)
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
    public void PressKey_OutQuitInTheOverworldWithoutASaveSlot_ReportsTheSaveErrorToTheHost()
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
    public void PressKey_OutAiming_ADirectionFinishesTheAttackAndOtherKeysAreIgnored()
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
    public void PressKey_OutAiming_CancelKeysEndTheAim(HostKey key)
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
    public void PressText_OutAiming_AnyTextCancelsTheAim()
    {
        // Arrange.
        var (host, router) = Routed(h => h.Out = ShootingWalker());
        router.PressKey(K(HostKey.A));

        // Act.
        router.PressText('x', HostModifiers.None);

        // Assert.
        host.Out!.IsAiming.ShouldBeFalse();
        host.Redraws.ShouldBe(2);
    }

    [Fact]
    public void PressKey_OutInteraction_RepliesAreRoutedAndPlainKeysAreNot()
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

    private (FakeHost Host, InputRouter Router) Dungeon(HostKey? facing = null)
    {
        byte[] record = SyntheticScenes.Record(48, 11);
        SyntheticScenes.Word(record, 0x32, 0);
        var outSession = SyntheticScenes.Out(record);
        outSession.EnterDungeon();
        return Routed(h => h.Out = outSession);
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
    public void PressKey_OutDungeon_CommandKeysNavigate(HostKey key)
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
    public void PressKey_OutDungeonTurn_ChangesTheFacing()
    {
        // Arrange.
        var (host, router) = Dungeon();
        string before = host.Out!.DungeonFacingLabel!;

        // Act.
        router.PressKey(K(HostKey.Left));

        // Assert.
        host.Out.DungeonFacingLabel.ShouldNotBe(before);
    }

    // SPACE: the key queue as DOS bytes.

    private (FakeHost Host, InputRouter Router) Space()
    {
        var outSession = FrameComposerTests.Shuttle();
        outSession.PendingSpaceDeparture.ShouldNotBeNull();
        return Routed(h => h.Out = outSession);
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
    public void PressKey_Space_QueuesTheDosByte(HostKey key, HostModifiers modifiers, int expected)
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
    public void PressKey_SpaceALoneModifier_QueuesNothing(HostKey key)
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
    public void PressKey_SpaceAltOrCtrl_IsConsumedButNotQueued()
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
    public void PressKey_SpaceLoadFailed_DropsKeys()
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
    public void PressKey_SpaceFull_DropsTheSixteenthKey()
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
    public void ReadSpaceAckKey_AnUnmappedKeyReadsAsNoKey()
    {
        // Arrange.
        var (_, router) = Space();
        router.PressKey(K(HostKey.F12));
        router.PressKey(K(HostKey.A));

        // Act.
        byte unmapped = router.ReadSpaceAckKey();
        byte mapped = router.ReadSpaceAckKey();

        // Assert.
        unmapped.ShouldBe((byte)0);
        mapped.ShouldBe((byte)'A');
    }

    [Fact]
    public void ClearSpaceKeys_FlushesTheBuffer()
    {
        // Arrange.
        var (_, router) = Space();
        router.PressKey(K(HostKey.A));

        // Act.
        router.ClearSpaceKeys();

        // Assert.
        router.ReadSpaceKey().ShouldBe((byte)0);
    }

    [Fact]
    public void PressText_WhileSpaceOrMondainIsRunning_IsConsumedWithoutATypedKey()
    {
        // Arrange.
        var (space, spaceRouter) = Space();
        var (mondain, mondainRouter) = Mondain();

        // Act.
        bool inSpace = spaceRouter.PressText('a', HostModifiers.None);
        bool inMondain = mondainRouter.PressText('a', HostModifiers.None);

        // Assert.
        inSpace.ShouldBeTrue();
        inMondain.ShouldBeTrue();
        space.Redraws.ShouldBe(0);
        mondain.Redraws.ShouldBe(0);
    }

    // MONDAIN.

    private (FakeHost Host, InputRouter Router) Mondain(bool intro = false)
    {
        var outSession = FrameComposerTests.TimeMachine();
        var assets = MondainAssets.Load(VideoAdapter.Ega, (_, limit) => new byte[limit]);
        var encounter = MondainSession.StartAt(
            outSession.PendingMondainDeparture.ShouldNotBeNull(), assets.Arena, DateTimeOffset.UnixEpoch);
        return Routed(h =>
        {
            h.Out = outSession;
            h.Mondain = encounter;
            h.MondainIntro = intro ? new MondainIntro(VideoAdapter.Ega) : null;
        });
    }

    [Fact]
    public void PressKey_MondainIntro_OnlySpaceOrEnterAdvancesIt()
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
    public void PressKey_MondainEnter_AlsoAdvancesTheIntro()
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
    public void PressKey_MondainAltOrCtrl_IsConsumedWithoutACommand(HostKey key, HostModifiers modifiers)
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
    public void PressKey_MondainCommands_FinishWithAFlashPollRestartAndRedraw(HostKey key)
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
    public void PressKey_MondainRefusals_AddADistinctRefusalLine(HostKey key, params string[] expected)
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
    public void PressKey_MondainRefusals_EachKeyHasItsOwnText()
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
    public void PressKey_MondainUnrecognisedKeystroke_PrintsHuh(HostKey key)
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
    public void PressKey_MondainNonKeystrokes_AreIgnored(HostKey key)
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
    public void PressKey_MondainBareDigit_IsAnAttackAlias(HostKey key)
    {
        // Arrange.
        var (host, router) = Mondain();

        // Act.
        router.PressKey(K(key));

        // Assert.
        host.Flashes.ShouldBe(1);
    }

    [Fact]
    public void PressKey_MondainShiftedDigit_IsNotAnAttackAlias()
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
    public void PressKey_MondainReady_OpensThePromptAndCancelsOnAnUnknownReply()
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
    public void PressKey_MondainReadyClass_OpensTheMatchingList(HostKey key, MondainEquipment expected)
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
    public void PressKey_MondainReadyClass_AnArrowCancelsAndOtherKeysAreIgnored()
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
    public void PressKey_MondainEquipmentList_AnyReplyFinishesTheReadyCommand(HostKey reply)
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
    public void ResetMondain_ForgetsThePromptEquipmentAndStats()
    {
        // Arrange.
        var (_, router) = Mondain();
        router.PressKey(K(HostKey.R));
        router.PressKey(K(HostKey.W));

        // Act.
        router.ResetMondain();

        // Assert.
        router.MondainPrompt.ShouldBe(HostKey.None);
        router.MondainEquipment.ShouldBeNull();
        router.MondainStats.ShouldBeNull();
    }

    [Fact]
    public void PressKey_MondainZtats_PagesThroughOnSpaceOrEnterThenResumes()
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
    public void PressKey_MondainDefeated_IgnoresKeys()
    {
        // Arrange. Drive the encounter to its outcome with a noisy arena as the composer tests do.
        var outSession = FrameComposerTests.TimeMachine(hits: 1);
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

    [Fact]
    public void FinishMondainCommand_Ztats_ShowsTheStatsScreens()
    {
        // Arrange.
        var (host, router) = Mondain();
        host.Mondain!.Ztats();

        // Act.
        router.FinishMondainCommand(MondainAction.Ztats);

        // Assert.
        router.MondainStats.ShouldBeSameAs(host.Mondain.Stats);
        router.MondainStatsPage.ShouldBe(0);
    }
}
