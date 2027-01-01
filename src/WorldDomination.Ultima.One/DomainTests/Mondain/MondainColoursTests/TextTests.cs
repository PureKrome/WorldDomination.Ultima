namespace WorldDomination.Ultima.One.DomainTests.Mondain.MondainColoursTests;

/// <summary>The intro screens, the death box and the victory sequence (1b9b-1de6, 12ec, 1ea8, 1f31).</summary>
public sealed class TextTests
{
    [Theory]
    [InlineData(VideoAdapter.Cga, 3, 2, 1)]
    [InlineData(VideoAdapter.Ega, 11, 1, 12)]
    [InlineData(VideoAdapter.Tandy, 11, 1, 12)]
    public void Text_GivenEachAdapter_ShouldFollowThe3f58RoleTable(
        VideoAdapter adapter,
        int text,
        int frame,
        int low)
    {
        // Arrange, act and assert. 3f58 stores DS:2046, DS:2042 and DS:2044 per adapter.
        MondainColours.Text(adapter).ShouldBe(text);
        MondainColours.Frame(adapter).ShouldBe(frame);
        MondainColours.Highlight(adapter).ShouldBe(low);
    }
}
