namespace WorldDomination.Ultima.One.DomainTests.Mondain.MondainIntroTests;

/// <summary>The intro screens, the death box and the victory sequence (1b9b-1de6, 12ec, 1ea8, 1f31).</summary>
public sealed class PressTests
{
    [Fact]
    public void Press_GivenSpaceAndEnter_ShouldAdvanceAndOtherKeysShouldNot()
    {
        // Arrange.
        var intro = new MondainIntro(VideoAdapter.Ega);

        // Act and assert.
        intro.Prompt.ShouldBe("Press Space to continue: ");
        intro.Press('x').ShouldBeFalse();
        intro.Press(' ').ShouldBeTrue();
        intro.Press('\r').ShouldBeTrue();
        intro.Press('\n').ShouldBeFalse();
        intro.IsComplete.ShouldBeFalse();
        intro.Press(' ').ShouldBeTrue();
        intro.Press(' ').ShouldBeTrue();
        intro.IsComplete.ShouldBeTrue();
        intro.Page.ShouldBeNull();
        intro.Press(' ').ShouldBeFalse();
    }
}
