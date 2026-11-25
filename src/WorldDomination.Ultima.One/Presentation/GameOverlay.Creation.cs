using WorldDomination.Ultima.One.Domain.Gen;

namespace WorldDomination.Ultima.One.Presentation;

/// <summary>
/// The "Creation info" page (enhancement 4, #175, auto-decision #175): while GEN is creating a character and the <c>creationInfo</c> option is on, it
/// explains the choices from the traced formulas (<see cref="CreationInfo"/>). The page only reads the <see cref="GenCreation"/>; it opens over the
/// creation screens like the other pages, pausing GEN, and it changes nothing in them. With the option off the page does not exist and GEN draws
/// exactly what it drew before.
/// </summary>
public sealed partial class GameOverlay
{
    /// <summary>The option id of the creation info page.</summary>
    public const string CreationInfoId = "creationInfo";

    /// <summary>Gets a value indicating whether the "Creation info" page may be offered (the <c>creationInfo</c> option is on).</summary>
    public bool CreationInfoEnabled => IsOn(CreationInfoId);

    /// <summary>Gets the attribute (0 Strength to 5 Intelligence) whose effects the "Creation info" page shows during allocation.</summary>
    public int CreationStat { get; private set; }

    // The page exists only while GEN is on a creation screen with no OUT running, and only when the option is on.
    private bool HasCreationPage => CreationInfoEnabled && Creation is not null;

    private GenCreation? Creation => Scene is { Out: null, Gen: { Screen: GenScreen.Creation } gen } ? gen.Creation : null;

    internal GenCreation? CreationShown => Creation;

    // Up and Down choose the attribute to read while allocating; Escape closes. Nothing is sent to GEN.
    private bool PressCreationKey(HostKeyEvent key)
    {
        switch (key.Bare)
        {
            case HostKey.Escape:
                Close();
                return true;
            case HostKey.Up when Creation is { Step: GenCreationStep.Allocation }:
                CreationStat = (CreationStat + CreationInfo.AttributeCount - 1) % CreationInfo.AttributeCount;
                break;
            case HostKey.Down when Creation is { Step: GenCreationStep.Allocation }:
                CreationStat = (CreationStat + 1) % CreationInfo.AttributeCount;
                break;
            default:
                return true;
        }

        Version++;
        return true;
    }
}
