using WorldDomination.Ultima.One.Domain.Out.Interiors;

namespace WorldDomination.Ultima.One.Domain.Out;

public sealed partial class OutSession
{
    private const int LastCastleQuest = 8, QuestPending = -1, QuestComplete = 1;
    private const int QuestSound = 5, NoEffectSound = 6;
    private const int LandmarkWeapon = 2, LandmarkNoGain = 6, LandmarkAttributes = 0x3708;
    private const int MaximumAttribute = 99, StrengthAttribute = 1;
    private const int RescueReward = 500, SpaceAceVessels = 20, TimeTravelExperience = 7000;
    private const int TimeMachineCap = 9, PlacementAttempts = 500;
    private const byte TimeMachineTile = 18;
    private const string CompletedQuest = "A quest has been completed!";

    /// <summary>The transfer to MONDAIN, if the time machine was boarded with all four gems.</summary>
    public OutTransfer? PendingMondainDeparture { get; private set; }

    private bool IsDeparting => PendingSpaceDeparture is not null || PendingMondainDeparture is not null;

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
        bool completed = (index & 1) != 0 && CompleteQuest(LastCastleQuest - index);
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

        // 50c6 prints only the gain text (DS:0b82/0b8d) or DS:0b9d below the inscription; the name is not repeated.
        var message = index == LandmarkNoGain ? name : gain ?? _executable.TextAt(OutText.NoEffect);
        // 50c6 draws the 4ea2 inscription first (frame cleared, strings placed), then the gain text below it.
        _ = _dialogue.AcknowledgeCampaign(
            completed ? $"{CompletedQuest} {message}" : message,
            header: OutBanners.Inscription(_executable, index));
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
                    return _executable.TextAt(OutText.YouFind) + article + " " + weaponName + _executable.TextAt(OutText.Exclaim);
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
        return _executable.TextAt(OutText.ThouDostGain) + amount.ToString(System.Globalization.CultureInfo.InvariantCulture) + " " + attribute;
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
            _turnMessages.Add(CompletedQuest);
        }
    }

    private string? TransactKing(InteriorVisit visit)
    {
        if (visit.CounterTile != InteriorVisit.Throne)
        {
            return "He is not here!";
        }

        if (visit.Alerted)
        {
            return "He rejects thine offer!";
        }

        int castle = visit.CastleQuest;
        if (_record.Quest(castle) == QuestComplete)
        {
            _record.SetQuest(castle, 0);
            return _dialogue.AcknowledgeKing($"{_record.Name}, quest complete! {RewardQuest(visit)}");
        }

        return _dialogue.OfferKing(key => key switch
        {
            'P' => _dialogue.OfferPence(PayKing),
            'S' => RequestQuest(castle),
            _ => "No offer."
        });
    }

    private string? RequestQuest(int castle)
    {
        if (_record.Quest(castle) == QuestPending)
        {
            return "Thou art on a quest for me already!";
        }

        if ((castle & 1) != 0)
        {
            if (_executable.LocationName(OutExecutable.FirstLandmark + LastCastleQuest - castle) is not { } target)
            {
                return "Invalid OUT.EXE quest target.";
            }

            _record.SetQuest(castle, QuestPending);
            return _dialogue.AcknowledgeKing($"Find {target}.");
        }

        _record.SetQuest(castle, QuestPending);
        string monster = castle switch
        {
            2 => "Gelatinous Cube",
            4 => "Carrion Creeper",
            6 => "Lich",
            _ => "Balron"
        };
        return _dialogue.AcknowledgeKing($"Slay the {monster}.");
    }

    private string RewardQuest(InteriorVisit visit)
    {
        if ((visit.CastleQuest & 1) != 0)
        {
            int amount = (MaximumAttribute - _record.Strength) / 8;
            if (amount == 0 && _record.Strength != MaximumAttribute)
            {
                amount = 1;
            }

            _record.AddAttribute(StrengthAttribute, amount);
            return FormattableString.Invariant($"Gained {amount} strength.");
        }

        int continent = OutMap.Continent(Position);
        _record.Inventory.ChangeOwned(OutItemKind.Gem, continent, 1);
        return continent switch
        {
            0 => "Red gem. The time machine needs all four gems.",
            1 => "Green gem. Victory requires time travel.",
            2 => "Blue gem. Seek the princess after becoming a space ace.",
            _ => visit.GrantStoreroomAllowance()
        };
    }

    private string PayKing(int pence)
    {
        if (pence == 0 || pence > _record.Coins)
        {
            if (pence != 0)
            {
                Play(CommandSound); // 794e: DS:03e4 "not that much" with sound 1.
            }

            return pence == 0 ? "Nothing offered." : "Thou hast not that much!";
        }

        _record.TransactCoins(-pence);
        int hits = pence * 3 / 2;
        _record.AddHitPoints(hits);
        return FormattableString.Invariant($"Received {hits} hit points.");
    }

    private string? BoardTimeMachine()
    {
        // 11fe–129a: boarding and removal precede the four nonzero-word checks.
        _showPollTiles = false;
        for (int gem = 0; gem < OutInventory.Count(OutItemKind.Gem); gem++)
        {
            if (_record.Inventory.Owned(OutItemKind.Gem, gem) == 0)
            {
                // 12dd calls 2141 before returning to the OUT command loop.
                return _dialogue.AcknowledgeCampaign("All four gems are required.");
            }
        }

        PendingMondainDeparture = CaptureTransfer();
        return "MONDAIN handoff pending.";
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

        string message = $"Rescued the princess of {visit.Name}. Gained 500 hit points, pence and experience.";
        if (eligible)
        {
            message += " The time machine is far to the northwest.";
        }

        _ = _dialogue.AcknowledgeCampaign(message, () => _interior = null);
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
