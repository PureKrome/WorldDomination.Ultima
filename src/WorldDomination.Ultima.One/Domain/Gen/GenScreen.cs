namespace WorldDomination.Ultima.One.Domain.Gen;

public enum GenScreen
{
    MainMenu,
    CharacterSelection,
    CreationUnavailable,
    OutHandoff,
    // Compatibility with the existing GEN contract; the host now consumes the handoff.
    OutPlaceholder = OutHandoff
}
