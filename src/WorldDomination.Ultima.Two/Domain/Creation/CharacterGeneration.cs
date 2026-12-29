using WorldDomination.Ultima.Two.Domain.Boot;
using WorldDomination.Ultima.Two.Domain.Bugs;
using WorldDomination.Ultima.Two.Domain.Saves;
using WorldDomination.Ultima.Two.Domain.Text;

namespace WorldDomination.Ultima.Two.Domain.Creation;

/// <summary>
/// The <c>PLAYER GENERATION</c> screen of the <c>C</c> menu entry (<c>5498-59f3</c>): six two-digit attributes drawn from a pool of 90 points, then sex, race,
/// type, name and confirmation, ending in a 0x100-byte <c>PLAYER</c> record. Every step reads one key (<see cref="Step"/>); the screen is drawn on the
/// <see cref="TextScreen"/> it is given. All numbers are packed BCD. Evidence: docs/ultima2/exe/ULTIMAII-boot.md, "Character generation".
/// </summary>
public sealed class CharacterGeneration
{
    /// <summary>The 90 points to distribute, BCD (<c>54e6</c>: <c>MOV AL,0x90</c>).</summary>
    public const byte StartingPoints = 0x90;

    /// <summary>The smallest attribute a player may type, BCD 10 (<c>5a69</c>: <c>CMP AL,0xa</c>, <c>JC</c>; the byte is compared as a number, so 00-09 are refused).</summary>
    public const byte MinimumAttribute = 0x0a;

    /// <summary>The number of attributes typed (<c>56b9-5739</c>).</summary>
    public const int StatCount = 6;

    /// <summary>The longest name (the loop ends at <c>DI</c> = 12, <c>59b7</c>).</summary>
    public const int MaxNameLength = PlayerRecord.NameLength;

    /// <summary>The key that restarts the name: Backspace (<c>59a5</c>).</summary>
    public const byte Backspace = 0x08;

    /// <summary>The key that ends the name: Enter (<c>59a9</c>).</summary>
    public const byte Enter = 0x0d;

    // Record offsets (docs/ultima2/exe/ULTIMAII-state.md, "Record layout"); DS address minus 0x36.
    private const int SexOffset = 0x10;
    private const int ClassOffset = 0x11;
    private const int RaceOffset = 0x12;
    private const int EraOffset = 0x13;
    private const int FirstStatOffset = 0x15;
    private const int HitPointsOffset = 0x1b;
    private const int FoodOffset = 0x1d;
    private const int GoldOffset = 0x22;
    private const int StartXOffset = 0x24;
    private const int StartYOffset = 0x25;
    private const int SpeedOffset = 0x3e;

    // Sex bonuses (BCD): male adds 5 to Strength (5760-5766), female 10 to Charisma (5792-5795).
    private const byte MaleStrengthBonus = 0x05;
    private const byte FemaleCharismaBonus = 0x10;

    private const int StrengthIndex = 0;
    private const int AgilityIndex = 1;
    private const int CharismaIndex = 3;
    private const int WisdomIndex = 4;
    private const int IntelligenceIndex = 5;

    // Fixed values of a new character (59dc-59f3).
    private const byte StartPosition = 0x14;
    private const byte StartEra = 2;
    private const byte StartResource = 4;

    // Screen positions (set_cursor_xy arguments, column then row).
    private const int StatColumn = 26;
    private const int FirstStatRow = 4;
    private const int PointsColumn = 33;
    private const int PointsRow = 2;
    private const int ChoiceColumn = 20;
    private const int SexRow = 11;
    private const int RaceRow = 12;
    private const int ClassRow = 13;
    private const int NameRow = 14;
    private const int ConfirmColumn = 29;
    private const int ConfirmRow = 16;

    private const byte KeyZero = (byte)'0';
    private const byte KeyNine = (byte)'9';
    private const byte KeyOne = (byte)'1';
    private const byte KeyFour = (byte)'4';
    private const int DigitHighShift = 4;
    private const byte Bell = 0x07;

    private const string Title = "          PLAYER GENERATION :";
    private const string PointsLabel = "\r\n     POINTS LEFT TO DISTRIBUTE : ";
    private const string NameBlank = "               ";

    private const string Form =
        "\r\n           STRENGTH.......\r           AGILITY........\r           STAMINA........\r           CHARISMA.......\r" +
        "           WISDOM.........\r           INTELLIGENCE...\r\n                M/F-\r               RACE-\r" +
        "               TYPE-\r               NAME-\r\n          SATISFACTORY (Y/N)-\r\n        RACES:         TYPES:\r" +
        "         1-HUMAN        1-FIGHTER\r         2-ELF          2-CLERIC\r         3-DWARF        3-WIZARD\r" +
        "         4-HOBBIT       4-THIEF";

    private static readonly string[] SexTexts = ["MALE", "FEMALE"];
    private static readonly string[] RaceTexts = ["HUMAN", "ELF", "DWARF", "HOBBIT"];
    private static readonly string[] ClassTexts = ["FIGHTER", "CLERIC", "WIZARD", "THIEF"];

