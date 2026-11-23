using System.Globalization;
using WorldDomination.Ultima.One.Domain.Out.Interiors;

namespace WorldDomination.Ultima.One.Domain.Out;

public sealed partial class OutSession
{
    private const int LastCastleQuest = 8, QuestPending = -1, QuestComplete = 1;
    private const int QuestSound = 5, NoEffectSound = 6;
    private const int LandmarkWeapon = 2, LandmarkNoGain = 6, LandmarkAttributes = 0x3708;
    private const int MaximumAttribute = 99, StrengthAttribute = 1;
    private const int RescueReward = 500, SpaceAceVessels = 20, TimeTravelExperience = 7000;
    private const int TimeMachineCap = 9, PlacementAttempts = 500, PrincessNames = 0x31cc;
    private const byte TimeMachineTile = 18;
    private const int GemWaitTicks = 10, PrincessWaitTicks = 5;
    private bool _questCompleted;

    // 7738 places the gem reward texts by continent (21e7: column, row and text).
    private static readonly (int Column, int Row, string Text)[][] GemScreens =
    [
        [
            (5, 9, "that it requires all four gems"), // DS:13ab.
            (5, 10, "  to launch a time machine!"), // DS:13ca.
            (5, 0xc, "The king gives thee a red gem.") // DS:13e6.
        ],
        [
            (5, 9, "that the time machine must be"), // DS:1405.
            (5, 10, "     used in order to win."), // DS:1423.
            (5, 0xc, "     The king gives thee a"), // DS:143e.
            (5, 0xd, "           green gem!") // DS:1459.
        ],
        [
            (5, 9, "   the princess will help a"), // DS:146f.
            (5, 10, "   space ace through time!"), // DS:148b.
            (5, 0xc, "    The king gives thee a"), // DS:14a6.
            (5, 0xd, "          blue gem!") // DS:14c0.
        ],
        [
            (5, 9, "   to take nine items from my"), // DS:14d4.
            (5, 10, "  storerooms - but only nine!"), // DS:14f2.
            (5, 0xc, "   The king also gives thee a"), // DS:1510.
            (5, 0xd, "          white gem!") // DS:152e.
        ]
    ];

    // 7526 names the monster of the even castles at DS:12f1, 1302, 1313 and 131d.
    private static readonly string[] QuestMonsters = [OutText.KillCube, OutText.KillCreeper, OutText.KillLich, OutText.KillBalron];

    /// <summary>The transfer to MONDAIN, if the time machine was boarded with all four gems.</summary>
    public OutTransfer? PendingMondainDeparture { get; private set; }

    private bool IsDeparting => PendingSpaceDeparture is not null || PendingMondainDeparture is not null;

    private OutTextCell Placed(int column, int row, string text) => new(column, row, text, OutTextColor.Normal);

    private OutEnterResult VisitLandmark(int location)
    {
        if (_executable.LocationName(location) is not { } name)
        {
            return new OutEnterResult.Unavailable("Invalid OUT.EXE landmark name.");
        }

        int index = location - OutExecutable.FirstLandmark;
        int selector = _executable.Word(LandmarkAttributes, index);
        if (index != LandmarkNoGain && !(index == LandmarkWeapon && selector == 0) &&
            (selector is < 1 or > 6))
        {
            return new OutEnterResult.Unavailable("Invalid OUT.EXE landmark attribute.");
        }

        // 50dd–50ff: the quest check precedes the repeat-visit guard.
        _questCompleted = (index & 1) != 0 && CompleteQuest(LastCastleQuest - index);
        string? gain = null;
        if (_record.LastLandmark != index)
        {
            _record.LastLandmark = index;
            gain = LandmarkGain(index, selector);
        }

        if (index != LandmarkNoGain)
        {
            // 50c6: sound 5 after a gain; otherwise DS:0b9d and sound 6, also on a repeat visit.
            Play(gain is null ? NoEffectSound : QuestSound);
        }

        // 50c6 draws the 4ea2 inscription first (frame cleared, strings placed), then prints only the gain text
        // (DS:0b82/0b8d) or DS:0b9d at the message cursor; the sign post of index 6 prints nothing.
        string message = index == LandmarkNoGain ? "" : gain ?? OutText.NoEffect;
        _ = _dialogue.Landmark(message, OutBanners.Inscription(index));
        return new OutEnterResult.Landmark(name);
    }

