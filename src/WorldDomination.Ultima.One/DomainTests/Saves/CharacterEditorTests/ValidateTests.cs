using WorldDomination.Ultima.One.Domain.Saves;

namespace WorldDomination.Ultima.One.DomainTests.Saves.CharacterEditorTests;

/// <summary>The shared apply function (U1-18, #165): bounds enforced, 820-byte round trips, every other byte kept.</summary>
public sealed class ValidateTests
{
    [Fact]
    public void Validate_GivenARecordOfTheWrongSize_ShouldThrowArgumentException()
    {
        // Arrange.
        var edit = CharacterEdit.Empty;

        // Act.
        var failure = Record.Exception(() => CharacterEditor.Validate(new byte[819], edit));
        var readFailure = Record.Exception(() => CharacterEditor.Read(new byte[10], CharacterFields.All[0]));

        // Assert.
        failure.ShouldBeOfType<ArgumentException>();
        readFailure.ShouldBeOfType<ArgumentException>();
    }
}
