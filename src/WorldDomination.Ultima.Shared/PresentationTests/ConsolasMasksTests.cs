using WorldDomination.Ultima.Shared.Presentation;

namespace WorldDomination.Ultima.Shared.PresentationTests;

public sealed class ConsolasMasksTests
{
    [Fact]
    public void Get_Space_HasNoInk() =>
        ConsolasMasks.Get(0).IsEmpty.ShouldBeTrue();

    [Fact]
    public void Get_ExclamationMark_IsPinned() =>
        ConsolasMasks.Get(1).ToArray().ShouldBe([0x00, 0x00, 0x00, 0x10, 0x10, 0x10, 0x10, 0x10, 0x00, 0x10, 0x00, 0x00, 0x00, 0x00]);

    [Fact]
    public void Get_CapitalA_IsPinned() =>
        ConsolasMasks.Get('A' - 0x20).ToArray().ShouldBe([0x00, 0x00, 0x00, 0x00, 0x10, 0x28, 0x28, 0x44, 0x7c, 0x44, 0x00, 0x00, 0x00, 0x00]);

    [Fact]
    public void Get_EveryAsciiGlyph_IsFourteenRows()
    {
        for (int index = 1; index < 0x5f; index++)
        {
            ConsolasMasks.Get(index).Length.ShouldBe(ConsolasMasks.Rows, $"index {index}");
        }
    }
}
