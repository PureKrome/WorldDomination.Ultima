namespace WorldDomination.Ultima.Two.Domain.Launcher;

/// <summary>
/// The video adapters Ultima II can be shown on. Only CGA was seen in <c>ULTIMAII.EXE</c> (mode 4, palette 1; docs/exe/ULTIMAII.EXE.md, "Video").
/// Which further adapters to offer is an open owner question, so nothing else is defined: a new adapter is a new member plus a case in
/// <see cref="GameFileInspection.RequiredFiles(DisplayAdapter)"/> and <see cref="DisplayAdapters"/>.
/// </summary>
public enum DisplayAdapter
{
    Cga
}
