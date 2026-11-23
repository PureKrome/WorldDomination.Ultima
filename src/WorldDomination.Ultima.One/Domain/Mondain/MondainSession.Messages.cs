using WorldDomination.Ultima.One.Domain.Out;

namespace WorldDomination.Ultima.One.Domain.Mondain;

public sealed partial class MondainSession
{
    private const int SoundFlagOffset = 0x38;
    private readonly List<int> _sounds = [];
    private readonly List<string> _messages = [];
    private readonly string[] _log = ["", "", "", ""];

    /// <summary>The lines the last command printed, in DOS order (each ends a 3b46 call).</summary>
    public IReadOnlyList<string> Messages => _messages;

    /// <summary>
    /// The four-row message area (rows 21-24, text from column 1). 3c7c scrolls it after every line, so the last
    /// row is the pending line and is empty between commands.
    /// </summary>
    public IReadOnlyList<string> Log => _log;

    /// <summary>The Attack prompt that stays on screen while the direction is read (0a0d).</summary>
    public string AttackPrompt => Text(MondainText.AttackWith) + (_arena.WeaponShortName(ReadiedWeapon) ?? string.Empty)
        + Text(MondainText.Colon);

    /// <summary>The Cast prompt that stays on screen while the direction is read (0ed3 then 0d08, 0b07, 0be4).</summary>
    public string CastPrompt => Text(MondainText.Cast) + (_arena.SpellName(ReadiedSpell) ?? string.Empty)
        + Text(MondainText.Colon);

    /// <summary>The prompt left by the R command before the item class and the item are chosen (43c8, 4341-439b).</summary>
    public string ReadyPromptFor(MondainEquipment? equipment) => equipment is null
        ? Text(MondainText.ReadyPrompt)
        : ReadyPrefix() + Text(equipment switch
        {
            MondainEquipment.Weapon => MondainText.ReadyWeapon,
            MondainEquipment.Armour => MondainText.ReadyArmour,
            _ => MondainText.ReadySpell
        });

    /// <summary>R then a class key (43c8): the first six columns of the prompt stay, the rest is erased (3123).</summary>
    private string ReadyPrefix()
    {
        string prompt = Text(MondainText.ReadyPrompt);
        return prompt[..Math.Min(prompt.Length, MondainText.ReadyPrefixLength)];
    }

    /// <summary>R followed by a key that is not W, A or S, or by no key at all (43c8): prints "nothing".</summary>
    public MondainAction CancelReady() => Dispatch(() =>
    {
        Print(ReadyPrefix());
        Line(MondainText.ReadyNothing);
        return MondainAction.Cancelled;
    });

    /// <summary>Answers a command letter with its refusal and sound (1194-124e). Hyperjump also lights the gem (2192).</summary>
    public MondainAction Refuse(MondainRefusal refusal) => Dispatch(() =>
    {
        if (refusal is MondainRefusal.Steal or MondainRefusal.Transact)
        {
            Line(refusal == MondainRefusal.Steal ? MondainText.StealWatching : MondainText.TransactWont);
        }

        Line(MondainText.Refusal(refusal));
        if (refusal == MondainRefusal.Hyperjump)
        {
            _glow = 1;
        }

        Play(1); // 117e.
        return MondainAction.Refused;
    });

    /// <summary>I)nform (1124): the hint depends on whether the gem has been destroyed.</summary>
    public MondainAction Inform() => Dispatch(() =>
    {
        Print(MondainText.InformAndSearch);
        if (!GemDestroyed)
        {
            Line(MondainText.LooksLike);
            Line(MondainText.CreatingEvil);
            Line(MondainText.GemWord);
        }
        else
        {
            Line(MondainText.Empty);
            Line(MondainText.AuraDoth);
            Line(MondainText.AuraDiminished);
            Line(MondainText.AuraAbsence);
        }

        return MondainAction.Informed;
    });

    /// <summary>N)oise toggles the record's sound flag (0576).</summary>
    public MondainAction Noise() => Dispatch(() =>
    {
        Print(MondainText.Noise);
        bool wasOn = Read(SoundFlagOffset) != 0;
        Write(SoundFlagOffset, wasOn ? 0 : 1);
        Line(wasOn ? MondainText.Off : MondainText.On);
        return MondainAction.NoiseToggled;
    });

    /// <summary>Any key that is not in the command table (055f); Escape takes this path too.</summary>
    public MondainAction Unrecognized() => Dispatch(() =>
    {
        Line(MondainText.Huh);
        Play(1); // 055f.
        return MondainAction.Unrecognized;
    });

    /// <summary>Returns and clears the sound routine ids (OUT's table) requested since the last call.</summary>
    public IReadOnlyList<int> TakeSounds()
    {
        int[] sounds = [.. _sounds];
        _sounds.Clear();
        return sounds;
    }

    // 053d: nothing is requested while the record's sound flag (word 0x38, DS:2090) is zero.
    private void Play(int id)
    {
        if (Read(SoundFlagOffset) != 0)
        {
            _sounds.Add(id);
        }
    }

    private string Text(int offset) => _arena.Message(offset) ?? string.Empty;

    // 30f2: print without ending the line.
    private void Print(int offset) => Print(Text(offset));
    private void Print(string text) => _log[^1] += text;
    private void PrintNumber(int value) => Print(((ushort)value).ToString(System.Globalization.CultureInfo.InvariantCulture));

    // 3b46: print, then 3c7c scrolls the message area up one row.
    private void Line(int offset) => Line(Text(offset));

    private void Line(string text)
    {
        string line = _log[^1] + text;
        _messages.Add(line);
        Array.Copy(_log, 1, _log, 0, _log.Length - 1);
        _log[^2] = line;
        _log[^1] = string.Empty;
        ScrollMarks();
    }

    private string Direction(OutDirection direction) => _arena.DirectionName((int)direction) ?? string.Empty;
}
