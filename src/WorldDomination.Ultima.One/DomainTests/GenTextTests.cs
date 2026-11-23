using System.Buffers.Binary;
using System.Text;
using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.One.DomainTests;

/// <summary>Tests that GEN screen text is read from the executable data segment (decision U1-16).</summary>
public sealed class GenTextTests
{
    private const int DataOffset = 0x200 + 0x4260;

    // Every plain text offset read by GenText; each gets a unique synthetic string.
    private static readonly int[] TextOffsets =
    [
        0x1b2, 0x1c3, 0x1d0, 0x1dd, 0x1ec, 0x206, 0x220, 0x22d, 0x23f, 0x248, 0x24f, 0x258, 0x262, 0x269, 0x27a,
        0x282, 0x28c, 0x292, 0x297, 0x29e, 0x2b1, 0x2bc, 0x2c6, 0x2d0, 0x2d9, 0x2e1, 0x2f2, 0x309, 0x32b, 0x346,
        0x359, 0x36c, 0x37f, 0x392, 0x3a5, 0x3b8, 0x3dd, 0x3fe, 0x421, 0x444, 0x463, 0x47f, 0x48f, 0x492, 0x4aa,
        0x4c8, 0x4e8, 0x503, 0x521, 0x579, 0x58c, 0x59b, 0x5b1, 0x5d2, 0x5f4, 0x616, 0x634, 0x656, 0x678
    ];

    /// <summary>Verifies GEN 1000:06bb menu text is whatever the EXE holds.</summary>
    [Fact]
    public void Lines_MainMenu_ReadsSyntheticStringsFromExecutable()
    {
        var text = new GenText(Executable(), VideoAdapter.Ega);
        var session = new GenSession(new(VideoAdapter.Ega, null), _ => default);

        var lines = text.Lines(session).ToArray();

        lines[0].ShouldBe(new ScreenText(12, 6, "T1b2", 15));
        lines[4].ShouldBe(new ScreenText(8, 14, "T1ec", 11));
        lines[6].Value.ShouldBe("T220_");
    }

    /// <summary>Verifies GEN 1000:07e2 and 0a91 print race and class names from the DS pointer tables.</summary>
    [Fact]
    public void Lines_Creation_ReadsRaceAndClassNamesFromPointerTables()
    {
        var text = new GenText(Executable(), VideoAdapter.Ega);
        var session = new GenSession(new(VideoAdapter.Ega, null), _ => default);
        session.PressKey('A');
        for (int i = 0; i < 15; i++)
        {
            session.PressKey(Right);
        }

        session.PressKey(Down);
        for (int i = 0; i < 15; i++)
        {
            session.PressKey(Right);
        }

        session.PressKey(' ');
        session.PressKey('b');
        session.PressKey('a');
        session.PressKey('d');

        var values = text.Lines(session).Select(line => line.Value).ToArray();

        values.ShouldContain("T262RaceB");
        values.ShouldContain("T2d9ClassD");
    }

    /// <summary>Verifies GEN 0d18/0e07: heading at column 9, caps around it, row caps, and dac accent colour.</summary>
    [Fact]
    public void Lines_Creation_UsesHeadingColumnNineCapsAndAccentColour()
    {
        var text = new GenText(Executable(), VideoAdapter.Ega);
        var session = new GenSession(new(VideoAdapter.Ega, null), _ => default);
        session.PressKey('A');
        session.PressKey(Down);

        var lines = text.Lines(session).ToArray();
        var caps = text.Caps(session).ToArray();

        lines[0].ShouldBe(new ScreenText(9, 0, "T2f2", 15));
        lines.Skip(1).ShouldAllBe(line => line.Color == 11);
        caps.ShouldBe([new(8, 0, true), new(31, 0, false), new(11, 7, true), new(30, 7, false)]);
    }

    /// <summary>Verifies GEN 14bb and 16dc cap columns.</summary>
    [Fact]
    public void Caps_SelectionAndReplacement_UseDosColumns()
    {
        var text = new GenText(Executable(), VideoAdapter.Ega);
        var selection = new GenSession(new(VideoAdapter.Ega, null), _ => default);
        selection.PressKey('B');

        text.Caps(selection).ShouldBe([new(9, 0, true), new(31, 0, false)]);
    }

    /// <summary>Verifies GEN 1000:136f error text uses the DOS position and the daa error colour.</summary>
    [Theory]
    [InlineData(VideoAdapter.Ega, 12)]
    [InlineData(VideoAdapter.Cga, 1)]
    public void Lines_SaveError_UsesDosPositionAndErrorColour(VideoAdapter adapter, int colour)
    {
        var text = new GenText(Executable(), adapter);
        var session = new GenSession(new(adapter, null), _ => default);
        session.PressKey('A');
        for (int i = 0; i < 15; i++)
        {
            session.PressKey(Right);
        }

        session.PressKey(Down);
        for (int i = 0; i < 15; i++)
        {
            session.PressKey(Right);
        }

        foreach (char key in " aaaZ\rY")
        {
            session.PressKey(key);
        }

        // No storage is attached, so the save fails and GEN shows the error screen.
        session.Screen.ShouldBe(GenScreen.SaveError);
        var rows = text.Lines(session).Take(2).ToArray();

        rows.ShouldBe([new ScreenText(7, 18, "T463", (byte)colour), new ScreenText(14, 19, "T47f", (byte)colour)]);
    }

    private const char Right = GenCreation.Right;
    private const char Down = GenCreation.Down;

    private static byte[] Executable()
    {
        var exe = new byte[DataOffset + 0x800];
        "MZ"u8.CopyTo(exe);
        BinaryPrimitives.WriteUInt16LittleEndian(exe.AsSpan(8), 0x20);
        foreach (int offset in TextOffsets)
        {
            Encoding.ASCII.GetBytes(offset == 0x48f ? "::" : $"T{offset:x3}").CopyTo(exe, DataOffset + offset);
        }

        WriteTable(exe, 0x13c, 0x100, "RaceA", "RaceB", "RaceC", "RaceD");
        WriteTable(exe, 0x160, 0x120, "ClassA", "ClassB", "ClassC", "ClassD");
        return exe;
    }

    private static void WriteTable(byte[] exe, int table, int first, params string[] names)
    {
        int offset = first;
        for (int i = 0; i < names.Length; i++)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(exe.AsSpan(DataOffset + table + (i * 2)), (ushort)offset);
            Encoding.ASCII.GetBytes(names[i]).CopyTo(exe, DataOffset + offset);
            offset += names[i].Length + 1;
        }
    }
}
