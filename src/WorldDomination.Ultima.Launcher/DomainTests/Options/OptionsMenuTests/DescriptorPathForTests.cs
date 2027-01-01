namespace WorldDomination.Ultima.Launcher.DomainTests.Options.OptionsMenuTests;

public sealed class DescriptorPathForTests
{
    [Fact]
    public void DescriptorPathFor_GivenAPortProgram_ShouldBeBesideIt()
    {
        // Arrange.
        string exe = Path.Combine(Path.GetTempPath(), "bin", "game.exe");

        // Act.
        string path = OptionsMenu.DescriptorPathFor(exe);

        // Assert.
        path.ShouldBe(Path.Combine(Path.GetTempPath(), "bin", "ultima1.options.json"));
    }
}
