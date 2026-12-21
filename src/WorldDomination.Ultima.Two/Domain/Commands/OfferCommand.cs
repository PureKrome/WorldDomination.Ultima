using System.Text;
using WorldDomination.Ultima.Two.Domain.Bugs;
using WorldDomination.Ultima.Two.Domain.Combat;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Talk;

namespace WorldDomination.Ultima.Two.Domain.Commands;

/// <summary>What <c>O</c>ffer waits for.</summary>
public enum OfferPrompt
{
    /// <summary>The command has ended.</summary>
    None,

    /// <summary>A digit 0-9: the gold in hundreds (<c>2028</c>).</summary>
    Digit
}

/// <summary>
/// The <c>O</c>ffer command (<c>cmd_O_offer</c>, <c>3c2e-3dbb</c>): gold for a person. <see cref="Start"/> runs it up to the question; <see cref="Answer"/> feeds the digit. After the direction (<c>2362</c>) the cell beside
/// the player is searched for a monster slot (<c>23e6</c>); nobody there prints <c>OFFER TO WHOM?</c> (<c>3c5c</c>). Otherwise the digit is read (<c>2028</c>, echoed with a new line) and paid from the gold <c>[58]:[59]</c>
/// as digit times 100 (<c>2052</c>: not enough gold prints <c>YOU DONT HAVE THAT MUCH!</c> and beeps; the gold is unchanged). The person's array 5 byte (<c>[slot + 1d7]</c>) then decides (<c>3c9d-3d7b</c>): without bit 7 set,
/// outside a town (<c>[4a]</c> 2) or outside era 3 the reply is <c>THANK YOU VERY MUCH!</c> and the gold is gone. In a town of era 3, object <c>0x81</c> with a digit of 5 or more gives the quick sword
/// (<c>[7f]</c> = 1, <c>ENILNO IS YOURS!</c>); object <c>0x82</c> with a digit of 5 or more says <c>EARN THE RING!</c> until the quest flag <c>[6c]</c> is set and then gives the ring (<c>[d6]</c> = 1, <c>THE RING IS YOURS!</c>);
/// object <c>0x83</c> gives one weapon 1 to 8 whatever the digit (<c>HERE TAKE THIS!</c>); any other object rolls <c>random and 7</c> and, below 6, raises attribute <c>[4b + roll]</c> by four times the digit
/// (<c>ALAKAZAM!</c>), else says <c>THANK YOU VERY MUCH!</c>. Weapon counts wrap at 99 (bugs row 20) and the attribute add has its own quirks (bugs row 21, <c>OriginalBugs.FixOfferAttributeGift</c>).
/// The direction key and the digit key are the host's. Evidence: docs/exe/ULTIMAII-commands.md.
/// </summary>
public sealed class OfferCommand
{
    /// <summary>The text at <c>3c31</c>.</summary>
    public const string Prompt = "OFFER GOLD DIRECT-";

    /// <summary>The text at <c>3c5f</c>.</summary>
    public const string ToWhom = "OFFER TO WHOM?";

    /// <summary>The text at <c>3c74</c>.</summary>
    public const string HowMuch = "HOW MUCH (*100) ? ";

    /// <summary>The text at <c>3cba</c>.</summary>
    public const string Thanks = "THANK YOU VERY MUCH!";

    /// <summary>The text at <c>3cf7</c>.</summary>
    public const string QuickSwordGiven = "ENILNO IS YOURS!";

    /// <summary>The text at <c>3d21</c>.</summary>
    public const string EarnTheRing = "EARN THE RING!";

    /// <summary>The text at <c>3d37</c>.</summary>
    public const string RingGiven = "THE RING IS YOURS!";

    /// <summary>The text at <c>3d6b</c>.</summary>
    public const string WeaponGiven = "HERE TAKE THIS!";

    /// <summary>The text at <c>3daf</c>.</summary>
    public const string Alakazam = "ALAKAZAM!";

    private const byte ObjectBit = 0x80;
    private const byte QuickSwordObject = 0x81;
    private const byte RingObject = 0x82;
    private const byte WeaponObject = 0x83;
    private const byte TownMap = 2;
    private const byte GiftEra = 3;
    private const byte LeastGiftDigit = 5;
    private const int ObjectArray = 5;
    private const int QuickSword = 9;
    private const int WeaponMask = 7;
    private const int AttributeRollLimit = 6;
    private const int AttributeAdditions = 4;
    private const byte LargestBcdByte = 0x99;

    private readonly StringBuilder _text = new();
    private readonly OverworldState _state;
    private readonly IRandomByte _random;
    private readonly OriginalBugs _bugs;
    private int _slot;

    private OfferCommand(OverworldState state, IRandomByte random, OriginalBugs bugs)
    {
        _state = state;
        _random = random;
        _bugs = bugs;
    }

