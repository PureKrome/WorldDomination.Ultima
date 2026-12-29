using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Saves;

namespace WorldDomination.Ultima.One.Domain.Gen;

public sealed class GenSession(GenHandoff entry, Func<int, SaveSlot> readSlot)
{
    private const char Escape = '\u001b';
    private readonly SaveSlot[] _slots = new SaveSlot[PlayerSlotStorage.SlotCount];
    private readonly PlayerSlotStorage? _storage;
    private SlotReplacementSnapshot? _replacement;
    public GenScreen Screen { get; private set; }
    public VideoAdapter Adapter => entry.Adapter;
    public OutHandoff? Handoff { get; private set; }
    public ReadOnlySpan<SaveSlot> Slots => _slots;
    public bool HasCharacters { get; private set; }
    public bool HasSlotProblems { get; private set; }
    public GenCreation Creation { get; } = new(TimeProvider.System);
    public int ReplacementSlot => _replacement?.Slot ?? 0;
    public string? SaveProblem { get; private set; }

    public GenSession(GenHandoff entry, PlayerSlotStorage storage, TimeProvider? timeProvider = null)
        : this(entry, storage.ReadSlot)
    {
        _storage = storage;
        Creation = new(timeProvider ?? TimeProvider.System);
    }

    // Key values and branches traced in docs/ultima1/exe/GEN.EXE.md.
    public bool PressKey(char key)
    {
        switch (Screen)
        {
            case GenScreen.MainMenu when key is 'a' or 'A':
                RefreshSlots();
                int free = Array.IndexOf(_slots, default);
                if (free < 0)
                {
                    Screen = GenScreen.ReplacementSelection;
                }
                else
                {
                    BeginCreation(free + 1);
                }

                return true;
            case GenScreen.MainMenu when key is 'b' or 'B':
                RefreshSlots();
                Screen = GenScreen.CharacterSelection;
                return true;
            case GenScreen.CharacterSelection or GenScreen.ReplacementSelection when key == Escape:
                Screen = GenScreen.MainMenu;
                return true;
            case GenScreen.CharacterSelection when key == '\r' && !HasCharacters && !HasSlotProblems:
                BeginCreation(1);
                return true;
            case GenScreen.CharacterSelection when key is >= '1' and <= '4':
                if (_slots[key - '1'].Name is null)
                {
                    return false;
                }

                Handoff = new OutHandoff(Adapter, key - '0');
                Screen = GenScreen.OutHandoff;
                return true;
            case GenScreen.OutHandoff when key == Escape:
                Handoff = null;
                Screen = GenScreen.MainMenu;
                return true;
            case GenScreen.ReplacementSelection when key is >= '1' and <= '4':
                ShowReplacementConfirmation(key - '0');
                return true;
            case GenScreen.ReplacementConfirmation when key is 'n' or 'N' or Escape:
                _replacement = null;
                RefreshSlots();
                Screen = GenScreen.ReplacementSelection;
                return true;
            case GenScreen.ReplacementConfirmation when key is 'y' or 'Y':
                BeginCreation(ReplacementSlot, _replacement);
                return true;
            case GenScreen.Creation:
                return PressCreationKey(key);
            case GenScreen.SaveError when key == '\r':
                SaveProblem = null;
                Screen = GenScreen.MainMenu;
                return true;
            default:
                return false;
        }
    }

    /// <summary>Whether this key is the Y that 0d50 accepts at the save prompt, after which it prints the echo and saves.</summary>
    /// <param name="key">The DOS key.</param>
    /// <returns>True when the key confirms the save.</returns>
    public bool ConfirmsSave(char key) =>
        Screen == GenScreen.Creation && Creation.Step == GenCreationStep.Confirmation && key is 'y' or 'Y';

    private void RefreshSlots()
    {
        HasCharacters = false;
        HasSlotProblems = false;
        for (int i = 0; i < _slots.Length; i++)
        {
            var slot = readSlot(i + 1);
            _slots[i] = slot;
            HasCharacters |= slot.Name is not null;
            HasSlotProblems |= slot.Problem is not null;
        }
    }

    private void ShowReplacementConfirmation(int slot)
    {
        try
        {
            var storage = _storage ?? throw new IOException("Save writing is not available.");
            _replacement = storage.CaptureReplacement(slot);
            _slots[slot - 1] = _replacement.Entry;
            Screen = GenScreen.ReplacementConfirmation;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ShowSaveError(ex);
        }
    }

    private void BeginCreation(int slot, SlotReplacementSnapshot? replacement = null)
    {
        _replacement = replacement;
        Creation.Begin(slot);
        Screen = GenScreen.Creation;
    }

    private bool PressCreationKey(char key)
    {
        if (!Creation.PressKey(key))
        {
            return false;
        }

        if (Creation.Step == GenCreationStep.Cancelled)
        {
            _replacement = null;
            Screen = GenScreen.MainMenu;
        }
        else if (Creation.Record is { } record)
        {
            try
            {
                var storage = _storage ?? throw new IOException("Save writing is not available.");
                var disposition = _replacement is null ? SlotWriteDisposition.CreateNew : SlotWriteDisposition.ReplaceConfirmed;
                storage.WriteSlot(Creation.Slot, record, disposition, _replacement);
                _replacement = null;
                Screen = GenScreen.MainMenu;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                ShowSaveError(ex);
            }
        }
        return true;
    }

    private void ShowSaveError(Exception ex)
    {
        _replacement = null;
        SaveProblem = ex.Message;
        Screen = GenScreen.SaveError;
    }
}
