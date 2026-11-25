using WorldDomination.Ultima.One.Presentation;

namespace WorldDomination.Ultima.One.PresentationTests;

/// <summary>Only the grave key's own key-downs are the overlay key; other keys pass through while it is held.</summary>
public sealed class OverlayKeyMapperTests
{
    private const int Tilde = OverlayKeyMapper.TildeKeyCode, OemPipe = 220, Back = 8;

    [Fact]
    public void Map_TheTildeKey_IsTheOverlayKeyWithOrWithoutTheScancodeState()
    {
        // Arrange.
        var mapper = new OverlayKeyMapper();

        // Act.
        var down = mapper.Map(Tilde, HostKey.Oem3, graveDown: true);
        var unknown = mapper.Map(Tilde, HostKey.Oem3, graveDown: false);

        // Assert.
        down.ShouldBe(HostKey.Oem3);
        unknown.ShouldBe(HostKey.Oem3);
    }

    [Fact]
    public void Map_AnotherKeyWhileTheTildeKeyIsHeld_PassesThrough()
    {
        // Arrange.
        var mapper = new OverlayKeyMapper();
        mapper.Map(Tilde, HostKey.Oem3, graveDown: true);

        // Act.
        var back = mapper.Map(Back, HostKey.Back, graveDown: true);
        var repeat = mapper.Map(Tilde, HostKey.Oem3, graveDown: true);

        // Assert.
        back.ShouldBe(HostKey.Back);
        repeat.ShouldBe(HostKey.Oem3);
    }

    [Fact]
    public void Map_NonUsLayout_OnlyTheFirstKeyDownAtTheEdgeAndItsRepeatsAreTheOverlayKey()
    {
        // Arrange. The grave key reports another code (OemPipe here).
        var mapper = new OverlayKeyMapper();

        // Act.
        var first = mapper.Map(OemPipe, HostKey.Oem3 + 0x1c, graveDown: true);
        var repeat = mapper.Map(OemPipe, HostKey.Oem3 + 0x1c, graveDown: true);
        var other = mapper.Map(Back, HostKey.Back, graveDown: true);

        // Assert.
        first.ShouldBe(HostKey.Oem3);
        repeat.ShouldBe(HostKey.Oem3);
        other.ShouldBe(HostKey.Back);
    }

    [Fact]
    public void Map_NonUsLayout_ReleasingTheKeyStartsOver()
    {
        // Arrange.
        var mapper = new OverlayKeyMapper();
        mapper.Map(OemPipe, HostKey.None, graveDown: true);

        // Act.
        var released = mapper.Map(OemPipe, HostKey.F5, graveDown: false);
        var next = mapper.Map(OemPipe, HostKey.None, graveDown: true);

        // Assert. After release the old code is an ordinary key; the next press claims the first unused key-down again.
        released.ShouldBe(HostKey.F5);
        next.ShouldBe(HostKey.Oem3);
    }

    [Fact]
    public void Map_NoGraveKey_EveryOtherKeyPassesThrough()
    {
        // Arrange.
        var mapper = new OverlayKeyMapper();

        // Act.
        var key = mapper.Map(Back, HostKey.Back, graveDown: false);

        // Assert.
        key.ShouldBe(HostKey.Back);
    }

    [Fact]
    public void Map_NonUsLayout_AKeyTheGameUsesPumpedFirstIsNotClaimed()
    {
        // Arrange.
        var mapper = new OverlayKeyMapper();

        // Act. Back arrives in the same frame, before the grave key's own event.
        var back = mapper.Map(Back, HostKey.Back, graveDown: true);
        var grave = mapper.Map(OemPipe, HostKey.None, graveDown: true);

        // Assert.
        back.ShouldBe(HostKey.Back);
        grave.ShouldBe(HostKey.Oem3);
    }

    [Fact]
    public void KeyDown_AShortTap_TogglesOnceEvenWhenThePollNeverSeesItDown()
    {
        // Arrange.
        var mapper = new OverlayKeyMapper();

        // Act. The key is already up again when the event is handled and when the update polls.
        var press = mapper.KeyDown(Tilde, HostKey.Oem3, graveDown: false);
        bool polled = mapper.Poll(graveDown: false);

        // Assert.
        press.ShouldBe(new OverlayKeyResult(HostKey.Oem3, true));
        polled.ShouldBeFalse();
    }

    [Fact]
    public void KeyDown_AHeldKeyWithRepeats_TogglesOnce()
    {
        // Arrange.
        var mapper = new OverlayKeyMapper();

        // Act.
        var first = mapper.KeyDown(Tilde, HostKey.Oem3, graveDown: true);
        var repeat = mapper.KeyDown(Tilde, HostKey.Oem3, graveDown: true);
        bool polled = mapper.Poll(graveDown: true);
        var again = mapper.KeyDown(Tilde, HostKey.Oem3, graveDown: true);

        // Assert. Every repeat still routes as the overlay key, but only the first toggles.
        first.Toggle.ShouldBeTrue();
        repeat.ShouldBe(new OverlayKeyResult(HostKey.Oem3, false));
        again.ShouldBe(new OverlayKeyResult(HostKey.Oem3, false));
        polled.ShouldBeFalse();
    }

    [Fact]
    public void Poll_AfterTheEventInTheSameFrame_DoesNotToggleAgain()
    {
        // Arrange.
        var mapper = new OverlayKeyMapper();
        mapper.KeyDown(Tilde, HostKey.Oem3, graveDown: true).Toggle.ShouldBeTrue();

        // Act.
        bool polled = mapper.Poll(graveDown: true);

        // Assert.
        polled.ShouldBeFalse();
    }

    [Fact]
    public void Poll_BeforeTheEventInTheSameFrame_TogglesAndTheEventDoesNot()
    {
        // Arrange. A non-US layout the poll catches; the event arrives under its own code.
        var mapper = new OverlayKeyMapper();

        // Act.
        bool polled = mapper.Poll(graveDown: true);
        var press = mapper.KeyDown(OemPipe, HostKey.None, graveDown: true);

        // Assert. The event is still swallowed as the overlay key.
        polled.ShouldBeTrue();
        press.ShouldBe(new OverlayKeyResult(HostKey.Oem3, false));
    }

    [Fact]
    public void Poll_AfterReleaseAndAFreshPress_TogglesAgain()
    {
        // Arrange.
        var mapper = new OverlayKeyMapper();
        mapper.Poll(graveDown: true).ShouldBeTrue();

        // Act.
        bool held = mapper.Poll(graveDown: true);
        mapper.Poll(graveDown: false);
        bool next = mapper.Poll(graveDown: true);

        // Assert.
        held.ShouldBeFalse();
        next.ShouldBeTrue();
    }

    [Fact]
    public void KeyDown_ADifferentKeyInTheSameFrame_IsNotClaimedAndDoesNotToggle()
    {
        // Arrange.
        var mapper = new OverlayKeyMapper();

        // Act.
        var back = mapper.KeyDown(Back, HostKey.Back, graveDown: true);

        // Assert.
        back.ShouldBe(new OverlayKeyResult(HostKey.Back, false));
    }
}