    /// <summary>What the command waits for.</summary>
    public OfferPrompt Prompting { get; private set; }

    /// <summary>How the command ended; <see cref="CommandEnd.Completed"/> until it ends in a beep.</summary>
    public CommandEnd End { get; private set; }

    /// <summary>Starts the command towards <paramref name="direction"/> (the key <c>2362</c> read).</summary>
    public static OfferCommand Start(OverworldState state, Direction direction, IRandomByte random, OriginalBugs? bugs = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(random);
        var command = new OfferCommand(state, random, bugs ?? OriginalBugs.Faithful);
        command.Run(direction);
        return command;
    }

    /// <summary>Returns the text printed since the last call.</summary>
    public string TakeText()
    {
        string text = _text.ToString();
        _text.Clear();
        return text;
    }

    /// <summary>Gives the command the digit key (<c>'0'</c>-<c>'9'</c>) it waits for; other keys are ignored (<c>2031-2037</c>).</summary>
    public void Answer(byte key)
    {
        if (Prompting != OfferPrompt.Digit || key is < (byte)'0' or > (byte)'9')
        {
            return;
        }

        Prompting = OfferPrompt.None;
        _text.Append((char)key).Append('\n');
        Pay((byte)(key - '0'));
    }

    private void Run(Direction direction)
    {
        (int dx, int dy) = DirectionStep.Of(direction);
        _text.Append(Prompt).Append(DirectionStep.Word(direction)).Append('\n');
        _slot = PlayerAttack.FindSlot(_state.Monsters, (byte)(_state.X + dx), (byte)(_state.Y + dy));
        if (_slot == 0)
        {
            _text.Append(ToWhom);
            return;
        }

        _text.Append(HowMuch);
        Prompting = OfferPrompt.Digit;
    }

    private void Pay(byte digit)
    {
        // 3c8a-3c92: [27] is the digit, [28] is 0; 2052 pays [27] * 100 from the gold and fails without changing it.
        if (!Gold.TryPay(_state.PlayerBytes, digit, 0))
        {
            _text.Append(TalkTexts.NotEnoughGold);
            End = CommandEnd.Beeped;
            return;
        }

        byte target = _state.Monsters[ObjectArray, _slot];
        bool giver = (target & ObjectBit) != 0 && _state.MapNumber == TownMap && _state.Era == GiftEra;
        if (!giver)
        {
            _text.Append(Thanks);
            return;
        }

        switch (target)
        {
            case QuickSwordObject:
                Gift(digit, QuickSwordGift);
                break;
            case RingObject:
                Gift(digit, RingGift);
                break;
            case WeaponObject:
                WeaponGift();
                break;
            default:
                AttributeGift(digit);
                break;
        }
    }

    private void Gift(byte digit, Action give)
    {
        if (digit < LeastGiftDigit)
        {
            _text.Append(Thanks);
            return;
        }

        give();
    }

    private void QuickSwordGift()
    {
        _text.Append(QuickSwordGiven);
        _state.PlayerBytes[CommandOffsets.Weapons + QuickSword] = 1;
    }

    private void RingGift()
    {
        if (_state.PlayerBytes[CommandOffsets.QuestFlag] == 0)
        {
            _text.Append(EarnTheRing);
            return;
        }

        _text.Append(RingGiven);
        _state.PlayerBytes[CommandOffsets.Ring] = 1;
    }

    private void WeaponGift()
    {
        int weapon = (_random.Next() & WeaponMask) + 1;
        byte[] record = _state.PlayerBytes;
        record[CommandOffsets.Weapons + weapon] = FoundCounter.Increment(record[CommandOffsets.Weapons + weapon], _bugs.FixFoundCounterWrap);
        _text.Append(WeaponGiven);
    }

    private void AttributeGift(byte digit)
    {
        int roll = _random.Next() & WeaponMask;
        if (roll >= AttributeRollLimit)
        {
            _text.Append(Thanks);
            return;
        }

        byte[] record = _state.PlayerBytes;
        int offset = CommandOffsets.Strength + roll;
        if (_bugs.FixOfferAttributeGift)
        {
            record[offset] = CappedSum(record[offset], digit);
        }
        else
        {
            // 3d8f-3da8: CLC, then four ADC AL,[27] with a DAA each; the carry of one step is added by the next.
            byte value = record[offset];
            bool carry = false;
            for (int i = 0; i < AttributeAdditions; i++)
            {
                value = BcdSum.Add(value, digit, carry, out carry);
            }

            record[offset] = value;
        }

        _text.Append(Alakazam);
    }

    private static byte CappedSum(byte attribute, byte digit)
    {
        int tens = (attribute >> 4) * 10;
        int sum = tens + (attribute & 0x0f) + (AttributeAdditions * digit);
        return sum > 99 ? LargestBcdByte : (byte)(((sum / 10) << 4) | (sum % 10));
    }
}
