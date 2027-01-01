using WorldDomination.Ultima.Two.Domain.Saves;

namespace WorldDomination.Ultima.Launcher.DomainTests.Characters.UltimaTwoCharacterEditMenuTests;

internal static class UltimaTwoCharacterEditMenuFixture
{
    internal static byte[] File384(string name = "AVATAR")
    {
        var file = new byte[PlayerRecord.FileSize];
        Encoding.ASCII.GetBytes(name).CopyTo(file, 0);
        file[0x10] = (byte)'M';
        file[0x22] = 0x04;
        file[0x100] = 0x1a;
        file[0x17f] = 0x55;
        return file;
    }

    internal static (UltimaTwoCharacterEditMenu Menu, string Saves) Open(TempDirectory temp)
    {
        string saves = Directory.CreateDirectory(temp.Combine("saves")).FullName;
        string install = Directory.CreateDirectory(temp.Combine("install")).FullName;
        return (UltimaTwoCharacterEditMenu.TryOpen(saves, install, out _)!, saves);
    }

    // A hard link on Windows, a symbolic link elsewhere: neither needs a special right, and a write in place through either changes the target.
    internal static void MakeSecondName(string name, string target)
    {
        if (!OperatingSystem.IsWindows())
        {
            File.CreateSymbolicLink(name, target);
            return;
        }

        using var process = System.Diagnostics.Process.Start(
            new System.Diagnostics.ProcessStartInfo("cmd.exe", ["/c", "mklink", "/H", name, target]) { RedirectStandardOutput = true })!;
        process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        process.ExitCode.ShouldBe(0);
    }
}
