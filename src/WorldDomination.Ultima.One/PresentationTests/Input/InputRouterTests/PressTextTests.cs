namespace WorldDomination.Ultima.One.PresentationTests.Input.InputRouterTests;

/// <summary>
/// <para>
/// The overlay key and the overlay's pause as the router and runner see them (U1-11): it is caught before every mode's key table, GEN's name
/// entry types it instead, and the game's idle "Pass" does not advance while the overlay is open.
/// </para>
/// <para>Host-neutral key routing: each program's key table, the BIOS type-ahead and the Alt/Ctrl pass-through.</para>
/// </summary>
public sealed class PressTextTests : InputRouterTestsBase
{
    [Fact]
    public void PressText_GivenOutWithoutTheOverlayAndAnUnknownCharacter_ShouldStillReachTheUnknownCommandHandler()
    {
        // Arrange. The control case: with no overlay configured nothing intercepts the key, so the tilde is OUT's to read.
        using var harness = new OverlayHarness();
        harness.StartOut(SyntheticScenes.Out(SyntheticScenes.Record(39, 39)));
        harness.Router.Overlay = null;

        // Act.
        bool keyHandled = harness.Router.PressKey(InputRouterOverlayFixture.K(HostKey.Oem3));
        harness.Router.PressText('~', HostModifiers.None);

        // Assert.
        keyHandled.ShouldBeFalse();
        harness.Router.PressOverlayKey().ShouldBeFalse();
        harness.Out!.MessageRows.ShouldContain("Huh?");
    }

    [Fact]
    public void PressText_GivenGenText_ShouldEncodeToCodePage437AndPressTheKey()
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
    public void PressText_GivenGenCharactersInCodePage437_ShouldConsumeThem(char character)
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
    public void PressText_GivenGenUnencodableOrControlCharacters_ShouldSwallowThemWithoutAKey(char character)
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
    public void PressText_GivenTheGameIsBeforeGen_ShouldLeaveItToTheHost()
    {
        // Arrange.
        var (_, router) = Routed();

        // Act and assert.
        router.PressText('A', HostModifiers.None).ShouldBeFalse();
    }

    [Fact]
    public void PressText_GivenPrintableTextInOut_ShouldRouteItToTheCommandLine()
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
    public void PressText_GivenTheNoiseCommandInOut_ShouldToggleTheSound()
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
    [InlineData(Alt)]
    [InlineData(Ctrl)]
    public void PressText_GivenAltOrCtrlInOut_ShouldPassThroughToTheHost(HostModifiers modifiers)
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
    public void PressText_GivenGenWithAltOrCtrl_ShouldStillType()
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
    public void PressText_GivenOutIsAnimating_ShouldReadTheTextAfterTheAnimationEnds()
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
    public void PressText_GivenOutIsAiming_ShouldCancelTheAimOnAnyText()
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
    public void PressText_GivenSpaceOrMondainIsRunning_ShouldConsumeTheTextWithoutATypedKey()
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
}
