using System.Text;
using WorldDomination.Ultima.Two.Domain.Bugs;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Saves;

namespace WorldDomination.Ultima.Two.Domain.Talk;

/// <summary>
/// The <c>T</c>alk command (<c>cmd_T_transact</c>, <c>4050-42f1</c>) with the shops, the pub, the hint seller, the TLK people and the hit-point priest it leads to.
/// <see cref="Start"/> runs the command up to its first question; <see cref="Answer"/> feeds the key the question waits for; <see cref="TakeText"/> returns what the
/// original prints in between. The direction key poll (<c>2362</c>, with its time-out), the delays and the screen refresh are the host's. Evidence: docs/ultima2/exe/ULTIMAII-talk.md.
/// </summary>
public sealed partial class TalkSession
{
    private const byte ShopkeeperTile = 0x68;
    private const byte CounterTile = 0x7c;
    private const byte SignBit = 0x80;
    private const byte ObjectTlkBase = 0x80;
    private const byte QuestObject = 0x81;
    private const byte QuestDestination = 9;
    private const byte QuestMap = 3;
    private const byte HitPointPriestTile = 0x6c;
    private const int HighestSlot = MonsterBlock.SlotCount - 1;
    private const int XArray = 0;
    private const int YArray = 1;
    private const int TileArray = 3;
    private const int ObjectArray = 5;
    private const int TownMap = 2;
    private const int QuadrantSize = 0x20;
    private const int NameFieldLength = 13;
    private const int CharacterMask = 0x7f;
    private const int FirstDigit = '0';
    private const int LastDigit = '9';
    private const int LowerA = 'a';
    private const int LowerZ = 'z';
    private const int UpperCaseBit = 0xdf;
    private const byte YesKey = (byte)'Y';
    private const int NibbleShift = 4;
    private const int LowNibbleMask = 0x0f;
    private const byte DigitZone = 0x30;

    private readonly StringBuilder _text = new();
    private readonly OverworldState _state;
    private readonly IRandomByte _random;
    private readonly OriginalBugs _bugs;
    private Action<byte>? _onKey;

    private TalkSession(OverworldState state, IRandomByte random, OriginalBugs bugs)
    {
        _state = state;
        _random = random;
        _bugs = bugs;
    }

    /// <summary>What the session waits for.</summary>
    public TalkPrompt Prompt { get; private set; }

    /// <summary>How the command ended; <see cref="TalkEnd.None"/> while it runs.</summary>
    public TalkEnd End { get; private set; }

    /// <summary>True after a <c>TLK</c> person spoke: the original pauses before the command ends (<c>4211-4221</c>).</summary>
    public bool PausesBeforeEnd { get; private set; }

    /// <summary>
    /// The conversation this command held, for the host's conversation log (U2-H4): the person and the text they said, or null when the command was not a conversation (a shop, the pub,
    /// a direction with no one in it); the clue seller counts once a clue is bought (after the digit is answered). The person is the game's role (<see cref="TalkPeople"/>) or <c>PERSON n</c> for string <c>n</c> of the map's talk file.
    /// </summary>
    public Conversation? Heard { get; private set; }

    private byte[] Record => _state.PlayerBytes;

    /// <summary>Starts the command towards <paramref name="direction"/> (the key <c>2362</c> read).</summary>
    public static TalkSession Start(OverworldState state, Direction direction, IRandomByte random, OriginalBugs? bugs = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(random);
        var session = new TalkSession(state, random, bugs ?? OriginalBugs.Faithful);
        session.Run(direction);
        return session;
    }

    /// <summary>Returns the text printed since the last call.</summary>
    public string TakeText()
    {
        string text = _text.ToString();
        _text.Clear();
        return text;
    }

    /// <summary>
    /// Gives the session the key it waits for. A digit prompt ignores keys other than <c>0</c>-<c>9</c> and echoes the digit and a new line (<c>2028</c>);
    /// a key prompt takes the key, with <c>a</c>-<c>z</c> upper-cased (<c>4fd3-4fdb</c>).
    /// </summary>
    public void Answer(byte key)
    {
        if (Prompt == TalkPrompt.None || _onKey is null)
        {
            return;
        }

        if (Prompt == TalkPrompt.Digit)
        {
            if (key is < FirstDigit or > LastDigit)
            {
                return;
            }

            Append((char)key);
            NewLineText();
            Action<byte> digitHandler = _onKey;
            Ask(TalkPrompt.None, null);
            digitHandler((byte)(key - FirstDigit));
            return;
        }

        byte upper = key is >= LowerA and <= LowerZ ? (byte)(key & UpperCaseBit) : key;
        Action<byte> handler = _onKey;
        Ask(TalkPrompt.None, null);
        handler(upper);
    }

    private static string BcdText(byte value) =>
        new([(char)((value >> NibbleShift) | DigitZone), (char)((value & LowNibbleMask) | DigitZone)]);

    private void Run(Direction direction)
    {
        (int dx, int dy) = direction switch
        {
            Direction.North => (0, -1),
            Direction.South => (0, 1),
            Direction.East => (1, 0),
            _ => (-1, 0)
        };
        Append(TalkTexts.Command);
        Append(direction switch
        {
            Direction.North => TalkTexts.North,
            Direction.South => TalkTexts.South,
            Direction.East => TalkTexts.East,
            _ => TalkTexts.West
        });
        NewLineText();
        if (_state.MapNumber == 0)
        {
            Funny();
            return;
        }

        byte targetX = (byte)(_state.X + dx);
        byte targetY = (byte)(_state.Y + dy);
        int slot = FindSlot(targetX, targetY);
        if (slot == 0)
        {
            Shop(targetX, targetY, dx, dy);
        }
        else
        {
            Person(slot);
        }
    }

