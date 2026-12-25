using WorldDomination.Ultima.Two.Domain.Boot;
using WorldDomination.Ultima.Two.Domain.Combat;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Sound;
using WorldDomination.Ultima.Two.Presentation;

namespace WorldDomination.Ultima.Two.PresentationTests;

/// <summary>The flashes of the map view around the combat tones (docs/exe/ULTIMAII-combat.md, "Flashes").</summary>
public sealed partial class GameSessionTests
{
    private static double ToneMicroseconds(SpeakerSound sound) => SpeakerRoutines.Play(sound, SpeakerConditions.From(new GameSpeed(), false)).TotalMicroseconds;

    private GameSession StartedWithAHittingMonster(bool soundOff = false)
    {
        // No special (0xff), a roll that hits (0x00); 0xff keeps the spawn and the damage roll quiet.
        var session = StartedWorld(random: new RandomScript(0xff, 0x00, 0xff), edit: bytes => bytes[HitPoints] = 0x01);
        session.World!.Monsters[0, 4] = 21;
        session.World.Monsters[1, 4] = 20;
        session.World.Monsters[2, 4] = 0x10;
        session.World.Monsters[3, 4] = 0x30;
        if (soundOff)
        {
            PressAndAdvance(session, BiosKeys.CtrlS);
        }

        return session;
    }

    [Fact]
    public void Press_Space_WhenAMonsterHits_ShowsTheDiscOnThePlayerWhileTheHitToneLasts()
    {
        // Arrange.
        var session = StartedWithAHittingMonster();
        var shown = new List<ScreenFlash[]>();

        // Act: the swing 5eac sounds first (no flash), then the disc around 5ef2 (0bb9-0bcc).
        PressAndAdvance(session, BiosKeys.Character(' '));
        shown.Add([.. session.ActiveFlashes]);
        Wait(session, ToneMicroseconds(SpeakerSound.Sweep5eac) + 50_000);
        shown.Add([.. session.ActiveFlashes]);
        Wait(session, ToneMicroseconds(SpeakerSound.Sweep5ef2));
        shown.Add([.. session.ActiveFlashes]);

        // Assert.
        shown[0].ShouldBeEmpty();
        shown[1].ShouldBe([ScreenFlash.PlayerDisc]);
        shown[2].ShouldBeEmpty();
    }

    [Fact]
    public void Press_Space_WhenAMonsterHits_DrawsTheDiscInTheViewAndRemovesIt()
    {
        // Arrange.
        var session = StartedWithAHittingMonster();
        PressAndAdvance(session, BiosKeys.Character(' '));
        Wait(session, ToneMicroseconds(SpeakerSound.Sweep5eac) + 50_000);
        var during = ViewArea(session);

        // Act.
        Wait(session, ToneMicroseconds(SpeakerSound.Sweep5ef2) + 100_000);
        var after = ViewArea(session);

        // Assert: only the player's cell (16 x 16 at 0x90, 0x50) differs while the disc shows.
        var changed = Enumerable.Range(0, during.Length).Where(i => during[i] != after[i]).ToList();
        changed.ShouldNotBeEmpty();
        changed.ShouldAllBe(i => i % 320 >= 0x90 && i % 320 < 0xa0 && i / 320 >= 0x50 && i / 320 < 0x60);
    }

    [Fact]
    public void Press_Space_WhenAMonsterHitsWithTheSoundOff_ShowsNoFlash()
    {
        // Arrange: the routines return at once, so the original draws and removes the disc in microseconds.
        var session = StartedWithAHittingMonster(soundOff: true);

        // Act.
        PressAndAdvance(session, BiosKeys.Character(' '));

        // Assert.
        session.ActiveFlashes.ShouldBeEmpty();
    }

    [Fact]
    public void Press_AHitToTheEast_ShowsTheDiscOnTheTargetCellForTheHitTone()
    {
        // Arrange: Minax in the next cell with plenty of health survives the blow.
        var session = StartedMinaxFight(health: 0x40, highHitPoints: 0x02);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('A'));
        PressAndAdvance(session, BiosKeys.Right);
        Wait(session, ToneMicroseconds(SpeakerSound.Sweep5fe0) + 50_000);

        // Assert: 2be6 draws it at 0xa0, 0x50 and 2c2a takes it away after 5ed7.
        session.ActiveFlashes.ShouldBe([ScreenFlash.DiscToward(Direction.East)]);
        Wait(session, ToneMicroseconds(SpeakerSound.Sweep5ed7));
        session.ActiveFlashes.ShouldBe([ScreenFlash.Inversion]);
    }

    [Fact]
    public void Press_AMissInTheWorld_ShowsNoFlash()
    {
        // Arrange: nobody to the east.
        var session = StartedWorld();

        // Act.
        PressAndAdvance(session, BiosKeys.Character('A'));
        PressAndAdvance(session, BiosKeys.Right);
        Wait(session, ToneMicroseconds(SpeakerSound.Sweep5fe0) + 50_000);

        // Assert.
        session.ActiveFlashes.ShouldBeEmpty();
    }

    [Fact]
    public void Advance_WithNoFlash_AllocatesNothingPerFrame()
    {
        // Arrange: warm up, then count the bytes of many idle frames.
        var session = StartedWorld();
        for (int i = 0; i < 20; i++)
        {
            session.Advance(Frame);
        }

        long before = GC.GetAllocatedBytesForCurrentThread();

        // Act.
        for (int i = 0; i < 100; i++)
        {
            session.Advance(Frame);
        }

        long perFrame = (GC.GetAllocatedBytesForCurrentThread() - before) / 100;

        // Assert.
        perFrame.ShouldBe(0, $"{perFrame} bytes a frame");
    }

    [Theory]
    [InlineData(0x00, true)]
    [InlineData(0xff, false)]
    public void Press_AInADungeon_ShowsTheDiscOnThePlayerOnlyOnAHit(byte roll, bool disc)
    {
        // Arrange: 2e96 is reached after the hit roll only; a miss goes to 2f64.
        var session = InTheDungeon(random: AfterTheEntryTurn(roll));
        PlaceMonster(session, 6, 5, kind: 1);

        // Act: the swing 5fe0 sounds first, then the disc around 5ed7 (owner decision U2-G12: the player's cell).
        PressAndAdvance(session, BiosKeys.Character('A'));
        Wait(session, ToneMicroseconds(SpeakerSound.Sweep5fe0) + 50_000);
        var during = session.ActiveFlashes.ToList();
        Wait(session, ToneMicroseconds(SpeakerSound.Sweep5ed7));

        // Assert.
        during.ShouldBe(disc ? [new ScreenFlash(FlashShape.Disc, 144, 80)] : []);
        session.ActiveFlashes.ShouldBeEmpty();
    }

    [Fact]
    public void Press_AInADungeon_WithTheSoundOff_ShowsNoDisc()
    {
        // Arrange.
        var session = InTheDungeon(random: AfterTheEntryTurn(0x00));
        PlaceMonster(session, 6, 5, kind: 1);
        PressAndAdvance(session, BiosKeys.CtrlS);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('A'));
        Wait(session, ToneMicroseconds(SpeakerSound.Sweep5fe0) + 50_000);

        // Assert.
        session.ActiveFlashes.ShouldBeEmpty();
    }
}