    // Per race (57c9-5879) and per type (589e-5953): the attribute index and the BCD amount added.
    private static readonly (int Stat, byte Amount)[] RaceBonus = [(IntelligenceIndex, 0x05), (AgilityIndex, 0x05), (StrengthIndex, 0x05), (WisdomIndex, 0x10)];
    private static readonly (int Stat, byte Amount)[] ClassBonus = [(StrengthIndex, 0x15), (WisdomIndex, 0x10), (IntelligenceIndex, 0x10), (AgilityIndex, 0x10)];

    private readonly byte[] _record;
    private readonly GameSpeed _speed;
    private readonly TextScreen _screen;
    private readonly OriginalBugs _bugs;
    private byte _points;
    private byte _firstDigit;
    private bool _haveFirstDigit;
    private int _nameLength;

    /// <summary>Starts the form (<c>5498</c>) on the record just read from a blank <c>PLAYER</c> file; the record's bytes are the starting buffer, as in the game.</summary>
    /// <param name="blank">The record read at <c>5444</c>; its first byte is 0.</param>
    /// <param name="speed">The speed <c>[74]</c>, which is written into the record's bytes 0x3e-0x3f because that word is part of the buffer.</param>
    /// <param name="screen">The screen the form is drawn on.</param>
    /// <param name="bugs">Which original bugs are fixed; null keeps them all (<see cref="OriginalBugs.Faithful"/>).</param>
    public CharacterGeneration(PlayerRecord blank, GameSpeed speed, TextScreen screen, OriginalBugs? bugs = null)
    {
        ArgumentNullException.ThrowIfNull(blank);
        ArgumentNullException.ThrowIfNull(speed);
        ArgumentNullException.ThrowIfNull(screen);
        _record = blank.ToBytes();
        _speed = speed;
        _screen = screen;
        _bugs = bugs ?? OriginalBugs.Faithful;
        Begin();
    }

    /// <summary>The step waiting for a key.</summary>
    public CreationPhase Phase { get; private set; }

    /// <summary>For <see cref="CreationPhase.Stats"/>: which attribute is being typed, 0 (Strength) to 5 (Intelligence).</summary>
    public int StatIndex { get; private set; }

    /// <summary>The points left to distribute, BCD (<c>[29]</c>).</summary>
    public byte PointsLeft => _points;

    /// <summary>The record as built so far (a copy); on <see cref="CreationPhase.Saved"/> it is the record written at <c>59ff</c>.</summary>
    public byte[] RecordBytes => (byte[])_record.Clone();

    /// <summary>The record written at <c>59ff</c> once <c>Y</c> was pressed; null before.</summary>
    public PlayerRecord? Saved { get; private set; }

    /// <summary>Gives the form the next key, as <c>get_key</c> returns it (letters already upper-case); a key a step does not accept is ignored, as in the game.</summary>
    public void Step(byte key)
    {
        switch (Phase)
        {
            case CreationPhase.Stats:
                StepStat(key);
                break;
            case CreationPhase.Sex:
                StepSex(key);
                break;
            case CreationPhase.Race:
                StepRace(key);
                break;
            case CreationPhase.Class:
                StepClass(key);
                break;
            case CreationPhase.Name:
                StepName(key);
                break;
            case CreationPhase.Confirm:
                StepConfirm(key);
                break;
            case CreationPhase.Saved:
            default:
                break;
        }
    }

    private void Begin()
    {
        _screen.Reset();
        _screen.Print(Title);
        _screen.Print(PointsLabel);
        _screen.Attribute = TextScreen.NumberAttribute;
        _points = StartingPoints;
        _screen.PrintBcd(_points);
        _screen.Attribute = TextScreen.WhiteAttribute;
        _screen.Print(Form);
        Phase = CreationPhase.Stats;
        StatIndex = 0;
        _haveFirstDigit = false;
        _screen.SetCursor(StatColumn, FirstStatRow);
    }

    private void StepStat(byte key)
    {
        if (key is < KeyZero or > KeyNine)
        {
            return;
        }

        _screen.PutChar(key);
        byte digit = (byte)(key - KeyZero);
        if (!_haveFirstDigit)
        {
            _firstDigit = (byte)(digit << DigitHighShift);
            _haveFirstDigit = true;
            return;
        }

        _haveFirstDigit = false;
        byte value = (byte)(_firstDigit + digit);
        _record[FirstStatOffset + StatIndex] = value;
        CheckStat(value);
    }

    private void CheckStat(byte value)
    {
        byte left = Bcd.Subtract(_points, value, out bool borrow);
        if (value < MinimumAttribute || borrow)
        {
            // 5a96: three BEL bytes are written as glyphs (INT 10h AH=9 does not beep), then 5498 clears the screen at once. The POP AX at 5a9d drops the return
            // address of the CALL 5a66, so the original's stack stays balanced however many entries are refused.
            _screen.PutChar(Bell);
            _screen.PutChar(Bell);
            _screen.PutChar(Bell);
            Begin();
            return;
        }

        _points = left;
        _screen.Attribute = TextScreen.NumberAttribute;
        _screen.SetCursor(PointsColumn, PointsRow);
        _screen.PrintBcd(_points);
        _screen.Attribute = TextScreen.WhiteAttribute;
        StatIndex++;
        if (StatIndex < StatCount)
        {
            _screen.SetCursor(StatColumn, FirstStatRow + StatIndex);
            return;
        }

        Phase = CreationPhase.Sex;
        _screen.SetCursor(ChoiceColumn, SexRow);
    }

