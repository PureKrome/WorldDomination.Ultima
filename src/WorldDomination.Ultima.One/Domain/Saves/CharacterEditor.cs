using System.Buffers.Binary;
using System.Globalization;

namespace WorldDomination.Ultima.One.Domain.Saves;

/// <summary>
/// The one function that edits a character (U1-18): checks a <see cref="CharacterEdit"/> against <see cref="CharacterFields"/> and writes the
/// new words into an 820-byte record. The launcher (a slot on disk) and the in-game overlay (the running session) both call it, so they write
/// the same bytes. Bytes outside the edited words are never touched: the name, the seed word (<c>0x32</c>), the object table and every
/// unknown byte stay as they are. Nothing here changes a game rule; it only stores values the EXEs themselves can store.
/// </summary>
public static class CharacterEditor
{
    /// <summary>Reads a field as the game does: a signed 16-bit little-endian word.</summary>
    /// <param name="record">Exactly 820 bytes.</param>
    /// <param name="field">The field.</param>
    /// <returns>The current value.</returns>
    public static int Read(ReadOnlySpan<byte> record, CharacterField field)
    {
        ArgumentNullException.ThrowIfNull(field);
        CheckSize(record.Length);
        return BinaryPrimitives.ReadInt16LittleEndian(record[field.Offset..]);
    }

    /// <summary>Checks an edit against the record without changing it.</summary>
    /// <param name="record">Exactly 820 bytes.</param>
    /// <param name="edit">The edit.</param>
    /// <returns>One sentence per problem; empty when the edit is legal.</returns>
    public static IReadOnlyList<string> Validate(ReadOnlySpan<byte> record, CharacterEdit edit)
    {
        ArgumentNullException.ThrowIfNull(edit);
        CheckSize(record.Length);
        var errors = new List<string>();
        var known = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var (id, value) in edit.Values)
        {
            if (CharacterFields.Find(id) is not { } field)
            {
                errors.Add($"'{id}' is not a field that can be edited.");
            }
            else if (value < field.Minimum || value > field.Maximum)
            {
                errors.Add(string.Create(CultureInfo.InvariantCulture, $"{field.Label} must be from {field.Minimum} to {field.Maximum}."));
            }
            else
            {
                known[field.Id] = value;
            }
        }

        if (errors.Count == 0)
        {
            CheckReadied(record, known, errors);
        }

        return errors;
    }

    /// <summary>Checks an edit and, when every value is legal, writes it into the record in place.</summary>
    /// <param name="record">Exactly 820 bytes; changed only when the result is <see cref="CharacterEditResult.Applied"/>.</param>
    /// <param name="edit">The edit.</param>
    /// <returns>Applied, or Rejected with the problems and the record untouched.</returns>
    public static CharacterEditResult Apply(Span<byte> record, CharacterEdit edit)
    {
        var errors = Validate(record, edit);
        if (errors.Count > 0)
        {
            return new CharacterEditResult.Rejected(errors);
        }

        foreach (var (id, value) in edit.Values)
        {
            var field = CharacterFields.Find(id)!; // Validate accepted every id.
            BinaryPrimitives.WriteInt16LittleEndian(record[field.Offset..], (short)value);
        }

        return new CharacterEditResult.Applied();
    }

    /// <summary>Applies an edit to a copy of a record.</summary>
    /// <param name="record">The record to start from; it is not changed.</param>
    /// <param name="edit">The edit.</param>
    /// <param name="edited">The edited copy when the result is Applied; otherwise null.</param>
    /// <returns>Applied, or Rejected with the problems.</returns>
    public static CharacterEditResult Apply(PlayerRecord record, CharacterEdit edit, out PlayerRecord? edited)
    {
        ArgumentNullException.ThrowIfNull(record);
        byte[] bytes = record.Bytes.ToArray();
        var result = Apply(bytes, edit);
        edited = result is CharacterEditResult.Applied ? new PlayerRecord(bytes) : null;
        return result;
    }

    // OUT 1000:ba63: a readied item must be owned (the count is not 0). Only checked for what the edit touches, so a record that already breaks the
    // rule is not refused for an unrelated change.
    private static void CheckReadied(ReadOnlySpan<byte> record, Dictionary<string, int> edited, List<string> errors)
    {
        foreach (var readied in CharacterFields.All.Where(field => field.IsReadied))
        {
            int index = edited.TryGetValue(readied.Id, out int chosen) ? chosen : Read(record, readied);
            if (index == 0 || (uint)index > (uint)readied.Maximum)
            {
                continue; // Index 0 (hands, skin, Prayer) is always available.
            }

            var owned = CharacterFields.All.First(field => field.Item == readied.Item && !field.IsReadied && field.ItemIndex == index);
            bool touched = edited.ContainsKey(readied.Id) || edited.ContainsKey(owned.Id);
            int count = edited.TryGetValue(owned.Id, out int newCount) ? newCount : Read(record, owned);
            if (touched && count == 0)
            {
                errors.Add($"{readied.Label} is {readied.ValueText(index)}, which is not owned.");
            }
        }
    }

    private static void CheckSize(int length)
    {
        if (length != PlayerRecord.Size)
        {
            throw new ArgumentException($"A player record must contain exactly {PlayerRecord.Size} bytes.", nameof(length));
        }
    }
}
