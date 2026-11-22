namespace WorldDomination.Ultima.One.Domain.Gen;

public enum GenScreen
{
    MainMenu,
    CharacterSelection,
    Creation,
    ReplacementSelection,
    ReplacementConfirmation,
    SaveError,
    OutHandoff,
    // Compatibility with the existing GEN contract; the host now consumes the handoff.
    OutPlaceholder = OutHandoff
}
