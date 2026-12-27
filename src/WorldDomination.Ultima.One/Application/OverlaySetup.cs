using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Options;
using WorldDomination.Ultima.One.Presentation;

namespace WorldDomination.Ultima.One.Application;

/// <summary>
/// What the in-game overlay and the start-up options need from disk: the options descriptor beside the exe (U1-14), the text of the
/// game's <c>settings.json</c> and the writer that saves each change. A missing or invalid descriptor is kept as a result, not
/// thrown, so the overlay can say why it has no options and the game still starts.
/// </summary>
/// <param name="Descriptor">The parsed descriptor, or the reason it could not be used.</param>
/// <param name="SettingsText">The settings file text, or null when there is none or it cannot be read.</param>
/// <param name="CommandLine">Option values given on the command line for this run, or null.</param>
/// <param name="Writer">Saves option changes through <see cref="SettingsWriter"/>.</param>
internal sealed record OverlaySetup(
    DescriptorResult Descriptor,
    string? SettingsText,
    IReadOnlyDictionary<string, OptionValue>? CommandLine,
    SettingsWriter Writer)
{
    /// <summary>The option id of the video adapter.</summary>
    internal const string VideoId = "video";

    /// <summary>Reads the descriptor and the settings file.</summary>
    /// <param name="descriptorFolder">The folder the descriptor sits in (beside the exe).</param>
    /// <param name="settingsPath">The path of <c>settings.json</c>, or null when the OS has no per-user folder.</param>
    /// <param name="commandLine">Option values for this run only, or null.</param>
    /// <returns>The setup.</returns>
    internal static OverlaySetup Load(string descriptorFolder, string? settingsPath, IReadOnlyDictionary<string, OptionValue>? commandLine)
    {
        var disk = new DiskSettingsFileSystem();
        return new OverlaySetup(ReadDescriptor(disk, Path.Combine(descriptorFolder, OptionsDescriptor.UltimaOneFileName)), ReadText(disk, settingsPath), commandLine, new SettingsWriter(settingsPath, disk));
    }

    /// <summary>The video adapter the options give for this run (command line, then the file, then the default), or null without a usable descriptor.</summary>
    internal VideoAdapter? Video() =>
        Descriptor is DescriptorResult.Valid valid && valid.Descriptor.Find(VideoId) is not null
            && EffectiveSettings.Resolve(valid.Descriptor, SettingsText, CommandLine).GetText(VideoId) is { } name
            ? name switch
            {
                "cga" => VideoAdapter.Cga,
                "tandy" => VideoAdapter.Tandy,
                "ega" => VideoAdapter.Ega,
                _ => null
            }
            : null;

    /// <summary>The display and audio options for this run (command line, then the file, then the descriptor defaults); the defaults without a usable descriptor.</summary>
    internal DisplayAudioOptions DisplayAudio() =>
        DisplayAudioOptions.From(Descriptor is DescriptorResult.Valid valid ? EffectiveSettings.Resolve(valid.Descriptor, SettingsText, CommandLine) : null);

    private static DescriptorResult ReadDescriptor(DiskSettingsFileSystem disk, string path)
    {
        try
        {
            // A descriptor the player left beside the exe wins; otherwise the copy embedded in the exe is used.
            return (disk.ReadAllText(path) ?? EmbeddedDescriptor()) is { } text
                ? OptionsDescriptor.Parse(text)
                : new DescriptorResult.Invalid([$"{OptionsDescriptor.UltimaOneFileName} was not found beside the game."]);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new DescriptorResult.Invalid([$"{OptionsDescriptor.UltimaOneFileName} could not be read: {ex.Message}"]);
        }
    }

    private static string? EmbeddedDescriptor()
    {
        using var stream = typeof(OverlaySetup).Assembly.GetManifestResourceStream(OptionsDescriptor.UltimaOneFileName);
        if (stream is null)
        {
            return null;
        }

        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    private static string? ReadText(DiskSettingsFileSystem disk, string? path)
    {
        try
        {
            return path is null ? null : disk.ReadAllText(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
