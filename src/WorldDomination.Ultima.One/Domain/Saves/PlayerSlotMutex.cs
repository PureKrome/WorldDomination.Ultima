using System.Security.Cryptography;
using System.Text;

namespace WorldDomination.Ultima.One.Domain.Saves;

// Serialize cooperating port instances without creating a lock file in the save directory.
internal sealed class PlayerSlotMutex : IDisposable
{
    private readonly Mutex _mutex;

    internal PlayerSlotMutex(string directoryIdentity)
    {
        string key = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(directoryIdentity.ToUpperInvariant())));
        _mutex = new Mutex(false, $"WorldDomination.Ultima.One.Saves.{key}");
        try
        {
            if (!_mutex.WaitOne(0))
                throw new IOException("The save directory is busy in another port instance. Try again.");
        }
        catch (AbandonedMutexException)
        {
            // Ownership was granted. All state will be rechecked before use.
        }
        catch
        {
            _mutex.Dispose();
            throw;
        }
    }

    public void Dispose()
    {
        _mutex.ReleaseMutex();
        _mutex.Dispose();
    }
}
