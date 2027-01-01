using static WorldDomination.Ultima.Launcher.DomainTests.Characters.CharacterEditMenuTests.CharacterEditMenuFixture;

namespace WorldDomination.Ultima.Launcher.DomainTests.Characters.CharacterEditMenuTests;

/// <summary>The launcher's "Edit character" action (U1-18, #165): list the slots, read a character, write only what changed.</summary>
public sealed class SlotsTests
{
    [Fact]
    public void Slots_GivenAllFourSlots_ShouldListNamesAndMarkEmptyAndUnusableSlots()
    {
        // Arrange.
        using var temp = new TempDirectory();
        var (menu, saves) = Open(temp);
        File.WriteAllBytes(Path.Combine(saves, "PLAYER1.U1"), Record());
        File.WriteAllBytes(Path.Combine(saves, "PLAYER3.U1"), new byte[5]);

        // Act.
        var slots = menu.Slots();

        // Assert.
        slots.Select(slot => slot.Text).ToList().ShouldBe(["1: Avatar", "2: (empty)", "3: Invalid save size", "4: (empty)"]);
        slots.Select(slot => slot.CanEdit).ToList().ShouldBe([true, false, false, false]);
    }
}
