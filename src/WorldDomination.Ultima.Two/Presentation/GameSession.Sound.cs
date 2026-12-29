using WorldDomination.Ultima.Two.Domain.Combat;
using WorldDomination.Ultima.Two.Domain.Dungeon;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Sound;
using WorldDomination.Ultima.Two.Domain.Space;
using WorldDomination.Ultima.Two.Presentation.Sound;

namespace WorldDomination.Ultima.Two.Presentation;

/// <summary>
/// The calls of the speaker routines. The sounds of one action are collected and handed over as one entry at the end of <see cref="Advance"/> (decision U2-G8); the game does not
/// wait for them (U2-G2), except in the ending. Evidence: docs/ultima2/exe/ULTIMAII-sound.md, "Call sites".
/// </summary>
public sealed partial class GameSession
{
    // 28cd-28d9: 5e3b, then 5ef2 four times.
    private const int TrapRepeats = 4;

    private readonly List<SpeakerTimeline> _sounds = [];

    /// <summary>Where the sounds go; null (the default) is silent.</summary>
    public ISpeakerOutput? Speaker { get; set; }

    private SpeakerConditions Conditions => SpeakerConditions.From(_speed, _keys.SoundOff, _enhancements.SteadySound);

    // What the queued sounds take as the game's pace (the ending waits for them): the original length, which steadySound does not shorten (U2-H8).
    private double _soundsPaceMicroseconds;

    private SpeakerConditions OriginalConditions => SpeakerConditions.From(_speed, _keys.SoundOff);

    private void Sound(SpeakerSound sound) => Sound(SpeakerRoutines.Play(sound, Conditions), SpeakerRoutines.Play(sound, OriginalConditions).TotalMicroseconds);

    private void Sound(SpeakerTimeline timeline) => Sound(timeline, timeline.TotalMicroseconds);

    private void Sound(SpeakerTimeline timeline, double paceMicroseconds)
    {
        if (timeline.Notes.Count > 0)
        {
            _sounds.Add(timeline);
            _soundsPaceMicroseconds += paceMicroseconds;
        }
    }

    private void FlushSounds()
    {
        AnchorFlashes();
        if (_sounds.Count == 0)
        {
            return;
        }

        Speaker?.Play([.. _sounds]);
        _sounds.Clear();
        _soundsPaceMicroseconds = 0;
    }

    // A sound with the flash the original draws around it (docs/ultima2/exe/ULTIMAII-combat.md, "Flashes"): the flash shows from where the sound starts in this action's entry for
    // the length of the routine's busy time, which is how long the original waits between drawing it and taking it away.
    private void Cue(CombatCue cue)
    {
        var timeline = SpeakerRoutines.Play(cue.Sound, Conditions);
        if (cue.Flash is ScreenFlash flash)
        {
            _pendingFlashes.Add(new PendingFlash(flash, _sounds.Sum(sound => sound.TotalMicroseconds), timeline.TotalMicroseconds));
        }

        Sound(timeline, SpeakerRoutines.Play(cue.Sound, OriginalConditions).TotalMicroseconds);
    }

    private void Cue(IEnumerable<CombatCue> cues)
    {
        foreach (var cue in cues)
        {
            Cue(cue);
        }
    }

    // A(2bc1, 2e17) and F(35ed) sound before the target is looked for; the hit sound (2bf8, 2e99, 360e) follows --HIT!!!; Minax struck and alive adds 5fa6 (2c3b).
    // On maps 0-3 the hit also draws the disc on the target cell; the tower and dungeon attack passes no direction (see CombatCues.ForStrike).
    private void SoundCombat(SpeakerSound swing, SpeakerSound hit, Direction? direction, IReadOnlyList<CombatEvent> events) =>
        Cue(CombatCues.ForStrike(swing, hit, direction, events));

    // In the order the original calls them: the ring field (24da, 2509), the walk (2557-2596), the era gate (26a5, 26f2).
    private void SoundStep(OverworldState world, StepEffects effects)
    {
        if (effects.HasFlag(StepEffects.RingFieldCrossed) || effects.HasFlag(StepEffects.RingFieldBurned))
        {
            Cue(CombatCues.ForRingField(effects.HasFlag(StepEffects.RingFieldBurned)));
        }

        if (effects.HasFlag(StepEffects.FootstepSound))
        {
            Sound(SpeakerRoutines.Footsteps(_speed, _keys.SoundOff, horse: world.AvatarTile == HorseAvatar, _enhancements.SteadySound));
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
    // The specials draw the inversion of the view around 5fc3 (4b26), Minax's strike and each hit the disc on the player around 5ef2 (523e, 5255).
    private void SoundMonsterTurn(MonsterTurnResult turn) => Cue(CombatCues.ForMonsterTurn(turn));

    // 1354, 136b, 13cf, 13f9, 142e and, for a torch that burns out, 12ca.
    private void SoundDungeonTurn(DungeonTurnResult turn)
    {
        foreach (var e in turn.Events)
        {
            switch (e.Kind)
            {
                case DungeonEventKind.Attacked or DungeonEventKind.Hit:
                    Cue(CombatCues.ForDungeonEvent(e.Kind)); // 1354, then 1368-136e: the whole view inverted around 5ef2.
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

    // 6c4c, 726b, 7276, 7289: the flight sets the speaker between two stars and does not wait, so the pass is one timeline as long as the pass (CommandTiming.StarPassMicroseconds).
    private void SoundFlightPass(FlightPass pass)
    {
        long total = CommandTiming.StarPassTotalInstructions(_speed, pass.Loop, pass.Mode);
        Sound(_flightSpeaker.Pass(pass.Speaker, StarField.StarCount, CommandTiming.StarPassInstructions / StarField.StarCount, total, _keys.SoundOff));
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
