using WorldDomination.Ultima.Two.Domain.Boot;
using WorldDomination.Ultima.Two.Domain.Combat;
using WorldDomination.Ultima.Two.Domain.Commands;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Sound;
using WorldDomination.Ultima.Two.Presentation;

namespace WorldDomination.Ultima.Two.PresentationTests;

/// <summary>The flashes of the map view around the combat tones (docs/ultima2/exe/ULTIMAII-combat.md, "Flashes").</summary>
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

    private const int FrigateItem = 0xa0 + 12; // PLAYER offset.
    private const byte FrigateTile = 0x48; // Terrain 0x24.

    // A monster on the cell east of the start (21, 20) that one blow or shot kills; the rolls are a hit (0x00), the gold, the experience and a quiet rest.
    private GameSession StartedWithAMonsterToTheEast(bool ship = false, bool soundOff = false, byte health = 0x08, params byte[] rolls)
    {
        var session = StartedWorld(random: new RandomScript(rolls.Length == 0 ? [0x00, 0x06, 0x01, 0xff] : rolls), edit: bytes => bytes[FrigateItem] = 1);
        var world = session.World!;
        world.Monsters[0, 4] = 21;
        world.Monsters[1, 4] = 20;
        world.Monsters[2, 4] = health;
        world.Monsters[3, 4] = 0x30;
        world.Map.SetTile(21, 20, 0x30);
        if (ship)
        {
            BoardTheFrigate(session);
        }

        if (soundOff)
        {
            PressAndAdvance(session, BiosKeys.CtrlS);
        }

        return session;
    }

    private static void BoardTheFrigate(GameSession session)
    {
        var world = session.World!;
        world.Map.SetTile(world.X, world.Y, FrigateTile);
        world.RefreshView();
        BoardCommand.Run(world);
    }

    // The view before the swing, while the disc shows, and after it is taken away.
    private static (int[] Before, int[] During, int[] After, int Discs) ShootEast(GameSession session, char command, SpeakerSound swing)
    {
        PressAndAdvance(session, BiosKeys.Character(command));
        int[] before = ViewArea(session);
        PressAndAdvance(session, BiosKeys.Right);
        Wait(session, ToneMicroseconds(swing) + 50_000);
        int[] during = ViewArea(session);
        int discs = session.ActiveFlashes.Count;
        Wait(session, ToneMicroseconds(SpeakerSound.Sweep5ed7) + 100_000);
        return (before, during, ViewArea(session), discs);
    }

    // The pixels the eastern disc changes on a black screen: with the picture held, exactly these differ between the screen during the disc and the view before the swing.
    private static HashSet<int> EastDiscPixels()
    {
        var flash = ScreenFlash.DiscToward(Direction.East);
        var video = new CgaVideo();
        video.XorTile(flash.X, flash.Y, ScreenFlash.DiscRows);
        return [.. Enumerable.Range(0, CgaVideo.Width * 160).Where(i => video.PixelAt(i % CgaVideo.Width, i / CgaVideo.Width) != 0)];
    }

    private static HashSet<int> Differences(int[] a, int[] b) => [.. Enumerable.Range(0, a.Length).Where(i => a[i] != b[i])];

    [Theory]
    [InlineData('A', false, SpeakerSound.Sweep5fe0)]
    [InlineData('F', true, SpeakerSound.Sweep5eac)]
    public void Press_AInTheWorldOrFOnTheShip_AKill_ShowsTheMonsterUnderTheDiscAndRemovesItWhenTheDiscGoes(char command, bool ship, SpeakerSound swing)
    {
        // Arrange: 2e96 draws the disc over the view that still has the monster, 2e9c takes it away and then 2ed1-2f00 clear the monster (the world attack and the ship's fire clear it before 2e03 takes the disc away, but the screen is not redrawn until after, so the picture is the same).
        var session = StartedWithAMonsterToTheEast(ship);

        // Act.
        var (before, during, after, discs) = ShootEast(session, command, swing);

        // Assert.
        discs.ShouldBe(1);
        Window(session)[2].ShouldContain("KILLED");
        before.ShouldNotBe(after);
        Differences(during, before).ShouldBe(EastDiscPixels(), ignoreOrder: true);
        session.ActiveFlashes.ShouldBeEmpty();
    }

    [Theory]
    [InlineData('A', false, SpeakerSound.Sweep5fe0)]
    [InlineData('F', true, SpeakerSound.Sweep5eac)]
    public void Press_AInTheWorldOrFOnTheShip_AKillWithTheSoundOff_ShowsTheLiveViewAtOnce(char command, bool ship, SpeakerSound swing)
    {
        // Arrange: no disc is shown, so nothing is held and the monster is gone from the view as soon as the live view is drawn.
        var session = StartedWithAMonsterToTheEast(ship, soundOff: true);

        // Act.
        var (before, during, after, discs) = ShootEast(session, command, swing);

        // Assert.
        discs.ShouldBe(0);
        during.ShouldNotBe(before);
        before.ShouldNotBe(after);
    }

    [Theory]
    [InlineData('A', false, SpeakerSound.Sweep5fe0)]
    [InlineData('F', true, SpeakerSound.Sweep5eac)]
    public void Press_AInTheWorldOrFOnTheShip_AMiss_ShowsNoDiscAndNoHeldView(char command, bool ship, SpeakerSound swing)
    {
        // Arrange: nobody to the east.
        var session = StartedWorld(edit: bytes => bytes[FrigateItem] = 1);
        if (ship)
        {
            BoardTheFrigate(session);
        }

        // Act.
        var (_, during, after, discs) = ShootEast(session, command, swing);

        // Assert.
        discs.ShouldBe(0);
        during.ShouldBe(after);
    }

    // The monster of the lit view: one sprite block (stream of kind 1 at 0x100: x 8, row 1, colour 0, then the end), pixels 48 to 51 of rows 20 to 23 in colour 3.
    private const int SpriteX = 48;
    private const int SpriteY = 20;

    private GameSession LitWithAMonsterAboutToDie(byte[] rolls)
    {
        var sprites = new byte[0x800];
        sprites[0x100] = 8;
        sprites[0x101] = 0x01;
        var random = new ArmedRandom();
        var session = InTheDungeon(random: random, edit: bytes => bytes[Torches] = 1);
        _store.Files["MONSTERS"] = sprites;
        PlaceMonster(session, 6, 5, kind: 1);
        PressAndAdvance(session, BiosKeys.Character('I')); // The monster is in the view the torch draws; nothing happens in that turn (0xff).
        session.World!.Monsters[2, 4] = 1; // Nearly dead after the turn in which it stayed: it would flee from the torch turn at this health.
        random.Arm(rolls);
        return session;
    }

    private static bool MonsterShows(GameSession session) => session.Pixels[(SpriteY * 320) + SpriteX] == CgaColors.Palette1[3];

    [Fact]
    public void Press_AInADungeon_AKill_ShowsTheMonsterUnderTheDiscAndRemovesItWhenTheDiscGoes()
    {
        // Arrange: a lit view with the monster ahead and a hit that kills it (2e96 draws the disc before 2ed1 clears the monster).
        var session = LitWithAMonsterAboutToDie([0x00, 0x11, 0x01]);
        MonsterShows(session).ShouldBeTrue();
        PressAndAdvance(session, BiosKeys.Character('A'));

        // Act: during the swing and the disc.
        Wait(session, ToneMicroseconds(SpeakerSound.Sweep5fe0) + 50_000);
        bool during = MonsterShows(session);
        bool disc = session.ActiveFlashes.Count == 1;
        Wait(session, ToneMicroseconds(SpeakerSound.Sweep5ed7));

        // Assert.
        disc.ShouldBeTrue();
        during.ShouldBeTrue();
        session.ActiveFlashes.ShouldBeEmpty();
        MonsterShows(session).ShouldBeFalse();
        session.World!.Monsters[3, 4].ShouldBe((byte)0);
    }

    [Fact]
    public void Press_AInADungeon_AKill_DoesNotWait_TheNextKeyIsTakenAtOnce()
    {
        // Arrange.
        var session = LitWithAMonsterAboutToDie([0x00, 0x11, 0x01]);
        PressAndAdvance(session, BiosKeys.Character('A'));
        Wait(session, ToneMicroseconds(SpeakerSound.Sweep5fe0) + 50_000);
        session.ActiveFlashes.Count.ShouldBe(1);

        // Act: a key while the disc is still showing is answered in the same frame.
        PressAndAdvance(session, BiosKeys.Character(' '));

        // Assert.
        Window(session)[2].ShouldBe("CMD: PASS");
    }

    [Fact]
    public void Press_AInADungeon_AMiss_HoldsNothing()
    {
        // Arrange: a miss draws no disc, so the view is the live one at once.
        var session = LitWithAMonsterAboutToDie([0xff]);
        session.World!.Monsters[2, 4] = 0x40; // Healthy, so it stays in the cell after the miss.

        // Act.
        PressAndAdvance(session, BiosKeys.Character('A'));

        // Assert.
        session.ActiveFlashes.ShouldBeEmpty();
        MonsterShows(session).ShouldBeTrue();
    }
}

// Rolls 0xff (nothing happens, every strike misses) until armed, then the given bytes and 0xff again.
internal sealed class ArmedRandom : WorldDomination.Ultima.Two.Domain.Talk.IRandomByte
{
    private readonly Queue<byte> _rolls = new();

    public void Arm(params byte[] rolls)
    {
        foreach (byte roll in rolls)
        {
            _rolls.Enqueue(roll);
        }
    }

    public byte Next() => _rolls.TryDequeue(out byte roll) ? roll : (byte)0xff;
}
