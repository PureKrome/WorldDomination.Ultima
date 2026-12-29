using System.Text;

namespace WorldDomination.Ultima.Two.Domain.Saves;

/// <summary>
/// The Ultima II <c>PLAYER</c> record: the first 0x100 bytes of the save file, the only part the game reads (<c>CX=0x100</c>) and writes. The file on
/// disk is 0x180 bytes; the 0x80-byte tail (<c>0x1a</c> at 0x100, then zeros) is never read or changed, so write-back leaves it alone. The whole record
/// round-trips unchanged, including the bytes no code references. Evidence: docs/ultima2/exe/ULTIMAII-state.md, "Record layout" and docs/ultima2/formats.md.
/// </summary>
public sealed class PlayerRecord
{
    /// <summary>The bytes the game reads and writes (<c>079f</c>, <c>5444</c> read; <c>2356</c>, <c>247d</c>, <c>38a2</c>, <c>59ff</c> write).</summary>
    public const int RecordSize = 0x100;

    /// <summary>The size of the file on disk: the record plus the untouched tail.</summary>
    public const int FileSize = 0x180;

    /// <summary>The longest name: 12 characters, then NUL (file offsets 0x00-0x0b; the input loop ends at <c>DI=0xc</c>).</summary>
    public const int NameLength = 12;

    private readonly byte[] _bytes;

    private PlayerRecord(byte[] bytes) => _bytes = bytes;

    /// <summary>A record of zeros: no character (the first byte is 0, <c>NO CHARACTER ON DISK</c>).</summary>
    public static PlayerRecord Empty => new(new byte[RecordSize]);

    /// <summary>True when the first name byte is not 0 (<c>07aa</c>, <c>544f</c>: 0 means no character).</summary>
    public bool HasCharacter => _bytes[0] != 0;

    /// <summary>The name: ASCII up to the first NUL, at most <see cref="NameLength"/> characters.</summary>
    public string Name
    {
        get
        {
            int length = Array.IndexOf(_bytes, (byte)0, 0, NameLength);
            return Encoding.ASCII.GetString(_bytes, 0, length < 0 ? NameLength : length);
        }
    }

    /// <summary>Reads the record from the start of a file's bytes; false when fewer than <see cref="RecordSize"/> bytes are given. Extra bytes are ignored.</summary>
    public static bool TryRead(ReadOnlySpan<byte> file, out PlayerRecord? record)
    {
        record = file.Length < RecordSize ? null : new PlayerRecord(file[..RecordSize].ToArray());
        return record is not null;
    }

    /// <summary>The record bytes (a copy).</summary>
    public byte[] ToBytes() => (byte[])_bytes.Clone();

    /// <summary>
    /// The file bytes after saving this record: the first <see cref="RecordSize"/> bytes replaced and everything after them (the tail) kept.
    /// A file shorter than the record is extended to it, as DOS does for a write of 0x100 bytes at record 0.
    /// </summary>
    public byte[] WriteInto(ReadOnlySpan<byte> existingFile)
    {
        var result = new byte[Math.Max(existingFile.Length, RecordSize)];
        existingFile.CopyTo(result);
        _bytes.CopyTo(result, 0);
        return result;
    }
}