    private string? LandmarkGain(int index, int selector)
    {
        if (index == LandmarkNoGain)
        {
            return null;
        }

        if (index == LandmarkWeapon && selector == 0)
        {
            for (int weapon = 1; weapon < OutInventory.Count(OutItemKind.Weapon); weapon++)
            {
                if (_record.Inventory.Owned(OutItemKind.Weapon, weapon) == 0)
                {
                    _record.Inventory.ChangeOwned(OutItemKind.Weapon, weapon, 1);
                    // "You find a" (DS:0b82), "n" before a vowel (b900 on the DS:2804 name), a space, the DS:277e name, "!".
                    string weaponName = _itemNames.Get(OutItemKind.Weapon, weapon);
                    string article = OutText.IsVowel(_itemNames.ShortWeaponName(weapon)) ? "n" : "";
                    return OutText.YouFind + article + " " + weaponName + OutText.Exclaim;
                }
            }

            return null;
        }

        int stat = _record.Attribute(selector);
        if (stat == MaximumAttribute)
        {
            return null;
        }

        int amount = Math.Min((stat + 8) / 10, MaximumAttribute - stat);
        _record.AddAttribute(selector, amount);
        // 50c6: "Thou dost gain " (DS:0b8d), the amount, a space and the DS:28aa attribute name; no punctuation.
        string attribute = _executable.TextAt(_executable.Word(OutText.AttributeNames, selector));
        return OutText.ThouDostGain + amount.ToString(CultureInfo.InvariantCulture) + " " + attribute;
    }

    private bool CompleteQuest(int castle)
    {
        if (_record.Quest(castle) != QuestPending)
        {
            return false;
        }

        _record.SetQuest(castle, QuestComplete);
        Play(QuestSound); // 5085: DS:0b66 then sound 5.
        return true;
    }

    private void OnDungeonMonsterKilled(int type)
    {
        DungeonMonsterKilled?.Invoke(type);
        int castle = type switch { 9 => 2, 14 => 4, 19 => 6, 24 => 8, _ => 0 };
        if (castle != 0 && CompleteQuest(castle))
        {
            _turnMessages.Add(OutText.CompletedQuest);
        }
    }

    // 794e: the command line is DS:156a; every answer is a line under it.
    private string? TransactKing(InteriorVisit visit)
    {
        string line = OutText.TransactKing;
        CommandLine = line; // 794e ends it at once with ac0a; the answers are lines under it.
        if (visit.CounterTile != InteriorVisit.Throne)
        {
            _turnMessages.Add(OutText.NotHere);
            return line;
        }

        if (visit.Alerted)
        {
            _turnMessages.Add(OutText.Rejects);
            return line;
        }

        int castle = visit.CastleQuest;
        if (_record.Quest(castle) == QuestComplete)
        {
            _record.SetQuest(castle, 0);
            return _dialogue.KingScreen(RewardScreen(visit), line);
        }

        _turnMessages.Add(OutText.OfferFirst);
        return _dialogue.OfferKing(key =>
        {
            // The key is not echoed; DS:15c8, DS:15d0 or nothing follows DS:15bb on the line.
            string offer = OutText.OfferSecond;
            switch (key)
            {
                case 'P':
                    _turnMessages.Add(offer + OutText.PenceWord);
                    return _dialogue.OfferPence(OutText.HowMuch, (pence, prompt) => PayKing(line, pence, prompt), ownLine: true);
                case 'S':
                    _turnMessages.Add(offer);
                    return RequestQuest(castle, line);
                default:
                    _turnMessages.Add(offer + OutText.Neither);
                    return line;
            }
        });
    }

    private string? RequestQuest(int castle, string line)
    {
        if (_record.Quest(castle) == QuestPending)
        {
            _turnMessages.AddRange([OutText.OnQuest, OutText.ForMeAlready]);
            return line;
        }

        var cells = new List<OutTextCell>();
        if ((castle & 1) != 0)
        {
            if (_executable.LocationName(OutExecutable.FirstLandmark + LastCastleQuest - castle) is not { } target)
            {
                return _dialogue.Acknowledge("Invalid OUT.EXE quest target.");
            }

            _record.SetQuest(castle, QuestPending);
            cells.Add(Placed(0xb, 6, OutText.FindFirst));
            cells.Add(Placed(castle switch { 1 => 8, 3 => 10, _ => 9 }, 8, target));
        }
        else
        {
            _record.SetQuest(castle, QuestPending);
            cells.Add(Placed(0xc, 6, OutText.KillFirst));
            cells.Add(Placed(0xc, 8, QuestMonsters[castle / 2 - 1]));
        }

        cells.Add(Placed(0xb, 10, OutText.QuestSecond));
        cells.Add(Placed(0xb, 0xb, OutText.QuestThird));
        return _dialogue.KingScreen(cells, line);
    }

