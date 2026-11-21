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
        // Without Global\, Windows gives each login session a different name table.
        string scope = OperatingSystem.IsWindows() ? @"Global\" : "";
        _mutex = Open($"{scope}WorldDomination.Ultima.One.Saves.{key}");
        try
        {
            if (!_mutex.WaitOne(0))
            {
                throw new IOException("The save directory is busy in another port instance. Try again.");
            }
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

    private static Mutex Open(string name)
    {
        try
        {
            return new Mutex(false, name);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or WaitHandleCannotBeOpenedException)
        {
            throw new IOException("Cannot access the save directory lock. No save was written.", ex);
        }
    }

    public void Dispose()
    {
        _mutex.ReleaseMutex();
        _mutex.Dispose();
    }
}
