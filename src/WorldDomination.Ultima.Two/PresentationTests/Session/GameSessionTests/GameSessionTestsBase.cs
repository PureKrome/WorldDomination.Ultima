namespace WorldDomination.Ultima.Two.PresentationTests.Session.GameSessionTests;

public abstract class GameSessionTestsBase : IDisposable
{
    // Map tiles; the terrain of cmd_E_enter is the tile divided by 4.
    internal const byte VillageTile = 0x14;

    internal const byte TowerTile = 0x1c;

    internal const byte SignTile = 0x28;

    // PLAYER offsets: [e3] the STRANGE COIN and [47] the class.
    internal const int StrangeCoin = 0xad;

    internal const int CharacterClass = 0x11;

    // PLAYER offsets (docs/ultima2/exe/ULTIMAII-state.md): hit points 0x1b, food 0x1d, era 0x13, map 0x14, saved x 0x24, saved y 0x25.
    internal const int HitPoints = 0x1b;

    internal const int Food = 0x1d;

    internal const int Era = 0x13;

    internal const int MapOffset = 0x14;

    internal const int SavedX = 0x24;

    internal const int SavedY = 0x25;

    internal static readonly TimeSpan Frame = TimeSpan.FromMilliseconds(16);

    private protected readonly FakePlayerFile _file = new();

    private protected readonly FakeStore _store = new();

    protected readonly List<OriginalBugs> _saved = [];

    protected readonly List<GameEnhancements> _savedExtras = [];

    protected readonly List<DisplaySettings> _savedDisplays = [];

    protected OriginalBugs _bugs = OriginalBugs.Faithful;

    protected GameEnhancements _extras = GameEnhancements.None;

    protected DisplaySettings _display = new();

    protected string? _displayProblem;

    protected string? _saveProblem;

    protected SidecarPlayerFile? _sidecarFile;

    internal const byte DungeonTile = 0x24;

    // PLAYER offsets: [64] torches and [66] tools.
    internal const int Torches = 0x2e;

    internal const int Tools = 0x30;

    internal const byte LadderUp = 0x10;

    internal const byte LadderDown = 0x20;

    internal const byte Wall = 0x80;

    // PLAYER offsets: [63] the readied spell, [b6] the charges and [d7] the wands.
    internal const int ReadiedSpell = 0x2d;

    internal const int Charges = 0x80;

    internal const int Wands = 0xa1;

    // [5d], where the world loop stores the key it read.
    internal const int LastKey = 0x27;

    internal const byte Chest = 0x40;

    // PLAYER offsets: [58]-[59] the gold (hundreds first), the strange coin (SpaceOffsets.StrangeCoin).
    internal const int GoldHundreds = 0x22;

    internal const int Coins = 0xad;

    internal const int FrigateItem = 0xa0 + 12; // PLAYER offset.

    internal const byte FrigateTile = 0x48; // Terrain 0x24.

    // The monster of the lit view: one sprite block (stream of kind 1 at 0x100: x 8, row 1, colour 0, then the end), pixels 48 to 51 of rows 20 to 23 in colour 3.
    internal const int SpriteX = 48;

    internal const int SpriteY = 20;

    // PLAYER offsets: the weapons and the armour counts, the readied weapon, the worn armour and the magical helm.
    internal const int Weapons = 0x40;

    internal const int ArmourCounts = 0x60;

    internal const int ReadiedWeapon = 0x2b;

    internal const int Helm = 0xa5;

    // PLAYER offsets: [62] the armour, [e5] the fuel and the ANKH that boarding needs.
    internal const int Armour = 0x2c;

    internal const int Fuel = 0xaf;

    internal const int Ankh = 0xa0 + 7;

    // The map tile of a parked rocket.
    internal const byte ParkedRocketTile = 0x50;

    // Longer than the hyperwarp-in of the start.
    internal const int FlightFrames = 600;

    internal const int DungeonMapKey = (2 * 8) + 5; // Era 2, map 5.

    internal static readonly int White = CgaColors.Palette1[3];

    internal const int UltimaOneFloor = unchecked((int)0xFF000066);

    internal const int UltimaOneWall = unchecked((int)0xFFAAAAAA);

    internal const int UltimaOneDoor = unchecked((int)0xFFAA5500);

    internal const int UltimaOneLadder = unchecked((int)0xFF55FF55);

