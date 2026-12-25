using WorldDomination.Ultima.Shared.Presentation;
using WorldDomination.Ultima.Two.Domain.Display;
using WorldDomination.Ultima.Two.Presentation;

namespace WorldDomination.Ultima.Two.PresentationTests;

public sealed class DisplayOptionsTests
{
    [Fact]
    public void Defaults_AreTheWindowThePortAlwaysOpened()
    {
        // Arrange and act.
        var options = new DisplayOptions(new GameDisplay());

        // Assert: 960 x 720, windowed, fit, 4:3.
        (options.WindowWidth, options.WindowHeight).ShouldBe((960, 720));
        options.Fullscreen.ShouldBeFalse();
        options.Scaling.ShouldBe(FrameScaling.Fit);
        options.Aspect.ShouldBe(PixelAspect.Dos43);
    }

    [Theory]
    [InlineData(960, 720)]
    [InlineData(1280, 720)]
    [InlineData(800, 1000)]
    [InlineData(1920, 1080)]
    [InlineData(336, 256)]
    [InlineData(10, 10)]
    public void Frame_WithTheDefaults_IsExactlyTheOldFourByThreeRectangle(int width, int height)
    {
        // Arrange: the rule the window used before the options existed.
        int drawWidth = Math.Min(width, height * 4 / 3);
        int drawHeight = drawWidth * 3 / 4;
        var expected = new PixelRect((width - drawWidth) / 2, (height - drawHeight) / 2, drawWidth, drawHeight);

        // Act and assert.
        new DisplayOptions(new GameDisplay()).Frame(width, height).ShouldBe(expected);
    }

    [Theory]
    [InlineData("2x", 640, 480)]
    [InlineData("3x", 960, 720)]
    [InlineData("4x", 1280, 960)]
    public void WindowSize_IsThatManyTimes320By240(string size, int width, int height)
    {
        // Act.
        var options = new DisplayOptions(new GameDisplay { WindowSize = size });

        // Assert.
        (options.WindowWidth, options.WindowHeight).ShouldBe((width, height));
    }

    [Fact]
    public void ScalingAndAspect_MapToTheSharedLayout()
    {
        // Arrange and act.
        var options = new DisplayOptions(new GameDisplay { Scaling = "integer", Aspect = "square", Fullscreen = true });

        // Assert: 1000 x 800 holds 3x of 320 x 200: 960 x 600.
        options.Fullscreen.ShouldBeTrue();
        options.Frame(1000, 800).ShouldBe(new PixelRect(20, 100, 960, 600));
    }
}
