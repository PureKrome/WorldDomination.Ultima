using System.Diagnostics;
using WorldDomination.Ultima.Launcher.Domain;

namespace WorldDomination.Ultima.Launcher.Application;

/// <summary>Starts a program and leaves it running.</summary>
internal sealed class ProcessStarter : IProcessStarter
{
    public void Start(string executablePath, IReadOnlyList<string> arguments)
    {
        var info = new ProcessStartInfo(executablePath)
        {
            UseShellExecute = false,
            WorkingDirectory = Path.GetDirectoryName(executablePath) ?? string.Empty
        };
        foreach (string argument in arguments)
        {
            info.ArgumentList.Add(argument);
        }

        using var process = Process.Start(info) ?? throw new IOException("The program did not start.");
    }
}
