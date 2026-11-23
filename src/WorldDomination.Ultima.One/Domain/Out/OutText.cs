using System.Globalization;

namespace WorldDomination.Ultima.One.Domain.Out;

/// <summary>
/// The OUT.EXE message strings, ported verbatim with their data segment offsets (decision U1-16), and the small
/// text helpers around them.
/// </summary>
internal static class OutText
{
    internal const string Exclaim = "!"; // DS:018d.
    internal const string Copper = " copper!"; // DS:0192.
    internal const string Silver = " silver!"; // DS:019c.
    internal const string Gold = " gold!"; // DS:01a5.
    internal const string ThouDostFind = "Thou dost find: "; // DS:01c7.
    internal const string HitPrefix = "Hit! "; // DS:01ac.
    internal const string DamageSuffix = " damage!"; // DS:01d8.
    internal const string Missed = "Missed!"; // DS:01e1.
    internal const string YouFind = "You find a"; // DS:0b82.
    internal const string ThouDostGain = "Thou dost gain "; // DS:0b8d.
    internal const string NoEffect = "Hmmmm...no effect!"; // DS:0b9d.
    internal const string AttackedBy = "Attacked by "; // DS:16f0.
    internal const string ArmorDestroyed = "Armor destroyed!"; // DS:16fd.
    internal const string GremlinStole = "A gremlin stole some food!"; // DS:170e.
    internal const string MentalAttack = "Mental attack!"; // DS:1729.
    internal const string ReadyPrompt = "Ready Weapon,Armour,Spell:"; // DS:26a3.
    internal const string ReadyNothing = "nothing"; // DS:26be.
    internal const string ReadyWeapon = "weapon: "; // DS:2689.
    internal const string ReadyArmour = "armour: "; // DS:2692.
    internal const string ReadySpell = "spell: "; // DS:269b.
    internal const string ThiefStole = "Thief stole a"; // DS:1738.
    internal const string ArticleN = "n "; // DS:1746.
    internal const string Mimic = "Mimic"; // DS:085d.
    internal const string Coffin = "Coffin"; // DS:02e1.
    internal const string Chest = "Chest"; // DS:02e8.

    /// <summary>Strings the combat and treasure code prints (0953, 0cf3, 0761, 2b6d, 294e, 873d, 81fc).</summary>
    internal const string Destroyed = " destroyed!"; // DS:01b2.
    internal const string Killed = " killed!"; // DS:01be.
    internal const string ShortExclaim = "! "; // DS:018f.
    internal const string Nothing = "Nothing"; // DS:01e9.
    internal const string Miss = "Miss!"; // DS:01f1.
    internal const string KilledThe = "Killed the "; // DS:01f7.
    internal const string HitThe = "Hit the "; // DS:0203.
    internal const string DamageWord = " damage"; // DS:020c.
    internal const string MissedThe = "Missed the "; // DS:0214.
    internal const string NoneLower = "nothing"; // DS:0220.
    internal const string HitBang = " Hit!"; // DS:16ea.
    internal const string Attacks = " attacks!"; // DS:16e0.
    internal const string HitCastle = "Hit "; // DS:04e0.
    internal const string HitDots = "Hit!..."; // DS:04d8.
    internal const string KilledBang = "Killed!"; // DS:052b.

    /// <summary>Command words (cmd_attack 10c2, cmd_board 118d, cmd_fire 53da, cmd_enter 52ab).</summary>
    internal const string AttackWith = "Attack with "; // DS:0228.
    internal const string Query = "?"; // DS:0235.
    internal const string ColonSpace = ": "; // DS:0237.
    internal const string BoardQuery = "Board?"; // DS:023a.
    internal const string ExitCraftFirst = "X-it thy craft first!"; // DS:0241.
    internal const string NothingToBoard = "Nothing to Board!"; // DS:0257.
    internal const string Mount = "Mount "; // DS:0269.
    internal const string BoardWord = "Board "; // DS:0270.
    internal const string TimeMachineFirst = "Thou canst not determine how"; // DS:028d.
    internal const string TimeMachineSecond = "to operate the craft at this"; // DS:02aa.
    internal const string TimeMachineThird = "           time."; // DS:02c7.
    internal const string EnterWord = "Enter"; // DS:0bb0.
    internal const string EnteringSuffix = "ing..."; // DS:0bb6.
    internal const string TheCityOf = "The city of "; // DS:0bbd.
    internal const string FireQuery = "Fire?"; // DS:0bca.
    internal const string FireWord = "Fire "; // DS:0bd0.
    internal const string FireWhat = "what?"; // DS:0bd6.
    internal const string Cannons = "cannons: "; // DS:0bdc.
    internal const string Lasers = "lasers: "; // DS:0be6.