    // 78af: "Ah, <name>!  Thou hast" and the completed quest, then 769d (strength) or 7738 (a gem).
    private List<OutTextCell> RewardScreen(InteriorVisit visit)
    {
        string name = _record.Name;
        var cells = new List<OutTextCell>
        {
            Placed(0xc - name.Length / 2, 5, OutText.AhPrefix + name + OutText.QuestDone),
            Placed(10, 6, OutText.QuestDoneSecond)
        };
        if ((visit.CastleQuest & 1) != 0)
        {
            int amount = (MaximumAttribute - _record.Strength) / 8;
            if (amount == 0 && _record.Strength != MaximumAttribute)
            {
                amount = 1;
            }

            _record.AddAttribute(StrengthAttribute, amount);
            cells.Add(Placed(8, 8, OutText.ForThisGive));
            // 769d prints the amount one column wide, DS:137b, an "s" (a026) unless it is one, and DS:1382.
            cells.Add(Placed(
                10,
                9,
                amount.ToString(CultureInfo.InvariantCulture) + OutText.PointWord
                + (amount != 1 ? "s" : "") + OutText.OfStrength));
            return cells;
        }

        int continent = OutMap.Continent(Position);
        _record.Inventory.ChangeOwned(OutItemKind.Gem, continent, 1);
        if (continent == 3)
        {
            visit.GrantStoreroomAllowance();
        }

        cells.Add(Placed(7, 8, OutText.ForThisTell));
        cells.AddRange(GemScreens[continent].Select(item => Placed(item.Column, item.Row, item.Text)));
        _delayTicks = GemWaitTicks; // 7738 waits ac2b(10) before ab39 prints its prompt.
        return cells;
    }

    // 794e after "pence": DS:15d6 and the amount read at column 11, "none" for zero, DS:03e4 with sound 1 for too
    // much, otherwise DS:15e1 and "thee <n> hit points".
    private string PayKing(string line, int pence, string prompt)
    {
        if (pence == 0)
        {
            _turnMessages.Add(prompt + OutText.NoneWord);
            return line;
        }

        _turnMessages.Add(prompt);
        if (pence > _record.Coins)
        {
            Play(CommandSound);
            _turnMessages.Add(OutText.NotThatMuch);
            return line;
        }

        _record.TransactCoins(-pence);
        int hits = pence * 3 / 2;
        _record.AddHitPoints(hits);
        _turnMessages.Add(OutText.InReturn);
        _turnMessages.Add(OutText.ThereHit + hits.ToString(CultureInfo.InvariantCulture) + OutText.HitPoints);
        return line;
    }

    private string? BoardTimeMachine(string line)
    {
        // 11fe–129a: boarding and removal precede the four nonzero-word checks.
        _showPollTiles = false;
        for (int gem = 0; gem < OutInventory.Count(OutItemKind.Gem); gem++)
        {
            if (_record.Inventory.Owned(OutItemKind.Gem, gem) == 0)
            {
                // 12dd clears the frame, places DS:028d, DS:02aa and DS:02c7, then calls 2141.
                CommandLine = line;
                return _dialogue.Wait(
                    [
                        Placed(6, 7, OutText.TimeMachineFirst),
                        Placed(6, 8, OutText.TimeMachineSecond),
                        Placed(6, 9, OutText.TimeMachineThird)
                    ],
                    line);
            }
        }

        PendingMondainDeparture = CaptureTransfer();
        return line;
    }

    private void RescuePrincess(InteriorVisit visit)
    {
        // 4be4–4bfa: check the returned SPACE count and XP before paying out.
        bool eligible = _record.VesselsDestroyed >= SpaceAceVessels && _record.Experience >= TimeTravelExperience;
        _record.AddHitPoints(RescueReward);
        _record.Earn(RescueReward, RescueReward);
        if (eligible && _record.Inventory.Owned(OutItemKind.Vehicle, (int)OutVehicle.TimeMachine) < TimeMachineCap)
        {
            _record.Inventory.ChangeOwned(OutItemKind.Vehicle, (int)OutVehicle.TimeMachine, 1);
            PlaceTimeMachine();
        }

        // 4bd6 moves the first screen down two rows when the player is not yet ready for time travel; the princess
        // is named by the DS:31cc table.
        int shift = eligible ? 0 : 2;
        var cells = new List<OutTextCell>
        {
            Placed(5, shift + 5, OutText.Saved1),
            Placed(5, shift + 6, _executable.TableText(PrincessNames, visit.CastleQuest - 1) + OutText.Saved2),
            Placed(8, shift + 7, OutText.Saved3),
            Placed(0xc, shift + 8, OutText.Saved4)
        };
        if (eligible)
        {
            cells.AddRange(
            [
                Placed(5, 10, OutText.Saved5),
                Placed(5, 0xb, OutText.Saved6),
                Placed(5, 0xc, OutText.Saved7),
                Placed(5, 0xd, OutText.Saved8)
            ]);
        }

        _ = _dialogue.Wait(cells, "", () => _interior = null);
        _delayTicks = PrincessWaitTicks; // 4bd6 waits ac2b(5) before 2141 polls for a key.
    }

    private void PlaceTimeMachine()
    {
        int continent = OutMap.Continent(Position);
        // 4cf9–4d44 uses the last coordinate of the preceding quadrant as the offset.
        int x = (continent & 1) * 83;
        int y = (continent >> 1) * 77;
        for (int i = 0; i < PlacementAttempts; i++)
        {
            var point = (x + _survival.Random.Next(12, 21), y + _survival.Random.Next(11, 15));
            if (_survival.TileAt(point, firstObject: 1) == OutMap.Woods)
            {
                _record.AddObject(new(TimeMachineTile, point, 0), OutMap.Woods);
                return;
            }
        }
    }
}
