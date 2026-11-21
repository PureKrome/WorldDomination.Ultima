using System.Buffers.Binary;
using System.Text;
using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.One.Application;

internal sealed class GenText
{
    // Steam GEN.EXE's initialized data segment; see docs/exe/GEN.EXE.md.
    private const int HeaderSize = 0x200;
    private const int DataOffset = HeaderSize + 0x4260;
    private readonly string _separator;
    private readonly string _selectionHeading;
    private readonly ScreenText[] _menu;
    private readonly ScreenText[] _empty;
    private readonly ScreenText[] _selection;
    private readonly ScreenText[] _loading;
    private readonly byte _normal;

    public GenText(ReadOnlySpan<byte> executable, VideoAdapter adapter)
    {
        if (executable.Length <= DataOffset || !executable.StartsWith("MZ"u8) ||
            BinaryPrimitives.ReadUInt16LittleEndian(executable[8..]) * 16 != HeaderSize)
        {
            throw new InvalidDataException("Unrecognized GEN.EXE MZ or data segment layout.");
        }

        var data = executable[DataOffset..];
        _normal = adapter == VideoAdapter.Cga ? (byte)3 : (byte)15;
        byte accent = adapter == VideoAdapter.Cga ? _normal : (byte)11;
        _separator = ReadString(data, 0x48f, 2);
        _selectionHeading = ReadString(data, 0x59b, 22);
        _menu =
        [
            new(12, 6, ReadString(data, 0x1b2, 28), _normal),
            new(14, 9, ReadString(data, 0x1c3, 26), _normal),
            new(14, 10, ReadString(data, 0x1d0, 26), _normal),
            new(13, 11, ReadString(data, 0x1dd, 27), _normal),
            new(8, 14, ReadString(data, 0x1ec, 32), accent),
            new(8, 15, ReadString(data, 0x206, 32), accent),
            new(13, 18, ReadString(data, 0x220, 27) + "_", accent)
        ];
        _empty =
        [
            new(4, 10, ReadString(data, 0x5b1, 36), _normal),
            new(4, 11, ReadString(data, 0x5d2, 36), _normal),
            new(4, 12, ReadString(data, 0x5f4, 36), _normal),
            new(4, 13, ReadString(data, 0x616, 36), _normal)
        ];
        _selection =
        [
            new(4, 14, ReadString(data, 0x634, 36), accent),
            new(4, 15, ReadString(data, 0x656, 36), accent),
            new(4, 16, ReadString(data, 0x678, 36), accent)
        ];
        _loading =
        [
            new(11, 8, ReadString(data, 0x579, 29), _normal),
            new(13, 10, ReadString(data, 0x58c, 27), _normal)
        ];
    }

    public IEnumerable<ScreenText> Lines(GenSession session)
    {
        switch (session.Screen)
        {
            case GenScreen.MainMenu:
                return _menu;
            case GenScreen.CharacterSelection when !session.HasCharacters && !session.HasSlotProblems:
                return [new(10, 0, _selectionHeading, _normal), .. _empty];
            case GenScreen.CharacterSelection:
                var lines = new List<ScreenText> { new(10, 0, _selectionHeading, _normal) };
                for (int i = 0; i < session.Slots.Length; i++)
                {
                    var slot = session.Slots[i];
                    lines.Add(new(15, 6 + i, $"{(char)('1' + i)}{_separator}{slot.Name ?? slot.Problem}", _normal));
                }
                if (session.HasCharacters)
                {
                    lines.AddRange(_selection);
                }
                else
                {
                    lines.Add(new(4, 14, "No usable saves. Press ESCAPE.", _normal));
                }

                return lines;
            case GenScreen.CreationUnavailable:
                return [new(4, 9, "Character creation not yet ported.", _normal),
                        new(4, 11, "Press ESCAPE to return.", _normal)];
            case GenScreen.OutPlaceholder when session.Handoff is { } handoff:
                return [.. _loading, new(4, 14, "OUT.EXE not yet ported.", _normal),
                        new(4, 16, $"{handoff.Adapter} / player slot {(char)('0' + handoff.Slot)}", _normal)];
            default:
                throw new InvalidOperationException("Unrecognized GEN screen.");
        }
    }

    private static string ReadString(ReadOnlySpan<byte> data, int offset, int maxLength)
    {
        if (offset < data.Length)
        {
            var bytes = data[offset..];
            int length = bytes[..Math.Min(bytes.Length, maxLength + 1)].IndexOf((byte)0);
            if (length > 0 && !bytes[..length].ContainsAnyExceptInRange((byte)32, (byte)126))
            {
                return Encoding.ASCII.GetString(bytes[..length]);
            }
        }
        throw new InvalidDataException($"Unrecognized GEN.EXE text at DS:{offset:x4}.");
    }
}
