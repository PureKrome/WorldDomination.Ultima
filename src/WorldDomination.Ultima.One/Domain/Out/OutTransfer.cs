using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Saves;

namespace WorldDomination.Ultima.One.Domain.Out;

/// <summary>In-process counterpart of OUT's video/slot arguments and 820-byte inuse.u1 payload.</summary>
public sealed record OutTransfer(OutHandoff Handoff, PlayerRecord Record);
