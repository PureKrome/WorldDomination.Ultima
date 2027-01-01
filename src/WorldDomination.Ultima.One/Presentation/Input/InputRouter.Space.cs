namespace WorldDomination.Ultima.One.Presentation.Input;

public sealed partial class InputRouter
{
    private const int SpaceKeyboardCapacity = 15;
    private readonly Queue<byte> _spaceKeys = new(SpaceKeyboardCapacity);

    /// <summary>Flushes the SPACE keyboard buffer.</summary>
    public void ClearSpaceKeys() => _spaceKeys.Clear();

    /// <summary>The next SPACE key as the DOS byte, or 0 when none is waiting.</summary>
    public byte ReadSpaceKey() => _spaceKeys.TryDequeue(out byte key) ? key : (byte)0;

    /// <summary>Like <see cref="ReadSpaceKey"/>, but an unmapped key (0xff) reads as no key.</summary>
    public byte ReadSpaceAckKey()
    {
        byte key = ReadSpaceKey();
        return key == 0xff ? (byte)0 : key;
    }

    private void QueueSpaceKey(HostKeyEvent e)
    {
        if (host.SpaceLoadFailed || e.HasAltOrControl || _spaceKeys.Count == SpaceKeyboardCapacity)
        {
            return;
        }

        var key = e.Key;
        int dos = key switch
        {
            HostKey.Left => 1,
            HostKey.Right => 2,
            HostKey.Up => 3,
            HostKey.Down => 4,
            HostKey.Space => ' ',
            HostKey.Escape => 0x1b,
            HostKey.Enter => 0x0d,
            HostKey.Back => 0x08,
            >= HostKey.F1 and <= HostKey.F10 => (int)key - (int)HostKey.F1 + 0xc9,
            >= HostKey.A and <= HostKey.Z => (int)key - (int)HostKey.A + 'A',
            >= HostKey.D0 and <= HostKey.D9 when (e.Modifiers & HostModifiers.Shift) == 0 => (int)key - (int)HostKey.D0 + '0',
            >= HostKey.NumPad0 and <= HostKey.NumPad9 => (int)key - (int)HostKey.NumPad0 + '0',
            _ => 0xff
        };
        if (key is not (HostKey.ShiftKey or HostKey.ControlKey or HostKey.Menu))
        {
            _spaceKeys.Enqueue((byte)dos);
        }
    }
}
