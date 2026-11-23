using WorldDomination.Ultima.One.Domain.Out.Dungeons;

namespace WorldDomination.Ultima.One.Domain.Out.Interiors;

internal sealed partial class InteriorVisit
{
    private const byte ArmourCounter = 0x37, FoodCounter = 0x39, WeaponCounter = 0x3b;
    private const int RefusedSound = 1, ThiefClass = 3, ItemLimit = 255;

    /// <summary>
    /// Castle G)et (54fb): the storeroom uses the counter handlers without the caught check. Returns the command
    /// line; later lines go to <paramref name="messages"/>.
    /// </summary>
    internal string Get(
        OutRecord record,
        DungeonRandom random,
        OutItemNames names,
        List<string> messages,
        Action<int> play)
    {
        if (CounterTile is not (ArmourCounter or FoodCounter or WeaponCounter))
        {
            return Text(OutText.GetWord) + Text(OutText.NothingHere); // DS:0c14 after DS:0c25.
        }

        if (_storeroom == 0)
        {
            // 5469: DS:0bef and DS:0c08 with sound 1.
            messages.AddRange([Text(OutText.NoPermission), Text(OutText.PermissionSuffix)]);
            play(RefusedSound);
            return Text(OutText.GetWord);
        }

        _storeroom--;
        Find(
            record,
            random,
            names,
            messages);
        return Text(OutText.GetWord);
    }

    /// <summary>S)teal (5db1) in a town or castle: the counter handlers with the caught check (5b8a).</summary>
    internal string Steal(
        OutRecord record,
        DungeonRandom random,
        OutItemNames names,
        List<string> messages,
        Action<int> play)
    {
        if (CounterTile is not (ArmourCounter or FoodCounter or WeaponCounter))
        {
            play(RefusedSound);
            return Text(OutText.StealWord) + Text(OutText.NothingHere); // DS:0c14 after DS:0da0.
        }

        if (!Caught(record, random, messages))
        {
            Find(
                record,
                random,
                names,
                messages);
        }

        return Text(OutText.StealWord);
    }

    private bool Caught(OutRecord record, DungeonRandom random, List<string> messages)
    {
        // 5b8a: one roll decides both tests; alerted guards always catch you.
        int roll = random.Next(1, 255);
        bool caught = Alerted || roll < 38;
        if (!caught && (record.Class == ThiefClass || roll > 77))
        {
            return false;
        }

        messages.Add(Text(OutText.Caught)); // DS:0d63.
        Alerted = true;
        return true;
    }

    private void Find(
        OutRecord record,
        DungeonRandom random,
        OutItemNames names,
        List<string> messages)
    {
        switch (CounterTile)
        {
            case FoodCounter:
            {
                // 5cba: DS:0c3a, the amount one column wide (a966), DS:0d8e, then DS:0d97 on its own line.
                int food = random.Next(2, 31);
                messages.AddRange(
                [
                    Text(OutText.ThouDostFindSpace) + food.ToString(System.Globalization.CultureInfo.InvariantCulture) + Text(OutText.BagsOf),
                    Text(OutText.FoodBang)
                ]);
                record.AddPurchasedFood(food);
                break;
            }
            case WeaponCounter:
            {
                // 5bfa: DS:0d7d, 'n' before a vowel (b900), then the name after a space if shorter than nine
                // characters (a531), otherwise on the next line.
                int weapon = random.Next(1, 15);
                string name = names.Get(OutItemKind.Weapon, weapon);
                string find = Text(OutText.FindA) + (OutText.IsVowel(name) ? "n" : "");
                messages.AddRange(name.Length < 9 ? [$"{find} {name}"] : [find, name]);
                AddItem(record, OutItemKind.Weapon, weapon);
                break;
            }
            default:
            {
                // 5d34: DS:0c3a, "a " (DS:0d9d) only for armour 5, then the name.
                int armour = random.Next(1, 5);
                messages.Add(Text(OutText.ThouDostFindSpace) + (armour > 4 ? Text(OutText.ArticleA) : "") + names.Get(OutItemKind.Armour, armour));
                AddItem(record, OutItemKind.Armour, armour);
                break;
            }
        }
    }

    private static void AddItem(OutRecord record, OutItemKind kind, int item)
    {
        if (record.Inventory.Owned(kind, item) < ItemLimit)
        {
            record.Inventory.ChangeOwned(kind, item, 1);
        }
    }
}
