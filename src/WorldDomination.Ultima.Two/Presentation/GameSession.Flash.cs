using WorldDomination.Ultima.Two.Domain.Boot;
using WorldDomination.Ultima.Two.Domain.Combat;
using WorldDomination.Ultima.Two.Domain.Text;

namespace WorldDomination.Ultima.Two.Presentation;

/// <summary>
/// The flashes of the map view (<c>4b26</c>, <c>523e</c>, <c>5255</c>): the original draws one by XOR, waits for a tone and draws it again to take it away. The port keeps
/// the game running (U2-G2) and shows each flash for the tone's busy time from where the tone starts in its action. Evidence: docs/exe/ULTIMAII-combat.md, "Flashes".
/// </summary>
public sealed partial class GameSession
{
    // A flash asked for in this action: where its tone starts in the action's sounds and how long the original is busy in it.
    private readonly record struct PendingFlash(ScreenFlash Flash, double OffsetMicroseconds, double DurationMicroseconds);

    private readonly record struct ActiveFlash(ScreenFlash Flash, double StartMicroseconds, double EndMicroseconds);

    // One 60 Hz frame: a flash that lasts less is never on the screen when a frame is drawn.
    private const double MinimumFlashMicroseconds = 1_000_000.0 / 60;

    private readonly List<PendingFlash> _pendingFlashes = [];
    private readonly List<ActiveFlash> _flashes = [];
    private double _clockMicroseconds;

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
            _flashes.Add(new ActiveFlash(pending.Flash, start, start + pending.DurationMicroseconds));
        }

        _pendingFlashes.Clear();
    }

    // XORs the showing flashes onto the video memory, composes, and XORs them off again, as the original does around its tone. In the world the view is drawn again every frame, in a
    // tower or dungeon the picture stays, so the screen is never left changed.
    private void ComposeWithFlashes(DisplayMode mode, TextScreen text)
    {
        if (_flashes.Count == 0)
        {
            _composer.Compose(mode, text, _video);
            return;
        }

        XorShowing();
        _composer.Compose(mode, text, _video);
        XorShowing();
    }

    private void XorShowing()
    {
        for (int i = 0; i < _flashes.Count; i++)
        {
            if (IsShowing(_flashes[i]))
            {
                Xor(_flashes[i].Flash);
            }
        }
    }

    private void Xor(ScreenFlash flash)
    {
        if (flash.Shape == FlashShape.PlayfieldInversion)
        {
            _video.InvertPlayfield();
        }
        else
        {
            _video.XorTile(flash.X, flash.Y, ScreenFlash.DiscRows);
        }
    }
}
