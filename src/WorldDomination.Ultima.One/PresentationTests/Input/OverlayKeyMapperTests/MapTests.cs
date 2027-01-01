using static WorldDomination.Ultima.One.PresentationTests.Input.OverlayKeyMapperTests.OverlayKeyMapperFixture;

namespace WorldDomination.Ultima.One.PresentationTests.Input.OverlayKeyMapperTests;

/// <summary>Only the grave key's own key-downs are the overlay key; other keys pass through while it is held.</summary>
public sealed class MapTests
{
    [Fact]
    public void Map_GivenTheTildeKey_ShouldBeTheOverlayKeyWithOrWithoutTheScancodeState()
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
    public void Map_GivenAnotherKeyWhileTheTildeKeyIsHeld_ShouldPassThrough()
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
    public void Map_GivenANonUsLayout_ShouldOnlyMapTheFirstKeyDownAtTheEdgeAndItsRepeatsToTheOverlayKey()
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
    public void Map_GivenANonUsLayoutAndTheKeyIsReleased_ShouldStartOver()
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
    public void Map_GivenNoGraveKey_ShouldPassEveryOtherKeyThrough()
    {
        // Arrange.
        var mapper = new OverlayKeyMapper();

        // Act.
        var key = mapper.Map(Back, HostKey.Back, graveDown: false);

        // Assert.
        key.ShouldBe(HostKey.Back);
    }

    [Fact]
    public void Map_GivenANonUsLayoutAndAKeyTheGameUsesPumpedFirst_ShouldNotClaimIt()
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
}
