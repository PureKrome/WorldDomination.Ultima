using WorldDomination.Ultima.Two.Domain.Idle;
using WorldDomination.Ultima.Two.Domain.Sound;

namespace WorldDomination.Ultima.Two.Presentation;

/// <summary>
/// The map view and the wait at the <c>CMD:</c> prompt on maps 0 to 3 (<c>0887-08fd</c>): what the view shows, the rotation of water and force field, and the idle
/// <c>PASS</c>. Evidence: docs/ultima2/exe/ULTIMAII-idle.md.
/// </summary>
public sealed partial class GameSession
{
    // One of each for the life of the session: nothing resets the rotation.
    private readonly TileAnimation _animation = new();
    private readonly MapViewCells _cells = new();
    private OverworldIdleLoop? _idleLoop;

    private OverworldIdleLoop IdleLoop => _idleLoop ??= new(_cells, _animation);

    // 5ab1's drawing half: the cells that changed, and all water and force field.
    private void RedrawView(bool freezeWater = false) => _cells.Redraw(_world!, _animation, freezeWater);

    private void WaitAtPrompt(double microseconds)
    {
        var world = _world!;
        int before = IdleLoop.Passes;
        bool over = IdleLoop.Advance(microseconds, world, _speed, _keys.SoundOff);

        // 08dc-08e3: in the plane every pass also sounds the engine.
        if (world.AvatarTile == PlaneAvatar)
        {
            for (int pass = before; pass < IdleLoop.Passes; pass++)
            {
                Sound(SpeakerSound.Sequence5ec7);
                FlushSounds();
            }
        }

        if (over)
        {
            PassWithFood();
        }
    }
}
