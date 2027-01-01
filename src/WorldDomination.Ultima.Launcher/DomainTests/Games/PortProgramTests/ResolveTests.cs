using static WorldDomination.Ultima.Launcher.DomainTests.Games.PortProgramTests.PortProgramFixture;

namespace WorldDomination.Ultima.Launcher.DomainTests.Games.PortProgramTests;

public sealed class ResolveTests
{
    [Fact]
    public void Resolve_GivenABlankPath_ShouldUseTheDefaultBesideTheLauncher()
    {
        // Arrange and act.
        var port = PortProgram.Resolve(null, Default);

        // Assert.
        port.ShouldBe(new PortProgram(Default, PortSource.BesideLauncher));
        port.Line.ShouldBe($"Port program: {Default} (beside the launcher)");
    }

    [Fact]
    public void Resolve_GivenAFullPath_ShouldWinOverTheDefault()
    {
        // Arrange.
        string chosen = Path.GetFullPath("chosen.exe");

        // Act.
        var port = PortProgram.Resolve(chosen, Default);

        // Assert.
        port.ShouldBe(new PortProgram(chosen, PortSource.Chosen));
        port.SourceText.ShouldBe("chosen in Settings");
    }

    [Fact]
    public void Resolve_GivenARelativePath_ShouldBeUnusableAndFallBack()
    {
        // Arrange and act.
        var port = PortProgram.Resolve("rel/chosen.exe", Default);

        // Assert.
        port.Path.ShouldBe(Default);
        port.Source.ShouldBe(PortSource.BesideLauncher);
        port.ChosenUnusable.ShouldBeTrue();
        port.SourceText.ShouldBe("beside the launcher; the path chosen in Settings is not a full path");
    }
}
