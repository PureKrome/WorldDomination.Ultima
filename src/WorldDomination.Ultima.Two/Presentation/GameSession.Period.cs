using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Saves;

namespace WorldDomination.Ultima.Two.Presentation;

public sealed partial class GameSession
{
    // U2-H2 (#267): which of the five eras a sign has been read in, as loaded from PLAYER.json when the world started. Kept up to date here and in the file whether or not the
    // ShowTimePeriod extra is on.
    private bool[] _periods = new bool[PlayerSidecar.EraCount];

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

    // Row 24 under GOLD: the symbol and name, a ? before the sign has been read, and nothing when the extra is off, in space, on a planet, or on any screen but the world.
    private void ShowPeriod()
    {
        string? text = null;
        if (_enhancements.ShowTimePeriod && _stage == Stage.World && _world is { } world && CurrentPeriod(world) is { } era)
        {
            text = TimePeriodSymbols.RowText(era, _periods[era]);
        }

        _window.ShowPeriodRow(text);
    }
}
