using static WorldDomination.Ultima.One.DomainTests.Space.SpaceFlightSessionTests.SpaceStatsFixture;

namespace WorldDomination.Ultima.One.DomainTests.Space.SpaceFlightSessionTests;

public sealed class ColorIndexTests
{
    [Theory]
    [InlineData(VideoAdapter.Cga, SpaceTextColor.Plain, 3)]
    [InlineData(VideoAdapter.Cga, SpaceTextColor.Accent, 2)]
    [InlineData(VideoAdapter.Cga, SpaceTextColor.Highlight, 1)]
    [InlineData(VideoAdapter.Cga, SpaceTextColor.Normal, 3)]
    [InlineData(VideoAdapter.Ega, SpaceTextColor.Plain, 15)]
    [InlineData(VideoAdapter.Ega, SpaceTextColor.Accent, 1)]
    [InlineData(VideoAdapter.Tandy, SpaceTextColor.Highlight, 12)]
    [InlineData(VideoAdapter.Tandy, SpaceTextColor.Normal, 11)]
    public void ColorIndex_GivenEachAdapter_ShouldFollowThePerAdapterSlots(VideoAdapter adapter, SpaceTextColor color, int expected)
    {
        // Arrange.
        var visit = Start(Record(), adapter);

        // Act.
        int index = visit.ColorIndex(color);

        // Assert.
        index.ShouldBe(expected);
    }
}
