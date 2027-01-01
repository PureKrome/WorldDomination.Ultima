namespace WorldDomination.Ultima.Two.DomainTests.Space.RocketLaunchTests;

/// <summary>
/// The letters whose handlers have no tower or dungeon branch, run on maps 4 and 5 (docs/ultima2/exe/ULTIMAII-dungeon-engine.md, "Every letter on maps 4 and 5"). The player is at (5, 5) of level 0,
/// byte 0x55 of the map; <c>50b3</c> still addresses the map as 64 x 64, so the cell it calls (6, 5) is byte 5 * 64 + 6 = 0x146 (level 1) and (7, 5) is 0x147.
/// </summary>
public sealed class LaunchTests
{
    [Theory]
    [InlineData(4)]
    [InlineData(5)]
    public void Launch_GivenInsideADungeon_ShouldDoNothingForLaunchAndEnter(byte map)
    {
        // Arrange.
        var world = new DungeonWorld(map: map);

        // Act.
        var launch = RocketLaunch.Launch(world.State, new QueueRandom());
        var enter = world.State.Enter();

        // Assert.
        launch.Outcome.ShouldBe(LaunchOutcome.NotAVehicle);
        launch.Text.ShouldBe("LAUNCH WHAT?");
        enter.Outcome.ShouldBe(EnterOutcome.AlreadyInside);
        world.State.MapNumber.ShouldBe(map);
    }

    [Fact]
    public void Launch_GivenOnFoot_ShouldAskWhatToLaunch()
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
    public void Launch_GivenInThePlane_ShouldLeaveTheCommandToThePlaneFlight()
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
    public void Launch_GivenNoFuel_ShouldRefuseAndLeaveTheWorldAlone()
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
    public void Launch_GivenTheWorldMapOfEarth_ShouldParkTheRocketAndSaveBeforeFlying()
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
    public void Launch_GivenAPlanet_ShouldSaveNothing()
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
    public void Launch_GivenASubMap_ShouldSaveNothing()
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
    public void Launch_GivenTheSaveFails_ShouldReportTheFile()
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
