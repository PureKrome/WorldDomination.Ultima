using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Mondain;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Presentation;

namespace WorldDomination.Ultima.One.Application;

// What the InputRouter asks of the game: the live sessions (held in the scene) and the effects, which run in the GameRunner.
internal sealed partial class UltimaGame
{
    LauncherSession IInputHost.Launcher => _session;

    GenSession? IInputHost.Gen => _scene.Gen;

    OutSession? IInputHost.Out => _scene.Out;

    MondainSession? IInputHost.Mondain => _scene.Mondain;

    MondainIntro? IInputHost.MondainIntro => _scene.MondainIntro;

    bool IInputHost.SpaceLoadFailed => _scene.SpaceLoadError is not null;

    long? IInputHost.MondainEndingTicks => _runner.MondainEndingTicks;

    void IInputHost.SkipLoading() => _runner.SkipLoading();

    void IInputHost.AdvanceOut(OutSession session) => _runner.AdvanceOut(session);

    void IInputHost.Redraw() => DrawFrame();

    void IInputHost.StartOut(GenSession gen, OutHandoff handoff) => StartOut(gen, handoff);

    void IInputHost.GenChanged(GenSession gen) => UpdateGenTitle(gen);

    void IInputHost.ShowOutSaveError(string problem)
    {
        Present();
        _dialogs.ShowError("Ultima I - OUT save error", problem);
    }

    void IInputHost.RestartMondainPollClock() => _runner.ResetMondainPollClock();

    void IInputHost.StartMondainFlash(MondainSession encounter) => _runner.StartMondainFlash(encounter);

    void IInputHost.RestartMondainEndingClock() => _runner.RestartMondainEndingClock();

    // MonoGame raises KeyDown for every SDL key-down, OS auto-repeats included, and so did the WinForms ProcessCmdKey
    // this replaces; the repeats are passed on unchanged (no edge detection), so a held key repeats as it always did.
    private void OnKeyDown(object? sender, InputKeyEventArgs e)
    {
        // A key the router handles makes no character, as ProcessCmdKey returning true stopped the WinForms KeyPress.
        // SDL sends the key-down before its text, so each key-down decides for the text event that follows it.
        _suppressText = _input.PressKey(new HostKeyEvent(MonoGameKeyMap.ToHostKey((int)e.Key), CurrentModifiers()));
    }

    private void OnTextInput(object? sender, TextInputEventArgs e)
    {
        if (_suppressText)
        {
            _suppressText = false;
            return;
        }

        _ = _input.PressText(e.Character, CurrentModifiers());
    }

    private static HostModifiers CurrentModifiers()
    {
        var keyboard = Keyboard.GetState();
        return (keyboard.IsKeyDown(Keys.LeftShift) || keyboard.IsKeyDown(Keys.RightShift) ? HostModifiers.Shift : 0)
            | (keyboard.IsKeyDown(Keys.LeftControl) || keyboard.IsKeyDown(Keys.RightControl) ? HostModifiers.Control : 0)
            | (keyboard.IsKeyDown(Keys.LeftAlt) || keyboard.IsKeyDown(Keys.RightAlt) ? HostModifiers.Alt : 0);
    }
}
