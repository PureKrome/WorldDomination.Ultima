using System.Globalization;
using WorldDomination.Ultima.One.Domain.Out.Dungeons;

namespace WorldDomination.Ultima.One.Domain.Out;

public sealed partial class OutSession
{
    private bool _aimTimedOut;

    /// <summary>
    /// The command line DOS has printed for the last command (a043 pieces joined, as ac0a ends the line). Lines that
    /// follow it are in <see cref="TurnMessages"/>. Texts that only the host knows (for example an unreadable save) are
    /// not part of it.
    /// </summary>
    public string CommandLine { get; private set; } = string.Empty;

    /// <summary>bdfb: the four status labels ("Hits:", "Food:", "Exp.:", "Coin:") at column 31, rows 21 to 24; the values follow at column 36.</summary>
    public IReadOnlyList<string> StatusLabels => [Text(0x26c6), Text(0x26cc), Text(0x26d2), Text(0x26d8)];

    /// <summary>456d: DS:0883 (" Level    ") from column 16 with the level two characters wide at column 23; null above ground.</summary>
    public string? DungeonLevelLabel => _dungeon is { } dungeon
        ? OverlayLevel(Text(OutText.LevelLabel), dungeon.Level)
        : null;

    private static string OverlayLevel(string label, int level)
    {
        label = label.PadRight(9);
        return label[..7] + level.ToString(CultureInfo.InvariantCulture).PadLeft(2) + label[9..];
    }

    /// <summary>3ce8: the facing name (DS:0863 to DS:087b, with their padding) printed from column 17; null above ground.</summary>
    public string? DungeonFacingLabel => _dungeon is { } dungeon
        ? Text(dungeon.Facing switch
        {
            OutDirection.West => OutText.FacingWest,
            OutDirection.East => OutText.FacingEast,
            OutDirection.North => OutText.FacingNorth,
            _ => OutText.FacingSouth
        })
        : null;

    private string Text(int offset) => _executable.TextAt(offset);

    // 10c2: DS:0228 and the short weapon name (DS:2804) of the readied weapon.
    private string AttackWords() => Text(OutText.AttackWith) + _itemNames.ShortWeaponName(_record.Weapon);

    // dungeon_search (5198): DS:0c3a and DS:0c4a, or DS:0220, on a line of their own.
    private DungeonCommandResult SearchDungeon(DungeonRun dungeon)
    {
        bool found = dungeon.Search();
        _turnMessages.Add(Text(OutText.ThouDostFindSpace) + Text(found ? OutText.SecretDoor : OutText.NoneLower));
        return found ? DungeonCommandResult.FoundDoor : DungeonCommandResult.FoundNothing;
    }

    // The command words of the dungeon commands: 4a82, 4acc, 4b16 and turn_around, 564b, 581a, 56f7, 0c52, 59d7, 7b63, 19ff.
    private string DungeonLine(DungeonCommand command, DungeonCommandResult result, int spell)
    {
        string climb = Text(OutText.KLimb);
        string open = Text(OutText.OpenWord) + Text(OutText.CoffinSuffix);
        string unlock = Text(OutText.UnlockWord) + Text(OutText.ChestSuffix);
        string level = (_dungeon?.Level ?? 0).ToString(CultureInfo.InvariantCulture);
        return command switch
        {
            DungeonCommand.Forward => Text(OutText.Forward) + (result == DungeonCommandResult.Blocked ? Text(OutText.PathBlocked) : ""),
            DungeonCommand.TurnLeft => Text(OutText.TurnLeft),
            DungeonCommand.TurnRight => Text(OutText.TurnRight),
            DungeonCommand.TurnAround => Text(OutText.TurnAround),
            DungeonCommand.Pass => Text(OutText.PassWord),
            DungeonCommand.Search => Text(OutText.Inform),
            DungeonCommand.Climb => result switch
            {
                DungeonCommandResult.NoLadder => climb + Text(OutText.UnlockWhat),
                DungeonCommandResult.Descended => climb + Text(OutText.DownToLevel) + level,
                DungeonCommandResult.Ascended => climb + Text(OutText.UpToLevel) + level,
                DungeonCommandResult.Exited => climb + Text(OutText.UpToLevel) + "0",
                _ => climb
            },
            DungeonCommand.Attack => result == DungeonCommandResult.CannotAttack ? AttackRefusal : AttackWords(),
            DungeonCommand.Open => result == DungeonCommandResult.NothingToOpen
                ? open + Text(OutText.NoneHere) : open,
            DungeonCommand.Unlock => result == DungeonCommandResult.NothingToOpen
                ? unlock + Text(OutText.NoneHere) : unlock,
            DungeonCommand.Cast => CastDungeonLine(result, spell),
            _ => ""
        };
    }

    // 19ff: DS:038e and the spell name; 13a8 then ends the line with the incantation of every spell that was cast.
    private string CastDungeonLine(DungeonCommandResult result, int spell)
    {
        string line = Text(OutText.CastWord) + _itemNames.Get(OutItemKind.Spell, spell);
        return spell == 0 || result == DungeonCommandResult.NoSpell ? line : line + _itemNames.Incantation(spell);
    }
}
