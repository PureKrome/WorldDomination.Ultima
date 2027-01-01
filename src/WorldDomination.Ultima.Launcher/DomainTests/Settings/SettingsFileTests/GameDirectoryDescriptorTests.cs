using WorldDomination.Ultima.One.Domain.Options;

namespace WorldDomination.Ultima.Launcher.DomainTests.Settings.SettingsFileTests;

public sealed class GameDirectoryDescriptorTests
{
    [Fact]
    public void GameDirectoryDescriptor_GivenTheShippedDescriptor_ShouldMatchIt()
    {
        // Arrange.
        string? directory = AppContext.BaseDirectory;
        string? shipped = null;
        while (directory is not null && shipped is null)
        {
            string candidate = Path.Combine(directory, "src", "WorldDomination.Ultima.One", "Application", OptionsDescriptor.UltimaOneFileName);
            shipped = File.Exists(candidate) ? candidate : null;
            directory = Path.GetDirectoryName(directory);
        }

        // Act.
        var parsed = OptionsDescriptor.Parse(File.ReadAllText(shipped!)).ShouldBeOfType<DescriptorResult.Valid>().Descriptor;
        var shippedOption = parsed.Find("gameDirectory").ShouldNotBeNull();
        var builtIn = SettingsFile.GameDirectoryDescriptor.Find("gameDirectory").ShouldNotBeNull();

        // Assert.
        builtIn.Kind.ShouldBe(shippedOption.Kind);
        builtIn.Scope.ShouldBe(shippedOption.Scope);
        builtIn.Default.ShouldBe(shippedOption.Default);
        builtIn.Label.ShouldBe(shippedOption.Label);
    }
}