    /// <summary>Spell texts (cmd_cast 19ff, 18fc, 1769, 13a8, 1351).</summary>
    internal const string Opened = " opened!"; // DS:02d8.
    internal const string LadderCreated = "Ladder created!"; // DS:02ee.
    internal const string Teleported = "Teleported!"; // DS:02fe.
    internal const string FieldCreated = "Field created!"; // DS:030a.
    internal const string FieldDestroyed = "Field destroyed!"; // DS:0319.
    internal const string SpellFailed = "Failed!"; // DS:032a.
    internal const string ShazamSpaced = " Shazam!"; // DS:0332.
    internal const string MonsterRemoved = "Monster removed!"; // DS:033b.
    internal const string PrayerIgnored = "Hmmmm... no effect!"; // DS:034c.
    internal const string MissileIncantation = "\"DELCIO-ERE-UI\" "; // DS:0360.
    internal const string KillIncantation = "\"INTERFICIO-NUNC!\" "; // DS:0371.
    internal const string CastDash = "Cast -- "; // DS:0385.
    internal const string CastWord = "Cast "; // DS:038e.
    internal const string UsedUp = "You've used up that spell!"; // DS:0394.
    internal const string DungeonSpellOnly = "Failed, dungeon spell only!"; // DS:03af.

    /// <summary>D)rop (204d, 1bc0, 1d71, 1edf, 1ae4).</summary>
    internal const string DropOk = "Ok!"; // DS:03cb.
    internal const string DropShazam = "Shazam!"; // DS:03cf.
    internal const string PencePrompt = "pence: "; // DS:03d7.
    internal const string NoneWord = "none"; // DS:03df.
    internal const string NotThatMuch = "Thou hast not that much!"; // DS:03e4.
    internal const string Alakazot = "Alakazot!"; // DS:03fd.
    internal const string WeaponPrompt = "weapon: "; // DS:040e.
    internal const string ListParen = ") "; // DS:0417.
    internal const string ArmourPrompt = "armour: "; // DS:041a.
    internal const string DropQuery = "Drop?"; // DS:0423.
    internal const string DropPrompt = "Drop Pence,Weapon,Armour:"; // DS:0429.

    /// <summary>Town and castle people (252c, 294e, 2b6d, 54fb, 5b8a, 5bfa, 5cba, 5d34, 7c31).</summary>
    internal const string IoloStole = "Iolo stole something!"; // DS:0443.
    internal const string JesterStole = " The jester stole something!"; // DS:0459.
    internal const string IoloSings = "Iolo the Bard sings:"; // DS:0476.
    internal const string IoloSong = "Ho eyoh he hum!"; // DS:048b.
    internal const string GwinoSings = "Gwino the jester sings:"; // DS:049b.
    internal const string GwinoSong = "I've got the key!"; // DS:04b3.
    internal const string AttackedByGuard = "Attacked by guard!"; // DS:04c5.
    internal const string KingName = "King! "; // DS:04e5.
    internal const string GuardName = "Guard! "; // DS:04ec.
    internal const string MerchantName = "Merchant! "; // DS:04f4.
    internal const string PrincessName = "Princess! "; // DS:04ff.
    internal const string BardName = "Bard! "; // DS:050a.
    internal const string JesterName = "Jester! "; // DS:0511.
    internal const string WenchName = "Wench! "; // DS:051a.
    internal const string LecherName = "Lecher! "; // DS:0522.
    internal const string FoundKey = "Thou hast found a key!"; // DS:0533.
    internal const string InteriorBlocked = "Blocked!"; // DS:054a.
    internal const string NoPermission = "Thou hast not the king's"; // DS:0bef.
    internal const string PermissionSuffix = "permission!"; // DS:0c08.
    internal const string NothingHere = " - nothing here!"; // DS:0c14.
    internal const string GetWord = "Get"; // DS:0c25.
    internal const string GetWhat = " what"; // DS:0c29.
    internal const string Caught = "Oh no!  Thou wert caught!"; // DS:0d63.
    internal const string FindA = "Thou dost find a"; // DS:0d7d.
    internal const string BagsOf = " bags of"; // DS:0d8e.
    internal const string FoodBang = "food!"; // DS:0d97.
    internal const string ArticleA = "a "; // DS:0d9d.
    internal const string StealWord = "Steal"; // DS:0da0.
    internal const string ThouDostFindSpace = "Thou dost find "; // DS:0c3a.
    internal const string CityOfLower = "the city of "; // DS:0c6b.
    internal const string NoKey = "Thou hast not a key!"; // DS:165e.
    internal const string NotCorrect = "Thou hast not"; // DS:1673.
    internal const string CorrectKey = "the correct key!"; // DS:1681.
    internal const string DoorOpen = "The door is open!"; // DS:1692.
    internal const string UnlockWord = "Unlock"; // DS:16a4.
    internal const string UnlockWhat = " what?"; // DS:0ce3.