    internal const int UltimaOnePlayer = unchecked((int)0xFFFFFF55);

    internal const int UltimaOneMarker = unchecked((int)0xFFFF55FF);

    internal const int SharedDungeonKey = (1 * 8) + 5; // Era 1, map 5: the lowest era with a dungeon file, the canonical key of the one dungeon memory.

    protected readonly List<string> _tempFolders = [];

    protected string? _sidecarFolder;

    internal const int PeriodRowNumber = 24;

    internal const int DestinationOffset = 0x37; // [6d] in the record.

    internal const byte ParkedPlaneTile = 0x4c;

    internal const int BrassButton = 0xab; // PLAYER offset.

    internal const int PlaneItem = 0xa0 + 9; // PLAYER offset.

    // Longer than any round of the flight at the start speed (108 ms), in frames.
    internal const int RoundFrames = 8;

    internal const byte HorseTile = 0x44;

    internal const byte WaterTile = 0x00;

    internal const byte GrassTile = 0x08;

    internal const byte RingFieldTileValue = 0x5c;

    internal const byte EraGateTile = 0xc0; // View value 0x60.

    // 6e30 starts the speaker at 0x2200 before the first star pass.
    internal const ushort FlightSweepStart = 0x2200;

    internal const int SpeedRow = 24;

    internal const string SpeedRowStart = "                              ";

    protected ushort _lastSpeedWord;

    internal static void Place(OverworldState world, byte x, byte y, byte tile)
    {
        world.Monsters[0, 4] = x;
        world.Monsters[1, 4] = y;
        world.Monsters[3, 4] = tile;
    }

    protected GameSession StartedOn(byte tile)
    {
        var session = StartedWorld();
        session.World!.Map.SetTile(20, 20, tile);
        session.World.RefreshView();
        return session;
    }

    protected GameSession InTheVillage(Action<byte[]>? edit = null, Domain.Talk.IRandomByte? random = null)
    {
        var session = StartedWorld(random: random, edit: edit);
        session.World!.Map.SetTile(20, 20, VillageTile);
        session.World.RefreshView();
        AddVillage();
        PressAndAdvance(session, BiosKeys.Character('E'));
        return session;
    }

    protected void AddVillage()
    {
        var names = MapFileNames.ForLoad(MapFileFamily.Era, 2, 1);
        var map = new byte[WorldMap.Size + 0x80];
        Array.Fill(map, (byte)0x08, 0, WorldMap.Size);
        _store.Files[names.Map] = map;
        _store.Files[names.Monsters] = new byte[MonsterBlock.Size + 0x80];
        var talk = new byte[MonsterBlock.Size];
        "HELLO"u8.CopyTo(talk.AsSpan(1));
        _store.Files[names.Talk] = talk;
    }

    // The game time of that many 16 ms frames.
    internal static void Run(GameSession session, int frames) => Wait(session, frames * Frame.TotalMicroseconds);

    internal static string[] Status(GameSession session) =>
        [.. Enumerable.Range(20, 4).Select(row => session.TextRow(row)[30..].TrimEnd())];

    internal static HashSet<int> ColoursIn(GameSession session, int column, int row, int cells)
    {
        var colours = new HashSet<int>();
        for (int y = row * 8; y < (row * 8) + 8; y++)
        {
            for (int x = column * 8; x < (column + cells) * 8; x++)
            {
                colours.Add(session.Pixels[(y * 320) + x]);
            }
        }

        return colours;
    }

    protected GameSession TalkingToAGuard(bool logOn)
    {
        _extras = new GameEnhancements { ConversationLog = logOn };
        var session = WithSidecar(() => InTheVillage());
        Place(session.World!, x: 32, y: 62, tile: 0x60);
        return session;
    }

    internal static void Talk(GameSession session)
    {
        PressAndAdvance(session, BiosKeys.Character('T'));
        PressAndAdvance(session, BiosKeys.Right);
        Run(session, 200);
    }

    // The ending waits for its tones (64 of 5ed7 and two of 5fa6) besides its delays: well under half a minute in all.
    internal static void FinishEnding(GameSession session) => Wait(session, 30_000_000);

