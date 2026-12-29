using WorldDomination.Ultima.Two.Domain.Boot;
using WorldDomination.Ultima.Two.Domain.Commands;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Sound;
using WorldDomination.Ultima.Two.Domain.Text;
using WorldDomination.Ultima.Two.Presentation;
using WorldDomination.Ultima.Two.Presentation.Sound;

namespace WorldDomination.Ultima.Two.PresentationTests;

/// <summary>Which speaker routines each action asks for, in order (docs/ultima2/exe/ULTIMAII-sound.md, "Call sites"). Each entry of the list is one action, one <c>Play</c> call.</summary>
public sealed partial class GameSessionTests
{
    private const byte HorseTile = 0x44;
    private const byte WaterTile = 0x00;
    private const byte GrassTile = 0x08;
    private const byte RingFieldTileValue = 0x5c;
    private const byte EraGateTile = 0xc0; // View value 0x60.

    [Fact]
    public void Press_AnIllegalKey_Beeps()
    {
        // Arrange.
        var session = StartedWorld();
        var heard = Listen(session);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('5'));

        // Assert.
        heard.ShouldBe([["Beep"]]);
    }

    [Theory]
    [InlineData(GrassTile, "Walk")]
    [InlineData(WaterTile, "Walk,Beep")]
    public void Press_AStepSouthOnFoot_SoundsTheTwoStepsAndBeepsWhenItIsRefused(byte south, string expected)
    {
        // Arrange.
        var session = StartedWorld(neighbourTile: south);
        var heard = Listen(session);

        // Act.
        PressAndAdvance(session, BiosKeys.Down);

        // Assert.
        heard.ShouldBe([[.. expected.Split(',')]]);
    }

    [Fact]
    public void Press_AStepOnAHorse_SoundsTheThreeSteps()
    {
        // Arrange: board the horse under the player.
        var session = StartedOn(HorseTile);
        PressAndAdvance(session, BiosKeys.Character('B'));
        var heard = Listen(session);

        // Act.
        PressAndAdvance(session, BiosKeys.Down);

        // Assert.
        heard.ShouldBe([["HorseWalk"]]);
    }

    [Fact]
    public void Press_AStepIntoTheRingField_SoundsItBeforeTheSteps()
    {
        // Arrange: enough hit points to lose a thousand.
        var session = StartedWorld(neighbourTile: RingFieldTileValue, edit: bytes => bytes[HitPoints] = 0x20);
        var heard = Listen(session);

        // Act.
        PressAndAdvance(session, BiosKeys.Down);

        // Assert.
        heard.Single()[..2].ShouldBe(["Sweep5ef2", "Walk"]);
    }

    [Theory]
    [InlineData("A", "Sweep5fe0")]
    [InlineData("F", "Beep")]
    public void Press_AOrF_AtNothing_SoundsTheSwingOrTheRefusal(string letter, string expected)
    {
        // Arrange.
        var session = StartedWorld();
        var heard = Listen(session);

        // Act.
        PressAndAdvance(session, BiosKeys.Character(letter[0]));
        if (letter == "A")
        {
            PressAndAdvance(session, BiosKeys.Right);
        }

        // Assert.
        heard.ShouldBe([[expected]]);
    }

    [Theory]
    [InlineData(1, "Sweep5fc3,Sweep5e83")]
    [InlineData(0, "Sweep5e83")]
    public void Press_CInTheWorld_SoundsTheChargeAndTheFailure(byte wands, string expected)
    {
        // Arrange: spell 3 is readied with five charges.
        var session = StartedWorld(edit: bytes => bytes[Wands] = wands);
        var heard = Listen(session);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('C'));

        // Assert.
        heard.ShouldBe([[.. expected.Split(',')]]);
    }

    [Fact]
    public void Press_AThatMinaxSurvives_SoundsTheHitTheWarbleAndHerStrikeAsOneAction()
    {
        // Arrange.
        var session = StartedMinaxFight(health: 0x40, highHitPoints: 0x02);
        var heard = Listen(session);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('A'));
        PressAndAdvance(session, BiosKeys.Right);

        // Assert.
        heard.ShouldBe([["Sweep5fe0", "Sweep5ed7", "Sweep5fa6", "Sweep5ef2"]]);
    }

    [Fact]
    public void Press_Space_WhenAMonsterHits_SoundsTheAttackAndTheHit()
    {
        // Arrange: no special (0xff), a roll that hits (0x00); 0xff keeps the spawn and the damage roll quiet.
        var session = StartedWorld(random: new RandomScript(0xff, 0x00, 0xff), edit: bytes => bytes[HitPoints] = 0x01);
        session.World!.Monsters[0, 4] = 21;
        session.World.Monsters[1, 4] = 20;
        session.World.Monsters[2, 4] = 0x10;
        session.World.Monsters[3, 4] = 0x30;
        var heard = Listen(session);

        // Act.
        PressAndAdvance(session, BiosKeys.Character(' '));

        // Assert.
        heard.ShouldBe([["Sweep5eac", "Sweep5ef2"]]);
    }

    [Fact]
    public void Press_WithTheSoundOff_PlaysNothing()
    {
        // Arrange.
        var session = StartedWorld();
        PressAndAdvance(session, BiosKeys.CtrlS);
        var heard = Listen(session);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('5'));
        PressAndAdvance(session, BiosKeys.Down);

        // Assert.
        heard.ShouldBeEmpty();
    }

    [Fact]
    public void Advance_NoDirection_BeepsWhenTheReadGivesUp()
    {
        // Arrange.
        var session = StartedWorld();
        PressAndAdvance(session, BiosKeys.Character('A'));
        var heard = Listen(session);

        // Act.
        Wait(session, CommandTiming.DirectionMicroseconds + 100_000);

        // Assert.
        heard.ShouldBe([["Beep"]]);
    }

    [Fact]
    public void Press_AgainstAWallInADungeon_Beeps()
    {
        // Arrange.
        var session = InTheDungeon();
        SetCell(session, 6, 5, Wall);
        var heard = Listen(session);

        // Act.
        PressAndAdvance(session, BiosKeys.Up);

        // Assert.
        heard.ShouldBe([["Beep"]]);
    }

    [Theory]
    [InlineData('D', 1)]
    [InlineData('K', 0)]
    public void Press_DOrKWithoutALadder_OnlyDBeeps(char letter, int actions)
    {
        // Arrange.
        var session = InTheDungeon();
        var heard = Listen(session);

        // Act.
        PressAndAdvance(session, BiosKeys.Character(letter));

        // Assert.
        heard.Count.ShouldBe(actions);
    }

    [Theory]
    [InlineData(1, 1, "Sweep5fc3")]
    [InlineData(4, 1, "Sweep5fc3,Sweep5e83")]
    [InlineData(1, 0, "Sweep5e83")]
    public void Press_CInADungeon_SoundsTheChargeAndARefusal(byte spell, byte charges, string expected)
    {
        // Arrange.
        var session = InTheDungeon(edit: bytes => Ready(bytes, spell, charges));
        var heard = Listen(session);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('C'));

        // Assert.
        heard.ShouldBe([[.. expected.Split(',')]]);
    }

    [Fact]
    public void Press_Up_IntoATrap_SoundsItsFiveSweepsAsOneAction()
    {
        // Arrange: the spawns of the E and D turns (62 bytes each), then a trap byte below level 1.
        byte[] script = [.. Enumerable.Repeat((byte)0xff, 124), 0x00, 0xff];
        var session = InTheDungeon(random: new RandomScript(script), edit: bytes => bytes[Tools] = 2);
        SetCell(session, 5, 5, LadderDown);
        PressAndAdvance(session, BiosKeys.Character('D'));
        var heard = Listen(session);

        // Act.
        PressAndAdvance(session, BiosKeys.Up);

        // Assert.
        heard.ShouldBe([["Sweep5e3b", "Sweep5ef2", "Sweep5ef2", "Sweep5ef2", "Sweep5ef2"]]);
    }

    [Fact]
    public void Press_Space_WhenTheTorchBurnsOut_Beeps()
    {
        // Arrange: the turn of I is the first of 150.
        var session = InTheDungeon(edit: bytes => bytes[Torches] = 1);
        PressAndAdvance(session, BiosKeys.Character('I'));
        for (int turn = 1; turn < 149; turn++)
        {
            PressAndAdvance(session, BiosKeys.Character(' '));
        }

        var heard = Listen(session);

        // Act.
        PressAndAdvance(session, BiosKeys.Character(' '));

        // Assert.
        heard.ShouldBe([["Beep"]]);
    }

    [Fact]
    public void Press_Space_WhenADungeonMonsterHits_SoundsTheSwingAndTheHit()
    {
        // Arrange: the placed monster's slot gets no spawn try, so the turn takes 60 bytes; then no special (0x40), a hit (0x00) and no damage (0x00).
        byte[] script = [.. Enumerable.Repeat((byte)0xff, 62 + 60), 0x40, 0x00, 0x00, 0xff];
        var session = InTheDungeon(random: new RandomScript(script));
        PlaceMonster(session, 6, 5, kind: 1);
        var heard = Listen(session);

        // Act.
        PressAndAdvance(session, BiosKeys.Character(' '));

        // Assert.
        heard.ShouldBe([["Sweep5eac", "Sweep5ef2"]]);
    }

    [Fact]
    public void Advance_TheEnding_SoundsAToneForEveryPassAndTheWarbleTwiceBeforeTheClosingText()
    {
        // Arrange.
        var session = StartedMinaxFight(health: 0x08);
        var heard = Listen(session);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('A'));
        PressAndAdvance(session, BiosKeys.Right);
        Wait(session, 10_000_000);
        bool closingEarly = InkIn(session, 0, 23);
        FinishEnding(session);

        // Assert: the 64 tones take 16 seconds, so after 10 the closing text is not up yet.
        closingEarly.ShouldBeFalse();
        InkIn(session, 0, 23).ShouldBeTrue();
        heard.Count.ShouldBe(66);
        heard[0].ShouldBe(["Sweep5fe0", "Sweep5ed7"]);
        heard.Skip(1).Take(64).ShouldAllBe(action => action.Count == 1 && action[0] == "Sweep5ed7");
        heard[^1].ShouldBe(["Sweep5fa6", "Sweep5fa6"]);
    }

    [Fact]
    public void Advance_TheEndingWithTheSoundOff_DoesNotWaitForTones()
    {
        // Arrange.
        var session = StartedMinaxFight(health: 0x08);
        PressAndAdvance(session, BiosKeys.CtrlS);
        var heard = Listen(session);

        // Act: the 64 passes at one frame each and no tones.
        PressAndAdvance(session, BiosKeys.Character('A'));
        PressAndAdvance(session, BiosKeys.Right);
        Wait(session, 2_000_000);

        // Assert.
        InkIn(session, 0, 23).ShouldBeTrue();
        heard.ShouldBeEmpty();
    }

    [Fact]
    public void Press_AStepOnAHorse_ThatStarves_SoundsOnlyTheFirstFootstep()
    {
        // Arrange: on the horse with no food.
        var session = StartedWorld(edit: bytes => Array.Clear(bytes, Food, 3));
        session.World!.Map.SetTile(20, 20, HorseTile);
        session.World.RefreshView();
        BoardCommand.Run(session.World);
        var heard = Listen(session);

        // Act.
        PressAndAdvance(session, BiosKeys.Down);

        // Assert.
        heard.ShouldBe([["Sequence5ec7"]]);
    }

    [Fact]
    public void Advance_TheEnding_HoldsTheClosingTextWhileTheTwoWarblesSound()
    {
        // Arrange: run to the frame that asks for the warbles (the swing, 64 tones, then they).
        var session = StartedMinaxFight(health: 0x08);
        var heard = Listen(session);
        PressAndAdvance(session, BiosKeys.Character('A'));
        PressAndAdvance(session, BiosKeys.Right);
        for (int frame = 0; heard.Count < 66 && frame < 2_000; frame++)
        {
            session.Advance(Frame);
        }

        double warbles = 2 * SpeakerRoutines.Play(SpeakerSound.Sweep5fa6, SpeakerConditions.From(session.Speed, false)).TotalMicroseconds;

        // Act.
        Wait(session, warbles - 200_000);
        string early = Screen(session);
        Wait(session, 400_000);

        // Assert.
        early.ShouldContain("STRANGE FORCE");
        early.ShouldNotContain("SAVED THE UNIVERSE");
        Screen(session).ShouldContain("SAVED THE UNIVERSE");
    }

    [Fact]
    public void Advance_TheEnding_HoldsTheFirstPassWhileTheSwingSounds()
    {
        // Arrange.
        var session = StartedMinaxFight(health: 0x08);
        var heard = Listen(session);

        // Act: less than the swing and its hit take.
        PressAndAdvance(session, BiosKeys.Character('A'));
        PressAndAdvance(session, BiosKeys.Right);
        Wait(session, 300_000);

        // Assert: no pass has asked for its tone yet.
        heard.Count.ShouldBe(1);
    }

    [Fact]
    public void Press_Space_WhenAMonsterUsesItsSpecialAttack_SoundsIt()
    {
        // Arrange: tile 0x34 beside the player; the special passes (0x00), its timer is 0 and the strike misses (0xff).
        var session = StartedWorld(random: new RandomScript(0x00, 0x00, 0xff));
        session.World!.Monsters[0, 4] = 21;
        session.World.Monsters[1, 4] = 20;
        session.World.Monsters[2, 4] = 0x40;
        session.World.Monsters[3, 4] = 0x34;
        var heard = Listen(session);

        // Act.
        PressAndAdvance(session, BiosKeys.Character(' '));

        // Assert.
        heard.ShouldBe([["Sweep5fc3", "Sweep5eac"]]);
    }

    [Fact]
    public void Press_Space_WhenThePlayerDiesBeforeTheTail_DoesNotSoundTheAttack()
    {
        // Arrange: in a village a monster strikes first (slot 31), then Minax's hundred kill a player with less.
        var session = InTheVillage(edit: bytes => bytes[HitPoints] = 0x00, random: new RandomScript(0xff));
        var monsters = session.World!.Monsters;
        (monsters[0, 31], monsters[1, 31]) = ((byte)(session.World.X + 1), session.World.Y);
        (monsters[2, 31], monsters[3, 31], monsters[5, 31]) = (0x40, 0x30, 1);
        (monsters[0, 3], monsters[1, 3], monsters[3, 3]) = ((byte)(session.World.X + 2), session.World.Y, 0x40);
        var heard = Listen(session);

        // Act.
        PressAndAdvance(session, BiosKeys.Character(' '));

        // Assert.
        heard.ShouldBe([["Sweep5ef2"]]);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(5)]
    [InlineData(7)]
    public void Press_Space_WhenADungeonMonsterUsesItsSpecial_Beeps(byte kind)
    {
        // Arrange: the special passes (0x3f); strong magic takes one more byte for its turns.
        byte[] script = [.. Enumerable.Repeat((byte)0xff, 62 + 62 + 60), 0x3f, 0x0d, 0xff];
        var session = InTheDungeon(random: new RandomScript(script), edit: bytes => bytes[Torches] = 1);
        PressAndAdvance(session, BiosKeys.Character('I'));
        PlaceMonster(session, 6, 5, kind);
        var heard = Listen(session);

        // Act.
        PressAndAdvance(session, BiosKeys.Character(' '));

        // Assert.
        heard[0].ShouldBe(["Beep"]);
    }

    [Fact]
    public void Press_AStepThroughAnEraGate_SoundsTheStepsAndTheWarbleTwice()
    {
        // Arrange.
        var session = StartedWorld(neighbourTile: EraGateTile);
        var here = MapFileNames.ForLoad(MapFileFamily.Era, 2, 0);
        for (byte era = 0; era < 10; era++)
        {
            var there = MapFileNames.ForLoad(MapFileFamily.Era, era, 0);
            _store.Files[there.Map] = [.. _store.Files[here.Map]];
            _store.Files[there.Monsters] = [.. _store.Files[here.Monsters]];
        }

        var heard = Listen(session);

        // Act.
        PressAndAdvance(session, BiosKeys.Down);

        // Assert.
        heard.ShouldBe([["Walk", "Sweep5fa6", "Sweep5fa6"]]);
    }

    private static string Screen(GameSession session) => string.Join('\n', Enumerable.Range(0, 25).Select(session.TextRow));

    // The session's sounds, each timeline named by the routine it equals (at the start speed).
    private static List<List<string>> Listen(GameSession session)
    {
        var recorder = new RecordingSpeaker();
        session.Speaker = recorder;
        return recorder.Actions;
    }

    private sealed class RecordingSpeaker : ISpeakerOutput
    {
        private readonly Dictionary<string, string> _names = Enum.GetValues<SpeakerSound>()
            .Select(sound => (Name: sound.ToString(), Timeline: SpeakerRoutines.Play(sound, SpeakerConditions.From(new GameSpeed(), false))))
            .Append((Name: "Walk", Timeline: SpeakerRoutines.Footsteps(new GameSpeed(), false, horse: false)))
            .Append((Name: "HorseWalk", Timeline: SpeakerRoutines.Footsteps(new GameSpeed(), false, horse: true)))
            .ToDictionary(entry => Key(entry.Timeline), entry => entry.Name);

        public List<List<string>> Actions { get; } = [];

        public void Play(params ReadOnlySpan<SpeakerTimeline> action)
        {
            var names = new List<string>();
            foreach (var timeline in action)
            {
                names.Add(_names[Key(timeline)]);
            }

            Actions.Add(names);
        }

        private static string Key(SpeakerTimeline timeline) => timeline.TotalInstructions + ":" + string.Join(",", timeline.Notes);
    }
}
