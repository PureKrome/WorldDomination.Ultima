using WorldDomination.Ultima.One.Domain.Gen;

namespace WorldDomination.Ultima.One.Presentation;

public sealed partial class GameRunner
{
    private GenSession? _genSession;
    private GenCursor _genCursor = new();
    private long _genClockStart, _genNextPoll;
    private char? _genKey;
    private bool _genEchoed;

    /// <summary>Gets the GEN timer ticks processed since the GEN session started.</summary>
    public long ProcessedGenTicks { get; private set; }

    /// <summary>
    /// Runs GEN's key wait (39c5) for the timer ticks that are due. Each poll draws the next cursor frame and reads a key
    /// (413c). With no key it sleeps three ticks (3e5e). With a key it drops the rest of the type-ahead, erases the cursor,
    /// sleeps one tick and then returns the key to the screen that asked, which polls again at once.
    /// </summary>
    private void AdvanceGen(GenSession gen)
    {
        if (!ReferenceEquals(_genSession, gen))
        {
            _genSession = gen;
            _genCursor = new GenCursor();
            _genClockStart = Clock.Timestamp;
            _genNextPoll = ProcessedGenTicks = 0;
            _genKey = null;
            _genEchoed = false;
            Scene.GenCursorShape = -1;
            Scene.GenEcho = false;
        }

        long ticks = Clock.BiosTicksSince(_genClockStart);
        while (_genNextPoll <= ticks)
        {
            ProcessedGenTicks = _genNextPoll;
            if (_genKey is { } key)
            {
                if (!_genEchoed && gen.ConfirmsSave(key))
                {
                    // 0d50 prints "Yes" before the character is written; show it for a frame first.
                    _genEchoed = Scene.GenEcho = true;
                    _host.Present();
                    return;
                }

                _genKey = null;
                _genEchoed = Scene.GenEcho = false;
                _input.DeliverGenKey(key);
                if (Scene.Out is not null || !ReferenceEquals(Scene.Gen, gen))
                {
                    return;
                }
            }

            bool visible = Scene.GenText?.CursorCell(gen) is not null;
            _genCursor.Draw(visible);
            if (_input.TryPollGenKey(out char polled))
            {
                _genCursor.Erase(visible);
                _genKey = polled;
                _genNextPoll += GenCursor.KeyTicks;
            }
            else
            {
                _genNextPoll += GenCursor.IdleTicks;
            }

            if (Scene.GenCursorShape != _genCursor.Shape)
            {
                Scene.GenCursorShape = _genCursor.Shape;
                if (visible)
                {
                    _host.Redraw();
                }
            }
        }
    }
}
