using WorldDomination.Ultima.One.Domain.Saves;

namespace WorldDomination.Ultima.One.DomainTests.Saves.CharacterEditTests;

/// <summary>The shared apply function (U1-18, #165): bounds enforced, 820-byte round trips, every other byte kept.</summary>
public sealed class WithTests
{
    [Fact]
    public void With_GivenAnEarlierValueForTheField_ShouldReturnANewEditAndReplaceIt()
    {
        // Arrange.
        var first = CharacterEdit.Empty.With("coins", 5);

        // Act.
        var second = first.With("COINS", 9);

        // Assert.
        first.Values["coins"].ShouldBe(5);
        second.Values["coins"].ShouldBe(9);
        second.Values.Count.ShouldBe(1);
        CharacterEdit.Empty.IsEmpty.ShouldBeTrue();
        Should.Throw<ArgumentException>(() => first.With(" ", 1));
    }
}
