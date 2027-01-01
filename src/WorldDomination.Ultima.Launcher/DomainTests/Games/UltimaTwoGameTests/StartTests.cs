using static WorldDomination.Ultima.Launcher.DomainTests.Games.UltimaTwoGameTests.UltimaTwoGameFixture;

namespace WorldDomination.Ultima.Launcher.DomainTests.Games.UltimaTwoGameTests;

public sealed class StartTests
{
    [Fact]
    public void Start_GivenAPort_ShouldStartItWithNoArguments()
    {
        // Arrange.
        using var rig = new Rig();

        // Act.
        string? error = rig.Game.Start();

        // Assert.
        error.ShouldBeNull();
        rig.Starter.ExecutablePath.ShouldBe(rig.Exe);
        rig.Starter.Arguments.ShouldBeEmpty();
    }

    [Fact]
    public void Start_GivenTheStarterFails_ShouldReturnTheMessage()
    {
        // Arrange.
        using var rig = new Rig();
        rig.Starter.Throws = new IOException("no");

        // Act.
        string? error = rig.Game.Start();

        // Assert.
        error.ShouldNotBeNull().ShouldContain("no");
    }

    [Fact]
    public void Start_GivenAKnownFolder_ShouldPassGameDirOnly()
    {
        // Arrange.
        using var rig = new Rig();
        string chosen = rig.Temp("u2");
        rig.Game.Save(chosen, null);

        // Act.
        string? error = rig.Game.Start();

        // Assert.
        error.ShouldBeNull();
        rig.Starter.Arguments.ShouldBe(["--game-dir", chosen]);
    }
}
