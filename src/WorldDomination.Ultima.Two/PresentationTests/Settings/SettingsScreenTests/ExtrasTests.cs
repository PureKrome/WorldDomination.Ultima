using static WorldDomination.Ultima.Two.PresentationTests.Settings.SettingsScreenTests.SettingsScreenTestsBase;

namespace WorldDomination.Ultima.Two.PresentationTests.Settings.SettingsScreenTests;

public sealed class ExtrasTests
{
    [Fact]
    public void Extras_GivenTheEnhancements_ShouldHaveExactlyOneRowPerEnhancementAndBeOffByDefaultExceptTheSteadySound()
    {
        // Arrange.
        var flags = typeof(GameEnhancements).GetProperties().Where(property => property.PropertyType == typeof(bool)).ToList();

        // Act.
        var changed = SettingsScreen.Extras
            .Select(row => flags.Where(p => (bool)p.GetValue(row.Set(AllOff, true))!).Select(p => p.Name).Single());

        // Assert.
        changed.Order().ShouldBe(flags.Select(p => p.Name).Order());
        SettingsScreen.Extras.ShouldAllBe(row => row.Get(GameEnhancements.None) == (row.Title == "EXTRA: STEADY SOUND"));
    }
}
