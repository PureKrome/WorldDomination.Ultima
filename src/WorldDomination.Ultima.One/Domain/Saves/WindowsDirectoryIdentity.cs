using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace WorldDomination.Ultima.One.Domain.Saves;

[SupportedOSPlatform("windows")]
internal static class WindowsDirectoryIdentity
{
    private const uint OpenExisting = 3;
    private const uint BackupSemantics = 0x02000000; // Required to open a directory.
    private const uint VolumeNameGuid = 1; // Compare physical volumes even through SUBST and drive aliases.

    internal static string Get(string path)
    {
        using var handle = CreateFile(path, 0, FileShare.ReadWrite | FileShare.Delete, IntPtr.Zero,
            OpenExisting, BackupSemantics, IntPtr.Zero);
        if (handle.IsInvalid)
        {
            throw Failure(path);
        }

        var buffer = new StringBuilder(512);
        uint length = GetFinalPathNameByHandle(handle, buffer, (uint)buffer.Capacity, VolumeNameGuid);
        if (length >= buffer.Capacity)
        {
            buffer.EnsureCapacity(checked((int)length + 1));
            length = GetFinalPathNameByHandle(handle, buffer, (uint)buffer.Capacity, VolumeNameGuid);
        }
        if (length == 0 || length >= buffer.Capacity)
        {
            throw Failure(path);
        }

        return Path.TrimEndingDirectorySeparator(buffer.ToString());
    }

    private static IOException Failure(string path) =>
        new($"Cannot identify local directory '{path}'.", new Win32Exception(Marshal.GetLastPInvokeError()));

    // StringBuilder is the writable UTF-16 buffer for GetFinalPathNameByHandleW.
    [DllImport("kernel32.dll", EntryPoint = "GetFinalPathNameByHandleW", ExactSpelling = true,
        CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern uint GetFinalPathNameByHandle(SafeFileHandle file, StringBuilder path, uint length, uint flags);

    [DllImport("kernel32.dll", EntryPoint = "CreateFileW", ExactSpelling = true,
        CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateFile(string path, uint access, FileShare share, IntPtr securityAttributes,
        uint creationDisposition, uint flags, IntPtr templateFile);
}
