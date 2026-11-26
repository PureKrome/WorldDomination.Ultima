using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Saves;

namespace WorldDomination.Ultima.One.Presentation;

/// <summary>
/// The "Edit character" page (U1-18, #165). It lists <see cref="CharacterFields"/> and changes the running OUT session in memory through
/// <see cref="OutSession.EditCharacter"/>, the same <see cref="CharacterEditor"/> the launcher uses. Nothing is written here: the slot is written
/// on the next OUT <c>Q</c>, like any other change to the character (owner answer Q2 on #143).
/// </summary>
public sealed partial class GameOverlay
{
    /// <summary>The note on the page that says when an edit reaches the save file.</summary>
    public const string CharacterSaveNote = "Edits are not saved until you press Q outdoors in the game.";

    /// <summary>The note shown once an edit is waiting for Q.</summary>
    public const string CharacterUnsavedNote = "Edited: written to the slot on the next Q.";

    /// <summary>The line shown when a prompt or animation is open and the character cannot be changed yet.</summary>
    public const string CharacterBusyNote = "Finish what the game is doing, then edit.";

    private const int ShiftStep = 10, ControlStep = 100;

    /// <summary>Gets the selected field on the "Edit character" page, an index into <see cref="CharacterFields.All"/>.</summary>
    public int SelectedField { get; private set; }

    /// <summary>Gets the loaded character's name (never edited), or empty when none is loaded.</summary>
    public string CharacterName => Character?.CharacterName ?? string.Empty;

    /// <summary>Gets a value indicating whether the character has edits that wait for the next OUT <c>Q</c>.</summary>
    public bool CharacterEditsUnsaved => Character?.HasUnsavedCharacterEdits == true;

    /// <summary>Gets a value indicating whether the game is in a prompt or animation, so the character cannot be changed now.</summary>
    public bool CharacterBusy => Character is { CanEditCharacter: false };

    /// <summary>Gets the field lines: label, current value, whether it can change now, and its range.</summary>
    public IReadOnlyList<OverlayRow> CharacterRows
    {
        get
        {
            if (Character is not { } session)
            {
                return [];
            }

            bool canChange = session.CanEditCharacter;
            return [.. CharacterFields.All.Select(item => new OverlayRow(
                item.Label,
                item.ValueText(session.CharacterValue(item)),
                canChange,
                item.Choices is null ? $"{item.Minimum} to {item.Maximum}" : string.Empty))];
        }
    }

    private bool HasCharacterPage => Character is not null;

    // The running OUT session, unless it is suspended at a SPACE or MONDAIN handoff; null hides the page.
    private OutSession? Character => Scene?.Out is { PendingSpaceDeparture: null, PendingMondainDeparture: null } session ? session : null;

    // Up and Down select; Left and Right change by 1 (Shift 10, Control 100); Home and End jump to the lowest and highest value.
    private bool PressCharacterKey(HostKeyEvent key)
    {
        if (key.Bare == HostKey.Escape)
        {
            Close();
            return true;
        }

        int count = CharacterFields.All.Count;
        int step = (key.Modifiers & HostModifiers.Alt) != 0 ? 0
            : (key.Modifiers & HostModifiers.Control) != 0 ? ControlStep
            : (key.Modifiers & HostModifiers.Shift) != 0 ? ShiftStep : 1;
        switch (key.Key)
        {
            case HostKey.Up when key.Bare == HostKey.Up:
                SelectedField = (SelectedField + count - 1) % count;
                break;
            case HostKey.Down when key.Bare == HostKey.Down:
                SelectedField = (SelectedField + 1) % count;
                break;
            case HostKey.Left when step > 0:
                ChangeField(-step);
                break;
            case HostKey.Right when step > 0:
                ChangeField(step);
                break;
            case HostKey.Home when key.Bare == HostKey.Home:
                ChangeField(int.MinValue);
                break;
            case HostKey.End when key.Bare == HostKey.End:
                ChangeField(int.MaxValue);
                break;
            default:
                return true;
        }

        Version++;
        return true;
    }

    // A readied item skips to the next one the character owns; every other field moves by the step and stops at its range.
    private void ChangeField(int delta)
    {
        if (Character is not { } session)
        {
            SetStatus(CharacterBusyNote, isError: true);
            return;
        }

        var field = CharacterFields.All[SelectedField];
        int current = session.CharacterValue(field);
        int target = field.IsReadied ? NextOwned(session, field, current, delta) : (int)Math.Clamp((long)current + delta, field.Minimum, field.Maximum);
        if (target == current)
        {
            return;
        }

        switch (session.EditCharacter(CharacterEdit.Empty.With(field.Id, target)))
        {
            case CharacterEditResult.Applied:
                SetStatus(string.Empty, isError: false); // The unsaved note line says it already; a stale error goes.
                _runner.RedrawScene(); // The status panel and the overlay backdrop show the new values.
                break;
            case CharacterEditResult.Rejected rejected:
                SetStatus(rejected.Errors[0], isError: true);
                break;
            case CharacterEditResult.Failed failed:
                SetStatus(failed.Reason, isError: true);
                break;
        }
    }

    private static int NextOwned(OutSession session, CharacterField readied, int current, int delta)
    {
        // Home and End search from just outside the list, so they find the lowest and the highest owned index.
        int direction = delta < 0 ? -1 : 1, from = current;
        if (delta == int.MinValue)
        {
            (from, direction) = (readied.Minimum - 1, 1);
        }
        else if (delta == int.MaxValue)
        {
            (from, direction) = (readied.Maximum + 1, -1);
        }

        for (int index = from + direction; index >= readied.Minimum && index <= readied.Maximum; index += direction)
        {
            var owned = CharacterFields.All.FirstOrDefault(field => field.Item == readied.Item && !field.IsReadied && field.ItemIndex == index);
            if (owned is null || session.CharacterValue(owned) != 0)
            {
                return index;
            }
        }

        return current;
    }
}
