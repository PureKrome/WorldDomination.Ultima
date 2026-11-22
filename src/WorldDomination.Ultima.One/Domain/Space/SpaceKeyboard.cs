namespace WorldDomination.Ultima.One.Domain.Space;

// The bytes here are after DOS extended-key translation (SPACE 6a3f).
internal static class SpaceKeyboard
{
    internal static SpaceCommand Decode(byte key, bool frontView)
    {
        if (key is >= (byte)'a' and <= (byte)'z')
        {
            key -= 'a' - 'A';
        }

        return key switch
        {
            0 => SpaceCommand.NoKey,
            1 => SpaceCommand.Left,
            2 => SpaceCommand.Right,
            3 => SpaceCommand.Up,
            4 => SpaceCommand.Down,
            >= (byte)'1' and <= (byte)'8' when frontView => SpaceCommand.Speed,
            (byte)'F' => SpaceCommand.Fire,
            (byte)'H' => SpaceCommand.Hyperjump,
            (byte)'I' => SpaceCommand.Scan,
            (byte)'N' => SpaceCommand.ToggleSound,
            (byte)'V' => SpaceCommand.ToggleView,
            (byte)'Z' => SpaceCommand.Stats,
            (byte)' ' => SpaceCommand.Pass,
            0x1b => SpaceCommand.Escape,
            (byte)'A' or (byte)'B' or (byte)'C' or (byte)'D' or (byte)'E' or (byte)'G'
                or (byte)'K' or (byte)'O' or (byte)'Q' or (byte)'R' or (byte)'S' or (byte)'T'
                or (byte)'U' or (byte)'X' => SpaceCommand.InvalidInSpace,
            _ => SpaceCommand.Unknown
        };
    }
}
