namespace WorldDomination.Ultima.Two.DomainTests.Saves.SaveLocationTests;

public sealed class CurrentTests
{
    [Fact]
    public void Current_GivenWindows_ShouldBeUnderTheSavedGamesKnownFolder()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        string? current = SaveLocation.Current();

        current.ShouldNotBeNull();
        Path.IsPathFullyQualified(current).ShouldBeTrue();
        current.ShouldEndWith(Path.Combine("World-Domination", "Ultima2"));
        current.ShouldNotContain("AppData");
    }
}
