using WorldDomination.Ultima.Launcher.Domain;

namespace WorldDomination.Ultima.Launcher.DomainTests;

internal sealed class TempDirectory : IDisposable
{
    public TempDirectory()
    {
        Path = System.IO.Path.Combine(ScratchFolder.Resolve(new DirectoryInfo(System.IO.Path.GetTempPath())), "wdu-launcher-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path);
    }

    public string Path { get; }

    public string Combine(params string[] parts) => System.IO.Path.Combine([Path, .. parts]);

    public void Dispose() => Directory.Delete(Path, recursive: true);
}

internal sealed class FakeRunner : ICommandRunner
{
    public Func<CancellationToken, Task<CommandResult>> Behaviour { get; set; } = _ => Task.FromResult(new CommandResult(0, string.Empty, string.Empty));

    public string? ExecutablePath { get; private set; }

    public IReadOnlyList<string> Arguments { get; private set; } = [];

    public Task<CommandResult> RunAsync(string executablePath, IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        ExecutablePath = executablePath;
        Arguments = arguments;
        return Behaviour(cancellationToken);
    }
}

internal sealed class FakeStarter : IProcessStarter
{
    public Exception? Throws { get; set; }

    public string? ExecutablePath { get; private set; }

    public IReadOnlyList<string> Arguments { get; private set; } = [];

    public void Start(string executablePath, IReadOnlyList<string> arguments)
    {
        ExecutablePath = executablePath;
        Arguments = arguments;
        if (Throws is not null)
        {
            throw Throws;
        }
    }
}

internal sealed class FakeSources(string? steamPath = null, params GogGame[] gog) : IInstallSources
{
    public string? SteamPath() => steamPath;

    public IReadOnlyList<GogGame> GogGames() => gog;
}

internal static class CheckJson
{
    public const string Ready = """
        {"schemaVersion":1,"game":"ultima1","ready":true,"gameDirectory":"G","gameDirectorySource":"commandLine","saveDirectory":"S","settingsPath":"P","missingExecutables":[],"files":[]}
        """;

    public const string Ambiguous = """
        {"schemaVersion":1,"game":"ultima1","ready":false,"gameDirectory":"G","gameDirectorySource":"default","saveDirectory":"S","settingsPath":null,"missingExecutables":[],"files":[],"error":"OUT.EXE: ambiguous file name."}
        """;

    public const string NotReady = """
        {
          "schemaVersion": 1,
          "game": "ultima1",
          "ready": false,
          "gameDirectory": "G",
          "gameDirectorySource": "default",
          "saveDirectory": "S",
          "settingsPath": null,
          "missingExecutables": ["ULTIMA.EXE"],
          "files": [
            { "name": "A.BIN", "state": "missing", "size": 0, "minimumSize": 10 },
            { "name": "B.BIN", "state": "tooShort", "size": 4, "minimumSize": 10 }
          ]
        }
        """;
}
