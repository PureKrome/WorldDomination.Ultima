namespace WorldDomination.Ultima.One.Domain.Space;

// SPACE data-segment offsets of the NUL-terminated game texts and their pointer tables. The strings themselves are
// read from the user's SPACE.EXE at runtime (decision U1-16); only the addresses live here.
internal static class SpaceTexts
{
    // Pointer tables: word `index` at the table address points at the string.
    internal const int SteerNames = 0x1c4, AimNames = 0x1e4, BerthSides = 0xe18;

    internal const int EndLine = 0x19a, EmptyRefusal = 0xb3b, Huh = 0xb31, View = 0xb36, ViewLocked = 0xb3d;
    internal const int ViewLockedDock = 0xb53, NotEnoughFuel = 0xb69, EliminateFirst = 0xb7a, EliminateFirstNext = 0xb92;
    internal const int Scan = 0xba5, ScanTitle = 0xbb7, FireRefusal = 0xbc4, Speed = 0xbca;
    internal const int NoFuel = 0xbe2, DriftForever = 0xbec, Crunch = 0xc07, ShieldDrained = 0xc0f;
    internal const int Pass = 0xc86, Center = 0xc8b;
    internal const int HyperJump = 0xcb0, HyperJumpFront = 0xcba, HyperJumpFrontNext = 0xcd5, HyperJumpDots = 0xce6;
    internal const int Lightspeed = 0xcea, HyperJumpDone = 0xcf6;
    internal const int AceAchieved = 0xd07, AceRank = 0xd1a, AceTitle = 0xd26;
    internal const int Fire = 0xd31, FireNoFuel = 0xd37, Hit = 0xd52, StillAce = 0xd59;
    internal const int StarMelt = 0xd75, LandedSafely = 0xd93, ShuttlesOnly = 0xdac, ShuttlesOnlyNext = 0xdc9;
    internal const int AlienFires = 0xde4, YouveBeenHit = 0xdf1;
    internal const int Docked = 0xe20, VacuumFirst = 0xe3a, VacuumNext = 0xe58;
    internal const int NoFeeFirst = 0xe73, NoFeeSecond = 0xe8d, NoFeeThird = 0xea5;
    internal const int ChooseShip = 0xebb, PortUnavailable = 0xecd, InThe = 0xee9, ShipSuffix = 0xefa;
    internal const int Noise = 0xf01, NoiseOn = 0xf08, NoiseOff = 0xf0b;
    internal const int CountdownDots = 0xf5a, LiftedOff = 0xf5d;
    internal const int StatsPrompt = 0x1132, ShieldLabel = 0xf73, FuelLabel = 0xf79;
    internal const int Ztats = 0x25d3, More = 0x25cc, Inventory = 0x25d9, Player = 0x25e5, Level = 0x25ee;
    internal const int Male = 0x25f7, Female = 0x25fe, Copper = 0x2607, Silver = 0x2615, Gold = 0x2623, Vessels = 0x2631;

    // 3cf4: the refusal for each command letter that has no meaning in space (19bd).
    internal static int Refusal(char upper) => upper switch
    {
        'A' => 0xc26,
        'B' => 0xc2e,
        'C' => 0xc35,
        'D' => 0xc3b,
        'E' => 0xc41,
        'G' => 0xc48,
        'K' => 0xc4d,
        'O' => 0xc54,
        'Q' => 0xc5a,
        'R' => 0xc60,
        'S' => 0xc67,
        'T' => 0xc6e,
        'U' => 0xc78,
        _ => 0xc80
    };
}