    private int FindSlot(byte x, byte y)
    {
        for (int slot = HighestSlot; slot > 0; slot--)
        {
            if (_state.Monsters[TileArray, slot] != 0 && _state.Monsters[XArray, slot] == x && _state.Monsters[YArray, slot] == y)
            {
                return slot;
            }
        }

        return 0;
    }

    private void Shop(byte x, byte y, int dx, int dy)
    {
        // 407c-40a3: the tile in front must be a sign-bit tile or the counter, and the one behind it the shopkeeper. The reads past the map are refused (D16).
        if (!WorldMap.Contains(x, y))
        {
            Finish(TalkEnd.Refused);
            return;
        }

        byte tile = _state.Map.TileAt(x, y);
        if (tile < SignBit && tile != CounterTile)
        {
            Funny();
            return;
        }

        byte beyondX = (byte)(x + dx);
        byte beyondY = (byte)(y + dy);
        if (!WorldMap.Contains(beyondX, beyondY))
        {
            Finish(TalkEnd.Refused);
            return;
        }

        if (_state.Map.TileAt(beyondX, beyondY) != ShopkeeperTile)
        {
            Funny();
            return;
        }

        bool west = _state.X < QuadrantSize;
        bool north = _state.Y < QuadrantSize;
        bool town = _state.MapNumber == TownMap;
        if (west && north)
        {
            if (town)
            {
                Weapons();
            }
            else
            {
                HintSeller();
            }
        }
        else if (west)
        {
            if (town)
            {
                Pub();
            }
            else
            {
                Wizard();
            }
        }
        else if (north)
        {
            if (town)
            {
                Armour();
            }
            else
            {
                Food();
            }
        }
        else if (town)
        {
            Transport();
        }
        else
        {
            Cleric();
        }
    }

    private void Person(int slot)
    {
        byte objectByte = _state.Monsters[ObjectArray, slot];
        if (objectByte >= ObjectTlkBase)
        {
            if (!TlkText.TryGet(_state.Talk, objectByte - ObjectTlkBase, out string text))
            {
                Finish(TalkEnd.Refused);
                return;
            }

            Append(text);
            Heard = new Conversation(TalkPeople.TalkFilePerson(objectByte - ObjectTlkBase), text);
            PausesBeforeEnd = true;
            if (_state.Destination == QuestDestination && _state.MapNumber == QuestMap && objectByte == QuestObject)
            {
                Record[TalkOffsets.QuestFlag] = 1;
            }

            Finish(TalkEnd.Normal);
            return;
        }

        byte tile = _state.Monsters[TileArray, slot];
        string? line = tile switch
        {
            0x60 => TalkTexts.Guard,
            0x64 => TalkTexts.Jester,
            ShopkeeperTile => TalkTexts.Merchant,
            0xf0 => TalkTexts.Fighter,
            0xf4 => TalkTexts.Cleric,
            0xf8 => TalkTexts.Wizard,
            0xfc => TalkTexts.Thief,
            _ => null
        };
        if (tile == HitPointPriestTile)
        {
            int printed = _text.Length;
            Priest();
            Heard = new Conversation(TalkPeople.HitPointPriest, _text.ToString(printed, _text.Length - printed));
        }
        else if (line is null)
        {
            Funny();
        }
        else
        {
            Append(line);
            Heard = new Conversation(TalkPeople.Role(tile)!, line);
            Finish(TalkEnd.Normal);
        }
    }

    private void Priest()
    {
        Append(TalkTexts.PriestWelcome);
        Append(Name());
        Append(TalkTexts.PriestTribute);
        if (!Pay(0, 0x50))
        {
            return;
        }

        Append(TalkTexts.PriestRaise);
        byte hitPoints = Record[PlayerOffsets.HitPoints];
        byte raise = hitPoints < 0x50 ? (byte)3 : hitPoints < 0x75 ? (byte)2 : hitPoints < 0x99 ? (byte)1 : (byte)0;
        Append(BcdText(raise));
        Append(BcdText(0));
        Record[PlayerOffsets.HitPoints] = BcdSum.Add(hitPoints, raise, carryIn: false, out _);
        Finish(TalkEnd.Normal);
    }

    private string Name()
    {
        var builder = new StringBuilder();
        for (int i = 0; i < NameFieldLength && Record[i] != 0; i++)
        {
            builder.Append((char)(Record[i] & CharacterMask));
        }

        return builder.ToString();
    }

    private void Funny()
    {
        Append(TalkTexts.FunnyNoResponse);
        Finish(TalkEnd.Normal);
    }

    private void Finish(TalkEnd end)
    {
        End = end;
        Ask(TalkPrompt.None, null);
    }

    private void Ask(TalkPrompt prompt, Action<byte>? onKey)
    {
        Prompt = prompt;
        _onKey = onKey;
    }

    private void Append(string text) => _text.Append(text);

    private void Append(char text) => _text.Append(text);

    private void NewLineText() => _text.Append('\n');

    private (byte High, byte Low) PriceOf(int item) =>
        ShopPrice.Of(item, Record[TalkOffsets.Charisma], Record[TalkOffsets.Intelligence]);

    private bool Pay(byte high, byte low)
    {
        if (Gold.TryPay(Record, high, low))
        {
            return true;
        }

        Append(TalkTexts.NotEnoughGold);
        Finish(TalkEnd.NotEnoughGold);
        return false;
    }

    private void AppendPrice((byte High, byte Low) price)
    {
        Append(BcdText(price.High));
        Append(BcdText(price.Low));
    }
}
