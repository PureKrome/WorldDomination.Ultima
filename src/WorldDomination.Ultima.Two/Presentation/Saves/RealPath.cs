using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32.SafeHandles;

namespace WorldDomination.Ultima.Two.Presentation.Saves;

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

    /// <summary>
    /// True when <paramref name="folder"/>, or a folder above it, is the very folder <paramref name="root"/>, by volume and file number. This sees through spellings that stay
    /// different after <see cref="OfFolder"/>, such as a network path to a folder of this PC.
    /// </summary>
    /// <param name="folder">A path from <see cref="OfFolder"/>.</param>
    /// <param name="root">A path from <see cref="OfFolder"/>.</param>
    /// <exception cref="IOException">A folder that exists cannot be identified.</exception>
    [SupportedOSPlatform("windows")]
    public static bool IsSameOrBelow(string folder, string root)
    {
        if (Identity(root) is not { } wanted)
        {
            return false;
        }

        for (string? at = folder; at is not null; at = Path.GetDirectoryName(at))
        {
            if (Identity(at) == wanted)
            {
                return true;
            }
        }

        return false;
    }

    // Null for a folder that is not there, or on a file system that gives no file numbers.
    [SupportedOSPlatform("windows")]
    private static (uint Volume, ulong File)? Identity(string path)
    {
        if (!Directory.Exists(path))
        {
            return null;
        }

        using var handle = Open(path);
        if (!GetFileInformationByHandle(handle, out var information))
        {
            throw Failure(path);
        }

        ulong file = ((ulong)information.FileIndexHigh << 32) | information.FileIndexLow;
        return file == 0 ? null : (information.VolumeSerialNumber, file);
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
        using var handle = Open(path);
        var buffer = new char[32_768]; // The longest path Windows has.
        uint length = GetFinalPathNameByHandle(handle, buffer, (uint)buffer.Length, 0);
        return length > 0 && length < buffer.Length
            ? Path.TrimEndingDirectorySeparator(new string(buffer, 0, (int)length))
            : throw Failure(path);
    }

    [SupportedOSPlatform("windows")]
    private static SafeFileHandle Open(string path)
    {
        const uint openExisting = 3;
        const uint backupSemantics = 0x02000000; // Needed to open a folder.
        var handle = CreateFile(path, 0, FileShare.ReadWrite | FileShare.Delete, IntPtr.Zero, openExisting, backupSemantics, IntPtr.Zero);
        return handle.IsInvalid ? throw Failure(path) : handle;
    }

    private static IOException Failure(string path) => new($"Cannot resolve the folder: {path}", new Win32Exception(Marshal.GetLastPInvokeError()));

    // BY_HANDLE_FILE_INFORMATION: only the volume and the file number are used.
    [StructLayout(LayoutKind.Sequential)]
    private struct FileInformation
    {
        public uint FileAttributes;
        public System.Runtime.InteropServices.ComTypes.FILETIME CreationTime, LastAccessTime, LastWriteTime;
        public uint VolumeSerialNumber, FileSizeHigh, FileSizeLow, NumberOfLinks, FileIndexHigh, FileIndexLow;
    }

    [DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetFileInformationByHandle(SafeFileHandle file, out FileInformation information);

    [DllImport("kernel32.dll", EntryPoint = "CreateFileW", ExactSpelling = true, CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateFile(string path, uint access, FileShare share, IntPtr securityAttributes, uint creationDisposition, uint flags, IntPtr templateFile);

    [DllImport("kernel32.dll", EntryPoint = "GetFinalPathNameByHandleW", ExactSpelling = true, CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern uint GetFinalPathNameByHandle(SafeFileHandle file, [Out] char[] path, uint length, uint flags);
}
