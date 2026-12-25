using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace WorldDomination.Ultima.One.Domain.Saves;

/// <summary>
/// The Windows <c>Saved Games</c> known folder (<c>FOLDERID_SavedGames</c>, default <c>%USERPROFILE%\Saved Games</c>), the folder Microsoft designates for
/// game saves (decision U1-20). Asked of the shell, never assumed, because the user can move it.
/// </summary>
internal static class SavedGamesFolder
{
    private static readonly Guid FolderIdSavedGames = new("4C5C32FF-BB9D-43b0-B5B4-2D72E54EAAA4");

    /// <summary>The user's Saved Games folder, or null off Windows or when the shell gives no absolute path.</summary>
    internal static string? Find() => OperatingSystem.IsWindows() ? FindOnWindows() : null;

    [SupportedOSPlatform("windows")]
    private static string? FindOnWindows()
    {
        Guid id = FolderIdSavedGames;
        nint buffer = IntPtr.Zero;
        try
        {
            if (SHGetKnownFolderPath(ref id, 0, IntPtr.Zero, out buffer) != 0)
            {
                return null;
            }

            string? path = Marshal.PtrToStringUni(buffer);
            return !string.IsNullOrWhiteSpace(path) && Path.IsPathFullyQualified(path) ? path : null;
        }
        finally
        {
            // The shell allocates the string with CoTaskMemAlloc, even when the call fails.
            Marshal.FreeCoTaskMem(buffer);
        }
    }

    [DllImport("shell32.dll", ExactSpelling = true)]
    private static extern int SHGetKnownFolderPath(ref Guid folderId, uint flags, nint token, out nint path);
}
