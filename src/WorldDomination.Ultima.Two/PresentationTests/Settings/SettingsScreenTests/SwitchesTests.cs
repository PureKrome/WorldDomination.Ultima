using System.Reflection;

namespace WorldDomination.Ultima.Two.PresentationTests.Settings.SettingsScreenTests;

public sealed class SwitchesTests
{
    [Fact]
    public void Switches_GivenTheOriginalBugs_ShouldHaveExactlyOneRowPerBugProperty()
    {
        // Arrange: every bool property of OriginalBugs is a fix switch (U2-01); a bug added later without a row here fails this test.
        var properties = typeof(OriginalBugs).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.PropertyType == typeof(bool) && property.CanWrite)
            .Select(property => property.Name)
            .Order();

        // Act: the switch changes the property it names and no other.
        var changed = SettingsScreen.Switches
            .Select(row => typeof(OriginalBugs).GetProperties().Where(p => p.PropertyType == typeof(bool))
                .Where(p => (bool)p.GetValue(row.Set(OriginalBugs.Faithful, true))!).Select(p => p.Name).Single())
            .Order();

        // Assert.
        changed.ShouldBe(properties);
    }

    [Fact]
    public void Switches_GivenTheDefaults_ShouldAllBeFaithful()
    {
        // Assert.
        SettingsScreen.Switches.ShouldAllBe(row => !row.Get(OriginalBugs.Faithful));
    }
}
