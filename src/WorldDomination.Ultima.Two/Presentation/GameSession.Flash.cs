using WorldDomination.Ultima.Two.Domain.Boot;
using WorldDomination.Ultima.Two.Domain.Combat;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Sound;
using WorldDomination.Ultima.Two.Domain.Text;

namespace WorldDomination.Ultima.Two.Presentation;

/// <summary>
/// The flashes of the map view (<c>4b26</c>, <c>523e</c>, <c>5255</c>): the original draws one by XOR, waits for a tone and draws it again to take it away. The port keeps
/// the game running (U2-G2) and shows each flash for the tone's busy time from where the tone starts in its action. Evidence: docs/ultima2/exe/ULTIMAII-combat.md, "Flashes".
/// </summary>
public sealed partial class GameSession
{
    // A flash asked for in this action: where its tone starts in the action's sounds and how long the original is busy in it.
    private readonly record struct PendingFlash(ScreenFlash Flash, double OffsetMicroseconds, double DurationMicroseconds, bool HoldsView = false);

    private readonly record struct ActiveFlash(ScreenFlash Flash, double StartMicroseconds, double EndMicroseconds);

    // One 60 Hz frame: a flash that lasts less is never on the screen when a frame is drawn.
    private const double MinimumFlashMicroseconds = 1_000_000.0 / 60;

    private readonly List<PendingFlash> _pendingFlashes = [];
    private readonly List<ActiveFlash> _flashes = [];
    private double _clockMicroseconds;

    // The view as it was before the dungeon attack changed it (U2-G12 part 5): shown, instead of the live one, until the attack disc is taken away.
    private CgaVideo? _heldView;
    private double _holdUntilMicroseconds;

    /// <summary>The flashes on the screen now, for tests and hosts that draw their own overlay.</summary>
    public IReadOnlyList<ScreenFlash> ActiveFlashes => [.. _flashes.Where(IsShowing).Select(f => f.Flash)];

    private bool IsShowing(ActiveFlash flash) => _clockMicroseconds >= flash.StartMicroseconds && _clockMicroseconds < flash.EndMicroseconds;

    // The clock runs on the time the window hands to Advance; flashes that are over are dropped.
    private void TickFlashes(double microseconds)
    {
        _clockMicroseconds += microseconds;
        for (int i = _flashes.Count - 1; i >= 0; i--)
        {
            if (_flashes[i].EndMicroseconds <= _clockMicroseconds)
            {
                _flashes.RemoveAt(i);
            }
        }
    }

    // The action's sounds go out now (FlushSounds), so its flashes start where their tones do.
    private void AnchorFlashes()
    {
        if (_pendingFlashes.Count == 0)
        {
            return;
        }

        foreach (var pending in _pendingFlashes)
        {
            // With the sound off the routines return at once (5da9) and the original draws and takes the flash away within microseconds: no frame of the screen shows it.
            if (pending.DurationMicroseconds < MinimumFlashMicroseconds)
            {
                continue;
            }

            double start = _clockMicroseconds + pending.OffsetMicroseconds;
            if (pending.HoldsView)
            {
                _holdUntilMicroseconds = start + pending.DurationMicroseconds;
            }

            _flashes.Add(new ActiveFlash(pending.Flash, start, start + pending.DurationMicroseconds));
        }

        _pendingFlashes.Clear();
    }

    // XORs the showing flashes onto the video memory, composes, and XORs them off again, as the original does around its tone. In the world the view is drawn again every frame, in a
    // tower or dungeon the picture stays, so the screen is never left changed.
    private void ComposeWithFlashes(DisplayMode mode, TextScreen text)
    {
        // The dungeon attack's disc is over the view as it was before the attack (the monster still on it) until the disc is taken away (2e9c); the live view, with the monster
        // removed (2ed1-2f00), shows after that. Only the picture is held: the game runs on and answers keys meanwhile.
        var video = _heldView is not null && _clockMicroseconds < _holdUntilMicroseconds ? _heldView : _video;
        if (_flashes.Count == 0)
        {
            _composer.Compose(mode, text, video);
            return;
        }

        XorShowing(video);
        _composer.Compose(mode, text, video);
        XorShowing(video);
    }

    // Keeps the view as it is now, for the attack that is about to change it.
    private void HoldView()
    {
        _heldView ??= new CgaVideo();
        _holdUntilMicroseconds = 0;
        _heldView.CopyFrom(_video);
    }

    // The combat sounds and flashes of an attack or a ship's shot. The original draws the disc over the view that still shows the monster (dungeon 2e96, world 2be6, ship 360b) and does not redraw the screen until the disc is gone; the dungeon takes it away (2e9c) and only
    // then removes the monster (2ed1-2f00), so the picture drawn before the action is held for the length of the disc (U2-G12 part 5). In the world the view is drawn again every
    // frame, so the picture in video memory is the one the last frame showed.
    private void SoundCombatHoldingView(SpeakerSound swing, SpeakerSound hit, Direction? direction, IReadOnlyList<CombatEvent> events)
    {
        HoldView();
        int cued = _pendingFlashes.Count;
        SoundCombat(swing, hit, direction, events);
        for (int i = cued; i < _pendingFlashes.Count; i++)
        {
            _pendingFlashes[i] = _pendingFlashes[i] with { HoldsView = _pendingFlashes[i].Flash.Shape == FlashShape.Disc };
        }
    }

    private void XorShowing(CgaVideo video)
    {
        for (int i = 0; i < _flashes.Count; i++)
        {
            if (IsShowing(_flashes[i]))
            {
                Xor(video, _flashes[i].Flash);
            }
        }
    }

    private static void Xor(CgaVideo video, ScreenFlash flash)
    {
        if (flash.Shape == FlashShape.PlayfieldInversion)
        {
            video.InvertPlayfield();
        }
        else
        {
            video.XorTile(flash.X, flash.Y, ScreenFlash.DiscRows);
        }
    }
}
