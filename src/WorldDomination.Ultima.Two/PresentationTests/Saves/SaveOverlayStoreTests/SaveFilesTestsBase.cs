namespace WorldDomination.Ultima.Two.PresentationTests.Saves.SaveOverlayStoreTests;

public abstract class SaveFilesTestsBase : IDisposable
{
    protected readonly string _root = Path.Combine(Path.GetTempPath(), "u2-presentation-" + Guid.NewGuid().ToString("N"));

    protected readonly string _game;

    protected readonly string _save;

    protected readonly List<string> _links = [];

    public SaveFilesTestsBase()
    {
        _game = Path.Combine(_root, "game");
        _save = Path.Combine(_root, "save");
        Directory.CreateDirectory(_game);
    }

    public void Dispose()
    {
        // Links first, so deleting the temporary folder cannot follow one.
        foreach (string link in _links)
        {
            Directory.Delete(link);
        }

        Directory.Delete(_root, recursive: true);
    }

    // The same folder reached through this PC's administrative share. Skips where there is no such thing.
    internal static string NetworkPath(string folder)
    {
        string root = Path.GetPathRoot(folder)!;
        string network = OperatingSystem.IsWindows() ? $@"\\localhost\{root[0]}$\{folder[root.Length..]}" : string.Empty;
        Assert.SkipUnless(Directory.Exists(network), "This system gives no network path to its own drive.");
        return network;
    }

    internal static PlayerRecord Parsed(string name)
    {
        PlayerRecord.TryRead(Character(name), out var record);
        return record!;
    }

    // A junction on Windows needs no special right; a symbolic link does.
    protected string MakeFolderLink(string name, string target)
    {
        string link = Path.Combine(_root, name);
        if (OperatingSystem.IsWindows())
        {
            MakeLink("/J", link, target);
        }
        else
        {
            Directory.CreateSymbolicLink(link, target);
        }

        _links.Add(link);
        return link;
    }

    // A hard link on Windows, a symbolic link elsewhere: neither needs a special right, and a write in place through either changes the target.
    internal static void MakeSecondName(string name, string target)
    {
        if (OperatingSystem.IsWindows())
        {
            MakeLink("/H", name, target);
        }
        else
        {
            File.CreateSymbolicLink(name, target);
        }
    }

    internal static void MakeLink(string kind, string link, string target)
    {
        using var process = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd.exe", ["/c", "mklink", kind, link, target]) { RedirectStandardOutput = true })!;
        process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        process.ExitCode.ShouldBe(0);
    }

    internal static byte[] Character(string name)
    {
        var bytes = new byte[PlayerRecord.RecordSize];
        System.Text.Encoding.ASCII.GetBytes(name).CopyTo(bytes, 0);
        return bytes;
    }
}