    protected GameSession StartedMinaxFight(byte health, byte minaxX = 21, bool withEndingMap = true, byte highHitPoints = 0)
    {
        var character = Character(era: 2, map: 3, x: 20, y: 20);
        var bytes = character.ToBytes();
        bytes[HitPoints] = highHitPoints;
        PlayerRecord.TryRead(bytes, out var record);
        _file.Current = record!;
        var names = MapFileNames.ForLoad(MapFileFamily.Era, 2, 3);
        var map = new byte[WorldMap.Size + 0x80];
        Array.Fill(map, (byte)0x08, 0, WorldMap.Size);
        _store.Files[names.Map] = map;
        var monsters = new byte[MonsterBlock.Size + 0x80];
        _store.Files[names.Monsters] = monsters;
        _store.Files["PLAYER"] = new byte[PlayerRecord.FileSize];
        if (withEndingMap)
        {
            var ending = new byte[WorldMap.Size + 0x80];
            Array.Fill(ending, (byte)0x30, 0, WorldMap.Size);
            _store.Files["MAPX30"] = ending;
        }

        var session = NewSession(new RandomScript(0x00, 0x05));
        ToTitle(session);
        Type(session, 'p');
        var world = session.World!;
        world.Monsters[0, 4] = minaxX;
        world.Monsters[1, 4] = 20;
        world.Monsters[2, 4] = health;
        world.Monsters[3, 4] = 0x40;
        world.Map.SetTile(minaxX, 20, 0x40);
        return session;
    }

    protected GameSession StartedWorld(byte neighbourTile = 0x08, Domain.Talk.IRandomByte? random = null, Action<byte[]>? edit = null)
    {
        var bytes = Character(era: 2, map: 0, x: 20, y: 20).ToBytes();
        edit?.Invoke(bytes);
        PlayerRecord.TryRead(bytes, out var record);
        _file.Current = record!;
        AddWorld(neighbourTile);
        var session = NewSession(random);
        ToTitle(session);
        Type(session, 'p');
        return session;
    }

    protected void AddWorld(byte neighbourTile)
    {
        var map = new byte[WorldMap.Size + 0x80];
        Array.Fill(map, (byte)0x08, 0, WorldMap.Size);
        map[(21 * WorldMap.Side) + 20] = neighbourTile; // South of the start.
        var names = MapFileNames.ForLoad(MapFileFamily.Era, 2, 0);
        _store.Files[names.Map] = map;
        _store.Files[names.Monsters] = new byte[MonsterBlock.Size + 0x80];
        _store.Files["PLAYER"] = new byte[PlayerRecord.FileSize];
    }

    internal static PlayerRecord Character(byte era, byte map, byte x, byte y)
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

    protected GameSession NewSession(Domain.Talk.IRandomByte? random = null)
    {
        var tiles = new byte[TileSet.Count * TileSet.PixelBytes];
        for (int n = 0; n < TileSet.Count; n++)
        {
            Array.Fill(tiles, (byte)n, n * TileSet.PixelBytes, TileSet.PixelBytes);
        }

        // Water has one row of its own, so that its rotation can be seen.
        Array.Fill(tiles, (byte)0x55, 0, TileSet.RowBytes);

        return new GameSession(
            _sidecarFile ?? (IPlayerFile)_file,
            _store,
            _ => null,
            TileSet.FromPixels(tiles),
            _bugs,
            bugs =>
            {
                if (_saveProblem is null)
                {
                    _saved.Add(bugs);
                }

                return _saveProblem;
            },
            random ?? new RandomScript(0xff),
            _extras,
            extras =>
            {
                _savedExtras.Add(extras);
                return null;
            },
            _display,
            display =>
            {
                if (_displayProblem is null)
                {
                    _savedDisplays.Add(display);
                }

                return _displayProblem;
            });
    }

    internal static void ToTitle(GameSession session)
    {
        session.Press(BiosKeys.Escape);
        session.Advance(Frame);
    }

    // One key and enough frames for the game to read it (a key is read once per round or poll, and the title and file screens poll once per frame).
    internal static void Type(GameSession session, char key) => PressAndAdvance(session, BiosKeys.Character(key));

    internal static void PressAndAdvance(GameSession session, ushort key)
    {
        session.Press(key);
        for (int i = 0; i < 3; i++)
        {
            session.Advance(Frame);
        }
    }

