using System.Globalization;

namespace WorldDomination.Ultima.One.Domain.Options;

/// <summary>The rules an options descriptor must meet before a menu or the game relies on it.</summary>
internal static class OptionsDescriptorValidator
{
    /// <summary>Every broken rule as one sentence; empty when the descriptor is usable.</summary>
    public static IReadOnlyList<string> Validate(OptionsDescriptor descriptor)
    {
        var errors = new List<string>();
        if (descriptor.SchemaVersion != OptionsDescriptor.CurrentSchemaVersion)
        {
            errors.Add(string.Create(
                CultureInfo.InvariantCulture,
                $"schemaVersion must be {OptionsDescriptor.CurrentSchemaVersion}, not {descriptor.SchemaVersion}."));
        }

        if (string.IsNullOrWhiteSpace(descriptor.Game))
        {
            errors.Add("game must not be blank.");
        }

        // JSON can hold null where the types promise a value, so check before relying on them.
        if ((object?)descriptor.Options is null)
        {
            errors.Add("options must be a list.");
            return errors;
        }

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var option in descriptor.Options)
        {
            if ((object?)option is null)
            {
                errors.Add("options must not contain null.");
                continue;
            }

            if (string.IsNullOrWhiteSpace(option.Id))
            {
                errors.Add("Every option needs an id.");
                continue;
            }

            if (!seen.Add(option.Id))
            {
                errors.Add($"Option id '{option.Id}' is used more than once.");
            }

            ValidateOption(option, errors);
        }

        return errors;
    }

    private static void ValidateOption(OptionDescriptor option, List<string> errors)
    {
        if (string.IsNullOrWhiteSpace(option.Label))
        {
            errors.Add($"Option '{option.Id}' needs a label.");
        }

        if (option.Scope is not { } scope)
        {
            errors.Add($"Option '{option.Id}' needs a scope.");
        }
        else if (!Enum.IsDefined(scope))
        {
            errors.Add($"Option '{option.Id}' has an unknown scope.");
        }

        switch (option.Kind)
        {
            case OptionKind.Choice:
                ValidateChoices(option, errors);
                break;
            case OptionKind.Int:
                ValidateRange(option, errors);
                break;
            case OptionKind.Bool:
            case OptionKind.Folder:
                break;
            case null:
                errors.Add($"Option '{option.Id}' needs a kind.");
                return;
            default:
                errors.Add($"Option '{option.Id}' has an unknown kind.");
                return;
        }

        ValidateDefault(option, errors);
    }

    private static void ValidateChoices(OptionDescriptor option, List<string> errors)
    {
        if (option.Choices is not { Count: > 0 } choices)
        {
            errors.Add($"Choice option '{option.Id}' needs at least one choice.");
            return;
        }

        var values = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var choice in choices)
        {
            if ((object?)choice is null)
            {
                errors.Add($"Choice option '{option.Id}' must not contain a null choice.");
            }
            else if (string.IsNullOrWhiteSpace(choice.Value)|| string.IsNullOrWhiteSpace(choice.Label))
            {
                errors.Add($"Every choice of option '{option.Id}' needs a value and a label.");
            }
            else if (!values.Add(choice.Value))
            {
                errors.Add($"Choice '{choice.Value}' of option '{option.Id}' is used more than once.");
            }
        }
    }

    private static void ValidateRange(OptionDescriptor option, List<string> errors)
    {
        if (option.Min is not { } min || option.Max is not { } max)
        {
            errors.Add($"Int option '{option.Id}' needs both min and max.");
        }
        else if (min > max)
        {
            errors.Add($"Int option '{option.Id}' has a min above its max.");
        }
    }

    // A folder may have no default (the game resolves it); every other kind must have a legal one.
    private static void ValidateDefault(OptionDescriptor option, List<string> errors)
    {
        if (option.Default is null)
        {
            if (option.Kind != OptionKind.Folder)
            {
                errors.Add($"Option '{option.Id}' needs a faithful default.");
            }

            return;
        }

        if (!option.TryNormalize(option.Default, out var normalized) || normalized != option.Default)
        {
            errors.Add($"The default of option '{option.Id}' is not a legal value for it.");
        }
    }
}
