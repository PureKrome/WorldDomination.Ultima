namespace WorldDomination.Ultima.Two.PresentationTests.Video.HelmMapTests;

/// <summary>The V map, with the expected pixels taken by hand from <c>29d2-2b8e</c> (docs/ultima2/exe/ULTIMAII-commands.md, "The helm's map").</summary>
public sealed class LastFirstRowTests
{
    [Fact]
    public void LastFirstRow_GivenTheLastView_ShouldBeTheViewThatEndsAtMapRow63()
    {
        // Assert: 36 rows fit, so the last view starts at row 28.
        HelmMap.VisibleRows.ShouldBe(36);
        HelmMap.LastFirstRow.ShouldBe(28);
    }
}
