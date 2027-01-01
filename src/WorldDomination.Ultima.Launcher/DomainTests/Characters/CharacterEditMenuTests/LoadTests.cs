using WorldDomination.Ultima.One.Domain.Saves;
using static WorldDomination.Ultima.Launcher.DomainTests.Characters.CharacterEditMenuTests.CharacterEditMenuFixture;

namespace WorldDomination.Ultima.Launcher.DomainTests.Characters.CharacterEditMenuTests;

/// <summary>The launcher's "Edit character" action (U1-18, #165): list the slots, read a character, write only what changed.</summary>
public sealed class LoadTests
{
    [Fact]
    public void Load_GivenAUsableSlot_ShouldReturnEveryFieldValueAndTheIdentity()
    {
        // Arrange.
        using var temp = new TempDirectory();
        var (menu, saves) = Open(temp);
        File.WriteAllBytes(Path.Combine(saves, "PLAYER1.U1"), Record());

        // Act.
        var loaded = menu.Load(1, out string? problem);

        // Assert.
        problem.ShouldBeNull();
        loaded.ShouldNotBeNull();
        loaded.Name.ShouldBe("Avatar");
        loaded.Identity.ShouldBe(new SlotIdentity("Avatar", 0x1234));
        loaded.Values.Count.ShouldBe(CharacterFields.All.Count);
        loaded.Values["strength"].ShouldBe(30);
        loaded.Values["coins"].ShouldBe(100);
        loaded.Values["weapon.1"].ShouldBe(2);
        loaded.Values["readied.weapon"].ShouldBe(1);
    }

    [Fact]
    public void Load_GivenAnEmptyOrUnusableSlot_ShouldReturnNullWithTheReason()
    {
        // Arrange.
        using var temp = new TempDirectory();
        var (menu, saves) = Open(temp);
        File.WriteAllBytes(Path.Combine(saves, "PLAYER2.U1"), new byte[5]);

        // Act.
        var empty = menu.Load(1, out string? emptyProblem);
        var unusable = menu.Load(2, out string? unusableProblem);

        // Assert.
        empty.ShouldBeNull();
        emptyProblem.ShouldBe("Slot 1 has no character.");
        unusable.ShouldBeNull();
        unusableProblem.ShouldBe("Invalid save size");
    }
}
