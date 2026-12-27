namespace WorldDomination.Ultima.TestSupport;

/// <summary>
/// A scratch folder whose path crosses no link. The save-folder guard (U1-07) refuses any link in the active path,
/// and the temp folder is behind one on macOS (<c>/var</c> is a link to <c>/private/var</c>), so tests that open
/// save storage under the temp folder must use the resolved path. The guard itself is not relaxed for this.
/// This file is compiled into each test assembly that needs it.
/// </summary>
internal static class ScratchFolder
{
    /// <summary>Creates a new empty folder under the temp folder and returns it by its link-free path.</summary>
    internal static DirectoryInfo Create(string prefix)
    {
        var created = Directory.CreateTempSubdirectory(prefix);
        return new DirectoryInfo(Resolve(created));
    }

    /// <summary>The path with every link on it replaced by its target.</summary>
    internal static string Resolve(DirectoryInfo info)
    {
        if ((info.Attributes & FileAttributes.ReparsePoint) != 0 && info.ResolveLinkTarget(true) is DirectoryInfo target)
        {
            return Resolve(target);
        }

        return info.Parent is { } parent ? Path.Combine(Resolve(parent), info.Name) : info.FullName;
    }
}
