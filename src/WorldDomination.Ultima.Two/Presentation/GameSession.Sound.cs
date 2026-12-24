using WorldDomination.Ultima.Two.Domain.Combat;
using WorldDomination.Ultima.Two.Domain.Dungeon;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Sound;
using WorldDomination.Ultima.Two.Presentation.Sound;

namespace WorldDomination.Ultima.Two.Presentation;

/// <summary>
/// The calls of the speaker routines. The sounds of one action are collected and handed over as one entry at the end of <see cref="Advance"/> (decision U2-G8); the game does not
/// wait for them (U2-G2), except in the ending. Evidence: docs/exe/ULTIMAII-sound.md, "Call sites".
/// </summary>
public sealed partial class GameSession
{
    // 28cd-28d9: 5e3b, then 5ef2 four times.
    private const int TrapRepeats = 4;

    private readonly List<SpeakerTimeline> _sounds = [];

    /// <summary>Where the sounds go; null (the default) is silent.</summary>
    public ISpeakerOutput? Speaker { get; set; }

    private SpeakerConditions Conditions => SpeakerConditions.From(_speed, _keys.SoundOff);

    private void Sound(SpeakerSound sound) => Sound(SpeakerRoutines.Play(sound, Conditions));

    private void Sound(SpeakerTimeline timeline)
    {
        if (timeline.Notes.Count > 0)
        {
            _sounds.Add(timeline);
        }
    }

    private void FlushSounds()
    {
        if (_sounds.Count == 0)
        {
            return;
        }

        Speaker?.Play([.. _sounds]);
        _sounds.Clear();
    }

    // A(2bc1, 2e17) and F(35ed) sound before the target is looked for; the hit sound (2bf8, 2e99, 360e) follows --HIT!!!; Minax struck and alive adds 5fa6 (2c3b).
    private void SoundCombat(SpeakerSound swing, SpeakerSound hit, IReadOnlyList<CombatEvent> events)
    {
        Sound(swing);
        if (events.Any(e => e.Kind is CombatEventKind.MonsterHit or CombatEventKind.MonsterKilled or CombatEventKind.MinaxKilled))
        {
            Sound(hit);
        }

        if (events.Any(e => e.Kind == CombatEventKind.MinaxDisplaced))
        {
            Sound(SpeakerSound.Sweep5fa6);
        }
    }

    // In the order the original calls them: the ring field (24da, 2509), the walk (2557-2596), the era gate (26a5, 26f2).
    private void SoundStep(OverworldState world, StepEffects effects)
    {
        if (effects.HasFlag(StepEffects.RingFieldCrossed) || effects.HasFlag(StepEffects.RingFieldBurned))
        {
            Sound(SpeakerSound.Sweep5ef2);
        }

        if (effects.HasFlag(StepEffects.FootstepSound))
        {
            Sound(SpeakerRoutines.Footsteps(_speed, _keys.SoundOff, horse: world.AvatarTile == HorseAvatar));
        }
        else if (effects.HasFlag(StepEffects.HorseFootstepOnly))
        {
            Sound(SpeakerSound.Sequence5ec7);
        }

        if (effects.HasFlag(StepEffects.EraGateSound))
        {
            Sound(SpeakerSound.Sweep5fa6);
            Sound(SpeakerSound.Sweep5fa6);
        }
    }

    // The monsters' specials and Minax sound as they happen (0e87-0f5c, 0fb5); the attacks and hits are played after the loop (0bb2-0bcf), unless the player died in it.
    private void SoundMonsterTurn(MonsterTurnResult turn)
    {
        foreach (var e in turn.Events)
        {
            if (e.Kind is CombatEventKind.SpecialAttack or CombatEventKind.SpecialResisted)
            {
                Sound(SpeakerSound.Sweep5fc3);
            }
            else if (e.Kind == CombatEventKind.MinaxStrike)
            {
                Sound(SpeakerSound.Sweep5ef2);
            }
        }

        if (!turn.ReachedTail)
        {
            return;
        }

        for (int attack = 0; attack < turn.Attacks; attack++)
        {
            Sound(SpeakerSound.Sweep5eac);
            if (attack < turn.Hits)
            {
                Sound(SpeakerSound.Sweep5ef2);
            }
        }
    }

    // 1354, 136b, 13cf, 13f9, 142e and, for a torch that burns out, 12ca.
    private void SoundDungeonTurn(DungeonTurnResult turn)
    {
        foreach (var e in turn.Events)
        {
            switch (e.Kind)
            {
                case DungeonEventKind.Attacked:
                    Sound(SpeakerSound.Sweep5eac);
                    break;
                case DungeonEventKind.Hit:
                    Sound(SpeakerSound.Sweep5ef2);
                    break;
                case DungeonEventKind.TorchBlownOut or DungeonEventKind.FoodStolen or DungeonEventKind.StrongMagic:
                    Sound(SpeakerSound.Beep);
                    break;
            }
        }

        if (turn.ReachedTorch && turn.Light == DungeonLight.BurnedOut)
        {
            Sound(SpeakerSound.Beep);
        }
    }

    private void SoundTrap()
    {
        Sound(SpeakerSound.Sweep5e3b);
        for (int i = 0; i < TrapRepeats; i++)
        {
            Sound(SpeakerSound.Sweep5ef2);
        }
    }
}
