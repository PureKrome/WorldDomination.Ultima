using System.Globalization;
using WorldDomination.Ultima.One.Domain.Out.Interiors;

namespace WorldDomination.Ultima.One.Domain.Out;

internal sealed class OutDialogue(
    OutRecord record,
    OutItemNames names,
    OutShops shops,
    OutExecutable executable,
    Action<int> play)
{
    private const int PageSize = 26, QuantityDigits = 4, RefusalSound = 1;
    private Func<char, string?>? _reply;
    private int _polls, _timeout;
    private string _quantity = "";

    // 2f3b, 2ff6, 30c0, 31b1 and 3240 redraw the frame with the shop name once the B or S key is read; it stays up
    // for every later screen of that transaction.
    private IReadOnlyList<string> _banner = [];

    internal bool Active => _reply is not null;
    internal string Prompt { get; private set; } = "";
    internal IReadOnlyList<string> Lines { get; private set; } = [];
    internal string Message { get; private set; } = "";

    internal void Start(char command, Func<string?> immediate)
    {
        switch (command)
        {
            case 'R':
                Ready();
                break;
            case 'Z':
                Stats();
                break;
            default:
                Message = immediate() ?? "";
                break;
        }
    }

    internal bool Reply(char key)
    {
        if (_reply?.Invoke(key) is not { } message)
        {
            return false;
        }

        _reply = null;
        _banner = [];
        Lines = [];
        Message = message;
        return true;
    }

    internal bool Poll() => _timeout != 0 && ++_polls == _timeout && Reply('\0');

    private string? Ask(
        string prompt,
        Func<char, string?> reply,
        IEnumerable<string>? lines = null,
        int timeout = 0)
    {
        Prompt = prompt;
        Lines = Array.AsReadOnly(_banner.Concat(lines ?? []).ToArray());
        _reply = reply;
        _timeout = timeout;
        _polls = 0;
        return null;
    }

    internal void Ready()
    {
        _ = Ask(
            executable.TextAt(OutText.ReadyPrompt),
            key => Upper(key) switch
            {
                'W' => ReadyItem(OutItemKind.Weapon),
                'A' => ReadyItem(OutItemKind.Armour),
                'S' => ReadyItem(OutItemKind.Spell),
                _ => ReadyLine(OutText.ReadyNothing)
            },
            timeout: 1500);
    }

    private string? ReadyItem(OutItemKind kind)
    {
        var options = Enumerable.Range(0, OutInventory.Count(kind))
            .Where(index => record.Inventory.Owned(kind, index) != 0);
        return Ask(
            ReadyLine(ReadyLabel(kind)),
            key =>
            {
                int index = Upper(key) - 'A';
                if (options.Contains(index))
                {
                    record.Inventory.SetReadied(kind, index);
                }

                return ReadyLine(ReadyLabel(kind)) + names.Get(kind, record.Inventory.Readied(kind));
            },
            options.Select(index => Option(kind, index)));
    }

    internal void Stats()
    {
        var entries = new List<string>();
        AddStat(entries, "Hits", record.HitPoints);
        AddStat(entries, "Strength", record.Strength);
        AddStat(entries, "Agility", record.Agility);
        AddStat(entries, "Stamina", record.Stamina);
        AddStat(entries, "Charisma", record.Charisma);
        AddStat(entries, "Wisdom", record.Wisdom);
        AddStat(entries, "Intelligence", record.Intelligence);
        AddStat(entries, "Copper pence", record.Coins % 10);
        AddStat(entries, "Silver pieces", record.Coins / 10 % 10);
        AddStat(entries, "Gold crowns", record.Coins / 100);
        AddStat(entries, "Vessels destroyed", record.VesselsDestroyed);
        foreach (var kind in new[] { OutItemKind.Armour, OutItemKind.Weapon, OutItemKind.Spell, OutItemKind.Vehicle, OutItemKind.Gem })
        {
            int ready = kind == OutItemKind.Gem ? -1 : record.Inventory.Readied(kind);
            for (int index = kind == OutItemKind.Gem ? 0 : 1; index < OutInventory.Count(kind); index++)
            {
                int owned = record.Inventory.Owned(kind, index);
                if (owned != 0)
                {
                    string prefix = ready == index ? "*" : "";
                    AddStat(entries, prefix + names.Get(kind, index), owned);
                }
            }
        }

        _ = StatsPage(entries, 0);
    }

    private string? StatsPage(List<string> entries, int offset) => Ask(
        FormattableString.Invariant($"{record.Name}, level {record.Experience / 1000 + 1}"),
        key => key is not (' ' or '\r') ? null : offset + PageSize < entries.Count
            ? StatsPage(entries, offset + PageSize) : "Ztats",
        entries.Skip(offset).Take(PageSize).Prepend(names.Identity(record)));

    private static void AddStat(List<string> entries, string name, int value)
    {
        if (value != 0)
        {
            entries.Add(FormattableString.Invariant($"{name}: {value}"));
        }
    }

    internal void Transact(
        InteriorVisit visit,
        uint turns,
        Func<int, string?> buyTransport,
        Func<bool, string?> tavern)
    {
        _ = Ask(
            "Transact: Buy or Sell?",
            key => Upper(key) switch
            {
                'B' => Shop(visit, turns, false, buyTransport, tavern),
                'S' => Shop(visit, turns, true, buyTransport, tavern),
                _ => OutShops.Nothing
            });
    }

    private string? Shop(
        InteriorVisit visit,
        uint turns,
        bool selling,
        Func<int, string?> buyTransport,
        Func<bool, string?> tavern)
    {
        if (visit.CounterTile == OutTavern.Counter)
        {
            return tavern(selling);
        }

        _banner = OutBanners.ShopLines(executable, visit.CounterTile, visit.LayoutIndex);
        if (visit.CounterTile is 0x38 or 0x39)
        {
            _quantity = "";
            return selling ? Acknowledge("This shop only sells food.") : Ask(FoodPrompt(), FoodQuantity);
        }

        if (OutShops.EquipmentAt(visit.CounterTile) is { } kind)
        {
            var stock = shops.EquipmentStock(kind, visit, turns, selling).ToArray();
            return Offer(
                kind,
                stock,
                index => shops.EquipmentPrice(kind, index, selling),
                index => shops.TradeEquipment(kind, index, selling) ? names.Get(kind, index) : OutShops.NoMoney,
                selling);
        }

        return selling ? Acknowledge("This shop only sells transport.") : Transport(
            visit,
            turns,
            buyTransport);
    }

    private string? Transport(
        InteriorVisit visit,
        uint turns,
        Func<int, string?> buy)
    {
        if (shops.TransportClosed(visit))
        {
            return Acknowledge("Nothing available.");
        }

        var stock = shops.TransportStock(visit, turns).ToArray();
        return Ask(
            "Buy Vehicle:",
            key =>
            {
                int index = Upper(key) - 'A' + 1;
                return stock.Contains(index) || index == (int)OutVehicle.Shuttle && shops.AcceptsShuttleChoice(visit, turns)
                    ? buy(index) : OutShops.Nothing;
            },
            stock.Select(index => FormattableString.Invariant($"{Option(OutItemKind.Vehicle, index)} {shops.TransportPrice(index)}")));
    }

    private string? Offer(
        OutItemKind kind,
        int[] stock,
        Func<int, int> price,
        Func<int, string> trade,
        bool selling)
    {
        return stock.Length == 0 ? Acknowledge("Nothing available.") : Ask(
            $"{(selling ? "Sell" : "Buy")} {kind}:",
            key =>
            {
                int index = Upper(key) - 'A';
                return stock.Contains(index) ? Acknowledge(Priced(trade(index))) : OutShops.Nothing;
            },
            // 6c53 omits Steal from display but applies the same parity check to its letter.
            stock.Where(index => kind != OutItemKind.Spell || index != 4)
                .Select(index => FormattableString.Invariant($"{Option(kind, index)} {price(index)}")));
    }

    private string FoodPrompt() =>
        FormattableString.Invariant($"{shops.FoodPrice} coins per 10. Lots: {_quantity}");

    private string? FoodQuantity(char key)
        => ReadQuantity(key, FoodPrompt, FinishFood);

    internal string? OfferPence(Func<int, string> pay, string label = "How much? ")
    {
        _quantity = "";
        string PromptText() => $"{label}{_quantity}";
        return Ask(PromptText(), key => ReadQuantity(key, PromptText, pay));
    }

    // 204d: the key picks 1bc0 (pence), 1d71 (weapons) or 1edf (armour); anything else prints DS:0220.
    internal string? Drop(Func<int, string> payPence) => Ask(
        "Drop Pence,Weapon,Armour:",
        key => Upper(key) switch
        {
            'P' => OfferPence(amount => amount == 0 ? "none" : payPence(amount), "pence: "),
            'W' => DropItem(OutItemKind.Weapon),
            'A' => DropItem(OutItemKind.Armour),
            _ => "nothing"
        });

    // 1d71 and 1edf list owned items 1.. with the letter 'a' + index. 1d35 closes the window when the key is read.
    private string? DropItem(OutItemKind kind)
    {
        var owned = Enumerable.Range(1, OutInventory.Count(kind) - 1)
            .Where(index => record.Inventory.Owned(kind, index) != 0)
            .ToArray();
        string label = kind == OutItemKind.Weapon ? "weapon: " : "armour: ";
        if (owned.Length == 0)
        {
            return "none";
        }

        return Ask(
            label,
            key =>
            {
                // a30c lowercases, then the index is the letter minus 'a'.
                int index = char.ToLowerInvariant(key) - 'a';
                if (!owned.Contains(index))
                {
                    return "none";
                }

                record.Inventory.ChangeOwned(kind, index, -1);
                if (record.Inventory.Readied(kind) == index && record.Inventory.Owned(kind, index) == 0)
                {
                    record.Inventory.SetReadied(kind, 0);
                }

                return names.Get(kind, index);
            },
            owned.Select(index => $"{(char)('a' + index)}) {names.Get(kind, index)}"));
    }

    private string? ReadQuantity(
        char key,
        Func<string> prompt,
        Func<int, string?> finish)
    {
        if (key is '\b' or '\u0001')
        {
            if (_quantity.Length > 0)
            {
                _quantity = _quantity[..^1];
            }
        }
        else if (key is >= '0' and <= '9')
        {
            if (key != '0' || _quantity.Length != 0)
            {
                _quantity += key;
            }
        }
        else
        {
            return finish(Quantity());
        }

        Prompt = prompt();
        return _quantity.Length == QuantityDigits ? finish(Quantity()) : null;
    }

    private int Quantity() => _quantity.Length == 0 ? 0 : int.Parse(_quantity, CultureInfo.InvariantCulture);

    private string? FinishFood(int lots)
    {
        string message = Priced(shops.BuyFood(lots));
        return lots == 0 ? message : Acknowledge(message);
    }

    // 2141 polls directly without a BIOS tick wait. The host requires a key instead of timing the busy poll loop.
    internal string? Acknowledge(string message, Action? complete = null) => Ask(
        $"{message} [key]",
        _ =>
        {
            complete?.Invoke();
            return message;
        });

    // ab39 accepts only Space or Enter; a81d reads until it gets a key.
    internal string? AcknowledgeKing(string message) =>
        Ask("Space or Enter to continue.", key => key is ' ' or '\r' ? message : null, Wrap(message));

    internal string? AcknowledgeCampaign(string message, Action? complete = null, IEnumerable<string>? header = null) => Ask(
        "Press a key to continue.",
        key =>
        {
            if (key == '\0')
            {
                return null;
            }

            complete?.Invoke();
            return message;
        },
        (header ?? []).Concat(Wrap(message)));

    private static IEnumerable<string> Wrap(string message)
    {
        const int width = 35;
        while (message.Length > width)
        {
            int split = message.LastIndexOf(' ', width);
            split = split > 0 ? split : width;
            yield return message[..split];
            message = message[split..].TrimStart();
        }

        yield return message;
    }

    internal string? OfferKing(Func<char, string?> offer) =>
        Ask("Dost thou offer pence or service?", key => offer(Upper(key)));

    // 622c shows its text, polls once (2141) and ends on the command-line word; the port waits for a key.
    internal string? TavernScreen(string word, IEnumerable<string> lines, Func<string?> next) =>
        Ask($"{word} [key]", _ => next(), lines);

    // 5ea4 (every shop except the tavern) plays sound 1 with its "canst not afford it" box.
    internal string Priced(string message)
    {
        if (message == OutShops.NoMoney)
        {
            play(RefusalSound);
        }

        return message;
    }

    private string Option(OutItemKind kind, int index) =>
        $"{(char)('A' + index - (kind == OutItemKind.Vehicle ? 1 : 0))}) {names.Get(kind, index)}";

    // bc20 leaves the first six characters of DS:26a3 ("Ready ") on the line; bb99, bbc6 and bbf3 add their label at
    // column 7 and ba63 ends the line with the name; an unknown key prints DS:26be.
    private string ReadyLine(int label) =>
        executable.TextAt(OutText.ReadyPrompt)[..Math.Min(6, executable.TextAt(OutText.ReadyPrompt).Length)] + executable.TextAt(label);

    private static int ReadyLabel(OutItemKind kind) => kind switch
    {
        OutItemKind.Weapon => OutText.ReadyWeapon,
        OutItemKind.Armour => OutText.ReadyArmour,
        _ => OutText.ReadySpell
    };

    private static char Upper(char key) => char.ToUpperInvariant(key);
}
