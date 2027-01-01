namespace WorldDomination.Ultima.One.PresentationTests.Frames.FrameUploadTests;

public sealed class ToRgbaTests
{
    [Fact]
    public void ToRgba_GivenRgbPixels_ShouldSwapRedAndBlueAndSetFullAlpha()
    {
        int[] target = new int[2];
        FrameUpload.ToRgba([0x112233, 0xff0000], target);
        target.ShouldBe([unchecked((int)0xff332211), unchecked((int)0xff0000ff)]);
    }

    [Fact]
    public void ToRgba_GivenAShortDestination_ShouldThrowArgumentOutOfRangeException() =>
        Should.Throw<ArgumentOutOfRangeException>(() => FrameUpload.ToRgba(new int[2], new int[1]));
}
