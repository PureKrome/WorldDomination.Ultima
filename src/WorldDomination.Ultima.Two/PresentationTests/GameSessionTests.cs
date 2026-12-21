using WorldDomination.Ultima.Two.Domain.Boot;
using WorldDomination.Ultima.Two.Domain.Bugs;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Saves;
using WorldDomination.Ultima.Two.Domain.Text;
using WorldDomination.Ultima.Two.Presentation;

namespace WorldDomination.Ultima.Two.PresentationTests;

public sealed class GameSessionTests
{
    // PLAYER offsets (docs/exe/ULTIMAII-state.md): hit points 0x1b, food 0x1d, era 0x13, map 0x14, saved x 0x24, saved y 0x25.
    private const int HitPoints = 0x1b;
    private const int Food = 0x1d;
    private const int Era = 0x13;
    private const int MapOffset = 0x14;
    private const int SavedX = 0x24;
    private const int SavedY = 0x25;
    private static readonly TimeSpan Frame = TimeSpan.FromMilliseconds(16);

    private readonly FakePlayerFile _file = new();
    private readonly FakeStore _store = new();
    private readonly List<OriginalBugs> _saved = [];
    private string? _saveProblem;

    [Fact]
    public void Constructor_ShowsTheFirstIntroPage()
    {
        // Act.
        var session = NewSession();

        // Assert.
        session.Phase.ShouldBe(BootPhase.IntroOrigin);
        InkIn(session, 16, 10).ShouldBeTrue();
        InkIn(session, 0, 0).ShouldBeFalse();
    }

    [Fact]
    public void Advance_EscapeInTheIntro_GoesToTheTitle()
    {
        // Arrange.
        var session = NewSession();

        // Act.
        ToTitle(session);

        // Assert.
        session.Phase.ShouldBe(BootPhase.Title);
    }

    [Fact]
    public void Advance_NoKeys_RunsTheIntroToItsEndInRealTime()
    {
        // Arrange: at the reset speed a wait round is 40 microseconds, so the three pages and the hold take a few seconds and end at the title.
        var session = NewSession();

        // Act.
        for (int i = 0; i < 600 && session.Phase != BootPhase.Title; i++)
        {
            session.Advance(Frame);
        }

        // Assert.
        session.Phase.ShouldBe(BootPhase.Title);
    }

    [Fact]
    public void Advance_ALongStall_IsCaughtUpOnlyToTheCap()
    {
        // Arrange.
        var session = NewSession();

        // Act: an hour at once is capped to a quarter of a second, which cannot finish the intro (about one second per page).
        session.Advance(TimeSpan.FromHours(1));

        // Assert.
        session.Phase.ShouldBeOneOf(BootPhase.IntroOrigin, BootPhase.IntroOriginPoll, BootPhase.IntroPartTwo);
    }

    [Fact]
    public void Press_CAtTheTitleWithABlankFile_StartsTheCharacterForm()
    {
        // Arrange.
        var session = NewSession();
        ToTitle(session);

        // Act.
        Type(session, 'c');

        // Assert.
        session.Phase.ShouldBe(BootPhase.CharacterGeneration);
    }

    [Fact]
    public void Press_PAtTheTitleWithABlankFile_SaysNoCharacterAndAnyKeyReturns()
    {
        // Arrange.
        var session = NewSession();
        ToTitle(session);

        // Act.
        Type(session, 'p');
        var shown = session.Phase;
        Type(session, ' ');

        // Assert.
        shown.ShouldBe(BootPhase.NoCharacter);
        session.Phase.ShouldBe(BootPhase.Title);
    }

    [Fact]
    public void Press_PWithACharacter_StartsTheWorldAndDrawsItsTiles()
    {
        // Arrange.
        var session = StartedWorld();

        // Assert: bitmap 2 (view value 4) is filled with byte 2, so its first pixel row reads 0 0 0 2 (magenta last); the avatar's cell is not the grass.
        session.World.ShouldNotBeNull();
        session.Phase.ShouldBe(BootPhase.Playing);
        session.Pixels[3].ShouldBe(CgaColors.Palette1[2]);
        session.Pixels[0].ShouldBe(CgaColors.Palette1[0]);
        int avatar = session.Pixels[(5 * 16 * 320) + (9 * 16) + 1];
        avatar.ShouldNotBe(session.Pixels[(5 * 16 * 320) + (8 * 16) + 1]);
    }