    /// <summary>Commands (cmd_inform 564b, 581a, 59d7, 7b63, 5b54, 58bd, 7d6b, 6883, 66f).</summary>
    internal const string HyperJump = "HyperJump?"; // DS:0c2f.
    internal const string SecretDoor = "a secret door!"; // DS:0c4a.
    internal const string Inform = "Inform and search"; // DS:0c59.
    internal const string AtSea = "You are at sea"; // DS:0c78.
    internal const string InWoods = "You are in the woods"; // DS:0c87.
    internal const string InLands = "You are in the lands"; // DS:0c9c.
    internal const string UpToLevel = " up to level "; // DS:0cb1.
    internal const string HitSpace = " hit "; // DS:0cbf.
    internal const string Points = "points"; // DS:0cc5.
    internal const string DownToLevel = " down to level "; // DS:0ccc.
    internal const string KLimb = "K-Limb"; // DS:0cdc.
    internal const string FaceLadder = "Thou must face the ladder!"; // DS:0cea.
    internal const string Noise = "Noise "; // DS:0d05.
    internal const string NoiseOn = "on"; // DS:0d0c.
    internal const string NoiseOff = "off"; // DS:0d0f.
    internal const string OpenWord = "Open"; // DS:0d13.
    internal const string CoffinSuffix = " coffin"; // DS:0d18.
    internal const string NoneHere = " - none here!"; // DS:0d20.
    internal const string SavingGame = "saving game..."; // DS:0d2e.
    internal const string Saved = "saved."; // DS:0d3d.
    internal const string QuitWord = "Quit - "; // DS:0d44.
    internal const string OutdoorsOnly = "only allowed outdoors!"; // DS:0d4c.
    internal const string TransactQuery = "Transact?"; // DS:162d.
    internal const string ViewQuery = "View?"; // DS:1637.
    internal const string ChestSuffix = " chest"; // DS:163d.
    internal const string SetOffTrap = "Thou hast set off a trap!"; // DS:1644.
    internal const string XitQuery = "X-it?"; // DS:16ab.
    internal const string XitWhat = "X-it what?"; // DS:16b1.
    internal const string XitWord = "X-it"; // DS:16bc.
    internal const string PassWord = "Pass"; // DS:16c1.
    internal const string Huh = "Huh?"; // DS:16c6.
    internal const string LevelLabel = " Level    "; // DS:0883.
    internal const string FacingNorth = " North "; // DS:0863.
    internal const string FacingSouth = " South "; // DS:086b.
    internal const string FacingEast = " East  "; // DS:0873.
    internal const string FacingWest = " West  "; // DS:087b.

    /// <summary>Dungeon movement (turn_left 4a82, turn_right 4acc, turn_around, move_forward 4b16).</summary>
    internal const string TurnAround = "Turn around"; // DS:088e.
    internal const string TurnLeft = "Turn left"; // DS:089a.
    internal const string TurnRight = "Turn right"; // DS:08a4.
    internal const string Forward = "Forward"; // DS:08af.
    internal const string PathBlocked = " - path blocked!"; // DS:08b7.

