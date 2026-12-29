using WorldDomination.Ultima.Two.Domain.Boot;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Sound;

namespace WorldDomination.Ultima.Two.Domain.Idle;

/// <summary>
/// The wait at the <c>CMD:</c> prompt on maps 0 to 3 (<c>0887-08fd</c>): 64 passes of 256 empty key polls, each followed by a redraw of the view and a rotation of the animated
/// tiles, then an idle <c>PASS</c>. The caller reads the keys and stops calling <see cref="Advance"/> once it has one; the next prompt calls <see cref="Start"/>.
/// Evidence: docs/ultima2/exe/ULTIMAII-idle.md.
/// </summary>
/// <param name="cells">What the view shows.</param>
/// <param name="animation">The rotation of the animated tiles.</param>
public sealed class OverworldIdleLoop(MapViewCells cells, TileAnimation animation)
{
    private const byte PlaneAvatar = 0x26;

    private readonly MapViewCells _cells = cells ?? throw new ArgumentNullException(nameof(cells));
    private readonly TileAnimation _animation = animation ?? throw new ArgumentNullException(nameof(animation));
    private double _budget;
    private double _redrawLeft;

    /// <summary>The passes done since <see cref="Start"/>, 0 to 64: <c>[22]</c> less <c>0xc0</c>.</summary>
    public int Passes { get; private set; }

    /// <summary>
    /// The start of every prompt (<c>0887-089d</c>): the tiles rotate once, without a redraw, and both counters start again. A sleeping turn (<c>08a0</c>) comes after this, so it
    /// rotates the tiles too.
    /// </summary>
    public void Start()
    {
        _animation.Rotate();
        Passes = 0;
        _budget = 0;
        _redrawLeft = 0;
    }

    /// <summary>
    /// Lets time pass with no key. At the end of each 256 polls the view is rebuilt (<c>08e7</c>; this also renews the cells <c>[14]</c>-<c>[18]</c> the next step tests) and drawn,
    /// and only then do the tiles rotate (<c>08ea-08f6</c>), so a rotation shows one pass later.
    /// </summary>
    /// <param name="microseconds">The time since the last call.</param>
    /// <param name="world">The world on screen.</param>
    /// <param name="speed">The game speed; a change counts from the pass that is running.</param>
    /// <param name="soundOff">The flag <c>[54d]</c>: in the plane each pass waits for the engine sound <c>5ec7</c> (<c>08dc-08e3</c>), which is over at once when it is set.</param>
    /// <returns>True when the last pass is over: print <c>PASS</c> and take its food (<c>08ff-0933</c>). The time left over is dropped.</returns>
    public bool Advance(double microseconds, OverworldState world, GameSpeed speed, bool soundOff = false)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(microseconds);
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(speed);
        _budget += microseconds;
        while (true)
        {
            if (_budget < _redrawLeft)
            {
                return false;
            }

            if (Passes == IdleTiming.PassesPerIdle)
            {
                return true;
            }

            double polls = IdleTiming.PollMicroseconds(speed);
            if (world.AvatarTile == PlaneAvatar)
            {
                polls += SpeakerRoutines.Sequence5ec7(SpeakerConditions.From(speed, soundOff)).TotalInstructions * BootTiming.InstructionMicroseconds;
            }

            if (_budget < _redrawLeft + polls)
            {
                return false;
            }

            _budget -= _redrawLeft + polls;
            world.RefreshView();
            _redrawLeft = IdleTiming.RedrawMicroseconds(_cells.Redraw(world, _animation));
            _animation.Rotate();
            Passes++;
        }
    }
}
