using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32.SafeHandles;

namespace WorldDomination.Ultima.Two.Presentation;

/// <summary>
/// The place a folder path really leads to, so two spellings of one folder compare equal. On Windows the system answers for junctions, symbolic links, 8.3 short names and
/// substituted drives; elsewhere each symbolic link on the way is followed. The folder need not exist yet.
/// </summary>
internal static class RealPath
{
    private const int MaximumLinks = 40;

    /// <exception cref="IOException">A folder or link on the way cannot be resolved.</exception>
    public static string OfFolder(string folder)
    {
        string full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
        return OperatingSystem.IsWindows() ? OfWindowsFolder(full) : FollowLinks(full, MaximumLinks);
    }

    // The system resolves the deepest folder that exists; the names below it are not there yet, so they cannot be links.
    [SupportedOSPlatform("windows")]
    private static string OfWindowsFolder(string path)
    {
        if (Directory.Exists(path))
        {
            return FinalPath(path);
        }

        string? parent = Path.GetDirectoryName(path);
        return parent is null ? path : Path.Combine(OfWindowsFolder(parent), Path.GetFileName(path));
    }

    private static string FollowLinks(string path, int linksLeft)
    {
        string? parent = Path.GetDirectoryName(path);
        if (parent is null)
        {
            return path;
        }

        string here = Path.Combine(FollowLinks(parent, linksLeft), Path.GetFileName(path));
        var info = new DirectoryInfo(here);
        if (info.LinkTarget is null)
        {
            return here;
        }

        return linksLeft > 0 && info.ResolveLinkTarget(returnFinalTarget: false) is { } target
            ? FollowLinks(Path.TrimEndingDirectorySeparator(target.FullName), linksLeft - 1)
            : throw new IOException($"Cannot resolve the folder link: {here}");
    }

    [SupportedOSPlatform("windows")]
    private static string FinalPath(string path)
    {
        const uint openExisting = 3;
        const uint backupSemantics = 0x02000000; // Needed to open a folder.
        using var handle = CreateFile(path, 0, FileShare.ReadWrite | FileShare.Delete, IntPtr.Zero, openExisting, backupSemantics, IntPtr.Zero);
        if (!handle.IsInvalid)
        {
            var buffer = new char[32_768]; // The longest path Windows has.
            uint length = GetFinalPathNameByHandle(handle, buffer, (uint)buffer.Length, 0);
            if (length > 0 && length < buffer.Length)
            {
                return Path.TrimEndingDirectorySeparator(new string(buffer, 0, (int)length));
            }
        }

        throw new IOException($"Cannot resolve the folder: {path}", new Win32Exception(Marshal.GetLastPInvokeError()));
    }

    [DllImport("kernel32.dll", EntryPoint = "CreateFileW", ExactSpelling = true, CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateFile(string path, uint access, FileShare share, IntPtr securityAttributes, uint creationDisposition, uint flags, IntPtr templateFile);

    [DllImport("kernel32.dll", EntryPoint = "GetFinalPathNameByHandleW", ExactSpelling = true, CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern uint GetFinalPathNameByHandle(SafeFileHandle file, [Out] char[] path, uint length, uint flags);
}
