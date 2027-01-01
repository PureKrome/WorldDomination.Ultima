using WorldDomination.Ultima.One.Domain.Options;

namespace WorldDomination.Ultima.Launcher.Domain.Options;

/// <summary>
/// A game's options menu (U1-10, U1-14): the options come from the game's descriptor (read-only, beside the port program) and every change is written
/// at once to the game's <c>settings.json</c> through <see cref="SettingsWriter"/>. Choosing the descriptor's default removes the value from the file
/// (a missing value means the default). When the descriptor cannot be used, <see cref="DisabledReason"/> says why and there are no options.
/// </summary>
public sealed class OptionsMenu
{
    private readonly SettingsFile? _file;
    private readonly OptionsDescriptor? _descriptor;
    private readonly object _setLock = new();
    private readonly Dictionary<string, OptionValue?> _values = new(StringComparer.OrdinalIgnoreCase);

    private OptionsMenu(string disabledReason)
    {
        DisabledReason = disabledReason;
    }

    private OptionsMenu(SettingsFile file, OptionsDescriptor descriptor)
    {
        _file = file;
        _descriptor = descriptor;
        var effective = EffectiveSettings.Resolve(descriptor, file.ReadText(), null);
        foreach (var option in descriptor.Options)
        {
            _values[option.Id] = effective[option.Id].Value;
        }
    }

    /// <summary>Why there are no options (the descriptor is missing or invalid), or null when the menu works.</summary>
    public string? DisabledReason { get; }

    /// <summary>The options in menu order; empty when the menu is disabled.</summary>
    public IReadOnlyList<OptionDescriptor> Options => _descriptor?.Options ?? [];

    /// <summary>The descriptor file that sits beside a port program.</summary>
    public static string DescriptorPathFor(string portProgramPath) =>
        Path.Combine(Path.GetDirectoryName(portProgramPath) ?? string.Empty, OptionsDescriptor.UltimaOneFileName);

    /// <summary>The menu for a descriptor the launcher itself holds (Ultima II, #285): the current values are read from <paramref name="file"/>.</summary>
    public static OptionsMenu ForDescriptor(OptionsDescriptor descriptor, SettingsFile file) => new(file, descriptor);

    /// <summary>
    /// Reads the descriptor and the current values. A descriptor file at <paramref name="descriptorPath"/> wins; without one the
    /// <paramref name="embeddedDescriptor"/> text (the copy built into the launcher) is used. Never throws; a problem becomes <see cref="DisabledReason"/>.
    /// </summary>
    public static OptionsMenu Load(string descriptorPath, SettingsFile file, string? embeddedDescriptor = null)
    {
        string text;
        try
        {
            if (File.Exists(descriptorPath))
            {
                text = File.ReadAllText(descriptorPath);
            }
            else if (embeddedDescriptor is not null)
            {
                text = embeddedDescriptor;
            }
            else
            {
                return new OptionsMenu($"Options are not available: {OptionsDescriptor.UltimaOneFileName} was not found beside the port program.");
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new OptionsMenu($"Options are not available: {OptionsDescriptor.UltimaOneFileName} could not be read ({ex.Message}).");
        }

        return OptionsDescriptor.Parse(text) switch
        {
            DescriptorResult.Valid valid => new OptionsMenu(file, valid.Descriptor),
            DescriptorResult.Invalid invalid => new OptionsMenu($"Options are not available: {OptionsDescriptor.UltimaOneFileName} is not valid. {invalid.Errors[0]}"),
            _ => new OptionsMenu("Options are not available.")
        };
    }

    /// <summary>The option's current value, or null for an unset folder option.</summary>
    public OptionValue? ValueOf(string id)
    {
        lock (_setLock)
        {
            return _values[id];
        }
    }

    /// <summary>
    /// Changes an option and writes it at once. A value equal to the default (or null) removes the property from the file. On failure nothing is
    /// changed here or on disk.
    /// </summary>
    public SaveResult Set(string id, OptionValue? value)
    {
        lock (_setLock)
        {
            return SetCore(id, value);
        }
    }

    private SaveResult SetCore(string id, OptionValue? value)
    {
        if (_descriptor is null || _file is null)
        {
            return new SaveResult.Failed(DisabledReason ?? "Options are not available.");
        }

        var option = _descriptor.Find(id);
        if (option is null)
        {
            return new SaveResult.Failed($"'{id}' is not an option of this game.");
        }

        OptionValue? canonical = null;
        if (value is not null && !option.TryNormalize(value, out canonical))
        {
            return new SaveResult.Failed($"That value is not legal for '{option.Label}'.");
        }

        bool isDefault = canonical is null || Equals(canonical, option.Default);
        var result = _file.SaveOptions(_descriptor, new Dictionary<string, OptionValue?> { [option.Id] = isDefault ? null : canonical });
        if (result is SaveResult.Saved)
        {
            _values[option.Id] = isDefault ? option.Default : canonical;
        }

        return result;
    }
}