    // The four rows of the command window as text, without the status panel to their right.
    internal static string[] Window(GameSession session) =>
        [.. Enumerable.Range(TextScreen.ScrollTopRow, 4).Select(row => session.TextRow(row)[..(CommandWindow.Width + 1)].TrimEnd())];

    // The command window only: columns 30 to 39 hold the status panel.
    internal static string Row(GameSession session, int row) => new string(Enumerable.Range(0, CommandWindow.Width + 1).Select(column => InkIn(session, column, row) ? '#' : ' ').ToArray());

    internal static bool InkIn(GameSession session, int column, int row)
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

    protected int FirstDisplayRow => SettingsScreen.Switches.Count + SettingsScreen.Extras.Count;

    internal static void MoveTo(GameSession session, int row)
    {
        for (int i = 0; i < row; i++)
        {
            session.Press(BiosKeys.Down);
        }
    }

    protected GameSession InTheDungeon(Action<byte[]>? edit = null, Domain.Talk.IRandomByte? random = null)
    {
        var session = StartedWorld(random: random, edit: edit);
        session.World!.Map.SetTile(20, 20, DungeonTile);
        session.World.RefreshView();
        AddDungeon(5);
        PressAndAdvance(session, BiosKeys.Character('E'));
        return session;
    }

    // Open cells, but a wall at (15, 15) of every level, where a spawn roll of 0xff looks: no monster appears by itself.
    protected void AddDungeon(byte map)
    {
        var names = MapFileNames.ForLoad(MapFileFamily.Era, 2, map);
        var cells = new byte[WorldMap.Size + 0x80];
        for (int level = 0; level < 16; level++)
        {
            cells[(level * 0x100) + 0xff] = Wall;
        }

        _store.Files[names.Map] = cells;
        _store.Files[names.Monsters] = new byte[MonsterBlock.Size + 0x80];
        _store.Files["MONSTERS"] = new byte[0x800];
    }

    // A cell of level 0: the map's 4096 bytes are 16 levels of 16 x 16 cells.
    internal static void SetCell(GameSession session, int x, int y, byte value)
    {
        int index = (y * 16) + x;
        session.World!.Map.SetTile((byte)(index % WorldMap.Side), (byte)(index / WorldMap.Side), value);
    }

    internal static void PlaceMonster(GameSession session, byte x, byte y, byte kind)
    {
        var monsters = session.World!.Monsters;
        monsters[0, 4] = x;
        monsters[1, 4] = y;
        monsters[2, 4] = 0x40;
        monsters[3, 4] = kind;
        monsters[4, 4] = 0;
        SetCell(session, x, y, kind);
    }

    // Game time in the longest steps Advance takes (250 ms). Each Advance call costs more than the game time it runs, so few
    // long steps are much faster than many 16 ms frames.
    internal static void Wait(GameSession session, double microseconds)
    {
        for (double left = microseconds; left > 0; left -= GameSession.MaximumCatchUpMicroseconds)
        {
            session.Advance(TimeSpan.FromMicroseconds(Math.Min(left, GameSession.MaximumCatchUpMicroseconds)));
        }
    }

    // Any pixel of the view area (rows 0 to 159) that is not black.
    internal static bool ViewHasInk(GameSession session) => session.Pixels.AsSpan(0, 160 * 320).ContainsAnyExcept(CgaColors.Palette1[0]);

    internal static RandomScript AfterTheEntryTurn(params byte[] rolls) => AfterTurns(1, rolls);

    // The spawn of a turn without monsters takes 62 bytes; 0xff afterwards means nothing appears and every strike misses.
    internal static RandomScript AfterTurns(int turns, params byte[] rolls) => new([.. Enumerable.Repeat((byte)0xff, 62 * turns), .. rolls, 0xff]);

    internal static void Ready(byte[] bytes, byte spell, byte charges)
    {
        bytes[ReadiedSpell] = spell;
        bytes[Charges + spell] = charges;
    }

    public static TheoryData<char> Letters => [.. Enumerable.Range('A', 26).Select(code => (char)code)];

    // The keys a command waits for: a digit, a direction, the return of Y)ell or any key to leave the status screen.
    internal static ushort[] Answers(char letter) => letter switch
    {
        'M' => [BiosKeys.Character('1')],
        'R' or 'W' => [BiosKeys.Character('0')],
        'O' or 'S' or 'T' or 'U' => [BiosKeys.Right],
        'Y' => [BiosKeys.Enter],
        'Z' => [BiosKeys.Character(' ')],
        _ => []
    };

