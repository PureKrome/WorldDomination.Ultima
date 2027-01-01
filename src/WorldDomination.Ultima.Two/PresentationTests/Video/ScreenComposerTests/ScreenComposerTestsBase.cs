namespace WorldDomination.Ultima.Two.PresentationTests.Video.ScreenComposerTests;

public abstract class ScreenComposerTestsBase
{
    protected readonly ScreenComposer _composer = new();

    protected readonly CgaVideo _video = new();

    protected List<int> CellPixels(int left, int top) =>
        [.. Enumerable.Range(top, 8).SelectMany(y => Enumerable.Range(left, 8).Select(x => _composer.Pixels[(y * 320) + x]))];
}
