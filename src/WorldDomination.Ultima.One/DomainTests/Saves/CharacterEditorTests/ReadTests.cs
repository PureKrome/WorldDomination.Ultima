using WorldDomination.Ultima.One.Domain.Saves;
using static WorldDomination.Ultima.One.DomainTests.Saves.CharacterEditorTests.CharacterEditorFixture;

namespace WorldDomination.Ultima.One.DomainTests.Saves.CharacterEditorTests;

/// <summary>The shared apply function (U1-18, #165): bounds enforced, 820-byte round trips, every other byte kept.</summary>
public sealed class ReadTests
{
    [Fact]
    public void Read_GivenANegativeWord_ShouldReturnTheSignedWordTheGameReads()
    {
        // Arrange.
        byte[] record = Opaque();
        SetWord(record, 0x24, -2);

        // Act.
        int coins = CharacterEditor.Read(record, CharacterFields.Find("coins")!);

        // Assert.
        coins.ShouldBe(-2);
    }
}
