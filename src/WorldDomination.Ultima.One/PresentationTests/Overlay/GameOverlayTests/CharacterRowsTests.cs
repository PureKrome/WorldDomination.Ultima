using static WorldDomination.Ultima.One.PresentationTests.Overlay.GameOverlayTests.GameOverlayCharacterFixture;

namespace WorldDomination.Ultima.One.PresentationTests.Overlay.GameOverlayTests;

/// <summary>The "Edit character" overlay page (U1-18, #165): in the Tab cycle only while OUT runs, edits the session in memory, never writes.</summary>
public sealed class CharacterRowsTests
{
    [Fact]
    public void CharacterRows_GivenALoadedCharacter_ShouldListEveryFieldWithItsValueAndRange()
    {
        // Arrange.
        using var harness = WithCharacter(out _);

        // Act.
        var rows = harness.Overlay.CharacterRows;

        // Assert.
        rows.Count.ShouldBe(CharacterFields.All.Count);
        rows[0].Label.ShouldBe("Race");
        rows[0].Value.ShouldBe("Human");
        rows[0].Note.ShouldBeEmpty();
        var strength = rows.First(row => row.Label == "Strength");
        strength.Note.ShouldBe("5 to 99");
        strength.CanChange.ShouldBeTrue();
        rows.First(row => row.Label == "Food").Value.ShouldBe("200");
    }
}
