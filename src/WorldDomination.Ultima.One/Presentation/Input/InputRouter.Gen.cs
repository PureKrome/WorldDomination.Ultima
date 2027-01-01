namespace WorldDomination.Ultima.One.Presentation.Input;

public sealed partial class InputRouter
{
    private const int GenKeyboardCapacity = 15;
    private readonly Queue<char> _genKeys = new(GenKeyboardCapacity);

    /// <summary>
    /// One INT 21h AH=06 read of GEN's key wait (413c): returns the oldest typed key and then drops every other
    /// key waiting in the buffer (FUN_1000_4234 copies the BIOS buffer tail to its head at CS:41c0).
    /// <see cref="GameRunner"/> polls it on GEN's timer ticks.
    /// </summary>
    /// <param name="key">The key read.</param>
    /// <returns>False when no key was waiting.</returns>
    public bool TryPollGenKey(out char key)
    {
        if (!_genKeys.TryDequeue(out key))
        {
            return false;
        }

        _genKeys.Clear();
        return true;
    }

    /// <summary>Gives GEN a key that its key wait returned.</summary>
    /// <param name="key">The DOS key.</param>
    public void DeliverGenKey(char key)
    {
        if (host.Gen is not { } gen || !gen.PressKey(key))
        {
            return;
        }

        if (gen.Handoff is { } handoff)
        {
            host.StartOut(gen, handoff);
        }

        host.GenChanged(gen);
        host.Redraw();
    }

    // Typed keys wait in the BIOS buffer (15 keys) until the key wait polls them.
    private void PressGenKey(char key)
    {
        if (_genKeys.Count < GenKeyboardCapacity)
        {
            _genKeys.Enqueue(key);
        }
    }
}