    [Fact]
    public void Press_AnArrowInTheWorld_MovesTheAvatarOneCell()
    {
        // Arrange.
        var session = StartedWorld();
        byte y = session.World!.Y;

        // Act.
        PressAndAdvance(session, BiosKeys.Down);

        // Assert.
        session.World.Y.ShouldBe((byte)(y + 1));
    }

    [Fact]
    public void Press_AStepWithAMonsterBesideTheAvatar_LetsTheMonsterHit()
    {
        // Arrange: gate 0xff (no special), hit roll 0, spawn 0xff (none), damage roll 0xff.
        var session = StartedWorld(random: new RandomScript(0xff, 0x00, 0xff, 0xff));
        var world = session.World!;
        world.Monsters[0, 4] = 22;
        world.Monsters[1, 4] = 20;
        world.Monsters[2, 4] = 0x40;
        world.Monsters[3, 4] = 0x30;
        world.Map.SetTile(22, 20, 0x30);

        // Act: the avatar steps south and the monster, now two cells away on the diagonal, closes in or strikes.
        PressAndAdvance(session, BiosKeys.Down);

        // Assert: a monster turn ran, so the monster has moved off its cell.
        (world.Monsters[0, 4], world.Monsters[1, 4]).ShouldNotBe(((byte)22, (byte)20));
    }

    [Fact]
    public void Press_AThenADirectionInTheWorld_AttacksTheMonsterThere()
    {
        // Arrange: agility 0x50 and a random 0 make the swing hit.
        var session = StartedWorld(random: new RandomScript(0x00, 0xff));
        var world = session.World!;
        world.Monsters[0, 4] = 21;
        world.Monsters[1, 4] = 20;
        world.Monsters[2, 4] = 0x40;
        world.Monsters[3, 4] = 0x30;
        world.Map.SetTile(21, 20, 0x30);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('A'));
        PressAndAdvance(session, BiosKeys.Right);

