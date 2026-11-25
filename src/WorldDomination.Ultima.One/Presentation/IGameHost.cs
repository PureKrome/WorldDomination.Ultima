using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;

namespace WorldDomination.Ultima.One.Presentation;

/// <summary>What <see cref="GameRunner"/> needs from its host while it advances the game clocks.</summary>
public interface IGameHost
{
    /// <summary>Draws the scene and presents it.</summary>
    void Redraw();

    /// <summary>Draws the scene and presents it at once, not at the next paint (the fatal SPACE readout, before OUT is launched).</summary>
    void Present();

    /// <summary>Sets the window title.</summary>
    /// <param name="title">The new title.</param>
    void SetTitle(string title);

    /// <summary>Reads the castle picture file the launcher intro shows once its loading screen ends.</summary>
    /// <param name="adapter">The video adapter in use.</param>
    /// <returns>The file bytes.</returns>
    byte[] ReadCastleFile(VideoAdapter adapter);

    /// <summary>Starts GEN when the launcher intro hands off to it; the host creates the GEN session and its text.</summary>
    /// <param name="handoff">The launcher handoff.</param>
    void StartGen(GenHandoff handoff);

}
