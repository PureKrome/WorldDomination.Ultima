using System.Globalization;

namespace WorldDomination.Ultima.One.Domain.Out;

/// <summary>
/// Data segment offsets of OUT.EXE message strings and the small text helpers around them. The strings are read
/// from the executable at runtime (decision U1-16); only their offsets are kept here.
/// </summary>
internal static class OutText
{
    internal const int Exclaim = 0x18d, Copper = 0x192, Silver = 0x19c, Gold = 0x1a5, ThouDostFind = 0x1c7;
    internal const int HitPrefix = 0x1ac, DamageSuffix = 0x1d8, Missed = 0x1e1;
    internal const int YouFind = 0xb82, ThouDostGain = 0xb8d, NoEffect = 0xb9d;
    internal const int AttackedBy = 0x16f0, ArmorDestroyed = 0x16fd, GremlinStole = 0x170e, MentalAttack = 0x1729;
    internal const int ReadyPrompt = 0x26a3, ReadyNothing = 0x26be, ReadyWeapon = 0x2689, ReadyArmour = 0x2692, ReadySpell = 0x269b;
    internal const int ThiefStole = 0x1738, ArticleN = 0x1746, Mimic = 0x85d, Coffin = 0x2e1, Chest = 0x2e8;

    /// <summary>Strings the combat and treasure code prints (0953, 0cf3, 0761, 2b6d, 294e, 873d, 81fc).</summary>
    internal const int Destroyed = 0x1b2, Killed = 0x1be, ShortExclaim = 0x18f, Nothing = 0x1e9, Miss = 0x1f1;
    internal const int KilledThe = 0x1f7, HitThe = 0x203, DamageWord = 0x20c, MissedThe = 0x214, NoneLower = 0x220;
    internal const int HitBang = 0x16ea, Attacks = 0x16e0, HitCastle = 0x4e0, HitDots = 0x4d8, KilledBang = 0x52b;

    /// <summary>Command words (cmd_attack 10c2, cmd_board 118d, cmd_fire 53da, cmd_enter 52ab).</summary>
    internal const int AttackWith = 0x228, Query = 0x235, ColonSpace = 0x237, BoardQuery = 0x23a, ExitCraftFirst = 0x241;
    internal const int NothingToBoard = 0x257, Mount = 0x269, BoardWord = 0x270;
    internal const int TimeMachineFirst = 0x28d, TimeMachineSecond = 0x2aa, TimeMachineThird = 0x2c7;
    internal const int EnterWord = 0xbb0, EnteringSuffix = 0xbb6, TheCityOf = 0xbbd, FireQuery = 0xbca, FireWord = 0xbd0;
    internal const int FireWhat = 0xbd6, Cannons = 0xbdc, Lasers = 0xbe6;

    /// <summary>Spell texts (cmd_cast 19ff, 18fc, 1769, 13a8, 1351).</summary>
    internal const int Opened = 0x2d8, LadderCreated = 0x2ee, Teleported = 0x2fe, FieldCreated = 0x30a;
    internal const int FieldDestroyed = 0x319, SpellFailed = 0x32a, ShazamSpaced = 0x332, MonsterRemoved = 0x33b;
    internal const int PrayerIgnored = 0x34c, MissileIncantation = 0x360, KillIncantation = 0x371, CastDash = 0x385;
    internal const int CastWord = 0x38e, UsedUp = 0x394, DungeonSpellOnly = 0x3af;

    /// <summary>D)rop (204d, 1bc0, 1d71, 1edf, 1ae4).</summary>
    internal const int DropOk = 0x3cb, DropShazam = 0x3cf, PencePrompt = 0x3d7, NoneWord = 0x3df, NotThatMuch = 0x3e4;
    internal const int Alakazot = 0x3fd, WeaponPrompt = 0x40e, ListParen = 0x417, ArmourPrompt = 0x41a, DropQuery = 0x423;
    internal const int DropPrompt = 0x429;

