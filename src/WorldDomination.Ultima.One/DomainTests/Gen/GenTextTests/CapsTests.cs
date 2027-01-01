namespace WorldDomination.Ultima.One.DomainTests.Gen.GenTextTests;

/// <summary>Tests that GEN screen text is ported from the executable data segment (decision U1-16).</summary>
public sealed class CapsTests
{
    /// <summary>Verifies GEN 14bb and 16dc cap columns.</summary>
    [Fact]
    public void Caps_GivenSelectionAndReplacementScreens_ShouldUseDosColumns()
    {
        var text = new GenText(VideoAdapter.Ega);
        var selection = new GenSession(new(VideoAdapter.Ega, null), _ => default);
        selection.PressKey('B');

        text.Caps(selection).ShouldBe([new(9, 0, true), new(31, 0, false)]);
    }
}
