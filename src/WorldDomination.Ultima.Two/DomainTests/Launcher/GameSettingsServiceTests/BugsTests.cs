using static WorldDomination.Ultima.Two.DomainTests.Launcher.GameSettingsServiceTests.GameSettingsBugsTestsBase;

namespace WorldDomination.Ultima.Two.DomainTests.Launcher.GameSettingsServiceTests;

public sealed class BugsTests
{
    [Fact]
    public void Bugs_GivenNoFile_ShouldBeFaithful()
    {
        // Arrange and act.
        var service = new GameSettingsService(new Store(null), "settings.json");

        // Assert.
        service.Bugs.ShouldBe(OriginalBugs.Faithful);
    }

    [Fact]
    public void Bugs_GivenAFileWithFixes_ShouldReadThem()
    {
        // Arrange.
        var service = new GameSettingsService(new Store("{ \"fixRaceShift\": true, \"fixNameFirstByte\": false }"), "settings.json");

        // Act.
        var bugs = service.Bugs;

        // Assert.
        bugs.FixRaceShift.ShouldBeTrue();
        bugs.FixNameFirstByte.ShouldBeFalse();
    }

    [Fact]
    public void Bugs_GivenShopAndClericFixes_ShouldReadThem()
    {
        // Arrange.
        var service = new GameSettingsService(new Store("{ \"fixShopCounterWrap\": true, \"fixClericSisterTitle\": true }"), "settings.json");

        // Act.
        var bugs = service.Bugs;

        // Assert.
        bugs.FixShopCounterWrap.ShouldBeTrue();
        bugs.FixClericSisterTitle.ShouldBeTrue();
        bugs.FixRaceShift.ShouldBeFalse();
        bugs.FixNameFirstByte.ShouldBeFalse();
    }

    [Theory]
    [InlineData("fixDungeonDamageSum", nameof(OriginalBugs.FixDungeonDamageSum))]
    [InlineData("fixDungeonSpawnOnPlayer", nameof(OriginalBugs.FixDungeonSpawnOnPlayer))]
    [InlineData("fixDungeonFrozenTimers", nameof(OriginalBugs.FixDungeonFrozenTimers))]
    [InlineData("fixDungeonLadderSpell", nameof(OriginalBugs.FixDungeonLadderSpell))]
    [InlineData("fixDungeonOfferLevel", nameof(OriginalBugs.FixDungeonOfferLevel))]
    [InlineData("fixAttackSlotZero", nameof(OriginalBugs.FixAttackSlotZero))]
    public void Bugs_GivenTheDungeonKeyFix_ShouldTurnOnItsOwnSwitchOnly(string key, string property)
    {
        // Arrange.
        var service = new GameSettingsService(new Store($"{{ \"{key}\": true }}"), "settings.json");

        // Act.
        var bugs = service.Bugs;

        // Assert.
        var on = typeof(OriginalBugs).GetProperties().Where(p => p.PropertyType == typeof(bool) && (bool)p.GetValue(bugs)!);
        on.Select(p => p.Name).ShouldBe([property]);
    }
}
