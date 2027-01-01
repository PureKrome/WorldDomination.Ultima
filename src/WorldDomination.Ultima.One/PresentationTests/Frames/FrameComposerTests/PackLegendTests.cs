namespace WorldDomination.Ultima.One.PresentationTests.Frames.FrameComposerTests;

/// <summary>The map's reveals option: how secret doors are shown, the monster marks, and the option itself.</summary>
public sealed class PackLegendTests
{
    [Fact]
    public void PackLegend_GivenEntries_ShouldFillRowsTwoSpacesApartAndWrap()
    {
        // Arrange.
        (char, int, string)[] entries = [('S', 0xaaaaaa, "secret door"), ('K', 0xffffff, "Skeleton"), ('c', 0x55ff55, "Carrion creeper")];

        // Act.
        var rows = FrameComposer.PackLegend(entries, 28);

        // Assert. "S secret door  K Skeleton" is 25 columns; the creeper (17) starts a new row.
        rows.Count.ShouldBe(2);
        rows[0].ShouldBe([(0, "S", 0xaaaaaa), (2, "secret door", 0xffffff), (15, "K", 0xffffff), (17, "Skeleton", 0xffffff)]);
        rows[1].ShouldBe([(0, "c", 0x55ff55), (2, "Carrion creeper", 0xffffff)]);
    }
}
