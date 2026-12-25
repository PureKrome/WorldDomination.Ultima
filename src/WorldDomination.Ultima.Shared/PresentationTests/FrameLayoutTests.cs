using WorldDomination.Ultima.Shared.Presentation;

namespace WorldDomination.Ultima.Shared.PresentationTests;

public sealed class FrameLayoutModeTests
{
    [Theory]
    [InlineData(640, 480)]
    [InlineData(1920, 1080)]
    [InlineData(800, 1000)]
    [InlineData(336, 280)]
    [InlineData(10, 10)]
    public void Fit_with_four_by_three_is_the_original_rule(int width, int height) =>
        FrameLayout.Frame(width, height, FrameScaling.Fit, PixelAspect.Dos43).ShouldBe(FrameLayout.Frame(width, height));

    [Fact]
    public void Fit_with_square_pixels_is_eight_by_five_and_centred()
    {
        // The whole 480 high: width = min(640, 480 * 8 / 5 = 768) = 640, height = 400.
        FrameLayout.Frame(640, 480, FrameScaling.Fit, PixelAspect.Square).ShouldBe(new PixelRect(0, 40, 640, 400));

        // Tall window, width-bound: 800 x 1000: width 800, height 500.
        FrameLayout.Frame(800, 1000, FrameScaling.Fit, PixelAspect.Square).ShouldBe(new PixelRect(0, 250, 800, 500));

        // Wide window, height-bound: 1920 x 1080: width 1728, height 1080.
        var wide = FrameLayout.Frame(1920, 1080, FrameScaling.Fit, PixelAspect.Square);
        (wide.Width, wide.Height).ShouldBe((1728, 1080));
        wide.X.ShouldBe((1920 - 1728) / 2);
    }

    [Fact]
    public void Integer_with_four_by_three_uses_whole_multiples_of_320_by_240()
    {
        // 640 x 480: exactly 2x, so the default window is filled.
        FrameLayout.Frame(640, 480, FrameScaling.Integer, PixelAspect.Dos43).ShouldBe(new PixelRect(0, 0, 640, 480));

        // 960 x 744: 3x, centred in the 24 spare rows.
        FrameLayout.Frame(960, 744, FrameScaling.Integer, PixelAspect.Dos43).ShouldBe(new PixelRect(0, 12, 960, 720));

        // 1920 x 1080: min(1920 / 320 = 6, 1080 / 240 = 4) = 4.
        FrameLayout.Frame(1920, 1080, FrameScaling.Integer, PixelAspect.Dos43).ShouldBe(new PixelRect(320, 60, 1280, 960));
    }

    [Fact]
    public void Integer_with_square_pixels_uses_whole_multiples_of_320_by_200()
    {
        // 640 x 480: min(2, 2) = 2 -> 640 x 400.
        FrameLayout.Frame(640, 480, FrameScaling.Integer, PixelAspect.Square).ShouldBe(new PixelRect(0, 40, 640, 400));

        // 1000 x 800: min(3, 4) = 3 -> 960 x 600.
        FrameLayout.Frame(1000, 800, FrameScaling.Integer, PixelAspect.Square).ShouldBe(new PixelRect(20, 100, 960, 600));
    }

    [Fact]
    public void Integer_falls_back_to_fit_when_not_even_one_times_fits()
    {
        FrameLayout.Frame(300, 280, FrameScaling.Integer, PixelAspect.Dos43)
            .ShouldBe(FrameLayout.Frame(300, 280, FrameScaling.Fit, PixelAspect.Dos43));
    }

    [Theory]
    [InlineData(FrameScaling.Fit, PixelAspect.Dos43)]
    [InlineData(FrameScaling.Fit, PixelAspect.Square)]
    [InlineData(FrameScaling.Integer, PixelAspect.Dos43)]
    [InlineData(FrameScaling.Integer, PixelAspect.Square)]
    public void The_frame_never_leaves_the_window(FrameScaling scaling, PixelAspect aspect)
    {
        foreach ((int width, int height) in new[] { (336, 280), (640, 480), (960, 720), (1280, 960), (1920, 1080), (2560, 1440), (500, 2000) })
        {
            var frame = FrameLayout.Frame(width, height, scaling, aspect);
            frame.X.ShouldBeGreaterThanOrEqualTo(0);
            frame.Y.ShouldBeGreaterThanOrEqualTo(0);
            (frame.X + frame.Width).ShouldBeLessThanOrEqualTo(width);
            (frame.Y + frame.Height).ShouldBeLessThanOrEqualTo(height);
        }
    }
}

public sealed class FrameLayoutTests
{
    [Fact]
    public void Fills_the_default_window_as_the_winforms_host_did()
    {
        FrameLayout.Frame(640, 480).ShouldBe(new PixelRect(0, 0, 640, 480)); // The whole window: there is no strip (#182).
    }

    [Fact]
    public void Letterboxes_a_wide_window_and_pillarboxes_a_tall_one()
    {
        FrameLayout.Frame(1920, 1080).ShouldBe(new PixelRect(240, 0, 1440, 1080));
        FrameLayout.Frame(800, 1000).ShouldBe(new PixelRect(0, 200, 800, 600));
    }

    [Fact]
    public void Keeps_the_frame_four_by_three_at_the_minimum_size()
    {
        var frame = FrameLayout.Frame(FrameLayout.MinimumWidth, FrameLayout.MinimumHeight);
        (frame.Width, frame.Height).ShouldBe((336, 252));
        frame.Height.ShouldBeGreaterThanOrEqualTo(240);
    }

    [Fact]
    public void Survives_a_tiny_or_empty_window()
    {
        FrameLayout.Frame(10, 10).ShouldBe(new PixelRect(0, 1, 10, 7));
        FrameLayout.Frame(-1, -1).Width.ShouldBe(0);
    }
}

public sealed class FrameLayoutWithPanelTests
{
    [Fact]
    public void Fit_SharesTheWidthByTheUnitsAndCentresThePair()
    {
        // Act.
        var (frame, panel) = FrameLayout.WithPanel(1920, 1080, FrameScaling.Fit, PixelAspect.Dos43, 640, 256);

        // Assert.
        frame.ShouldBe(new PixelRect(0, 26, 1371, 1028));
        panel.ShouldBe(new PixelRect(1371, 26, 548, 1028));
    }

    [Fact]
    public void Integer_KeepsWholeScalesForBoth()
    {
        // Act.
        var (frame, panel) = FrameLayout.WithPanel(1920, 1080, FrameScaling.Integer, PixelAspect.Dos43, 640, 256);

        // Assert.
        frame.ShouldBe(new PixelRect(64, 60, 1280, 960));
        panel.ShouldBe(new PixelRect(1344, 60, 512, 960));
    }
}
