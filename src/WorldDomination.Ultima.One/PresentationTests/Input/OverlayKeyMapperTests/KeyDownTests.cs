using static WorldDomination.Ultima.One.PresentationTests.Input.OverlayKeyMapperTests.OverlayKeyMapperFixture;

namespace WorldDomination.Ultima.One.PresentationTests.Input.OverlayKeyMapperTests;

/// <summary>Only the grave key's own key-downs are the overlay key; other keys pass through while it is held.</summary>
public sealed class KeyDownTests
{
    [Fact]
    public void KeyDown_GivenAShortTap_ShouldToggleOnceEvenWhenThePollNeverSeesItDown()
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
    public void KeyDown_GivenAHeldKeyWithRepeats_ShouldToggleOnce()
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
    public void KeyDown_GivenADifferentKeyInTheSameFrame_ShouldNotClaimItOrToggle()
    {
        // Arrange.
        var mapper = new OverlayKeyMapper();

        // Act.
        var back = mapper.KeyDown(Back, HostKey.Back, graveDown: true);

        // Assert.
        back.ShouldBe(new OverlayKeyResult(HostKey.Back, false));
    }
}
