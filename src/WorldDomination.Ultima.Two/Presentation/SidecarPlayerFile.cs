using WorldDomination.Ultima.Two.Domain.Launcher;
using WorldDomination.Ultima.Two.Domain.Saves;

namespace WorldDomination.Ultima.Two.Presentation;

/// <summary>
/// The game's <c>PLAYER</c> file plus its <c>PLAYER.json</c> sidecar (decision U2-H1). Every <see cref="Write"/> saves <c>PLAYER</c> first and then the sidecar, with the same temporary file
/// and rename as <see cref="SaveFile"/>. The launcher's character editor uses <see cref="SaveFolderPlayerFile"/> alone, so it never touches the sidecar.
/// </summary>
/// <remarks>
/// The name in <c>PLAYER</c> is the identity: a changed name (a new character) starts from an empty sidecar, and a blank <c>PLAYER</c> (no name) holds an empty one under the empty name.
/// A missing file loads empty. A file whose content cannot be used (not JSON in the expected shape, too large, a newer schema) is renamed to <c>PLAYER.json.bad</c> (an older one is replaced),
/// a new empty one is created and <see cref="TakeRecreatedNotice"/> says so once (owner decision, #274). A file that cannot be opened at all (locked, a directory, an ambiguous name) gives an
/// empty in-memory sidecar, is never overwritten and never stops the game. A file of another valid character is replaced by the next save.
/// A failure to write the sidecar, after <c>PLAYER</c> was saved, is reported in <see cref="SidecarProblem"/> and not thrown.
/// </remarks>
/// <param name="player">The <c>PLAYER</c> file.</param>
/// <param name="saveDirectory">The save folder.</param>
/// <param name="resolver">Finds the file ignoring letter case; null for the real file system.</param>
public sealed class SidecarPlayerFile(IPlayerFile player, string saveDirectory, IGameFileResolver? resolver = null) : IPlayerFile
{
    private readonly IGameFileResolver _resolver = resolver ?? GameFileResolver.Default;
    private PlayerSidecar? _sidecar;
    private bool _protected;
    private bool _recreated;

    /// <summary>The text of the game's note that the sidecar was unusable and has been replaced (the lines are 29 columns or fewer for the command window).</summary>
    public const string RecreatedNotice = "PLAYER.JSON WAS CORRUPT.\rA NEW ONE WAS CREATED.\rOLD SAVED EXTRAS ARE LOST.\r";

    /// <summary>The note to show once when the world starts, or null: set when the last load had to replace an unusable <c>PLAYER.json</c>; taking it clears it.</summary>
    public string? TakeRecreatedNotice()
    {
        bool recreated = _recreated;
        _recreated = false;
        return recreated ? RecreatedNotice : null;
    }

    /// <summary>Why the last write of <c>PLAYER.json</c> did not happen, or null.</summary>
    public string? SidecarProblem { get; private set; }

    /// <inheritdoc/>
    public PlayerRecord? Read() => player.Read();

    /// <inheritdoc/>
    /// <exception cref="IOException">The <c>PLAYER</c> file cannot be written (the sidecar is then not written either).</exception>
    public void Write(PlayerRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        player.Write(record);
        SaveSidecar(record);
    }

    /// <summary>
    /// The in-memory sidecar of the character in <paramref name="record"/>: loaded from the save folder the first time, empty when the file is missing, another character's or
    /// unreadable. Asking for another name than the one held starts an empty sidecar for that name.
    /// </summary>
    /// <param name="record">The character the sidecar is for.</param>
    public PlayerSidecar GetSidecar(PlayerRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        if (_sidecar is null)
        {
            Load(record.Name);
        }
        else if (_sidecar.Name != record.Name)
        {
            _sidecar = PlayerSidecar.Create(record.Name);
        }

        return _sidecar!;
    }

    private void Load(string name)
    {
        _sidecar = PlayerSidecar.Create(name);
        try
        {
            string? path = _resolver.Find(saveDirectory, SaveLocation.SidecarFileName);
            if (path is null)
            {
                return;
            }

            bool unusable;
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                if (stream.Length > PlayerSidecar.MaximumBytes)
                {
                    unusable = true;
                }
                else
                {
                    var bytes = new byte[(int)stream.Length];
                    stream.ReadExactly(bytes);
                    unusable = PlayerSidecar.Parse(bytes, name, out var parsed) == SidecarStatus.Unreadable;
                    _sidecar = parsed ?? _sidecar;
                }
            }

            if (unusable)
            {
                Recreate(path);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or AmbiguousGameFileException)
        {
            _protected = true; // Not readable, so not ours to replace.
        }
    }

    // The unusable file is kept as PLAYER.json.bad (nothing is deleted but an older .bad) and a new empty sidecar is written. If the rename fails the file is left as it was; if only the
    // write of the new file fails, the next save tries again.
    private void Recreate(string path)
    {
        try
        {
            File.Move(path, path + ".bad", overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _protected = true;
            return;
        }

        _sidecar = PlayerSidecar.Create(_sidecar!.Name);
        _recreated = true;
        try
        {
            SaveFile.Replace(path, _sidecar.ToUtf8());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            SidecarProblem = ex.Message;
        }
    }

    /// <summary>Writes the sidecar now (a feature changed it between two <c>PLAYER</c> saves); a failure or an unreadable file is left in <see cref="SidecarProblem"/> and does not throw.</summary>
    /// <param name="record">The character the sidecar is for.</param>
    public void SaveSidecar(PlayerRecord record)
    {
        SidecarProblem = null;
        var sidecar = GetSidecar(record);
        if (_protected)
        {
            SidecarProblem = $"{SaveLocation.SidecarFileName} is unreadable and was left alone.";
            return;
        }

        try
        {
            string path = _resolver.Find(saveDirectory, SaveLocation.SidecarFileName) ?? Path.Combine(saveDirectory, SaveLocation.SidecarFileName);
            Directory.CreateDirectory(saveDirectory);
            SaveFile.Replace(path, sidecar.ToUtf8());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or AmbiguousGameFileException)
        {
            SidecarProblem = ex.Message;
        }
    }
}