    internal static double ToneMicroseconds(SpeakerSound sound) => SpeakerRoutines.Play(sound, SpeakerConditions.From(new GameSpeed(), false)).TotalMicroseconds;

    protected GameSession StartedWithAHittingMonster(bool soundOff = false)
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

    // A monster on the cell east of the start (21, 20) that one blow or shot kills; the rolls are a hit (0x00), the gold, the experience and a quiet rest.
    protected GameSession StartedWithAMonsterToTheEast(bool ship = false, bool soundOff = false, byte health = 0x08, params byte[] rolls)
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

    internal static void BoardTheFrigate(GameSession session)
    {
        var world = session.World!;
        world.Map.SetTile(world.X, world.Y, FrigateTile);
        world.RefreshView();
        BoardCommand.Run(world);
    }

    // The view before the swing, while the disc shows, and after it is taken away.
    internal static (int[] Before, int[] During, int[] After, int Discs) ShootEast(GameSession session, char command, SpeakerSound swing)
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
    internal static HashSet<int> EastDiscPixels()
    {
        var flash = ScreenFlash.DiscToward(Direction.East);
        var video = new CgaVideo();
        video.XorTile(flash.X, flash.Y, ScreenFlash.DiscRows);
        return [.. Enumerable.Range(0, CgaVideo.Width * 160).Where(i => video.PixelAt(i % CgaVideo.Width, i / CgaVideo.Width) != 0)];
    }

    internal static HashSet<int> Differences(int[] a, int[] b) => [.. Enumerable.Range(0, a.Length).Where(i => a[i] != b[i])];

    protected GameSession LitWithAMonsterAboutToDie(byte[] rolls)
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

    internal static bool MonsterShows(GameSession session) => session.Pixels[(SpriteY * 320) + SpriteX] == CgaColors.Palette1[3];

    internal static int[] ViewArea(GameSession session) => session.Pixels[..(160 * 320)];

    // The idle wait over land: only the player's own cell is drawn each pass.
    internal static double LandIdlePassMicroseconds(GameSpeed speed) =>
        IdleTiming.PassesPerIdle * (IdleTiming.PollMicroseconds(speed) + IdleTiming.RedrawMicroseconds(1));

    // The pixels of the view cell north of the avatar, (9, 4).
    internal static int[] WaterCell(GameSession session) =>
        [.. Enumerable.Range(4 * 16, 16).SelectMany(y => session.Pixels[((y * 320) + (9 * 16))..((y * 320) + (10 * 16))])];

    protected PlayerRecord SavedPlayer()
    {
        PlayerRecord.TryRead(_store.Files["PLAYER"], out var record);
        return record!;
    }

    // The helm's map over a world whose row n has 0x10 (dense) in the first 1 + n / 4 columns, so the picture says which row is at the top.
    protected GameSession ViewingHelmMap(byte helms = 1)
    {
        var session = StartedWorld(edit: bytes => bytes[Helm] = helms);
        for (int y = 0; y < WorldMap.Side; y++)
        {
            for (int x = 0; x < WorldMap.Side; x++)
            {
                session.World!.Map.SetTile((byte)x, (byte)y, x <= y / 4 ? (byte)0x10 : (byte)0);
            }
        }

        PressAndAdvance(session, BiosKeys.Character('V'));
        return session;
    }

    // The scroll step is four rows, so the lit width of the top line gives the row.
    internal static int TopRow(GameSession session) =>
        Enumerable.Range(16, 256).Count(x => session.Pixels[(16 * 320) + x] == CgaColors.Palette1[3]) - 4;

    internal static void Hyperwarp(GameSession session, string coordinates)
    {
        PressAndAdvance(session, BiosKeys.Character('H'));
        foreach (char digit in coordinates)
        {
            PressAndAdvance(session, BiosKeys.Character(digit));
        }

        Run(session, FlightFrames);
    }

    // Game time in the longest step Advance takes (250 ms) until the condition holds; see Wait.
    internal static void RunUntil(GameSession session, Func<GameSession, bool> done)
    {
        var step = TimeSpan.FromMicroseconds(GameSession.MaximumCatchUpMicroseconds);
        for (int i = 0; i < FlightFrames; i++)
        {
            session.Advance(step);
            if (done(session))
            {
                return;
            }
        }

        throw new ShouldAssertException($"The condition did not hold within {FlightFrames} steps of {step.TotalMilliseconds} ms.");
    }

