namespace WorldDomination.Ultima.One.Domain.Saves;

// U1-07: the active path may not traverse a link, and the install's actual directory is protected.
internal sealed class SaveDirectoryGuard
{
    private readonly string _installIdentity;

    internal SaveDirectoryGuard(string activeDirectory, string installDirectory)
    {
        ActiveDirectory = Normalize(activeDirectory);
        _installIdentity = ResolveDirectory(Normalize(installDirectory), allowLinks: true, allowMissing: false);
        _ = CheckActive();
    }

    internal string ActiveDirectory { get; }

    internal bool CheckActive() => CheckActive(out _);

    internal bool CheckActive(out string activeIdentity)
    {
        activeIdentity = ResolveDirectory(ActiveDirectory, allowLinks: false, allowMissing: true);
        // Case-insensitive even on Unix: conservative on case-sensitive volumes and safe on case-folding ones.
        string installPrefix = Path.EndsInDirectorySeparator(_installIdentity)
            ? _installIdentity
            : _installIdentity + Path.DirectorySeparatorChar;
        if (string.Equals(activeIdentity, _installIdentity, StringComparison.OrdinalIgnoreCase) ||
            activeIdentity.StartsWith(installPrefix, StringComparison.OrdinalIgnoreCase))
        {
            throw new IOException("The active save directory must not be inside the game install.");
        }

        return GetAttributes(ActiveDirectory) is not null;
    }

    internal static FileAttributes? GetAttributes(string path)
    {
        try
        {
            return File.GetAttributes(path);
        }
        catch (IOException ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }
    }

    private static string Normalize(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        if (!Path.IsPathFullyQualified(path))
        {
            throw new ArgumentException("Supply an absolute directory path.", nameof(path));
        }

        string fullPath = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        if (OperatingSystem.IsWindows() && Path.GetPathRoot(fullPath) is not { Length: 3 })
        {
            throw new IOException("Save storage requires local drive paths; UNC and device paths are not supported.");
        }

        return fullPath;
    }

    private static string ResolveDirectory(string path, bool allowLinks, bool allowMissing, int linksLeft = 40)
    {
        // Walk top-down. In particular, do not mistake a dangling link for a missing directory.
        string? parent = Path.GetDirectoryName(path);
        string? parentIdentity = parent is null ? null : ResolveDirectory(parent, allowLinks, allowMissing, linksLeft);
        var attributes = GetAttributes(path);
        if (attributes is null)
        {
            if (!allowMissing || parentIdentity is null)
            {
                throw new DirectoryNotFoundException($"Directory not found: '{path}'.");
            }

            return Path.Combine(parentIdentity, Path.GetFileName(path));
        }

        if (attributes.Value.HasFlag(FileAttributes.ReparsePoint))
        {
            if (!allowLinks)
            {
                throw new IOException($"The active save directory crosses a link or reparse point: '{path}'.");
            }

            if (!OperatingSystem.IsWindows())
            {
                if (linksLeft == 0 || new DirectoryInfo(path).ResolveLinkTarget(false) is not { } target)
                {
                    throw new IOException($"Cannot resolve the game install directory: '{path}'.");
                }

                return ResolveDirectory(
                    Normalize(target.FullName), allowLinks: true, allowMissing: false, linksLeft - 1);
            }
        }

        if (!attributes.Value.HasFlag(FileAttributes.Directory))
        {
            throw new IOException($"Not a directory: '{path}'.");
        }

        if (OperatingSystem.IsWindows())
        {
            return WindowsDirectoryIdentity.Get(path);
        }

        return parentIdentity is null ? path : Path.Combine(parentIdentity, Path.GetFileName(path));
    }
}
