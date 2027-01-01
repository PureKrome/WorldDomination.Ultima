namespace WorldDomination.Ultima.Shared.PresentationTests.ConsolasMasksTests;

public sealed class GetTests
{
    [Fact]
    public void Get_GivenTheSpaceGlyph_ShouldHaveNoInk() =>
        ConsolasMasks.Get(0).IsEmpty.ShouldBeTrue();

    [Fact]
    public void Get_GivenTheExclamationMark_ShouldMatchThePinnedMask() =>
        ConsolasMasks.Get(1).ToArray().ShouldBe([0x00, 0x00, 0x00, 0x10, 0x10, 0x10, 0x10, 0x10, 0x00, 0x10, 0x00, 0x00, 0x00, 0x00]);

    [Fact]
    public void Get_GivenCapitalA_ShouldMatchThePinnedMask() =>
        ConsolasMasks.Get('A' - 0x20).ToArray().ShouldBe([0x00, 0x00, 0x00, 0x00, 0x10, 0x28, 0x28, 0x44, 0x7c, 0x44, 0x00, 0x00, 0x00, 0x00]);

    [Fact]
    public void Get_GivenEveryAsciiGlyph_ShouldBeFourteenRows()
    {
        for (int index = 1; index < 0x5f; index++)
        {
            ConsolasMasks.Get(index).Length.ShouldBe(ConsolasMasks.Rows, $"index {index}");
        }
    }
}
