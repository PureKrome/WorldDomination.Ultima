namespace WorldDomination.Ultima.Launcher.Domain.Games;

/// <summary>What a finished child process wrote and returned.</summary>
public sealed record CommandResult(int ExitCode, string StandardOutput, string StandardError);

/// <summary>Runs a program to completion and captures its output. The real one lives in the UI project; tests use a fake.</summary>
public interface ICommandRunner
{
    /// <summary>Runs <paramref name="executablePath"/> and waits. Cancelling must stop the process.</summary>
    /// <exception cref="IOException">The program could not be started.</exception>
    Task<CommandResult> RunAsync(string executablePath, IReadOnlyList<string> arguments, CancellationToken cancellationToken);
}

/// <summary>Starts a program and leaves it running (fire and forget).</summary>
public interface IProcessStarter
{
    /// <exception cref="IOException">The program could not be started.</exception>
    void Start(string executablePath, IReadOnlyList<string> arguments);
}