    /// <summary>Town and castle people (252c, 294e, 2b6d, 54fb, 5b8a, 5bfa, 5cba, 5d34, 7c31).</summary>
    internal const int IoloStole = 0x443, JesterStole = 0x459, IoloSings = 0x476, IoloSong = 0x48b, GwinoSings = 0x49b;
    internal const int GwinoSong = 0x4b3, AttackedByGuard = 0x4c5, KingName = 0x4e5, GuardName = 0x4ec;
    internal const int MerchantName = 0x4f4, PrincessName = 0x4ff, BardName = 0x50a, JesterName = 0x511;
    internal const int WenchName = 0x51a, LecherName = 0x522, FoundKey = 0x533, InteriorBlocked = 0x54a;
    internal const int NoPermission = 0xbef, PermissionSuffix = 0xc08, NothingHere = 0xc14, GetWord = 0xc25, GetWhat = 0xc29;
    internal const int Caught = 0xd63, FindA = 0xd7d, BagsOf = 0xd8e, FoodBang = 0xd97, ArticleA = 0xd9d, StealWord = 0xda0;
    internal const int ThouDostFindSpace = 0xc3a, CityOfLower = 0xc6b, NoKey = 0x165e, NotCorrect = 0x1673;
    internal const int CorrectKey = 0x1681, DoorOpen = 0x1692, UnlockWord = 0x16a4, UnlockWhat = 0xce3;

    /// <summary>Commands (cmd_inform 564b, 581a, 59d7, 7b63, 5b54, 58bd, 7d6b, 6883, 66f).</summary>
    internal const int HyperJump = 0xc2f, SecretDoor = 0xc4a, Inform = 0xc59, AtSea = 0xc78, InWoods = 0xc87, InLands = 0xc9c;
    internal const int UpToLevel = 0xcb1, HitSpace = 0xcbf, Points = 0xcc5, DownToLevel = 0xccc, KLimb = 0xcdc;
    internal const int FaceLadder = 0xcea, Noise = 0xd05, NoiseOn = 0xd0c, NoiseOff = 0xd0f, OpenWord = 0xd13;
    internal const int CoffinSuffix = 0xd18, NoneHere = 0xd20, SavingGame = 0xd2e, Saved = 0xd3d, QuitWord = 0xd44;
    internal const int OutdoorsOnly = 0xd4c, TransactQuery = 0x162d, ViewQuery = 0x1637, ChestSuffix = 0x163d;
    internal const int SetOffTrap = 0x1644, XitQuery = 0x16ab, XitWhat = 0x16b1, XitWord = 0x16bc, PassWord = 0x16c1;
    internal const int Huh = 0x16c6, LevelLabel = 0x883, FacingNorth = 0x863, FacingSouth = 0x86b, FacingEast = 0x873, FacingWest = 0x87b;

    /// <summary>Dungeon movement (turn_left 4a82, turn_right 4acc, turn_around, move_forward 4b16).</summary>
    internal const int TurnAround = 0x88e, TurnLeft = 0x89a, TurnRight = 0x8a4, Forward = 0x8af, PathBlocked = 0x8b7;

    /// <summary>Shops, king and quests (5ea4, 63f2, 6823, 6c53, 6de3, 70cf, 7377, 794e, 7526, 769d, 7738, 78af).</summary>
    internal const int NotAfford = 0xdb2, NoWeaponry = 0x1164, NoArmour = 0x1186, NoSpells = 0x11a5, NoUsedFood = 0x11c3;
    internal const int PacksCost = 0x11da, Pence = 0x11f2, EachHowMany = 0x11f9, WishPurchase = 0x1213, PacksFood = 0x1225;
    internal const int NoUsedStuff1 = 0x1231, NoUsedStuff2 = 0x1249, ClosedForDay = 0x1255, TransactWord = 0x1269;
    internal const int NoTalk = 0x1272, NotByCounter = 0x128a, BuySellPrompt = 0x12a5, NothingPadded = 0x12b2;
    internal const int BuyBlank = 0x12c1, SellBlank = 0x12cb, SellPrompt = 0x12d8;
    internal const int KillFirst = 0x12df, KillCube = 0x12f1, KillCreeper = 0x1302, KillLich = 0x1313, KillBalron = 0x131d;
    internal const int FindFirst = 0x1328, QuestSecond = 0x133a, QuestThird = 0x134e, ForThisGive = 0x1361;
    internal const int PointWord = 0x137b, OfStrength = 0x1382, ForThisTell = 0x1390, AhPrefix = 0x1543;
    internal const int QuestDone = 0x1548, QuestDoneSecond = 0x1555, TransactKing = 0x156a, NotHere = 0x157d, Rejects = 0x158d;
    internal const int OfferFirst = 0x15a5, OfferSecond = 0x15bb, Neither = 0x15c8, PenceWord = 0x15d0, HowMuch = 0x15d6;
    internal const int InReturn = 0x15e1, ThereHit = 0x15f7, HitPoints = 0x15fd, OnQuest = 0x1609, ForMeAlready = 0x161d;
    internal const int SoldBang = 0xda6, DoneBang = 0xdac;

