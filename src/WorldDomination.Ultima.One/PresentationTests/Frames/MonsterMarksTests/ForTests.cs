namespace WorldDomination.Ultima.One.PresentationTests.Frames.MonsterMarksTests;

/// <summary>The map's reveals option: how secret doors are shown, the monster marks, and the option itself.</summary>
public sealed class ForTests
{
    [Fact]
    public void For_GivenEveryTypeOfTheNameTable_ShouldGiveEachItsOwnLetter()
    {
        // Act.
        var letters = Enumerable.Range(0, 25).Select(type => MonsterMarks.For(type).Letter).ToList();

        // Assert.
        letters.Distinct().Count().ShouldBe(25);
        letters.ShouldNotContain('?');
        MonsterMarks.For(99).Letter.ShouldBe('?');
    }
}
