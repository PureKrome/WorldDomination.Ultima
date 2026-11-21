using System.Text;
using WorldDomination.Ultima.One.Domain.Saves;

namespace WorldDomination.Ultima.One.Domain.Gen;

/// <summary>Rules for creating a character, after the caller has selected a save slot.</summary>
public sealed class GenCreation(TimeProvider timeProvider)
{
    // GEN CS:4180..4194 translates extended DOS keys to these codes.
    public const char Left = '\x01';
    public const char Right = '\x02';
    public const char Up = '\x03';
    public const char Down = '\x04';

    // docs/exe/GEN.EXE.md; CS:0c2c (name), CS:106a (allocation).
    public const int MaxNameLength = 14;
    private const int InitialPoints = 30;
    private const int MinAllocation = 10;
    private const int MaxAllocation = 25;
    private const int Strength = 0;
    private const int Agility = 1;
    private const int Wisdom = 4;
    private const int Intelligence = 5;
    private const int AttributeCount = 6;
    private static readonly Encoding DosEncoding = CodePagesEncodingProvider.Instance.GetEncoding(437)
        ?? throw new InvalidOperationException("Code page 437 is unavailable.");

    private readonly int[] _attributes = new int[AttributeCount];
    private readonly byte[] _nameField = new byte[InitialPlayerRecord.NameFieldSize];
    private int _nameLength;

    public GenCreationStep Step { get; private set; }
    public int Slot { get; private set; }
    public int PointsRemaining { get; private set; }
    public int SelectedAttributeIndex { get; private set; }
    /// <summary>Strength, Agility, Stamina, Charisma, Wisdom, Intelligence, including applied bonuses.</summary>
    public ReadOnlySpan<int> Attributes => _attributes;
    /// <summary>Zero-based choice in DOS A-D order, or null until selected.</summary>
    public int? RaceIndex { get; private set; }
    /// <summary>Zero-based choice in DOS A-B order, or null until selected.</summary>
    public int? SexIndex { get; private set; }
    /// <summary>Zero-based choice in DOS A-D order, or null until selected.</summary>
    public int? ClassIndex { get; private set; }
    public string Name => DosEncoding.GetString(_nameField.AsSpan(0, _nameLength));
    public PlayerRecord? Record { get; private set; }

    /// <summary>Starts allocation for a one-based slot. Reuse this instance for the lifetime of GEN.</summary>
    public void Begin(int slot)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(slot, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(slot, 4);

        Slot = slot;
        ResetAllocation();
    }

    /// <summary>Accepts translated DOS keys (including CP437 bytes as char values). Returns true on a state change.</summary>
    public bool PressKey(char key)
    {
        // DOS uppercases only ASCII; name entry uses the original byte.
        char choice = key is >= 'a' and <= 'z' ? char.ToUpperInvariant(key) : key;
        switch (Step)
        {
            case GenCreationStep.Allocation:
                return Allocate(key);
            case GenCreationStep.Race when choice is >= 'A' and <= 'D':
                RaceIndex = choice - 'A';
                ApplyRaceBonus(choice);
                Step = GenCreationStep.Sex;
                return true;
            case GenCreationStep.Sex when choice is 'A' or 'B':
                SexIndex = choice - 'A';
                Step = GenCreationStep.Class;
                return true;
            case GenCreationStep.Class when choice is >= 'A' and <= 'D':
                ClassIndex = choice - 'A';
                ApplyClassBonus(choice);
                Step = GenCreationStep.Name;
                return true;
            case GenCreationStep.Name:
                return EditName(key);
            case GenCreationStep.Confirmation when choice == 'N':
                ResetAllocation();
                return true;
            case GenCreationStep.Confirmation
                when choice == 'Y' && RaceIndex is int race && SexIndex is int sex && ClassIndex is int characterClass:
                Record = InitialPlayerRecord.Create(
                    _nameField, race, sex, characterClass, _attributes, timeProvider.GetLocalNow());
                Step = GenCreationStep.Completed;
                return true;
            default:
                return false;
        }
    }

    private void ResetAllocation()
    {
        Array.Fill(_attributes, MinAllocation);
        SelectedAttributeIndex = 0;
        PointsRemaining = InitialPoints;
        RaceIndex = SexIndex = ClassIndex = null;
        // CS:0c98 / 0ce6 are the only name-field writes: typing and Enter.
        // Keep the backing bytes even when starting over or creating in another slot.
        _nameLength = 0;
        Record = null;
        Step = GenCreationStep.Allocation;
    }

    private bool Allocate(char key)
    {
        ref int attribute = ref _attributes[SelectedAttributeIndex];
        switch (key)
        {
            case Left when attribute > MinAllocation:
                attribute--;
                PointsRemaining++;
                return true;
            case Right when attribute < MaxAllocation && PointsRemaining > 0:
                attribute++;
                PointsRemaining--;
                return true;
            case Up:
                SelectedAttributeIndex = (SelectedAttributeIndex + AttributeCount - 1) % AttributeCount;
                return true;
            case Down:
                SelectedAttributeIndex = (SelectedAttributeIndex + 1) % AttributeCount;
                return true;
            case ' ' when PointsRemaining == 0:
                Step = GenCreationStep.Race;
                return true;
            case '\u001b':
                Step = GenCreationStep.Cancelled;
                return true;
            default:
                return false;
        }
    }

    private bool EditName(char key)
    {
        switch (key)
        {
            case Left or '\b' when _nameLength > 0:
                _nameLength--;
                return true;
            case '\r' when !string.IsNullOrWhiteSpace(Name):
                _nameField[_nameLength] = 0;
                Step = GenCreationStep.Confirmation;
                return true;
            // Unlike DOS, exclude DEL and require a nonblank name, as SaveSlot does.
            case >= ' ' and <= (char)byte.MaxValue and not '\x7f'
                when _nameLength < MaxNameLength && (key != ' ' || _nameLength > 0):
                _nameField[_nameLength++] = (byte)key;
                return true;
            default:
                return false;
        }
    }

    // GEN CS:07e2 and CS:0a91 apply bonuses directly, without the allocation cap.
    private void ApplyRaceBonus(char choice)
    {
        switch (choice)
        {
            case 'A': _attributes[Intelligence] += 5; break;
            case 'B': _attributes[Agility] += 5; break;
            case 'C': _attributes[Strength] += 5; break;
            case 'D':
                _attributes[Wisdom] += 10;
                _attributes[Strength] -= 5;
                break;
        }
    }

    private void ApplyClassBonus(char choice)
    {
        switch (choice)
        {
            case 'A':
                _attributes[Strength] += 10;
                _attributes[Agility] += 10;
                break;
            case 'B': _attributes[Wisdom] += 10; break;
            case 'C': _attributes[Intelligence] += 10; break;
            case 'D': _attributes[Agility] += 10; break;
        }
    }
}
