using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Saves;

namespace WorldDomination.Ultima.Two.Presentation;

public sealed partial class GameSession
{
    // U2-H2 (#267): which of the five eras a sign has been read in, as loaded from PLAYER.json when the world started. Kept up to date here and in the file whether or not the
    // ShowTimePeriod extra is on.
    private bool[] _periods = new bool[PlayerSidecar.EraCount];

    // U2-H7 (#300): the speed text shows for this long after a Ctrl+Left or Ctrl+Right off the rocket flight (the flight shows it all the time).
    private const double SpeedTextMicroseconds = 3_000_000;
    private double _speedTextLeft;
    private int _speedPressesSeen;
    private int _soundPressesSeen;
    private bool _rowMessageIsSound;

    // #302: NO SOUND DEVICE shows on row 24 for this long after the speaker device is seen failing (at start, or later). Not behind a setting: it appears only on a failure.
    private const double NoSoundTextMicroseconds = 3_000_000;
    private double _noSoundLeft;
    private bool _speakerWasWorking = true;
    private bool _noticeShown;
    private bool _noSoundPending;

    // The sidecar is kept by the player file when the host gave one (SidecarPlayerFile); without it the periods last for the run only.
    private void LoadPeriods(OverworldState world)
    {
        var record = world.ToPlayerRecord();
        _sidecar = (_playerFile as SidecarPlayerFile)?.GetSidecar(record) ?? PlayerSidecar.Create(record.Name);
        _markedAt = null;
        _periods = [.. Enumerable.Range(0, PlayerSidecar.EraCount).Select(_sidecar.IsPeriodKnown)];
    }

    // The era the character is in, or null off Earth (a planet number is in [49] while [6d] is not 0) and for an era the five do not name.
    private static int? CurrentPeriod(OverworldState world) => world.Destination == 0 && world.Era < PlayerSidecar.EraCount ? world.Era : null;

    // E on a sign marks the current era known and keeps it in the sidecar. A sidecar that cannot be read or written is left alone and the game goes on (U2-H1).
    private void RememberPeriod(OverworldState world)
    {
        if (CurrentPeriod(world) is not { } era || _periods[era])
        {
            return;
        }

        _periods[era] = true;
        if (_playerFile is SidecarPlayerFile file)
        {
            var record = world.ToPlayerRecord();
            if (file.GetSidecar(record).MarkPeriodKnown(era))
            {
                file.SaveSidecar(record);
            }
        }
    }

    // Called every frame: a Ctrl+Left or Ctrl+Right (a refused one too) starts the speed text and a Ctrl+S the sound text, the later one replacing the earlier, except on the title and the other
    // text screens, which have no row 24 to show them on.
    private void NoteSpeedPresses()
    {
        bool speed = _speed.Presses != _speedPressesSeen;
        bool sound = _keys.SoundPresses != _soundPressesSeen;
        if (!speed && !sound)
        {
            return;
        }

        _speedPressesSeen = _speed.Presses;
        _soundPressesSeen = _keys.SoundPresses;
        _rowMessageIsSound = sound;
        _speedTextLeft = _stage == Stage.Boot ? 0 : SpeedTextMicroseconds;
    }

    // Called every frame: the first frame that finds the device failed (a working one that fails, or one that never started) is held until the first frame past the title screen, which has no row 24, and then starts the notice.
    private void NoteSpeakerState()
    {
        bool working = Speaker?.IsWorking ?? true;
        if (!working && _speakerWasWorking)
        {
            _noSoundPending = true;
        }
        else if (working)
        {
            _noSoundPending = false;
        }

        _speakerWasWorking = working;
        if (_noSoundPending && _stage != Stage.Boot)
        {
            _noSoundPending = false;
            _noSoundLeft = NoSoundTextMicroseconds;
        }
    }

    // Row 24 under GOLD: on the world screen the symbol and name, a ? before the sign has been read, and nothing when the extra is off or on a planet; in the rocket flight (Stage.Space)
    // the speed (U2-H7, #300) when that extra is on; nothing on any other screen.
    private void ShowPeriod()
    {
        string? text = null;
        if (_enhancements.ShowTimePeriod && _stage == Stage.World && _world is { } world && CurrentPeriod(world) is { } era)
        {
            text = TimePeriodSymbols.RowText(era, _periods[era]);
        }

        if (_enhancements.ShowSpeed && _speedTextLeft > 0 && _rowMessageIsSound)
        {
            text = _keys.SoundOff ? " SOUND OFF" : " SOUND ON";
        }
        else if (_enhancements.ShowSpeed && (_stage == Stage.Space || _speedTextLeft > 0))
        {
            text = $"  SPEED {_speed.Level}";
        }

        if (_noSoundLeft > 0)
        {
            _window.ShowNoticeRow("NO SOUND DEVICE");
            _noticeShown = true;
            return;
        }

        if (_noticeShown)
        {
            _window.ShowNoticeRow(null);
            _noticeShown = false;
        }

        _window.ShowPeriodRow(text);
    }
}
