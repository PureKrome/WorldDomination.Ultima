using WorldDomination.Ultima.One.Domain.Out.Sound;

namespace WorldDomination.Ultima.One.Domain.Space;

/// <summary>
/// The sound ids SPACE passes to <c>play_sound</c> (1000:0411) and the effects they select through 5d26 and the
/// DS:1152 table. The ten effect routines at 5d43-5e15 are the same PC speaker pulse lists as OUT's
/// (<see cref="OutSounds" />), so the same table plays them. Decoded from the EXE bytes in order: id 0 is 16 writes of
/// 1000 loops, id 1 is 48 writes of 0x163 loops, ids 2-4 are sweeps with bl 200/255/8 and dh from 0x7e, id 5 is a
/// warble with bl 0xc0 and bh 0x3c, id 6 a rise from 0xa0, id 7 a warble with bl 5 and bh 0x0f, id 8 a fall from 0xfb
/// and id 9 a sweep with bl 4 and dh from 0.
/// </summary>
internal static class SpaceSounds
{
    /// <summary>"Crunch!" (350a, 16d3).</summary>
    internal const int Crunch = 0;

    /// <summary>The error beep after a refusal (19bd, 0f0e).</summary>
    internal const int Error = 1;

    /// <summary>A hit: the player's shot (2352) or the enemy's (32f1).</summary>
    internal const int Hit = 2;

    /// <summary>A beam: the player's shot (22ed) or the enemy's (32a2).</summary>
    internal const int Beam = 8;

    /// <summary>The tick played at the start and end of every star pass (1c34, 1dd0).</summary>
    internal const int Star = 9;
}
