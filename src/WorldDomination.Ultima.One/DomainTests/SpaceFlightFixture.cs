using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Space;

namespace WorldDomination.Ultima.One.DomainTests;

internal static class SpaceFlightFixture
{
    internal static SpaceAssets Assets(
        VideoAdapter adapter,
        bool berthInFlightPath = false,
        bool emptyFirstHitInterval = false,
        SpaceHitBox? firstHitBox = null)
    {
        var image = Executable(berthInFlightPath, emptyFirstHitInterval);
        if (firstHitBox is { } box)
        {
            const int data = 0x74d0;
            Word(image, data + 0x212, box.Left);
            Word(image, data + 0x220, box.Right);
            Word(image, data + 0x1f6, box.Top);
            Word(image, data + 0x204, box.Bottom);
        }

        return SpaceAssets.Load(adapter, (name, size) => name switch
        {
            "SPACE.EXE" => image,
            _ when name.EndsWith("FIGHT.BIN", StringComparison.Ordinal) => FighterBank(adapter, size),
            _ => Bank(adapter, size)
        });
    }

    internal static SpaceAssets Cga() => Assets(VideoAdapter.Cga);

    internal static byte[] Executable(bool berthInFlightPath = false, bool emptyFirstHitInterval = false)
    {
        const int data = 0x74d0;
        var file = new byte[39824];
        Word(file, 0, 0x5a4d);
        Word(file, 8, 32);
        file[0x200] = 0xb8;
        Word(file, 0x201, 0x72d);
        Word(file, data + 0x22e, 1);
        Word(file, data + 0x4da, 1);
        for (int frame = 0; frame < 7; frame++)
        {
            // Synthetic, increasing hit box; deliberately independent of the one-pixel test sprite.
            Word(file, data + 0x1f6 + 2 * frame, (short)(5 + frame));
            Word(file, data + 0x204 + 2 * frame, (short)(6 + frame));
            Word(file, data + 0x212 + 2 * frame, 1);
            Word(file, data + 0x220 + 2 * frame, 2);
        }

        if (emptyFirstHitInterval)
        {
            Word(file, data + 0x204, 4);
            Word(file, data + 0x220, 5);
        }

        for (int speed = 1; speed <= 8; speed++)
        {
            Word(file, data + 0xc9e + 2 * speed, (short)(9 - speed));
        }
        // One Earth pixel in the shuttle's path; the rest of the pattern is transparent.
        Word(file, data + 0x7fa + 2 * (21 * 15 + 20), 1);
        for (int i = 0; i < 12; i++)
        {
            Word(file, data + 0xaee + 2 * i, (short)(i * 3));
            Word(file, data + 0xb06 + 2 * i, 12);
        }

        if (berthInFlightPath)
        {
            Word(file, data + 0xaee + 6, 50);
            Word(file, data + 0xb06 + 6, -10);
        }

        NameTables(file, data);
        GameTexts(file, data);
        return file;
    }

    // Synthetic game texts at the DOS addresses (U1-16): the code under test reads them from the executable image.
    private static void GameTexts(byte[] file, int data)
    {
        foreach (var (offset, text) in Texts)
        {
            System.Text.Encoding.ASCII.GetBytes(text, file.AsSpan(data + offset));
        }

        for (int i = 0; i < 32; i++)
        {
            file[data + 0x2686 + i] = CursorRow(i / 8, i % 8);
        }

        // The three pointer tables: steering names, aim names and berth sides.
        Pointers(0x1c4, 0x19a, 0x19b, 0x1ad, 0x1b7, 0x1be);
        Pointers(0x1e4, 0x19a, 0x1ce, 0x1d3, 0x1d9, 0x1df);
        Pointers(0xe18, 0xe02, 0xe07, 0xe0d, 0xe11);

        void Pointers(int table, params int[] targets)
        {
            for (int i = 0; i < targets.Length; i++)
            {
                Word(file, data + table + 2 * i, (short)targets[i]);
            }
        }
    }

    /// <summary>The synthetic cursor bitmap row at DS:2686 (frames 0-3 are distinct and non-zero; the fifth is blank).</summary>
    internal static byte CursorRow(int frame, int row) => (byte)(frame * 8 + row + 1);

    /// <summary>The synthetic text at a SPACE data-segment offset (empty where DOS also has the empty string).</summary>
    internal static string Text(int offset) => Texts.GetValueOrDefault(offset, string.Empty);