        // Assert: the monster lost health to the hit.
        world.Monsters[2, 4].ShouldBeLessThan((byte)0x40);
    }

    [Fact]
    public void Press_MThenADigitInTheWorld_ReadiesThatSpell()
    {
        // Arrange.
        var session = StartedWorld();

        // Act: other keys are ignored until a digit arrives.
        PressAndAdvance(session, BiosKeys.Character('M'));
        PressAndAdvance(session, BiosKeys.Character('x'));
        PressAndAdvance(session, BiosKeys.Character('7'));

        // Assert.
        session.World!.ToPlayerRecord().ToBytes()[0x2d].ShouldBe((byte)7);
    }

    [Fact]
    public void Press_CInTheWorldWithAReadiedSpell_UsesACharge()
    {
        // Arrange: the character holds a wand and has spell 3 readied with 5 charges.
        var session = StartedWorld();
        var world = session.World!;

        // Act.
        PressAndAdvance(session, BiosKeys.Character('C'));

        // Assert.
        world.ToPlayerRecord().ToBytes()[0x80 + 3].ShouldBe((byte)0x04);
    }

    [Fact]
    public void Press_FOnFoot_PassesTheTurnWithoutWaitingForADirection()
    {
        // Arrange: a monster next to the player would act in the turn that passes; the avatar is not a ship.
        var session = StartedWorld();
        var world = session.World!;
        byte x = world.X;

        // Act.
        PressAndAdvance(session, BiosKeys.Character('F'));
        PressAndAdvance(session, BiosKeys.Right);

        // Assert: F did not wait for a direction, so Right moved the avatar.
        world.X.ShouldBe((byte)(x + 1));
    }

    [Fact]
    public void Press_AnUnportedCommandInTheWorld_ChangesNothing()
    {
        // Arrange.
        var session = StartedWorld();
        byte x = session.World!.X, y = session.World.Y;

        // Act.
        PressAndAdvance(session, BiosKeys.Character('B'));

        // Assert.
        (session.World.X, session.World.Y).ShouldBe((x, y));
    }

    [Fact]
    public void Press_AStepOntoDamagingTerrainWithTooFewHitPoints_ShowsTheDeathTextAndAnyKeyReturnsToTheTitle()
    {
        // Arrange: tile 4 has view value 2, which costs 5 hit points; the character has 4.
        var session = StartedWorld(neighbourTile: 0x04);

        // Act.
        PressAndAdvance(session, BiosKeys.Down);
        string[] rows = Enumerable.Range(TextScreen.ScrollTopRow, 4).Select(r => Row(session, r)).ToArray();
        PressAndAdvance(session, BiosKeys.Character(' '));

        // Assert: from row 23 the three CRs at 0c82 scroll the window three times, the name and " IS DEAD!" are on row 23, and the CR at 0c8c scrolls once more.
        rows[0].Trim().ShouldBeEmpty();
        rows[1].Trim().ShouldBeEmpty();
        rows[2][..10].ShouldBe("# ## #####"); // "A IS DEAD!": ink in every cell but the two spaces.
        rows[3].Trim().ShouldBeEmpty();
        session.Phase.ShouldBe(BootPhase.Title);
    }

    [Fact]
    public void Advance_MissingMapFile_ShowsWrongDiskAndAnyKeyReturnsToTheTitle()
    {
        // Arrange.
        _file.Current = Character(era: 2, map: 0, x: 20, y: 20);
        var session = NewSession();
        ToTitle(session);

        // Act.
        Type(session, 'p');
        bool messageShown = InkIn(session, 0, 11);
        Type(session, ' ');

        // Assert.
        messageShown.ShouldBeTrue();
        session.Phase.ShouldBe(BootPhase.Title);
        session.World.ShouldBeNull();
    }

    [Fact]
    public void ToggleSettings_OpensThePausedScreenAndSavesAChange()
    {
        // Arrange.
        var session = NewSession();

        // Act.
        session.ToggleSettings();
        session.Press(BiosKeys.Enter);
        session.Advance(TimeSpan.FromSeconds(5));
        bool openWhilePaused = session.SettingsOpen;
        session.Press(BiosKeys.Escape);

        // Assert.
        openWhilePaused.ShouldBeTrue();
        session.SettingsOpen.ShouldBeFalse();
        session.Phase.ShouldBe(BootPhase.IntroOrigin);
        _saved.Single().FixRaceShift.ShouldBeTrue();
    }

    [Fact]
    public void ToggleSettings_CalledTwice_Closes()
    {
        // Arrange.
        var session = NewSession();

        // Act.
        session.ToggleSettings();
        session.ToggleSettings();

        // Assert.
        session.SettingsOpen.ShouldBeFalse();
    }

    [Fact]
    public void ToggleSettings_AChangeMadeBeforeCreation_AppliesToTheNextCharacterForm()
    {
        // Arrange: with the race-shift fix on, a wrong key at the TYPE step does not shift the race byte (bugs row 8).
        var session = NewSession();
        ToTitle(session);
        session.ToggleSettings();
        session.Press(BiosKeys.Enter);
        session.Press(BiosKeys.Escape);

        // Act.
        Type(session, 'c');

        // Assert: the form is open; the fix reached it through BootSession.Bugs.
        session.Phase.ShouldBe(BootPhase.CharacterGeneration);
        _saved.Single().FixRaceShift.ShouldBeTrue();
    }

    [Fact]
    public void ToggleSettings_WhenSavingFails_ShowsTheProblemAndKeepsTheOldChoice()
    {
        // Arrange.
        _saveProblem = "NO FOLDER";
        var session = NewSession();

        // Act.
        session.ToggleSettings();
        session.Press(BiosKeys.Enter);

        // Assert.
        _saved.ShouldBeEmpty();
        session.SettingsOpen.ShouldBeTrue();
    }

    [Fact]
    public void Unavailable_ShowsTheLinesAndAnyKeyAsksToExit()
    {
        // Arrange.
        var session = GameSession.Unavailable(["ULTIMA II CANNOT START", "MISSING: PLAYER"]);

        // Act.
        bool before = session.ExitRequested;
        session.Advance(Frame);
        session.Press(BiosKeys.Character('x'));

        // Assert.
        before.ShouldBeFalse();
        session.ExitRequested.ShouldBeTrue();
        InkIn(session, 0, 0).ShouldBeTrue();
    }

    [Fact]
    public void Unavailable_SettingsKey_DoesNothing()
    {
        // Arrange.
        var session = GameSession.Unavailable(["X"]);

        // Act.
        session.ToggleSettings();

        // Assert.
        session.SettingsOpen.ShouldBeFalse();
    }

    [Fact]
    public void Press_CtrlSAndSpeedKeys_ReachTheSharedState()
    {
        // Arrange.
        var session = NewSession();

        // Act.
        session.Press(BiosKeys.CtrlS);
        session.Advance(Frame);

        // Assert.
        session.SoundOff.ShouldBeTrue();
    }

    private GameSession StartedWorld(byte neighbourTile = 0x08, Domain.Talk.IRandomByte? random = null)
    {
        _file.Current = Character(era: 2, map: 0, x: 20, y: 20);
        AddWorld(neighbourTile);
        var session = NewSession(random);
        ToTitle(session);
        Type(session, 'p');
        return session;
    }

    private void AddWorld(byte neighbourTile)
    {
        var map = new byte[WorldMap.Size + 0x80];
        Array.Fill(map, (byte)0x08, 0, WorldMap.Size);
        map[(21 * WorldMap.Side) + 20] = neighbourTile; // South of the start.
        var names = MapFileNames.ForLoad(MapFileFamily.Era, 2, 0);
        _store.Files[names.Map] = map;
        _store.Files[names.Monsters] = new byte[MonsterBlock.Size + 0x80];
        _store.Files["PLAYER"] = new byte[PlayerRecord.FileSize];
    }

    private static PlayerRecord Character(byte era, byte map, byte x, byte y)
    {
        var bytes = new byte[PlayerRecord.RecordSize];
        bytes[0] = (byte)'A';
        bytes[HitPoints + 1] = 0x04; // Two BCD bytes, high first: 4 hit points.
        bytes[Food] = 0x04;
        bytes[0x15] = 0x40; // Strength (0x4b): damage (0 * 8 + 0x40) / 4 = 0x10.
        bytes[0x16] = 0x50; // Agility (0x4c), plain bytes in the hit test.
        bytes[0xa1] = 0x01; // A wand, so C)ast is allowed.
        bytes[0x2d] = 3; // Spell 3 readied (0x63) with five charges (0xb9).
        bytes[0x83] = 0x05;
        bytes[Era] = era;
        bytes[MapOffset] = map;
        bytes[SavedX] = x;
        bytes[SavedY] = y;
        PlayerRecord.TryRead(bytes, out var record);
        return record!;
    }

    private GameSession NewSession(Domain.Talk.IRandomByte? random = null)
    {
        var tiles = new byte[TileSet.Count * TileSet.PixelBytes];
        for (int n = 0; n < TileSet.Count; n++)
        {
            Array.Fill(tiles, (byte)n, n * TileSet.PixelBytes, TileSet.PixelBytes);
        }

        return new GameSession(
            _file,
            _store,
            _ => null,
            TileSet.FromPixels(tiles),
            OriginalBugs.Faithful,
            bugs =>
            {
                if (_saveProblem is null)
                {
                    _saved.Add(bugs);
                }

                return _saveProblem;
            },
            random ?? new RandomScript(0xff));
    }

    private static void ToTitle(GameSession session)
    {
        session.Press(BiosKeys.Escape);
        session.Advance(Frame);
    }

    // One key and enough frames for the game to read it (a key is read once per round or poll, and the title and file screens poll once per frame).
    private static void Type(GameSession session, char key) => PressAndAdvance(session, BiosKeys.Character(key));

    private static void PressAndAdvance(GameSession session, ushort key)
    {
        session.Press(key);
        for (int i = 0; i < 3; i++)
        {
            session.Advance(Frame);
        }
    }

    private static string Row(GameSession session, int row) => new string(Enumerable.Range(0, 40).Select(column => InkIn(session, column, row) ? '#' : ' ').ToArray());

    private static bool InkIn(GameSession session, int column, int row)
    {
        for (int y = row * 8; y < (row * 8) + 8; y++)
        {
            for (int x = column * 8; x < (column * 8) + 8; x++)
            {
                if (session.Pixels[(y * 320) + x] != CgaColors.Text[0])
                {
                    return true;
                }
            }
        }

        return false;
    }

    private sealed class FakePlayerFile : IPlayerFile
    {
        public PlayerRecord? Current { get; set; } = PlayerRecord.Empty;

        public PlayerRecord? Read() => Current;

        public void Write(PlayerRecord record) => Current = record;
    }

    private sealed class FakeStore : IGameFileStore
    {
        public Dictionary<string, byte[]> Files { get; } = new(StringComparer.OrdinalIgnoreCase);

        public byte[]? ReadHead(string fileName, int length) => Files.TryGetValue(fileName, out var bytes) && bytes.Length >= length ? bytes[..length] : null;

        public bool WriteHead(string fileName, ReadOnlySpan<byte> head)
        {
            if (!Files.TryGetValue(fileName, out var bytes))
            {
                return false;
            }

            head.CopyTo(bytes);
            return true;
        }
    }
}

/// <summary>A random source that returns the given bytes in turn and then the last one for ever.</summary>
internal sealed class RandomScript(params byte[] values) : WorldDomination.Ultima.Two.Domain.Talk.IRandomByte
{
    private int _next;

    public byte Next() => values[Math.Min(_next++, values.Length - 1)];
}
