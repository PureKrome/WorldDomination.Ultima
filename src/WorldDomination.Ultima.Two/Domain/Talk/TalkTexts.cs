namespace WorldDomination.Ultima.Two.Domain.Talk;

/// <summary>
/// The talk, shop and pub texts of <c>ULTIMAII.EXE</c>, ported from the inline strings (<c>CALL 4fdf</c>) and the two <c>CS</c> tables. A new line is <c>\n</c>. Each constant's address is the first character after the call.
/// Evidence: docs/ultima2/exe/ULTIMAII-talk.md.
/// </summary>
public static class TalkTexts
{
    /// <summary>The text at <c>4053</c>.</summary>
    public const string Command = "TRANSACT-";

    /// <summary>The text at <c>40a9</c>.</summary>
    public const string FunnyNoResponse = "FUNNY, NO RESPONSE!";

    /// <summary>The text at <c>40e3</c>.</summary>
    public const string Guard = "A GUARD SAYS:\nPAY YOUR TAXES!";

    /// <summary>The text at <c>410b</c>.</summary>
    public const string Jester = "A JESTER SINGS:\nHO HO HO!";

    /// <summary>The text at <c>412f</c>.</summary>
    public const string Merchant = "A MERCHANT SAYS:\nWILL YOU BUY MY APPLES?";

    /// <summary>The text at <c>4162</c>.</summary>
    public const string Fighter = "A FIGHTER SAYS:\nUGH, ME TOUGH!";

    /// <summary>The text at <c>418b</c>.</summary>
    public const string Cleric = "A CLERIC SAYS:\nBELIEVE!";

    /// <summary>The text at <c>41ad</c>.</summary>
    public const string Wizard = "A WIZARD SAYS:\nHEX-E-POO-HEX-ON-YOU!";

    /// <summary>The text at <c>41dc</c>.</summary>
    public const string Thief = "A THIEF SAYS:\nPSST, WANNA BUY A WATCH?";

    /// <summary>The text at <c>424d</c>.</summary>
    public const string PriestWelcome = "WELCOME MY CHILD ";

    /// <summary>The text at <c>4265</c>.</summary>
    public const string PriestTribute = "\nFIRST MY 50 G.P. TRIBUTE!\n";

    /// <summary>The text at <c>4291</c>.</summary>
    public const string PriestRaise = "AND FOR IT I RAISE THEE ";

    /// <summary>The text at <c>15e8</c>.</summary>
    public const string PubMenu = "WELCOME TO THE PUB!\n1-BUY, 2-TIP --- ";

    /// <summary>The text at <c>162d</c>.</summary>
    public const string PubStrongOne = "HERE, HAVE A STRONG ONE!\n";

    /// <summary>The text at <c>1655</c>.</summary>
    public const string PubTipHow = "TIP HOW MUCH? ";

    /// <summary>The text at <c>168d</c>.</summary>
    public const string PubBarkeep = "THE BARKEEP SAYS:\n";

    /// <summary>The text at <c>179d</c>.</summary>
    public const string FoodCosts = "THE FOOD HERE COSTS ";

    /// <summary>The text at <c>17c8</c>.</summary>
    public const string FoodPer100 = "\nPER 100, WANT ONE? ";

    /// <summary>The text at <c>17ec</c>.</summary>
    public const string FoodNo = "NO";

    /// <summary>The text at <c>17f5</c>.</summary>
    public const string FoodYes = "YES,\nNO ONIONS AND TO GO PLEASE!\n";

    /// <summary>The text at <c>1827</c>.</summary>
    public const string FoodThanks = "THANK YOU, COME AGAIN!";

    /// <summary>The text at <c>184f</c>.</summary>
    public const string ClericNot = " YOU ARE NOT A CLERIC!";

    /// <summary>The text at <c>186d</c>.</summary>
    public const string ClericWelcome = "WELCOME ";

    /// <summary>The text at <c>1880</c>.</summary>
    public const string ClericBrother = "BROTHER ";

    /// <summary>The text at <c>188f</c>.</summary>
    public const string ClericSister = "SISTER ";

    /// <summary>The text at <c>189d</c>.</summary>
    public const string ClericMenu = "\n1-LIGHT, 2-L.D., 3-L.U.,\n4-PASS 5-SURFACE, 6-PRAYER.\nYOUR INTEREST? ";

