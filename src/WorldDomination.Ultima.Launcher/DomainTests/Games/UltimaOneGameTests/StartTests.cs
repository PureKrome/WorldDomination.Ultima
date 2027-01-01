using static WorldDomination.Ultima.Launcher.DomainTests.Games.UltimaOneGameTests.UltimaOneGameFixture;

namespace WorldDomination.Ultima.Launcher.DomainTests.Games.UltimaOneGameTests;

public sealed class StartTests
{
    [Fact]
    public void Start_GivenAChosenFolder_ShouldStartTheExeWithGameDirOnly()
    {
        // Arrange.
        using var rig = new Rig();
        string chosen = rig.Temp("chosen");
        rig.Game.Save(chosen, null);

        // Act.
        string? error = rig.Game.Start();

        // Assert.
        error.ShouldBeNull();
        rig.Starter.ExecutablePath.ShouldBe(rig.Exe);
        rig.Starter.Arguments.ShouldBe(["--game-dir", chosen]);
    }

    [Fact]
    public void Start_GivenNoFolderKnown_ShouldStartTheExeWithNoArguments()
    {
        // Arrange.
        using var rig = new Rig();

        // Act.
        string? error = rig.Game.Start();

        // Assert.
        error.ShouldBeNull();
        rig.Starter.Arguments.ShouldBeEmpty();
    }

    [Fact]
    public void Start_GivenTheProcessCannotStart_ShouldReturnTheMessage()
    {
        // Arrange.
        using var rig = new Rig();
        rig.Starter.Throws = new IOException("No such file.");

        // Act.
        string? error = rig.Game.Start();

        // Assert.
        error.ShouldBe("The game could not be started: No such file.");
    }
}
