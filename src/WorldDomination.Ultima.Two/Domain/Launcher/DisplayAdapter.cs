namespace WorldDomination.Ultima.Two.Domain.Launcher;

/// <summary>
/// The video adapters Ultima II can be shown on. Only CGA was seen in <c>ULTIMAII.EXE</c> (mode 4, palette 1; docs/ultima2/exe/ULTIMAII.EXE.md, "Video").
/// Owner decision (PR #199): CGA only for the faithful port; EGA comes later as an opt-in enhancement (docs/enhancements.md, section 10). A new adapter is a new member plus a case in
/// <see cref="GameFileInspection.RequiredFiles(DisplayAdapter)"/> and <see cref="DisplayAdapters"/>.
/// </summary>
public enum DisplayAdapter
{
    Cga
}
