using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.One.Domain.Mondain;

/// <summary>One of MONDAIN's two dialog frames: the large intro frame (0423, 047d) or the small box (04be, 0518).</summary>
public enum MondainDialogSize { Large, Small }

/// <summary>The colour roles of DS:2040-2046 that text is printed in.</summary>
public enum MondainInk { Text, Bright, Highlight }

/// <summary>
/// Text placed at a text cell (04a2). A colour index overrides the role, which is how the gem holes are coloured.
/// </summary>
public sealed record MondainTextRun(
    int Column,
    int Row,
    string Text,
    int? Colour = null,
    MondainInk Ink = MondainInk.Text);

/// <summary>A framed box and the text DOS prints into it. Rectangles are inclusive pixel coordinates.</summary>
public sealed record MondainDialog(MondainDialogSize Size, IReadOnlyList<MondainTextRun> Runs)
{
    /// <summary>The rectangle filled with colour 0 before the frame is drawn (3123 from 047d and 0518).</summary>
    public (int Left, int Top, int Right, int Bottom) Clear => Size == MondainDialogSize.Large
        ? (0x16, 0xf, 300, 0x8f) : (0x1f, 0x17, 0x11f, 0x7f);

    /// <summary>The frame outline (3834 and 3812 from 0423 and 04be).</summary>
    public (int Left, int Top, int Right, int Bottom) Frame => Size == MondainDialogSize.Large
        ? (0x19, 0x12, 0x129, 0x8c) : (0x22, 0x1a, 0x11c, 0x7c);
}

/// <summary>The colour roles 3f58 stores at DS:2040-2046, as indexes into the adapter's palette.</summary>
public static class MondainColours
{
    /// <summary>DS:2046, the colour of printed text.</summary>
    public static int Text(VideoAdapter adapter) => adapter == VideoAdapter.Cga ? 3 : 11;

    /// <summary>DS:2042, the colour of dialog frames.</summary>
    public static int Frame(VideoAdapter adapter) => adapter == VideoAdapter.Cga ? 2 : 1;

    /// <summary>DS:2040, the bright colour of the Ztats name and level lines.</summary>
    public static int Bright(VideoAdapter adapter) => adapter == VideoAdapter.Cga ? 3 : 15;

    /// <summary>DS:2044, the colour of a status value below 100 (4437, 44a2) and of the readied item in Ztats (46e5).</summary>
    public static int Highlight(VideoAdapter adapter) => adapter == VideoAdapter.Cga ? 1 : 12;
}