    /// <summary>The princess and the time machine (4bd6, 118d).</summary>
    internal const int Saved1 = 0x8c8, Saved2 = 0x8e6, Saved3 = 0x8f9, Saved4 = 0x913, Saved5 = 0x926, Saved6 = 0x943;
    internal const int Saved7 = 0x962, Saved8 = 0x97f, CompletedQuest = 0xb66;

    /// <summary>Death (c47c) and attacks from the overworld.</summary>
    internal const int ThouArtDead = 0x39fa, Resurrection = 0x3a0a, CannotLeave = 0x154;

    /// <summary>The direction pointer table at DS:37d4 (1 West, 2 East, 3 North, 4 South; 0 is empty).</summary>
    internal const int DirectionTable = 0x37d4;

    /// <summary>The blocked_message pointer table at DS:37ae; index 5 is "Blocked by a".</summary>
    internal const int BlockedTable = 0x37ae, BlockedByMonster = 5;

    /// <summary>The attribute name pointer table at DS:28aa, indexed by the DS:3708 selector.</summary>
    internal const int AttributeNames = 0x28aa;

    /// <summary>The weapon name pointer table at DS:277e used by the Ready menu and the thief.</summary>
    internal const int WeaponNames = 0x277e;

    /// <summary>OUT 1000:b900: whether the first character is A, E, I, O or U.</summary>
    internal static bool IsVowel(string name) =>
        name.Length > 0 && char.ToUpperInvariant(name[0]) is 'A' or 'E' or 'I' or 'O' or 'U';

    /// <summary>
    /// OUT 1000:0761: the coin breakdown printed after an inline prefix. Copper (units), silver (tens digit) and
    /// gold (thousands) are paired two to a line, the first after the prefix. A zero <paramref name="nameLength"/>
    /// continues the prefix at once; otherwise the prefix ends in DS:018f after a short name, or in DS:018d on its
    /// own line after a long one.
    /// </summary>
    internal static List<string> CoinLines(OutExecutable executable, string prefix, int coins, int nameLength = 0)
    {
        var lines = new List<string>();
        string line = prefix;
        bool open = true;
        if (nameLength >= 7)
        {
            lines.Add(line + executable.TextAt(Exclaim));
            line = "";
            open = false;
        }
        else if (nameLength > 0)
        {
            line += executable.TextAt(ShortExclaim);
        }

        int copper = coins % 10, silver = coins % 100 / 10, gold = coins / 1000;
        (int Value, int Width, int Label)[] parts = [(copper, 1, Copper), (silver, 2, Silver), (gold, 2, Gold)];
        foreach (var (value, width, label) in parts)
        {
            if (value == 0)
            {
                continue;
            }

            line += value.ToString(CultureInfo.InvariantCulture).PadLeft(width) + executable.TextAt(label);
            if (open)
            {
                lines.Add(line);
                line = "";
                open = false;
            }
            else
            {
                open = true;
            }
        }

        if (open && (line.Length > 0 || lines.Count == 0))
        {
            lines.Add(line);
        }

        return lines;
    }
}