    private void StepSex(byte key)
    {
        _record[SexOffset] = key;
        if (key == (byte)'M')
        {
            _screen.Print(SexTexts[0]);
            AddToStat(StrengthIndex, MaleStrengthBonus);
        }
        else if (key == (byte)'F')
        {
            _screen.Print(SexTexts[1]);
            AddToStat(CharismaIndex, FemaleCharismaBonus);
        }
        else
        {
            return;
        }

        Phase = CreationPhase.Race;
        _screen.SetCursor(ChoiceColumn, RaceRow);
    }

    private void StepRace(byte key)
    {
        _record[RaceOffset] = key;
        if (key is < KeyOne or > KeyFour)
        {
            _screen.SetCursor(ChoiceColumn, RaceRow);
            return;
        }

        int choice = key - KeyOne;
        _screen.Print(RaceTexts[choice]);
        AddToStat(RaceBonus[choice].Stat, RaceBonus[choice].Amount);
        SubtractKeyBase(RaceOffset);
        Phase = CreationPhase.Class;
        _screen.SetCursor(ChoiceColumn, ClassRow);
    }

    private void StepClass(byte key)
    {
        _record[ClassOffset] = key;
        if (key is < KeyOne or > KeyFour)
        {
            // 5929: the jump goes back to 5879, which subtracts '1' from the race byte again before it waits for a key (bugs row 8).
            if (!_bugs.FixRaceShift)
            {
                SubtractKeyBase(RaceOffset);
            }

            _screen.SetCursor(ChoiceColumn, ClassRow);
            return;
        }

        int choice = key - KeyOne;
        _screen.Print(ClassTexts[choice]);
        AddToStat(ClassBonus[choice].Stat, ClassBonus[choice].Amount);
        SubtractKeyBase(ClassOffset);
        Phase = CreationPhase.Name;
        BeginName();
    }

    private void StepName(byte key)
    {
        if (key == Backspace)
        {
            BeginName();
            return;
        }

        if (key == Enter)
        {
            EnterConfirm();
            return;
        }

        _screen.PutChar(key);
        _record[_nameLength] = key;
        _nameLength++;
        if (_nameLength >= MaxNameLength)
        {
            EnterConfirm();
        }
    }

    private void StepConfirm(byte key)
    {
        _screen.PutChar(key);
        if (key == (byte)'N')
        {
            Begin();
        }
        else if (key == (byte)'Y')
        {
            Save();
        }
        else
        {
            _screen.SetCursor(ConfirmColumn, ConfirmRow);
        }
    }

    private void BeginName()
    {
        _screen.SetCursor(ChoiceColumn, NameRow);
        _screen.Print(NameBlank);
        _screen.SetCursor(ChoiceColumn, NameRow);

        // 5991-599a: bytes 14 down to 1 are cleared; byte 0 is not (the loop stops when DI reaches 0; bugs row 9).
        int lowest = _bugs.FixNameFirstByte ? 0 : 1;
        for (int i = MaxNameLength + 2; i >= lowest; i--)
        {
            _record[i] = 0;
        }

        _nameLength = 0;
    }

    private void EnterConfirm()
    {
        Phase = CreationPhase.Confirm;
        _screen.SetCursor(ConfirmColumn, ConfirmRow);
    }

    private void Save()
    {
        _record[StartXOffset] = StartPosition;
        _record[StartYOffset] = StartPosition;
        _record[EraOffset] = StartEra;
        _record[HitPointsOffset] = StartResource;
        _record[FoodOffset] = StartResource;
        _record[GoldOffset] = StartResource;
        _record[SpeedOffset] = (byte)(_speed.Value & byte.MaxValue);
        _record[SpeedOffset + 1] = (byte)(_speed.Value >> 8);
        // The buffer is exactly RecordSize bytes, the only length TryRead accepts, so it cannot fail; the throw only guards a future change.
        Saved = PlayerRecord.TryRead(_record, out var record) && record is not null
            ? record
            : throw new InvalidOperationException("The record buffer is not a full PLAYER record.");
        Phase = CreationPhase.Saved;
    }

    // Adds a BCD amount to attribute 0-5 and redraws it at (26, 4 + n), as 5760, 5792, 57cf, 57fb, 5829, 585b and the type routines do.
    private void AddToStat(int stat, byte amount)
    {
        int offset = FirstStatOffset + stat;
        _record[offset] = Bcd.Add(_record[offset], amount);
        _screen.SetCursor(StatColumn, FirstStatRow + stat);
        _screen.PrintBcd(_record[offset]);
    }

    // 587a-587f and 5959: the stored key minus '1' (a byte subtraction, so it wraps).
    private void SubtractKeyBase(int offset) => _record[offset] = unchecked((byte)(_record[offset] - KeyOne));
}
