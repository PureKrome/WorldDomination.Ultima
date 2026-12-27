using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using WorldDomination.Ultima.Launcher.Domain;
using ShapePath = Avalonia.Controls.Shapes.Path;

namespace WorldDomination.Ultima.Launcher.Application;

/// <summary>
/// The banner above the game list. Each game with art (Media/{id}/library_hero.jpg and an optional logo.png, embedded)
/// gets a slide; with more than one, they cross-fade in turn every <see cref="BannerRotation.Interval"/>.
/// </summary>
internal sealed class GameBanner : Panel
{
    private static readonly TimeSpan Fade = TimeSpan.FromMilliseconds(800);
    private readonly Dictionary<string, Control> _slides = [];
    private readonly BannerRotation _rotation;
    private readonly DispatcherTimer? _timer;

    private GameBanner(IReadOnlyList<(string Id, Control Slide)> slides)
    {
        Height = 230;
        ClipToBounds = true;
        foreach (var (id, slide) in slides)
        {
            slide.Opacity = 0;
            slide.Transitions = [new DoubleTransition { Property = OpacityProperty, Duration = Fade }];
            _slides[id] = slide;
            Children.Add(slide);
        }

        _rotation = new BannerRotation([.. slides.Select(s => s.Id)]);
        Show(_rotation.Current);
        if (_rotation.Rotates)
        {
            _timer = new DispatcherTimer { Interval = BannerRotation.Interval };
            _timer.Tick += (_, _) => Show(_rotation.Tick());
            Children.Add(PauseButton());
            AttachedToVisualTree += (_, _) => _timer.Start();
            DetachedFromVisualTree += (_, _) => _timer.Stop();
        }
    }

    /// <summary>Builds the banner from the catalog, or returns null when no game has art.</summary>
    internal static GameBanner? Create()
    {
        var slides = new List<(string, Control)>();
        foreach (var entry in GameCatalog.Games)
        {
            if (LoadBitmap($"Banner.{entry.Id}.hero") is { } hero)
            {
                slides.Add((entry.Id, Slide(entry.Title, hero, LoadBitmap($"Banner.{entry.Id}.logo"))));
            }
        }

        return slides.Count == 0 ? null : new GameBanner(slides);
    }

    // A small round button over the banner's top right corner: pause bars while it rotates, a play triangle while it is paused (drawn, so no font is needed).
    private Button PauseButton()
    {
        var button = new Button
        {
            Content = Symbol(false),
            Width = 32,
            Height = 32,
            Padding = new Thickness(0),
            CornerRadius = new CornerRadius(16),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, 10, 10, 0),
            Background = new SolidColorBrush(Colors.Black, 0.55),
            Foreground = Brushes.White
        };
        ToolTip.SetTip(button, "Pause the banner rotation");
        button.Click += (_, _) =>
        {
            bool paused = _rotation.TogglePause();
            button.Content = Symbol(paused);
            ToolTip.SetTip(button, paused ? "Resume the banner rotation" : "Pause the banner rotation");
        };
        return button;
    }

    // Two bars (pause) or a triangle (play), 12 high, in the button's white foreground.
    private static ShapePath Symbol(bool play) => new()
    {
        Data = Geometry.Parse(play ? "M1,0 L12,6 L1,12 Z" : "M0,0 H4 V12 H0 Z M7,0 H11 V12 H7 Z"),
        Fill = Brushes.White,
        Width = 12,
        Height = 12,
        Stretch = Stretch.Fill,
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center
    };

    private void Show(string? id)
    {
        foreach (var (slideId, slide) in _slides)
        {
            slide.Opacity = slideId == id ? 1 : 0;
        }
    }

    // The hero fills the banner; the logo sits over its left side, where the hero art is plain.
    private static Panel Slide(string title, Bitmap hero, Bitmap? logo)
    {
        var slide = new Panel();
        slide.Children.Add(new Image { Source = hero, Stretch = Stretch.UniformToFill });
        if (logo is not null)
        {
            slide.Children.Add(new Image
            {
                Source = logo,
                Stretch = Stretch.Uniform,
                Width = 300,
                Margin = new Thickness(24, 0),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center
            });
        }

        ToolTip.SetTip(slide, title);
        return slide;
    }

    private static Bitmap? LoadBitmap(string resourceName)
    {
        using var stream = typeof(GameBanner).Assembly.GetManifestResourceStream(resourceName);
        return stream is null ? null : new Bitmap(stream);
    }
}
