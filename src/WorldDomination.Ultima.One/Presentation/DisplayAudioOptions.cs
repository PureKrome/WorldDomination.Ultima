using WorldDomination.Ultima.One.Domain.Options;
using WorldDomination.Ultima.Shared.Presentation;

namespace WorldDomination.Ultima.One.Presentation;

/// <summary>
/// The display and audio options (enhancement 3 stage 1 and 7, U1-12): window size, full screen, scaling, pixel aspect, volume and mute. The
/// defaults are what the M2 host did: a 640 x 480 window, windowed, fit, 4:3, full volume, not muted. The host reads it at start from the
/// effective settings and keeps it current through the overlay's appliers; <c>cmd_noise</c> (U1-13) is separate and untouched by mute.
/// </summary>
public sealed class DisplayAudioOptions
{
    /// <summary>The window size option id; its values are <c>2x</c>, <c>3x</c> and <c>4x</c> times 320 x 240.</summary>
    public const string WindowSizeId = "windowSize";

    /// <summary>The full screen option id.</summary>
    public const string FullscreenId = "fullscreen";

    /// <summary>The scaling option id (<c>fit</c> or <c>integer</c>).</summary>
    public const string ScalingId = "scaling";

    /// <summary>The pixel aspect option id (<c>4:3</c> or <c>square</c>).</summary>
    public const string AspectId = "aspect";

    /// <summary>The volume option id (0 to 100).</summary>
    public const string VolumeId = "volume";

    /// <summary>The mute option id.</summary>
    public const string MuteId = "mute";

    /// <summary>The ids this class handles, for registering appliers.</summary>
    public static IReadOnlyList<string> Ids { get; } = [WindowSizeId, FullscreenId, ScalingId, AspectId, VolumeId, MuteId];

    /// <summary>The window size as a multiple of 320 x 240 (2 is the 640 x 480 start).</summary>
    public int WindowScale { get; private set; } = 2;

    /// <summary>Whether the game fills the screen.</summary>
    public bool Fullscreen { get; private set; }

    /// <summary>How the frame is sized in the window.</summary>
    public FrameScaling Scaling { get; private set; } = FrameScaling.Fit;

    /// <summary>The shape of a source pixel.</summary>
    public PixelAspect Aspect { get; private set; } = PixelAspect.Dos43;

    /// <summary>The volume, 0 to 100.</summary>
    public int Volume { get; private set; } = 100;

    /// <summary>Whether all sound is silenced.</summary>
    public bool Mute { get; private set; }

    /// <summary>The window width the size option asks for, in pixels.</summary>
    public int WindowWidth => 320 * WindowScale;

    /// <summary>The window height the size option asks for, in pixels.</summary>
    public int WindowHeight => 240 * WindowScale;

    /// <summary>The frame rectangle for a window of this client size under the current scaling and aspect.</summary>
    /// <param name="clientWidth">The client width.</param>
    /// <param name="clientHeight">The client height.</param>
    /// <returns>The frame destination.</returns>
    public PixelRect Frame(int clientWidth, int clientHeight) => FrameLayout.Frame(clientWidth, clientHeight, Scaling, Aspect);

    /// <summary>The frame and side panel rectangles for a window of this client size under the current scaling and aspect.</summary>
    /// <param name="clientWidth">The client width.</param>
    /// <param name="clientHeight">The client height.</param>
    /// <returns>The frame and panel destinations.</returns>
    public (PixelRect Frame, PixelRect Panel) FrameWithPanel(int clientWidth, int clientHeight) =>
        SidePanelLayout.WithPanel(clientWidth, clientHeight, Scaling, Aspect);

    /// <summary>Reads every option from the resolved settings. An option missing from the descriptor keeps its default.</summary>
    /// <param name="settings">The settings for this run, or null when there is no usable descriptor.</param>
    /// <returns>The options.</returns>
    public static DisplayAudioOptions From(EffectiveSettings? settings)
    {
        var options = new DisplayAudioOptions();
        if (settings is null)
        {
            return options;
        }

        foreach (string id in Ids)
        {
            try
            {
                _ = options.Set(id, settings[id].Value);
            }
            catch (KeyNotFoundException)
            {
                // The descriptor does not list this option: the default stands.
            }
        }

        return options;
    }

    /// <summary>Sets one option from a saved value.</summary>
    /// <param name="id">The option id.</param>
    /// <param name="value">The new value; null or a value of the wrong shape or range gives the default.</param>
    /// <returns>False when the id is not one of this class's options.</returns>
    public bool Set(string id, OptionValue? value)
    {
        switch (id)
        {
            case WindowSizeId:
                WindowScale = value is OptionValue.Text { Value: var size } && size.Length == 2 && size[1] == 'x' && size[0] is >= '2' and <= '4' ? size[0] - '0' : 2;
                return true;
            case FullscreenId:
                Fullscreen = value is OptionValue.Bool { Value: true };
                return true;
            case ScalingId:
                Scaling = value is OptionValue.Text { Value: "integer" } ? FrameScaling.Integer : FrameScaling.Fit;
                return true;
            case AspectId:
                Aspect = value is OptionValue.Text { Value: "square" } ? PixelAspect.Square : PixelAspect.Dos43;
                return true;
            case VolumeId:
                Volume = value is OptionValue.Int { Value: var level } ? Math.Clamp(level, 0, 100) : 100;
                return true;
            case MuteId:
                Mute = value is OptionValue.Bool { Value: true };
                return true;
            default:
                return false;
        }
    }

    /// <summary>Scales PCM samples in place by the volume; mute gives zeros. Full volume leaves them unchanged.</summary>
    /// <param name="samples">16-bit samples.</param>
    public void ApplyGain(Span<short> samples)
    {
        if (Mute || Volume == 0)
        {
            samples.Clear();
        }
        else if (Volume < 100)
        {
            for (int i = 0; i < samples.Length; i++)
            {
                samples[i] = (short)(samples[i] * Volume / 100);
            }
        }
    }
}
