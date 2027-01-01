using static WorldDomination.Ultima.One.PresentationTests.Input.OverlayKeyMapperTests.OverlayKeyMapperFixture;

namespace WorldDomination.Ultima.One.PresentationTests.Input.OverlayKeyMapperTests;

/// <summary>Only the grave key's own key-downs are the overlay key; other keys pass through while it is held.</summary>
public sealed class PollTests
{
    [Fact]
    public void Poll_GivenTheEventCameEarlierInTheSameFrame_ShouldNotToggleAgain()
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
    public void Poll_GivenThePollComesBeforeTheEventInTheSameFrame_ShouldToggleAndTheEventShouldNot()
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
    public void Poll_GivenAReleaseAndAFreshPress_ShouldToggleAgain()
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
}
