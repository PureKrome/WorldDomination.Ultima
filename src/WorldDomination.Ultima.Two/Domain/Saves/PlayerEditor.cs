using System.Globalization;
using System.Text;

namespace WorldDomination.Ultima.Two.Domain.Saves;

/// <summary>
/// Reads and changes the fields of <see cref="PlayerFields"/> in a <c>PLAYER</c> record. A change is checked first and applied whole or not at all, and only
/// the bytes of the changed fields are written, so every other byte of the record (including the ones no code references) stays as it was.
/// </summary>
public static class PlayerEditor
{
    private const byte FirstPrintable = 0x20;
    private const byte LastPrintable = 0x7e;
    private const int LowNibbleMask = 0x0f;
    private const int NibbleBits = 4;
    private const int Decimal = 10;
    private const int StrengthOffset = 0x15;
    private const int AgilityOffset = 0x16;

    /// <summary>Reads a field's current value. An invalid BCD digit counts as 9, so reading never fails.</summary>
    /// <param name="record">The record, at least <see cref="PlayerRecord.RecordSize"/> bytes.</param>
    /// <param name="field">The field.</param>
    /// <returns>The value, in decimal.</returns>
    public static int Read(ReadOnlySpan<byte> record, PlayerField field)
    {
        ArgumentNullException.ThrowIfNull(field);
        switch (field.Kind)
        {
            case PlayerFieldKind.Byte:
                return record[field.Offset];
            case PlayerFieldKind.SexLetter:
                return record[field.Offset] == (byte)'F' ? 1 : 0;
            default:
                int value = 0;
                for (int i = 0; i < field.Bytes; i++)
                {
                    byte b = record[field.Offset + i];
                    value = (value * 100) + (Math.Min(b >> NibbleBits, 9) * Decimal) + Math.Min(b & LowNibbleMask, 9);
                }

                return value;
        }
    }

    /// <summary>Reads the name: ASCII up to the first NUL, at most <see cref="PlayerRecord.NameLength"/> characters.</summary>
    /// <param name="record">The record.</param>
    /// <returns>The name.</returns>
    public static string ReadName(ReadOnlySpan<byte> record)
    {
        int length = record[..PlayerRecord.NameLength].IndexOf((byte)0);
        return Encoding.ASCII.GetString(record[..(length < 0 ? PlayerRecord.NameLength : length)]);
    }

    /// <summary>Checks an edit against the record and, when every value is legal, returns the edited record.</summary>
    /// <param name="record">The record to edit; it is not changed.</param>
    /// <param name="edit">The new values.</param>
    /// <returns>Applied with the new record, or Rejected with one sentence per problem.</returns>
    public static PlayerEditResult Apply(ReadOnlySpan<byte> record, PlayerEdit edit)
    {
        ArgumentNullException.ThrowIfNull(edit);
        if (record.Length < PlayerRecord.RecordSize)
        {
            return new PlayerEditResult.Failed("The character record is too short.");
        }

        byte[] result = record[..PlayerRecord.RecordSize].ToArray();
        var errors = new List<string>();
        var changed = new List<PlayerField>();
        foreach (var (id, value) in edit.Values)
        {
            var field = PlayerFields.Find(id);
            if (field is null)
            {
                errors.Add($"'{id}' is not a field that can be edited.");
            }
            else if (value < field.Minimum || value > field.Maximum)
            {
                errors.Add($"{field.Label} must be from {field.Minimum} to {field.Maximum}.");
            }
            else
            {
                Write(result, field, value);
                changed.Add(field);
            }
        }

        if (edit.Name is { } name)
        {
            string? problem = WriteName(result, name);
            if (problem is not null)
            {
                errors.Add(problem);
            }
        }

        errors.AddRange(CheckReadied(result, changed));
        return errors.Count > 0 ? new PlayerEditResult.Rejected(errors) : new PlayerEditResult.Applied(result);
    }

    // A non-zero readied weapon or armour must be one the character owns, and its number times 8 must be below the raw agility (weapon) or strength (armour) byte:
    // R and W refuse otherwise (3ea8-3ee1, 4463-4491). Checked when the readied field, its owned count or that attribute changed. A spell has no such rule.
    private static IEnumerable<string> CheckReadied(byte[] result, List<PlayerField> changed)
    {
        foreach (var readied in PlayerFields.All.Where(field => field.OwnedOffset >= 0))
        {
            int index = Read(result, readied);
            if (index == 0 || index > readied.Maximum)
            {
                continue;
            }

            int ownedOffset = readied.OwnedOffset + index;
            bool isWeapon = readied.Readied == PlayerItemKind.Weapon;
            int attributeOffset = isWeapon ? AgilityOffset : StrengthOffset;
            bool touched = changed.Any(field => field.Offset == readied.Offset || field.Offset == ownedOffset || field.Offset == attributeOffset);
            if (!touched)
            {
                continue;
            }

            if (result[ownedOffset] == 0)
            {
                yield return $"{readied.Label} is {readied.ValueText(index)}, which the character does not own.";
            }
            else if (((index * 8) & byte.MaxValue) >= result[attributeOffset])
            {
                string attribute = isWeapon ? "Agility" : "Strength";
                yield return $"{readied.Label} is {readied.ValueText(index)}, which needs more {attribute} than the character has "
                    + $"(the game compares the number times 8 with the {attribute} byte: {index * 8} against {result[attributeOffset]:X2} read as a plain byte).";
            }
        }
    }

    private static void Write(byte[] record, PlayerField field, int value)
    {
        switch (field.Kind)
        {
            case PlayerFieldKind.Byte:
                record[field.Offset] = (byte)value;
                break;
            case PlayerFieldKind.SexLetter:
                record[field.Offset] = (byte)(value == 1 ? 'F' : 'M');
                break;
            default:
                int rest = value;
                for (int i = field.Bytes - 1; i >= 0; i--)
                {
                    int pair = rest % 100;
                    record[field.Offset + i] = (byte)(((pair / Decimal) << NibbleBits) | (pair % Decimal));
                    rest /= 100;
                }

                break;
        }
    }

    // The name field is 12 characters, then NUL; the 4 bytes at 0x0c to 0x0f are never touched. The game upper-cases the letters it reads, so the port does too.
    private static string? WriteName(byte[] record, string name)
    {
        string upper = name.ToUpperInvariant();
        if (upper.Length == 0 || upper[0] == ' ')
        {
            return "The name must start with a letter, digit or sign (the game ends a name at its first empty byte).";
        }

        if (upper.Length > PlayerRecord.NameLength)
        {
            return string.Create(CultureInfo.InvariantCulture, $"The name can have at most {PlayerRecord.NameLength} characters.");
        }

        if (upper.Any(c => c < FirstPrintable || c > LastPrintable))
        {
            return "The name can only have printable ASCII characters.";
        }

        Array.Clear(record, PlayerFields.NameOffset, PlayerRecord.NameLength);
        Encoding.ASCII.GetBytes(upper).CopyTo(record, PlayerFields.NameOffset);
        return null;
    }
}