    /// <summary>The text at <c>18f2</c>.</summary>
    public const string ClericLeave = "FOLLOW THE LIGHT, FRIEND!";

    /// <summary>The text at <c>1915</c>.</summary>
    public const string ClericFive = "FIVE ";

    /// <summary>The text at <c>1927</c>.</summary>
    public const string ClericFor = "S FOR ";

    /// <summary>The text at <c>1945</c>.</summary>
    public const string ClericAsk = "\nYES, FRIEND? ";

    /// <summary>The text at <c>1963</c>.</summary>
    public const string ClericNo = "NO\nI'M SORRY, GOOD DAY.";

    /// <summary>The text at <c>1981</c>.</summary>
    public const string ClericYes = "YES,\nI WILL TAKE 5!";

    /// <summary>The text at <c>19bd</c>.</summary>
    public const string WizardNot = " YOU ARE NOT A WIZARD!";

    /// <summary>The text at <c>19db</c>.</summary>
    public const string WizardMenu = " MUSERREF OLDUM!\n1-LIGHT, 2-L.D., 3-L.U.,\n4-M.M., 5-BLINK, 6-KILL,\nBIR IKI UC...? ";

    /// <summary>The text at <c>1a3d</c>.</summary>
    public const string WizardLeave = "\nUGURLA OLSUN!";

    /// <summary>The text at <c>1a5c</c>.</summary>
    public const string WizardFive = "FIVE ";

    /// <summary>The text at <c>1a6e</c>.</summary>
    public const string WizardFor = "S FOR ";

    /// <summary>The text at <c>1a8c</c>.</summary>
    public const string WizardAsk = "\nLUTFEN EVET? ";

    /// <summary>The text at <c>1aaa</c>.</summary>
    public const string WizardNo = "NO!";

    /// <summary>The text at <c>1ab3</c>.</summary>
    public const string WizardYes = "YES\n";

    /// <summary>The text at <c>1ad2</c>.</summary>
    public const string WizardBye = "GULE GULE!";

    /// <summary>The text at <c>1ae4</c>.</summary>
    public const string HintSeller = "TIME AND TRAVEL MADE ME WISE,\nPRECIOUS GOLD, A CLUE IT BUYS!HOW MUCH WILL YOU PAY *100?";

    /// <summary>The text at <c>1d21</c>.</summary>
    public const string ArmourMenu = "     THE ARMOUR SHOPPE:\n1-CLOTH, 2-LEATHER, 3-CHAIN,\n4-PLATE, 5-REFLECT, 6-POWER,\nYOUR INTEREST? ";

    /// <summary>The text at <c>1d92</c>.</summary>
    public const string ArmourLeave = "THANKS FOR COMING BY...";

    /// <summary>The text at <c>1db3</c>.</summary>
    public const string ArmourAh = "AH! YES! ";

    /// <summary>The text at <c>1dc9</c>.</summary>
    public const string ArmourFor = "\nFOR YOU ONLY ";

    /// <summary>The text at <c>1df1</c>.</summary>
    public const string ArmourAsk = "\nHOW 'BOUT IT? ";

    /// <summary>The text at <c>1e1e</c>.</summary>
    public const string ArmourNo = "OH, WELL.";

    /// <summary>The text at <c>1e32</c>.</summary>
    public const string ArmourSold = "SOLD!";

    /// <summary>The text at <c>1e53</c>.</summary>
    public const string WeaponMenu = "  THE WEAPONS SHOPPE:\n1-DA, 2-MA, 3-AX, 4-BO,\n5-SW, 6-GR, 7-LI, 8-PH.\nYOUR INTEREST? ";

    /// <summary>The text at <c>1eb8</c>.</summary>
    public const string WeaponLeave = "THANKS FOR COMING BY...";

    /// <summary>The text at <c>1ed9</c>.</summary>
    public const string WeaponAh = "AH! YES! A ";

    /// <summary>The text at <c>1ef1</c>.</summary>
    public const string WeaponFor = "\nFOR YOU ONLY ";

    /// <summary>The text at <c>1f17</c>.</summary>
    public const string WeaponAsk = "\nHOW 'BOUT IT? ";

    /// <summary>The text at <c>1f44</c>.</summary>
    public const string WeaponNo = "OH, WELL.";

    /// <summary>The text at <c>1f58</c>.</summary>
    public const string WeaponSold = "SOLD!";

