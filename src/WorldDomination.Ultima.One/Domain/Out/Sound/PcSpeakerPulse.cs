namespace WorldDomination.Ultima.One.Domain.Out.Sound;

/// <summary>
/// One level of the PC speaker data line (port 61h bit 1) held for a number of
/// <c>dec reg / jnz</c> delay-loop iterations.
/// </summary>
/// <param name="High">True while port 61h bit 1 is set.</param>
/// <param name="Loops">Delay-loop iterations the level is held.</param>
public readonly record struct PcSpeakerPulse(bool High, int Loops);
