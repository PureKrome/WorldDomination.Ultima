namespace WorldDomination.Ultima.One.Domain.Out;

public sealed partial class OutSession
{
    // The command table at CS:8f13 jumps every handler back to 9054, so each of these takes a turn.
    private static bool IsOutsideCommand(char command) => command is 'H' or 'V' or 'G' or 'I' or 'K' or 'O' or 'U' or 'D';

    /// <summary>Whether <see cref="Interact"/> dispatches this key in the current zone (dungeon I, K, O and U use <see cref="NavigateDungeon"/>).</summary>
    private bool DispatchesInteraction(char command) =>
        command is 'B' or 'X' or 'R' or 'Z' or 'T' or 'S' or 'H' or 'V' or 'G'
        || (Zone != OutZone.Dungeon && IsOutsideCommand(command));

    // 5550 G)et: DS:0c25, DS:0c29 only in a town, DS:0235 and sound 1; a castle runs 54fb instead.
    private string? Get() => _interior is { Zone: OutZone.Castle } castle
        ? castle.Get(
            _record,
            _survival.Random,
            _itemNames,
            _turnMessages,
            Play)
        : Refuse(Text(OutText.GetWord) + (Zone == OutZone.Town ? Text(OutText.GetWhat) : "") + Text(OutText.Query));

    // 7cf2 U)nlock outside a dungeon: a castle runs 7c31, a town prints DS:0ce3, the overworld DS:0235.
    private string? Unlock() => _interior is { Zone: OutZone.Castle } castle
        ? castle.Unlock(_turnMessages, Play)
        : Refuse(Text(OutText.UnlockWord) + Text(Zone == OutZone.Town ? OutText.UnlockWhat : OutText.Query));

    private string Refuse(string text)
    {
        Play(CommandSound);
        return text;
    }

    // 564b I)nform outside a dungeon. The command line is DS:0c59; the answer follows on its own lines.
    private string Inform()
    {
        int location = _executable.LocationAt(Position);
        if (location != 0)
        {
            // Towns (below 33) are prefixed by DS:0c6b; castles and landmarks print only the name.
            string name = _executable.LocationName(location) ?? "";
            _turnMessages.Add(location < OutExecutable.FirstCastle ? Text(OutText.CityOfLower) + name : name);
        }
        else
        {
            byte terrain = RawMapTile(Position);
            if (terrain == OutMap.Water)
            {
                _turnMessages.Add(Text(OutText.AtSea));
            }
            else if (terrain == OutMap.Woods)
            {
                _turnMessages.Add(Text(OutText.InWoods));
            }
            else
            {
                _turnMessages.Add(Text(OutText.InLands));
                _turnMessages.Add(_executable.ContinentName(OutMap.Continent(Position)) ?? "");
            }
        }

        return Text(OutText.Inform);
    }
}
