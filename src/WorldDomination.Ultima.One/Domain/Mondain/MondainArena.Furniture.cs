using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.One.Domain.Mondain;

public sealed partial class MondainArena
{
    private const int CursorShapes = 0x1fee, FlashRegisters = 0xc5e;

    /// <summary>The number of blink phases 4b3e cycles through; phase 4 (a blank shape) follows a key.</summary>
    public const int CursorPhases = 4;

    /// <summary>
    /// The 8×8 cursor shape of a blink phase (4b3e reads eight row bytes at DS:1fee + 8 × phase, least significant
    /// bit leftmost). Phase 4 is the blank shape that follows a key.
    /// </summary>
    public bool[] CursorShape(int phase)
    {
        bool[] shape = new bool[64];
        if (phase >= CursorPhases)
        {
            return shape;
        }

        for (int row = 0; row < 8; row++)
        {
            byte bits = _data[CursorShapes + phase * 8 + row];
            for (int column = 0; column < 8; column++)
            {
                shape[row * 8 + column] = (bits & (1 << column)) != 0;
            }
        }

        return shape;
    }

    /// <summary>
    /// The 16 colours of the palette 4031 loads for the screen flash: the EGA and Tandy palette registers at DS:0c5e,
    /// or CGA palette 0 with a white background (BIOS function 0Bh with the arguments 4031 passes).
    /// </summary>
    public int[] FlashPalette(VideoAdapter adapter)
    {
        if (adapter == VideoAdapter.Cga)
        {
            return [0xFFFFFF, 0x00AA00, 0xAA0000, 0xAA5500];
        }

        int[] palette = new int[16];
        for (int index = 0; index < palette.Length; index++)
        {
            int register = _data[FlashRegisters + index];
            int red = ((register >> 2) & 1) * 2 + ((register >> 5) & 1);
            int green = ((register >> 1) & 1) * 2 + ((register >> 4) & 1);
            int blue = (register & 1) * 2 + ((register >> 3) & 1);
            palette[index] = (red * 0x55 << 16) | (green * 0x55 << 8) | (blue * 0x55);
        }

        return palette;
    }
}