    /// <summary>The text at <c>1f79</c>.</summary>
    public const string TransportOffer = "WELCOME, TO THE TRANSPORT\nSHOPPE. I SELL YOU HORSE ";

    /// <summary>The text at <c>1fc3</c>.</summary>
    public const string TransportAsk = "\nGOLD, DEAL, OK? --- ";

    /// <summary>The text at <c>1ff2</c>.</summary>
    public const string TransportNo = "\nO.K. BYE THEN...";

    /// <summary>The text at <c>200d</c>.</summary>
    public const string TransportYes = "\nRIDE SWIFTLY!";

    /// <summary>The text at <c>208b</c>.</summary>
    public const string NotEnoughGold = "YOU DONT HAVE THAT MUCH!";

    /// <summary>The text at <c>23b3</c>.</summary>
    public const string North = "NORTH";

    /// <summary>The text at <c>23c1</c>.</summary>
    public const string South = "SOUTH";

    /// <summary>The text at <c>23cf</c>.</summary>
    public const string East = "EAST";

    /// <summary>The text at <c>23dc</c>.</summary>
    public const string West = "WEST";

    /// <summary>The pub gossip table at <c>CS:16bc</c> (a NUL sentinel, then these ten strings); entry <c>[25]</c> is printed with <c>SI = [25] + 1</c> (<c>16a0-16b6</c>).</summary>
    public static IReadOnlyList<string> Gossip { get; } =
    [
        "CAUGH...",
        "ISN'T THIS A GREAT GAME?",
        "HHMMM...",
        "SOME FIGHTERS WEAR MAGIC HELMS!",
        "AVIATORS USE SKULL KEYS!",
        "SAYLORS WEAR BLUE TASSLES!",
        "MAGES CARRY WANDS OR STAFFS!",
        "GUARDS CARRY KEYS!",
        "ANKHS OPEN SPACE!",
        "PLANES NEED BRASS BUTTONS!",
    ];

    /// <summary>The hint seller's clue table at <c>CS:1b6a</c> (a NUL sentinel, then these ten strings); entry <c>[1f]</c> is printed with <c>SI = [1f] + 1</c> (<c>1b4d-1b64</c>).</summary>
    public static IReadOnlyList<string> Clues { get; } =
    [
        "ASK ME NO QUESTIONS,\nI'LL TELL YOU NO LIES.",
        "THE QUEEN IS THE KING\nAND THE KING IS A SPY.",
        "THE EVIL MEN DO\nIS A HORRIBLE THING.",
        "BUT DISPELLING MEANS\nTHAT YOU MUST HAVE THE RING.",
        "JUST WHERE IT IS,\nI CANNOT SAY.",
        "BUT I'LL TELL YOU RIGHT NOW,\nTHERE IS NO OTHER WAY.",
        "I HEAR IN A TOWN\nWHERE THE WATER RUNS FREE.",
        "THERE IS AN OLD MAN\nLIVING UNDER A TREE.",
        "HE HAS NOT A NAME\nBUT HE DOES HAVE A CLUE",
        "MAYHAPS IF YOU FIND HIM,\nHE'LL TELL IT TO YOU!",
    ];

    /// <summary>Weapon names, entries 20-27 of the table at <c>CS:4c60</c> (<c>508c</c>), shop numbers 1-8 (entry <c>n + 0x13</c>).</summary>
    public static IReadOnlyList<string> WeaponNames { get; } =
    [
        "DAGGER",
        "MACE",
        "AXE",
        "BOW",
        "SWORD",
        "GREAT SWORD",
        "LIGHT SWORD",
        "PHASER",
    ];

    /// <summary>Armour names, entries 30-35 of the table at <c>CS:4c60</c>, shop numbers 1-6 (entry <c>n + 0x1d</c>).</summary>
    public static IReadOnlyList<string> ArmourNames { get; } =
    [
        "CLOTH",
        "LEATHER",
        "CHAIN",
        "PLATE",
        "REFLECT",
        "POWER",
    ];

    /// <summary>Spell names, entries 37-45 of the table at <c>CS:4c60</c>, spell numbers 1-9 (entry <c>n + 0x24</c>).</summary>
    public static IReadOnlyList<string> SpellNames { get; } =
    [
        "LIGHT",
        "DOWN LADDER",
        "UP LADDER",
        "PASSWALL",
        "SURFACE",
        "PRAYER",
        "MAGIC MISSILE",
        "BLINK",
        "KILL",
    ];

}