    /// <summary>Shops, king and quests (5ea4, 63f2, 6823, 6c53, 6de3, 70cf, 7377, 794e, 7526, 769d, 7738, 78af).</summary>
    internal const string NotAfford = "Thou canst not afford it!"; // DS:0db2.
    internal const string NoWeaponry = "Thou hast no weaponry to sell!"; // DS:1164.
    internal const string NoArmour = "  Thou hast no armour to sell!"; // DS:1186.
    internal const string NoSpells = "  Sorry, we don't buy spells!"; // DS:11a5.
    internal const string NoUsedFood = "Used food?  No thanks!"; // DS:11c3.
    internal const string PacksCost = " Packs of 10 food cost "; // DS:11da.
    internal const string Pence = " pence"; // DS:11f2.
    internal const string EachHowMany = "each.  How many dost thou"; // DS:11f9.
    internal const string WishPurchase = "wish to purchase?"; // DS:1213.
    internal const string PacksFood = " packs food"; // DS:1225.
    internal const string NoUsedStuff1 = "Sorry, we don't deal in"; // DS:1231.
    internal const string NoUsedStuff2 = "used stuff."; // DS:1249.
    internal const string ClosedForDay = "Closed for the day."; // DS:1255.
    internal const string TransactWord = "Transact"; // DS:1269.
    internal const string NoTalk = "None will talk to thee!"; // DS:1272.
    internal const string NotByCounter = "Thou art not by a counter!"; // DS:128a.
    internal const string BuySellPrompt = "-Buy, Sell: "; // DS:12a5.
    internal const string NothingPadded = " nothing      "; // DS:12b2.
    internal const string BuyBlank = "         "; // DS:12c1.
    internal const string SellBlank = "            "; // DS:12cb.
    internal const string SellPrompt = "Sell: "; // DS:12d8.
    internal const string KillFirst = "Go now and kill a"; // DS:12df.
    internal const string KillCube = " Gelatinous Cube"; // DS:12f1.
    internal const string KillCreeper = " Carrion Creeper"; // DS:1302.
    internal const string KillLich = "     Lich"; // DS:1313.
    internal const string KillBalron = "    Balron"; // DS:131d.
    internal const string FindFirst = "Go forth and find"; // DS:1328.
    internal const string QuestSecond = "Do not return until"; // DS:133a.
    internal const string QuestThird = "thy quest is done!"; // DS:134e.
    internal const string ForThisGive = "For this I will give thee"; // DS:1361.
    internal const string PointWord = " point"; // DS:137b.
    internal const string OfStrength = " of strength."; // DS:1382.
    internal const string ForThisTell = "For this I shall tell thee"; // DS:1390.
    internal const string AhPrefix = "Ah, "; // DS:1543.
    internal const string QuestDone = "!  Thou hast"; // DS:1548.
    internal const string QuestDoneSecond = "completed thy quest."; // DS:1555.
    internal const string ContinuePrompt = "Press Space to continue: "; // DS:19d2.
    internal const string TransactKing = "Transact with king"; // DS:156a.
    internal const string NotHere = "He is not here!"; // DS:157d.
    internal const string Rejects = "He rejects thine offer!"; // DS:158d.
    internal const string OfferFirst = "Dost thou offer pence"; // DS:15a5.
    internal const string OfferSecond = "or service: "; // DS:15bb.
    internal const string Neither = "neither"; // DS:15c8.
    internal const string PenceWord = "pence"; // DS:15d0.
    internal const string HowMuch = "How much? "; // DS:15d6.
    internal const string InReturn = "In return I give unto"; // DS:15e1.
    internal const string ThereHit = "thee "; // DS:15f7.
    internal const string HitPoints = " hit points"; // DS:15fd.
    internal const string OnQuest = "Thou art on a quest"; // DS:1609.
    internal const string ForMeAlready = "for me already!"; // DS:161d.
    internal const string SoldBang = "Sold!"; // DS:0da6.
    internal const string DoneBang = "Done!"; // DS:0dac.

    /// <summary>The princess and the time machine (4bd6, 118d).</summary>
    internal const string Saved1 = " Thou hast saved the princess"; // DS:08c8.
    internal const string Saved2 = ".  She giveth thee"; // DS:08e6.
    internal const string Saved3 = "500 hit points, pence and"; // DS:08f9.
    internal const string Saved4 = "experience points."; // DS:0913.
    internal const string Saved5 = "  She informs thee that thou"; // DS:0926.
    internal const string Saved6 = "art now ready for time travel,"; // DS:0943.
    internal const string Saved7 = "    and that there is a time"; // DS:0962.
    internal const string Saved8 = " machine far to the northwest!"; // DS:097f.
    internal const string CompletedQuest = "A quest has been completed!"; // DS:0b66.

    /// <summary>Death (c47c) and attacks from the overworld.</summary>
    internal const string ThouArtDead = ", thou art dead"; // DS:39fa.
    internal const string Resurrection = "Attempting resurrection!"; // DS:3a0a.
    internal const string CannotLeave = "Thy canst not leave it here!"; // DS:0154.

    /// <summary>The direction pointer table at DS:37d4 (1 West, 2 East, 3 North, 4 South; 0 is empty).</summary>
    internal const int DirectionTable = 0x37d4;

    /// <summary>The blocked_message pointer table at DS:37ae; index 5 is "Blocked by a".</summary>
    internal const int BlockedByMonster = 5;
    internal const int BlockedTable = 0x37ae;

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
    internal static List<string> CoinLines(string prefix, int coins, int nameLength = 0)
    {
        var lines = new List<string>();
        string line = prefix;
        bool open = true;
        if (nameLength >= 7)
        {
            lines.Add(line + Exclaim);
            line = "";
            open = false;
        }
        else if (nameLength > 0)
        {
            line += ShortExclaim;
        }

        int copper = coins % 10, silver = coins % 100 / 10, gold = coins / 1000;
        (int Value, int Width, string Label)[] parts = [(copper, 1, Copper), (silver, 2, Silver), (gold, 2, Gold)];
        foreach (var (value, width, label) in parts)
        {
            if (value == 0)
            {
                continue;
            }

            line += value.ToString(CultureInfo.InvariantCulture).PadLeft(width) + label;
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