    // Every text offset the port reads, with a short unique synthetic string that fits before the next string.
    private static readonly IReadOnlyDictionary<int, string> Texts = BuildTexts();

    private static Dictionary<int, string> BuildTexts()
    {
        var offsets = typeof(SpaceTexts)
            .GetFields(System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)
            .Where(field => field.IsLiteral && field.FieldType == typeof(int) && field.Name is not (nameof(SpaceTexts.SteerNames) or nameof(SpaceTexts.AimNames) or nameof(SpaceTexts.BerthSides) or nameof(SpaceTexts.EndLine) or nameof(SpaceTexts.EmptyRefusal)))
            .Select(field => (int)field.GetRawConstantValue()!)
            .Concat("ABCDEGKOQRSTUX".Select(letter => SpaceTexts.Refusal(letter)))
            .Concat([0x19b, 0x1ad, 0x1b7, 0x1be, 0x1ce, 0x1d3, 0x1d9, 0x1df, 0xe02, 0xe07, 0xe0d, 0xe11])
            .Distinct()
            .Order()
            .ToArray();
        var texts = new Dictionary<int, string>();
        for (int i = 0; i < offsets.Length; i++)
        {
            int room = i + 1 < offsets.Length ? Math.Min(5, offsets[i + 1] - offsets[i] - 1) : 5;
            texts[offsets[i]] = $"@{offsets[i]:x}"[..Math.Min(room, $"@{offsets[i]:x}".Length)];
        }

        return texts;
    }

    // Synthetic Ztats name tables at the DOS addresses (DS:13e8-1656); the strings are not DOS art.
    private static void NameTables(byte[] file, int data)
    {
        int next = 0x1200;
        Table(0x14a6, "Human", "Elf", "Dwarf", "Bobbit");
        Table(0x14ca, "Fighter", "Cleric", "Wizard", "Thief");
        Table(0x1514, "Hit Points", "Strength", "Agility", "Stamina", "Charisma", "Wisdom", "Intelligence");
        Table(0x15d2, ["", .. Enumerable.Range(1, 5).Select(i => $"Armor {i}")]);
        Table(0x13e8, ["", .. Enumerable.Range(1, 15).Select(i => $"Weapon {i}")]);
        Table(0x157a, ["", .. Enumerable.Range(1, 10).Select(i => $"Spell {i}")]);
        Table(0x1618, ["", .. Enumerable.Range(1, 7).Select(i => $"Vehicle {i}")]);
        Table(0x164e, "Red Gem", "Green Gem", "Blue Gem", "White Gem");

        void Table(int table, params string[] names)
        {
            for (int i = 0; i < names.Length; i++)
            {
                Word(file, data + table + 2 * i, (short)next);
                System.Text.Encoding.ASCII.GetBytes(names[i], file.AsSpan(data + next));
                next += names[i].Length + 1;
            }
        }
    }

    private static byte[] Bank(VideoAdapter adapter, int size)
    {
        var bank = new byte[size];
        var (phases, bytesPerRow, bits) = adapter switch
        {
            VideoAdapter.Cga => (4, 8, 2),
            VideoAdapter.Ega => (8, 4, 1),
            _ => (2, 16, 4)
        };
        for (int variant = 0; variant < 12; variant++)
        {
            for (int phase = 0; phase < phases; phase++)
            {
                // CGA/Tandy use all color bits; in EGA this is the write mask.
                bank[variant * 0x260 + phase * bytesPerRow * 19] =
                    (byte)(((1 << bits) - 1) << (8 - (phase + 1) * bits));
            }
        }

        return bank;
    }

    private static byte[] FighterBank(VideoAdapter adapter, int size)
    {
        var bank = new byte[size];
        var (phases, bits) = adapter switch
        {
            VideoAdapter.Cga => (4, 2),
            VideoAdapter.Ega => (8, 1),
            _ => (2, 4)
        };
        const int frameBytes = 0x1c8;
        for (int frame = 0; frame < 7; frame++)
        {
            for (int phase = 0; phase < phases; phase++)
            {
                int pixel = phase + frame;
                int address = frame * frameBytes + phase * frameBytes / phases + pixel / phases;
                bank[address] = (byte)(((1 << bits) - 1) << (8 - (pixel % phases + 1) * bits));
            }
        }

        return bank;
    }

    internal static void Word(byte[] bytes, int offset, short value) =>
        BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(offset), value);
}
