using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Mondain;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Options;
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

    void IInputHost.GenChanged(GenSession gen) => RefreshTitle();

    void IInputHost.ShowOutSaveError(string problem)
    {
        Present();
        _dialogs.ShowError($"{WindowTitle.AppName} - OUT save error", problem);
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
        // The overlay key is the physical key left of 1 whatever it types on this layout, so it reaches the router as Oem3.
        var press = _overlayKeys.KeyDown((int)e.Key, MonoGameKeyMap.ToHostKey((int)e.Key), OverlayKeyDown());
        if (press.Toggle && _input.PressOverlayKey())
        {
            _suppressText = true; // The toggle took the key; its character is not typed. In GEN name entry it declines and types.
            return;
        }

        _suppressText = _input.PressKey(new HostKeyEvent(press.Key, CurrentModifiers()));
    }

    private GameOverlay CreateOverlay(OverlaySetup setup)
    {
        // The video adapter is registered as restart-only: every session is built around the adapter chosen at start, and
        // reloading them live would change Domain rules (U1-12). The choice is saved and the next start uses it.
        var applier = new OverlayApplier();
        applier.Register(OverlaySetup.VideoId, _ => OptionApplyOutcome.AppliesOnRestart);

        // Display and audio options apply live: scaling, pixel shape, volume and mute are read on the next draw or audio chunk;
        // the window size and full screen go through the graphics device.
        // The notebook pages read the running session at draw time, so a changed switch is live at once.
        applier.Register(GameOverlay.DungeonMapId, _ => OptionApplyOutcome.Applied);
        applier.Register(GameOverlay.QuestLogId, _ => OptionApplyOutcome.Applied);
        applier.Register(GameOverlay.MapRevealsId, _ => OptionApplyOutcome.Applied);
        applier.Register(GameOverlay.TurnCountId, _ => OptionApplyOutcome.Applied);
        applier.Register(GameOverlay.CoordinatesId, _ => OptionApplyOutcome.Applied);

        // Free turning is a rule of the running OUT session, set at once (and on every OUT start, in StartOut).
        applier.Register(GameOverlay.FreeTurningId, value =>
        {
            if (_scene.Out is { } session)
            {
                session.FreeTurning = value is OptionValue.Bool { Value: true };
            }

            return OptionApplyOutcome.Applied;
        });

        // Keep level changes is a rule of the running OUT session too, read at each ladder (and set on every OUT start, in StartOut).
        applier.Register(GameOverlay.KeepLevelChangesId, value =>
        {
            if (_scene.Out is { } session)
            {
                session.KeepLevelChanges = value is OptionValue.Bool { Value: true };
            }

            return OptionApplyOutcome.Applied;
        });
        applier.Register(GameOverlay.CreationInfoId, _ => OptionApplyOutcome.Applied);

        foreach (string id in DisplayAudioOptions.Ids)
        {
            string optionId = id;
            applier.Register(optionId, value =>
            {
                _ = _display.Set(optionId, value);
                if (optionId is DisplayAudioOptions.WindowSizeId or DisplayAudioOptions.FullscreenId)
                {
                    ApplyWindow();
                }

                return OptionApplyOutcome.Applied;
            });
        }

        return new GameOverlay(_runner, setup.Descriptor, setup.SettingsText, setup.CommandLine, setup.Writer, applier);
    }

    // Whether the physical key left of 1 is down: SDL scancode GRAVE, which does not depend on the layout (m2-spike.md, M2-Q5).
    // When SDL cannot be asked, the key code OemTilde stands in.
    private static bool OverlayKeyDown() =>
        SdlNative.IsScancodeDown(SdlNative.ScancodeGrave) ?? Keyboard.GetState().IsKeyDown(Keys.OemTilde);

    // The key-down event toggles first (a tap shorter than one frame never shows in this poll); this once-per-update sample, before the game
    // advances, catches layouts where the event was not recognised. The mapper lets only one of them toggle per press, and a held key not at all.
    private void PollOverlayKey()
    {
        if (_overlayKeys.Poll(OverlayKeyDown()))
        {
            _ = _input.PressOverlayKey();
        }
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