    // The window is 31 wide in flight, so a row is read up to the panel's labels, which start with two spaces.
    internal static string[] FlightWindow(GameSession session) =>
        [.. Enumerable.Range(20, 4).Select(row => session.TextRow(row)[..30].TrimEnd())];

    protected GameSession InTheRocket(byte fuel = 0x10, byte armour = 5)
    {
        var session = StartedWorld(edit: bytes =>
        {
            bytes[Fuel] = fuel;
            bytes[Armour] = armour;
            bytes[Ankh] = 1;
        });
        var world = session.World!;
        world.Map.SetTile(20, 20, ParkedRocketTile);
        world.RefreshView();
        BoardCommand.Run(world);
        return session;
    }

    protected GameSession InOrbit()
    {
        var session = InTheRocket();
        PressAndAdvance(session, BiosKeys.Character('L'));
        Run(session, FlightFrames);
        return session;
    }

    // The map the landing on Earth loads: era 4.
    protected void AddEarth(byte tile)
    {
        var names = MapFileNames.ForLoad(MapFileFamily.Era, 4, 0);
        var map = new byte[WorldMap.Size + 0x80];
        Array.Fill(map, tile, 0, WorldMap.Size);
        _store.Files[names.Map] = map;
        _store.Files[names.Monsters] = new byte[MonsterBlock.Size + 0x80];
    }

    // Whether any pixel of grid cell (cx, cy) of the F3 map has the colour: the grid is 10 pixel cells from (80, 8).
    internal static bool CellHas(GameSession session, int cx, int cy, int colour) => Region(session, 80 + (cx * 10), 8 + (cy * 10), 10, colour);

    // The legend swatch at a text row and column is an 8 x 8 cell.
    internal static bool SwatchHas(GameSession session, int row, int column, int colour) => Region(session, column * 8, row * 8, 8, colour);

    internal static bool Region(GameSession session, int left, int top, int side, int colour) =>
        Enumerable.Range(top, side).Any(py => Enumerable.Range(left, side).Any(px => session.Pixels[(py * 320) + px] == colour));

    // The sidecar as it is on disk, or null when there is no file yet.
    protected PlayerSidecar? SidecarOnDisk(GameSession session)
    {
        string path = Path.Combine(_sidecarFolder!, "PLAYER.json");
        if (!File.Exists(path))
        {
            return null;
        }

        PlayerSidecar.Parse(File.ReadAllBytes(path), session.World!.ToPlayerRecord().Name, out var sidecar).ShouldBe(SidecarStatus.Usable);
        return sidecar;
    }

    internal static bool CellOnDisk(PlayerSidecar? sidecar, GameSession session) =>
        sidecar is not null && sidecar.IsMapCellSeen(DungeonMapKey, 0, session.World!.X, session.World.Y);

    // Era `era` gets a map like AddDungeon's, with an extra wall at cell 1 of level 15 when `different`.
    protected void AddDungeonOfEra(byte era, bool different, byte map = 5)
    {
        AddDungeon(map);
        var source = MapFileNames.ForLoad(MapFileFamily.Era, 2, map);
        var names = MapFileNames.ForLoad(MapFileFamily.Era, era, map);
        byte[] cells = [.. _store.Files[source.Map]];
        if (different)
        {
            cells[(15 * 0x100) + 1] = Wall;
        }

        _store.Files[names.Map] = cells;
    }

    // In the dungeon with a torch lit by I and that many turns of light left. The 150 turns a torch burns and their count down
    // have their own Domain tests (IgniteCommandTests, DungeonTurnTests), so a test of the burn-out starts near the end of them.
    protected GameSession WithTorchTurnsLeft(byte turns)
    {
        var session = InTheDungeon(edit: bytes => bytes[Torches] = 1);
        PressAndAdvance(session, BiosKeys.Character('I'));
        session.World!.StepToggle = turns;
        return session;
    }

