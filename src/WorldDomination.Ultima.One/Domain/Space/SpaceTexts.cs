namespace WorldDomination.Ultima.One.Domain.Space;

// SPACE.EXE game texts, ported verbatim (decision U1-16: the executable is never read). Each value carries its DOS
// data-segment offset; the pointer tables list the strings that the table words point at, in table order.
internal static class SpaceTexts
{
    // DS:01c4: Steering command names, indexed by the key byte (1-4); entry 0 is the empty line.
    internal static readonly string[] SteerNames = ["", "Counter-Clockwise", "Clockwise", "Thrust", "Retro"];

    // DS:01e4: Front-view aim names, indexed by the key byte (1-4); entry 0 is the empty line.
    internal static readonly string[] AimNames = ["", "Left", "Right", "Climb", "Dive"];

    // DS:0e18: Berth side names.
    internal static readonly string[] BerthSides = ["left", "right", "top", "bottom"];

    // DS:1514: Ztats attribute names.
    internal static readonly string[] StatNames = ["Hit Points", "Strength", "Agility", "Stamina", "Charisma", "Wisdom", "Intelligence"];

    // DS:14a6: Ztats race names.
    internal static readonly string[] RaceNames = ["Human", "Elf", "Dwarf", "Bobbit"];

    // DS:14ca: Ztats class names.
    internal static readonly string[] ClassNames = ["Fighter", "Cleric", "Wizard", "Thief"];

    // DS:15d2: Ztats armour names (index 0 is not printed).
    internal static readonly string[] ArmourNames = ["Skin", "Leather armor", "Chain mail", "Plate mail", "Vacuum suit", "Reflect suit"];

    // DS:13e8: Ztats weapon names (index 0 is not printed).
    internal static readonly string[] WeaponNames = ["Hands", "Dagger", "Mace", "Axe", "Rope & Spikes", "Sword", "Great Sword", "Bow & Arrows", "Amulet", "Wand", "Staff", "Triangle", "Pistol", "Light Sword", "Phazor", "Blaster"];

    // DS:157a: Ztats spell names (index 0 is not printed).
    internal static readonly string[] SpellNames = ["Prayer", "Open", "Unlock", "Magic Missile", "Steal", "Ladder Down", "Ladder Up", "Blink", "Create", "Destroy", "Kill"];

    // DS:1618: Ztats vehicle names (index 0 is not printed).
    internal static readonly string[] VehicleNames = ["Foot", "Horse", "Cart", "Raft", "Frigate", "Aircar", "Shuttle", "Time Machine"];

    // DS:164e: Ztats gem names.
    internal static readonly string[] GemNames = ["Red Gem", "Green Gem", "Blue Gem", "White Gem"];

