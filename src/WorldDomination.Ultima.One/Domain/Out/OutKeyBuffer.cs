namespace WorldDomination.Ultima.One.Domain.Out;

/// <summary>
/// The BIOS keyboard buffer as OUT sees it. OUT polls the keyboard only between its sounds and <c>ac2b</c> waits, so
/// a key typed during an attack animation (<c>play_sound</c>, <c>ac2b(2)</c>) or a reward wait (<c>ac2b(5)</c>,
/// <c>ac2b(10)</c>) stays queued and is read, in order, once OUT polls again. The ring buffer of the IBM BIOS
/// (16 words, one always free) holds 15 keys; a 16th is dropped with a beep.
/// </summary>
/// <typeparam name="TKey">The host's key event.</typeparam>
public sealed class OutKeyBuffer<TKey>
{
    /// <summary>The most keys the BIOS ring holds.</summary>
    public const int Capacity = 15;
    private readonly Queue<TKey> _keys = new();

    /// <summary>The queued keys.</summary>
    public int Count => _keys.Count;

    /// <summary>Queues a key. Returns false, dropping it, when the buffer is full.</summary>
    public bool TryEnqueue(TKey key)
    {
        if (_keys.Count >= Capacity)
        {
            return false;
        }

        _keys.Enqueue(key);
        return true;
    }

    /// <summary>Takes the oldest key.</summary>
    public bool TryDequeue(out TKey key) => _keys.TryDequeue(out key!);

    /// <summary>Empties the buffer.</summary>
    public void Clear() => _keys.Clear();
}
