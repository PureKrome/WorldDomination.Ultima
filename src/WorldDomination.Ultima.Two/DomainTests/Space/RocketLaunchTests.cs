using WorldDomination.Ultima.Two.Domain.Space;
using WorldDomination.Ultima.Two.DomainTests.Overworld;

namespace WorldDomination.Ultima.Two.DomainTests.Space;

public sealed class RocketLaunchTests
{
    [Fact]
    public void Launch_OnFoot_AsksWhatToLaunch()
    {
        // Arrange.
        var fixture = new SpaceFixture();
        fixture.State.AvatarTile = 0x78;

        // Act.
        var result = RocketLaunch.Launch(fixture.State, SpaceFixture.Random());

        // Assert.
        result.Outcome.ShouldBe(LaunchOutcome.NotAVehicle);
        result.Text.ShouldBe("LAUNCH WHAT?");
    }

    [Fact]
    public void Launch_InThePlane_LeavesTheCommandToThePlaneFlight()
    {
        // Arrange.
        var fixture = new SpaceFixture();
        fixture.State.AvatarTile = 0x26;

        // Act.
        var result = RocketLaunch.Launch(fixture.State, SpaceFixture.Random());

        // Assert.
        result.Outcome.ShouldBe(LaunchOutcome.InPlane);
    }

    [Fact]
    public void Launch_WithoutFuel_RefusesAndLeavesTheWorldAlone()
    {
        // Arrange.
        var fixture = new SpaceFixture(fuel: 0);
        byte[] before = [.. fixture.World.Store.Files["PLAYER"]];

        // Act.
        var result = RocketLaunch.Launch(fixture.State, SpaceFixture.Random());

        // Assert.
        result.Outcome.ShouldBe(LaunchOutcome.NoFuel);
        result.Text.ShouldBe("LAUNCH--ROCKET\rA METALLIC VOICE SAYS:\rSHIP INCAPABLE OF LAUNCH!");
        fixture.World.Store.Files["PLAYER"].ShouldBe(before);
    }

    [Fact]
    public void Launch_FromTheWorldMapOfEarth_ParksTheRocketAndSavesBeforeFlying()
    {
        // Arrange.
        var fixture = new SpaceFixture();

        // Act.
        var result = RocketLaunch.Launch(fixture.State, SpaceFixture.Random());

        // Assert: the saved record has the flag and the launch cell, and the old fuel (the flight uses its fuel only in memory).
        result.Outcome.ShouldBe(LaunchOutcome.Flying);
        result.Text.ShouldBe("LAUNCH--ROCKET\rPREPARE FOR LAUNCH!");
        result.Flight.ShouldNotBeNull();
        byte[] saved = fixture.World.Store.Files["PLAYER"];
        saved[0x33].ShouldBe((byte)1);
        saved[0x34].ShouldBe((byte)10);
        saved[0x35].ShouldBe((byte)12);
        saved[SpaceFixture.Fuel].ShouldBe((byte)0x10);
        fixture.Record[SpaceFixture.Fuel].ShouldBe((byte)0x09);
    }

    [Fact]
    public void Launch_FromAPlanet_SavesNothing()
    {
        // Arrange: [6d] != 0, so the world is never written (22fd).
        var fixture = new SpaceFixture();
        fixture.State.Destination = 3;
        byte[] before = [.. fixture.World.Store.Files["PLAYER"]];

        // Act.
        var result = RocketLaunch.Launch(fixture.State, SpaceFixture.Random());

        // Assert.
        result.Outcome.ShouldBe(LaunchOutcome.Flying);
        fixture.World.Store.Files["PLAYER"].ShouldBe(before);
    }

    [Fact]
    public void Launch_FromASubMap_SavesNothing()
    {
        // Arrange.
        var fixture = new SpaceFixture();
        fixture.State.MapNumber = 2;
        byte[] before = [.. fixture.World.Store.Files["PLAYER"]];

        // Act.
        RocketLaunch.Launch(fixture.State, SpaceFixture.Random());

        // Assert.
        fixture.World.Store.Files["PLAYER"].ShouldBe(before);
    }

    [Fact]
    public void Launch_SaveFails_ReportsTheFile()
    {
        // Arrange.
        var fixture = new SpaceFixture();
        fixture.World.Store.Remove("MAPX20");

        // Act.
        var result = RocketLaunch.Launch(fixture.State, SpaceFixture.Random());

        // Assert.
        result.Outcome.ShouldBe(LaunchOutcome.Faulted);
        result.Fault!.FileName.ShouldBe("MAPX20");
    }
}