    internal const string EndLine = ""; // DS:019a
    internal const string EmptyRefusal = "?"; // DS:0b3b
    internal const string Huh = "Huh?"; // DS:0b31
    internal const string View = "View"; // DS:0b36
    internal const string ViewLocked = "View can't be changed"; // DS:0b3d
    internal const string ViewLockedDock = "whilst in space dock."; // DS:0b53
    internal const string NotEnoughFuel = "Not enough fuel!"; // DS:0b69
    internal const string EliminateFirst = "Thou must eliminate all"; // DS:0b7a
    internal const string EliminateFirstNext = "enemy craft first!"; // DS:0b92
    internal const string Scan = "Inform and Search"; // DS:0ba5
    internal const string ScanTitle = "Sector Scan:"; // DS:0bb7
    internal const string FireRefusal = "Fire?"; // DS:0bc4
    internal const string Speed = "Speed "; // DS:0bca
    internal const string NoFuel = "No fuel!!"; // DS:0be2
    internal const string DriftForever = "Wilt thou drift forever?!?"; // DS:0bec
    internal const string Crunch = "Crunch!"; // DS:0c07
    internal const string ShieldDrained = "Thy shield is drained!"; // DS:0c0f
    internal const string Pass = "Pass"; // DS:0c86
    internal const string Center = "Center"; // DS:0c8b
    internal const string HyperJump = "HyperJump"; // DS:0cb0
    internal const string HyperJumpFront = "Hyperjump can only be made"; // DS:0cba
    internal const string HyperJumpFrontNext = "from front view."; // DS:0cd5
    internal const string HyperJumpDots = "..."; // DS:0ce6
    internal const string Lightspeed = "Lightspeed!"; // DS:0cea
    internal const string HyperJumpDone = " completed.     "; // DS:0cf6
    internal const string AceAchieved = "Thou hast achieved"; // DS:0d07
    internal const string AceRank = "the rank of"; // DS:0d1a
    internal const string AceTitle = "Space Ace!"; // DS:0d26
    internal const string Fire = "Fire!"; // DS:0d31
    internal const string FireNoFuel = "Thou hast not enough fuel!"; // DS:0d37
    internal const string Hit = "Hit!!!"; // DS:0d52
    internal const string StillAce = "Thou art still a Space ace!"; // DS:0d59
    internal const string StarMelt = "Thy ship melts near the star!"; // DS:0d75
    internal const string LandedSafely = "Thou hast landed safely!"; // DS:0d93
    internal const string ShuttlesOnly = "Only space shuttles are heat"; // DS:0dac
    internal const string ShuttlesOnlyNext = "shielded for landings!"; // DS:0dc9
    internal const string AlienFires = "Alien fires!"; // DS:0de4
    internal const string YouveBeenHit = "You've been hit!"; // DS:0df1
    internal const string Docked = "Docked!  Welcome to base!"; // DS:0e20
    internal const string VacuumFirst = "The spacedoors open, exposing"; // DS:0e3a
    internal const string VacuumNext = "thee to a complete vacuum!"; // DS:0e58
    internal const string NoFeeFirst = "Sorry, but thou canst not"; // DS:0e73
    internal const string NoFeeSecond = "refuel thy ship without"; // DS:0e8d
    internal const string NoFeeThird = "the 500p docking fee."; // DS:0ea5
    internal const string ChooseShip = "Choose thy ship: "; // DS:0ebb
    internal const string PortUnavailable = "That port is not available."; // DS:0ecd
    internal const string InThe = "Thou art in the "; // DS:0ee9
    internal const string ShipSuffix = " ship."; // DS:0efa
    internal const string Noise = "Noise "; // DS:0f01
    internal const string NoiseOn = "on"; // DS:0f08
    internal const string NoiseOff = "off"; // DS:0f0b
    internal const string CountdownDots = ".."; // DS:0f5a
    internal const string LiftedOff = "Thou hast lifted off!"; // DS:0f5d
    internal const string StatsPrompt = "Press Space to continue: "; // DS:1132
    internal const string ShieldLabel = "Shld:"; // DS:0f73
    internal const string FuelLabel = "Fuel:"; // DS:0f79
    internal const string Ztats = "Ztats"; // DS:25d3
    internal const string More = " More "; // DS:25cc
    internal const string Inventory = " Inventory "; // DS:25d9
    internal const string Player = "Player: "; // DS:25e5
    internal const string Level = "A Level "; // DS:25ee
    internal const string Male = " Male "; // DS:25f7
    internal const string Female = " Female "; // DS:25fe
    internal const string Copper = "Copper pence."; // DS:2607
    internal const string Silver = "Silver pieces"; // DS:2615
    internal const string Gold = "Gold crowns.."; // DS:2623
    internal const string Vessels = "Enemy vessels"; // DS:2631

    // 3cf4: the refusal for each command letter that has no meaning in space (19bd).
    internal static string Refusal(char upper) => upper switch
    {
        'A' => "Attack?", // DS:0c26
        'B' => "Board?", // DS:0c2e
        'C' => "Cast?", // DS:0c35
        'D' => "Drop?", // DS:0c3b
        'E' => "Enter?", // DS:0c41
        'G' => "Get?", // DS:0c48
        'K' => "Klimb?", // DS:0c4d
        'O' => "Open?", // DS:0c54
        'Q' => "Quit?", // DS:0c5a
        'R' => "Ready?", // DS:0c60
        'S' => "Steal?", // DS:0c67
        'T' => "Transact?", // DS:0c6e
        'U' => "Unlock?", // DS:0c78
        _ => "X-it?" // DS:0c80
    };
}