    // Starts in the era 2 dungeon with the other eras' files added by the caller and the sidecar seeded before the map is first drawn.
    protected GameSession InTheDungeonSeeded(Action<PlayerSidecar> seed)
    {
        var session = StartedWorld(edit: bytes => bytes[Torches] = 1);
        session.World!.Map.SetTile(20, 20, DungeonTile);
        session.World.RefreshView();
        AddDungeon(5);
        AddDungeonOfEra(1, different: false);
        AddDungeonOfEra(3, different: true); // its walls differ and it still shares
        seed(_sidecarFile!.GetSidecar(session.World.ToPlayerRecord()));
        PressAndAdvance(session, BiosKeys.Character('E'));
        return session;
    }

    protected bool[] Known(GameSession session) => [.. Enumerable.Range(0, PlayerSidecar.EraCount).Select(era => _sidecarFile!.GetSidecar(session.World!.ToPlayerRecord()).IsPeriodKnown(era))];

    public void Dispose()
    {
        foreach (string folder in _tempFolders.Where(Directory.Exists))
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    protected GameSession StartedOnInEra(byte era)
    {
        var names = MapFileNames.ForLoad(MapFileFamily.Era, era, 0);
        var map = new byte[WorldMap.Size + 0x80];
        Array.Fill(map, (byte)0x08, 0, WorldMap.Size);
        _store.Files[names.Map] = map;
        _store.Files[names.Monsters] = new byte[MonsterBlock.Size + 0x80];
        var session = StartedWorld(edit: bytes => bytes[Era] = era);
        session.World!.Map.SetTile(20, 20, SignTile);
        session.World.RefreshView();
        return session;
    }

    protected GameSession StartedOnPlanet()
    {
        var names = MapFileNames.ForLoad(MapFileFamily.Era, 3, 0);
        var map = new byte[WorldMap.Size + 0x80];
        Array.Fill(map, (byte)0x08, 0, WorldMap.Size);
        _store.Files[names.Map] = map;
        _store.Files[names.Monsters] = new byte[MonsterBlock.Size + 0x80];
        var session = StartedWorld(edit: bytes =>
        {
            bytes[Era] = 3;
            bytes[DestinationOffset] = 3;
        });
        session.World!.Map.SetTile(20, 20, SignTile);
        return session;
    }

    // Starts the session with a sidecar in a temporary save folder (removed in Dispose).
    protected GameSession WithSidecar(Func<GameSession> start, bool keepFolder = false)
    {
        if (!keepFolder || _sidecarFolder is null)
        {
            _sidecarFolder = Path.Combine(Path.GetTempPath(), "u2-period-" + Guid.NewGuid().ToString("N"));
            _tempFolders.Add(_sidecarFolder);
        }

        _sidecarFile = new SidecarPlayerFile(_file, _sidecarFolder);
        return start();
    }

    protected GameSession InThePlane(bool button = true)
    {
        var session = StartedWorld(edit: bytes =>
        {
            bytes[BrassButton] = (byte)(button ? 1 : 0);
            bytes[PlaneItem] = 1;
        });
        var world = session.World!;
        world.Map.SetTile(20, 20, ParkedPlaneTile);
        world.RefreshView();
        BoardCommand.Run(world);
        return session;
    }

    internal static string Screen(GameSession session) => string.Join('\n', Enumerable.Range(0, 25).Select(session.TextRow));

    // The session's sounds, each timeline named by the routine it equals (at the start speed).
    internal static List<List<string>> Listen(GameSession session)
    {
        var recorder = new RecordingSpeaker();
        session.Speaker = recorder;
        return recorder.Actions;
    }

    internal static string SpeedText(GameSession session) => session.TextRow(SpeedRow).TrimEnd();

    internal static void PressCtrlS(GameSession session) => PressAndAdvance(session, BiosKeys.CtrlS);

    // A refused step south on foot at the slowest speed: the two footsteps and the beep, with the timelines the session hands the speaker.
    protected List<SpeakerTimeline> SlowBlockedStep(bool steady)
    {
        _extras = new GameEnhancements { SteadySound = steady };
        var session = StartedWorld(neighbourTile: WaterTile);
        for (int i = 0; i < GameSpeed.LevelCount; i++)
        {
            PressAndAdvance(session, BiosKeys.CtrlLeft);
        }

        _lastSpeedWord = session.Speed.Value;
        var speaker = new TimelineSpeaker();
        session.Speaker = speaker;
        PressAndAdvance(session, BiosKeys.Down);
        return speaker.Timelines;
    }

    // Ctrl+Left presses for SlowEnding. Four levels down, the original pass tone is already longer than the steady one (the
    // start speed and two levels down play the same tone either way), and the ending lasts 27 s of game time instead of 166 s at the slowest speed.
    internal const int SlowEndingLevels = 4;

    // The 250 ms steps from the killing blow to the closing text, and the length of the longest sound the session played, at a slow speed.
    protected (int Steps, long LongestToneInstructions) SlowEnding(bool steady)
    {
        _extras = new GameEnhancements { SteadySound = steady };
        var session = StartedMinaxFight(health: 0x08);
        for (int i = 0; i < SlowEndingLevels; i++)
        {
            PressAndAdvance(session, BiosKeys.CtrlLeft);
        }

        var speaker = new TimelineSpeaker();
        session.Speaker = speaker;
        PressAndAdvance(session, BiosKeys.Character('A'));
        PressAndAdvance(session, BiosKeys.Right);
        int steps = 0;
        while (!Screen(session).Contains("SAVED THE UNIVERSE", StringComparison.Ordinal) && steps < 20_000)
        {
            session.Advance(TimeSpan.FromMicroseconds(GameSession.MaximumCatchUpMicroseconds));
            steps++;
        }

        return (steps, speaker.Timelines.Max(t => t.TotalInstructions));
    }

    internal sealed class FakePlayerFile : IPlayerFile
    {
        public PlayerRecord? Current { get; set; } = PlayerRecord.Empty;

        public PlayerRecord? Read() => Current;

        public void Write(PlayerRecord record) => Current = record;
    }

    internal sealed class FakeStore : IGameFileStore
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

    internal sealed class StatusSpeaker : ISpeakerOutput
    {
        public bool IsWorking { get; set; } = true;

        public void Play(params ReadOnlySpan<SpeakerTimeline> action)
        {
        }
    }

    internal sealed class CollectingDevice : ISpeakerDevice
    {
        public List<short> Samples { get; } = [];

        public int PendingChunks { get; set; }

        public bool TrySubmit(ReadOnlySpan<short> samples)
        {
            Samples.AddRange(samples);
            PendingChunks++;
            return true;
        }
    }

    internal sealed class RecordingSpeaker : ISpeakerOutput
    {
        private readonly Dictionary<SpeakerTimeline, string> _names = Enum.GetValues<SpeakerSound>()
            .Select(sound => (Name: sound.ToString(), Timeline: SpeakerRoutines.Play(sound, SpeakerConditions.From(new GameSpeed(), false))))
            .Append((Name: "Walk", Timeline: SpeakerRoutines.Footsteps(new GameSpeed(), false, horse: false)))
            .Append((Name: "HorseWalk", Timeline: SpeakerRoutines.Footsteps(new GameSpeed(), false, horse: true)))
            .ToDictionary(entry => entry.Timeline, entry => entry.Name, new SameSound());

        public List<List<string>> Actions { get; } = [];

        public void Play(params ReadOnlySpan<SpeakerTimeline> action)
        {
            var names = new List<string>();
            foreach (var timeline in action)
            {
                names.Add(_names[timeline]);
            }

            Actions.Add(names);
        }

        // The same length and the same notes. The hash leaves the notes out: a pass tone has thousands, and the ending plays 64.
        private sealed class SameSound : IEqualityComparer<SpeakerTimeline>
        {
            public bool Equals(SpeakerTimeline? x, SpeakerTimeline? y) =>
                ReferenceEquals(x, y) || (x is not null && y is not null && x.TotalInstructions == y.TotalInstructions && x.Notes.SequenceEqual(y.Notes));

            public int GetHashCode(SpeakerTimeline obj) => HashCode.Combine(obj.TotalInstructions, obj.Notes.Count);
        }
    }

    internal sealed class TimelineRecorder : ISpeakerOutput
    {
        public List<SpeakerTimeline> Timelines { get; } = [];

        public void Play(params ReadOnlySpan<SpeakerTimeline> action) => Timelines.AddRange(action);
    }

    internal sealed class TimelineSpeaker : ISpeakerOutput
    {
        public List<SpeakerTimeline> Timelines { get; } = [];

        public void Play(params ReadOnlySpan<SpeakerTimeline> action)
        {
            foreach (SpeakerTimeline timeline in action)
            {
                Timelines.Add(timeline);
            }
        }
    }
}
