using static WorldDomination.Ultima.Two.DomainTests.Space.PlaneFlightTests.PlaneFlightFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Space.PlaneFlightTests;

/// <summary>The plane half of <c>L</c>, worked out by hand from the listing (<c>39fa-3b8f</c>) on synthetic maps.</summary>
public sealed class LaunchTests
{
    [Fact]
    public void Launch_GivenNoBrassButton_ShouldRefuse()
    {
        // Arrange.
        var state = InPlane();
        state.PlayerBytes[BrassButton] = 0;

        // Act.
        var result = PlaneFlight.Launch(state);

        // Assert.
        result.Flight.ShouldBeNull();
        result.Text.ShouldBe("LAUNCH--PLANE\rFUNNY THIS PLANE IS\rMISSING A BRASS BUTTON!");
    }

    [Fact]
    public void Launch_GivenTheBrassButton_ShouldPromptAndKeepTheButton()
    {
        // Arrange.
        var state = InPlane();

        // Act.
        var result = PlaneFlight.Launch(state);

        // Assert.
        result.Flight.ShouldNotBeNull();
        result.Text.ShouldBe("LAUNCH--PLANE\rCMD: ");
        state.PlayerBytes[BrassButton].ShouldBe((byte)1);
        (state.X, state.Y).ShouldBe(((byte)20, (byte)20));
    }

    [Fact]
    public void Launch_GivenNotInThePlane_ShouldThrow()
    {
        // Arrange.
        var state = InPlane();
        state.AvatarTile = 0x28;

        // Act and assert.
        Should.Throw<ArgumentException>(() => PlaneFlight.Launch(state));
    }
}
