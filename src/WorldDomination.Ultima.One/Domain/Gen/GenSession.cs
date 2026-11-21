using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.One.Domain.Gen;

public sealed class GenSession(GenHandoff entry, Func<int, SaveSlot> readSlot)
{
    private const int SlotCount = 4;
    private readonly SaveSlot[] _slots = new SaveSlot[SlotCount];
    public GenScreen Screen { get; private set; }
    public VideoAdapter Adapter => entry.Adapter;
    public OutHandoff? Handoff { get; private set; }
    public ReadOnlySpan<SaveSlot> Slots => _slots;
    public bool HasCharacters { get; private set; }
    public bool HasSlotProblems { get; private set; }

    // Key values and branches traced in docs/exe/GEN.EXE.md.
    public bool PressKey(char key)
    {
        switch (Screen)
        {
            case GenScreen.MainMenu when key is 'a' or 'A':
                return ShowCreationUnavailable();
            case GenScreen.MainMenu when key is 'b' or 'B':
                HasCharacters = false;
                HasSlotProblems = false;
                for (int i = 0; i < _slots.Length; i++)
                {
                    var slot = readSlot(i + 1);
                    _slots[i] = slot;
                    HasCharacters |= slot.Name is not null;
                    HasSlotProblems |= slot.Problem is not null;
                }
                Screen = GenScreen.CharacterSelection;
                return true;
            case GenScreen.CharacterSelection when key == '\u001b':
                Screen = GenScreen.MainMenu;
                return true;
            case GenScreen.CharacterSelection when key == '\r' && !HasCharacters && !HasSlotProblems:
                return ShowCreationUnavailable();
            case GenScreen.CharacterSelection when key is >= '1' and <= '4':
                if (_slots[key - '1'].Name is null)
                    return false;
                Handoff = new OutHandoff(Adapter, key - '0');
                Screen = GenScreen.OutHandoff;
                return true;
            case GenScreen.OutHandoff when key == '\u001b':
                Handoff = null;
                Screen = GenScreen.MainMenu;
                return true;
            case GenScreen.CreationUnavailable when key == '\u001b':
                Screen = GenScreen.MainMenu;
                return true;
            default:
                return false;
        }
    }

    private bool ShowCreationUnavailable()
    {
        Screen = GenScreen.CreationUnavailable;
        return true;
    }
}
