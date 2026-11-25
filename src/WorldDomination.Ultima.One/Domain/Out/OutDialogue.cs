using System.Globalization;
using WorldDomination.Ultima.One.Domain.Out.Interiors;

namespace WorldDomination.Ultima.One.Domain.Out;

/// <summary>
/// The OUT screens that wait for a reply: Ready, Z)tats, the shops, the tavern, D)rop and the king. Every game text
/// is ported verbatim from OUT.EXE (decision U1-16); the prompts the host adds are marked as such.
/// </summary>
internal sealed class OutDialogue(
    OutRecord record,
    OutShops shops,
    List<string> messages,
    Action<int> play)
{
    private const int PageSize = 26, QuantityDigits = 4, RefusalSound = 1, FoodColumn = 15, SellColumn = 16;
    private const string ListDash = "- "; // DS:1183.
    private Func<char, string?>? _reply;
    private int _polls, _timeout;
    private string _quantity = "";

    // 7377 builds the command line "Transact-Buy: " or "Transact-Sell: "; the answers are printed at a column of it.
    private string _line = "";
    private int _column = FoodColumn;
    private InteriorVisit? _visit;

    // 2f3b, 2ff6, 30c0, 31b1 and 3240 redraw the frame with the shop name once the B or S key is read; it stays up
    // for every later screen of that transaction.
    private IReadOnlyList<string> _banner = [];

    // The shop entry banner (2f3b, 2ff6, 30c0, 31b1, 3240, 32f8) is drawn inside the framed box (21c2), so every reply
    // screen that carries it is framed too.
    private bool _shopBanner;

    internal bool Active => _reply is not null;
    internal string Prompt { get; private set; } = "";
    internal IReadOnlyList<string> Lines { get; private set; } = [];
    internal string Message { get; private set; } = "";

    /// <summary>Whether the command line has already ended above the prompt (the king and landmark screens), not continued by it.</summary>
    internal bool PromptIsOwnLine { get; private set; }

    /// <summary>Placed text for the Z)tats and Ready screens, which replace the whole view; empty for other prompts.</summary>
    internal IReadOnlyList<OutTextCell> Cells { get; private set; } = [];

    /// <summary>Whether the box clears only its DOS window (5e4f) and leaves the view behind visible: the shop boxes 5e6c, 5e88 and 5ea4.</summary>
    internal bool ClearsWindow { get; private set; }

    /// <summary>Whether the box is a framed king or landmark screen: 21c2 clears x 31 to 287, y 23 to 127 and draws a frame at x 34 to 284, y 26 to 124 over the view.</summary>
    internal bool FramesBox { get; private set; }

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
        _shopBanner = false;
        Lines = [];
        Cells = [];
        ClearsWindow = false;
        FramesBox = false;
        _visit = null;
        Message = message;
        return true;
    }

    internal bool Poll() => _timeout != 0 && ++_polls == _timeout && Reply('\0');

    private string? Ask(
        string prompt,
        Func<char, string?> reply,
        IEnumerable<string>? lines = null,
        int timeout = 0,
        IEnumerable<OutTextCell>? cells = null,
        bool ownLine = false,
        bool framed = false)
    {
        PromptIsOwnLine = ownLine;
        FramesBox = framed || _shopBanner;
        Prompt = prompt;
        Cells = Array.AsReadOnly((cells ?? []).ToArray());
        Lines = Array.AsReadOnly(_banner.Concat(lines ?? []).ToArray());
        _reply = reply;
        _timeout = timeout;
        _polls = 0;
        return null;
    }

    // 9fd6 puts the cursor at a one-based column of the line; the text replaces what was there.
    private static string At(string line, int column, string text) => line.PadRight(column - 1)[..(column - 1)] + text;

    internal void Ready()
    {
        _ = Ask(
            OutText.ReadyPrompt,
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

                return ReadyLine(ReadyLabel(kind)) + OutItemNames.Get(kind, record.Inventory.Readied(kind));
            },
            cells: OutStatsPage.ReadyMenu(
                [.. options.Select(index => (index, OutItemNames.Get(kind, index)))]));
    }

    // cmd_ztats: the command line reads Ztats, the page is drawn at once and Space or Enter turns the page (be9d)
    // or ends the command.
    internal void Stats()
    {
        var header = OutStatsPage.Header(record);
        var entries = OutStatsPage.Entries(record);
        _ = StatsPage(header, entries, 0);
    }

    private string? StatsPage(IReadOnlyList<OutTextCell> header, IReadOnlyList<OutStatsPage.Entry> entries, int page) => Ask(
        OutText.ContinuePrompt, // be9d and the end of bfe6 call ab39 under the finished Ztats line.
        key => key is not (' ' or '\r') ? null : (page + 1) * PageSize < entries.Count
            ? StatsPage(header, entries, page + 1) : OutStatsPage.Title,
        cells: OutStatsPage.Page(header, entries, page),
        ownLine: true);

    // 7377: "Transact" and DS:12a5 stay on the command line; B keeps "Transact-Buy" and adds DS:0237, S keeps
    // "Transact-" and adds DS:12d8, any other key puts DS:12b2 after "Transact".
    internal void Transact(
        InteriorVisit visit,
        uint turns,
        Func<int, OutTransportSale> buyTransport,
        Func<bool, string?> tavern)
    {
        string word = OutText.TransactWord;
        string prompt = word + OutText.BuySellPrompt;
        _ = Ask(
            prompt,
            key => Upper(key) switch
            {
                'B' => Shop(visit, turns, false, buyTransport, tavern, At(prompt, 13, OutText.ColonSpace)),
                'S' => Shop(visit, turns, true, buyTransport, tavern, At(prompt, 10, OutText.SellPrompt)),
                _ => At(word, 9, OutText.NothingPadded)
            });
    }

    private string? Shop(
        InteriorVisit visit,
        uint turns,
        bool selling,
        Func<int, OutTransportSale> buyTransport,
        Func<bool, string?> tavern,
        string line)
    {
        _line = line;
        _column = selling ? SellColumn : FoodColumn;
        _visit = visit;
        if (visit.CounterTile == OutTavern.Counter)
        {
            return tavern(selling);
        }

        _banner = OutBanners.ShopLines(visit.CounterTile, visit.LayoutIndex);
        _shopBanner = true;
        int row = OutBanners.ListRow(visit.CounterTile, visit.LayoutIndex);
        if (visit.CounterTile is 0x38 or 0x39)
        {
            return selling
                ? Pause(Screen((9, row + 2, OutText.NoUsedFood)), At(_line, FoodColumn, OutText.NoneLower), printed: false)
                : Food(row);
        }

        if (OutShops.EquipmentAt(visit.CounterTile) is { } kind)
        {
            var stock = shops.EquipmentStock(kind, visit, turns, selling).ToArray();
            return Offer(
                kind,
                stock,
                index => shops.EquipmentPrice(kind, index, selling),
                index => shops.TradeEquipment(kind, index, selling),
                selling,
                row);
        }

        return Transport(visit, turns, buyTransport, selling, row);
    }

    // 70cf: the closed message, the used-stuff refusal or the vehicle list; the vehicle bought is named at the cursor.
    private string? Transport(
        InteriorVisit visit,
        uint turns,
        Func<int, OutTransportSale> buy,
        bool selling,
        int row)
    {
        if (selling)
        {
            return Pause(
                Screen((9, row + 2, OutText.NoUsedStuff1), (0xf, row + 3, OutText.NoUsedStuff2)),
                At(_line, SellColumn, OutText.NoneLower),
                printed: false);
        }

        if (shops.TransportClosed(visit))
        {
            return Pause(Screen((0xb, row + 2, OutText.ClosedForDay)), _line, printed: false);
        }

        var stock = shops.TransportStock(visit, turns).ToArray();
        return Ask(
            _line,
            key =>
            {
                int index = Upper(key) - 'A' + 1;
                if (!(stock.Contains(index) || index == (int)OutVehicle.Shuttle && shops.AcceptsShuttleChoice(visit, turns)))
                {
                    return At(_line, _column, OutText.NoneLower);
                }

                var sale = buy(index);
                return sale.Result switch
                {
                    OutPurchase.NoMoney => NoMoney(),
                    OutPurchase.Bought => Pause(
                        Screen((0x12, 9, OutText.SoldBang)),
                        At(_line, _column, OutItemNames.Get(OutItemKind.Vehicle, index)),
                        sale.Complete,
                        windowed: true),
                    _ => Acknowledge(sale.Problem ?? "")
                };
            },
            stock.Select(index => ListLine(
                0xc,
                (char)('a' + index - 1),
                OutItemNames.Get(OutItemKind.Vehicle, index),
                0x17,
                shops.TransportPrice(index),
                4)));
    }

    // 6a77, 665d and 6c53 (buying) and 63f2, 6823 and 6c53 (selling): the list, the pick and its window.
    private string? Offer(
        OutItemKind kind,
        int[] stock,
        Func<int, int> price,
        Func<int, bool> trade,
        bool selling,
        int row)
    {
        if (stock.Length == 0)
        {
            string text = kind switch
            {
                OutItemKind.Weapon => OutText.NoWeaponry,
                OutItemKind.Armour => OutText.NoArmour,
                _ => OutText.NoSpells
            };
            return Pause(
                Screen((5, kind == OutItemKind.Spell ? row + 2 : row + 1, text)),
                At(_line, SellColumn, OutText.NoneLower),
                printed: false);
        }

        return Ask(
            _line,
            key =>
            {
                // a30c lowercases, then the index is the letter minus 'a'.
                int index = char.ToLowerInvariant(key) - 'a';
                if (!stock.Contains(index))
                {
                    return At(_line, _column, OutText.NoneLower);
                }

                if (!trade(index))
                {
                    return NoMoney();
                }

                return Pause(
                    Screen((0x12, 9, selling ? OutText.DoneBang : OutText.SoldBang)),
                    At(_line, _column, OutItemNames.Get(kind, index)),
                    windowed: true);
            },
            // 6c53 omits Steal from display but applies the same parity check to its letter.
            stock.Where(index => kind != OutItemKind.Spell || index != 4)
                .Select(index => ListLine(9, (char)('a' + index), OutItemNames.Get(kind, index), 0x1a, price(index), 3)));
    }

    // 5ea4: "nothing" at the cursor, then the window with DS:0db2 and sound 1.
    private string? NoMoney()
    {
        play(RefusalSound);
        return Pause(Screen((8, 9, OutText.NotAfford)), At(_line, _column, OutText.NoneLower), windowed: true);
    }

    // The letter, DS:0417, the name at one column, DS:1183 and the price at another (a966, space padded).
    private string ListLine(int column, char letter, string name, int priceColumn, int price, int width)
    {
        string left = new string(' ', column) + letter + OutText.ListParen + name;
        return left.PadRight(priceColumn) + ListDash + price.ToString(CultureInfo.InvariantCulture).PadLeft(width);
    }

    // 6de3: the three lines of the food offer and the lots read at the cursor.
    private string? Food(int row)
    {
        _quantity = "";
        string price = shops.FoodPrice.ToString(CultureInfo.InvariantCulture);
        _shopBanner = true;
        _banner = OutBanners.Compose(
            [.. OutBanners.Resolve(OutBanners.Shop(_visit!.CounterTile, _visit.LayoutIndex)),
                (5, row + 2, OutText.PacksCost + price + OutText.Pence),
                (8, row + 3, OutText.EachHowMany),
                (0xb, row + 4, OutText.WishPurchase)]);
        return Ask(At(_line, FoodColumn, _quantity), key => ReadQuantity(key, () => At(_line, FoodColumn, _quantity), FinishFood));
    }

    private string? FinishFood(int lots)
    {
        string nothing = At(_line, FoodColumn, OutText.NoneLower);
        return shops.BuyFood(lots) switch
        {
            OutPurchase.Nothing => nothing,
            OutPurchase.NoMoney => NoMoney(),
            _ => Pause(
                Screen((0x12, 9, OutText.SoldBang)),
                At(_line, FoodColumn, _quantity) + OutText.PacksFood,
                windowed: true)
        };
    }

    // The shop banner with placed strings under it, as the cleared 5e4f window leaves it.
    private List<string> Screen(params (int Column, int Row, string Text)[] items) => OutBanners.Compose(
        [.. OutBanners.Resolve(OutBanners.Shop(_visit!.CounterTile, _visit.LayoutIndex)),
            .. items]);

    // 2141 waits for a key; the host requires one instead of timing the busy poll loop. The answer is already on the
    // command line when it was printed before the window (a purchase, "nothing" before the cannot-afford box).
    private string? Pause(IEnumerable<string> screen, string line, Action? complete = null, bool printed = true, bool windowed = false)
    {
        _banner = [];
        _shopBanner = false;
        string? reply = Ask(
            printed ? line : _line,
            _ =>
            {
                complete?.Invoke();
                return line;
            },
            screen,
            framed: windowed); // The purchase boxes keep the entry frame (5e4f inside 21c2).
        ClearsWindow = windowed;
        return reply;
    }

    // D)rop (204d): DS:0429 stays on the line while the key is read; then DS:03d7, DS:040e or DS:041a follows "Drop "
    // at the cleared column, and anything else prints DS:0220.
    internal string? Drop(Func<int, string?> payPence)
    {
        string prompt = OutText.DropPrompt;
        string prefix = prompt[..Math.Min(5, prompt.Length)];
        return Ask(
            prompt,
            key => Upper(key) switch
            {
                'P' => OfferPence(
                    prefix + OutText.PencePrompt,
                    (amount, line) => amount == 0 ? line + OutText.NoneWord : PayDrop(line, payPence(amount))),
                'W' => DropItem(OutItemKind.Weapon, prefix + OutText.WeaponPrompt),
                'A' => DropItem(OutItemKind.Armour, prefix + OutText.ArmourPrompt),
                _ => prefix + OutText.NoneLower
            });
    }

    private string PayDrop(string line, string? result)
    {
        if (!string.IsNullOrEmpty(result))
        {
            messages.Add(result);
        }

        return line;
    }

    // 1d71 and 1edf list owned items 1.. with the letter 'a' + index. 1d35 closes the window when the key is read.
    private string? DropItem(OutItemKind kind, string label)
    {
        var owned = Enumerable.Range(1, OutInventory.Count(kind) - 1)
            .Where(index => record.Inventory.Owned(kind, index) != 0)
            .ToArray();
        if (owned.Length == 0)
        {
            return label + OutText.NoneWord;
        }

        return Ask(
            label,
            key =>
            {
                // a30c lowercases, then the index is the letter minus 'a'.
                int index = char.ToLowerInvariant(key) - 'a';
                if (!owned.Contains(index))
                {
                    return label + OutText.NoneWord;
                }

                record.Inventory.ChangeOwned(kind, index, -1);
                if (record.Inventory.Readied(kind) == index && record.Inventory.Owned(kind, index) == 0)
                {
                    record.Inventory.SetReadied(kind, 0);
                }

                return label + OutItemNames.Get(kind, index);
            },
            owned.Select(index => $"{(char)('a' + index)}{OutText.ListParen}{OutItemNames.Get(kind, index)}"));
    }

    /// <summary>b0b5: reads up to four digits after <paramref name="label"/>; <paramref name="finish"/> gets the amount and the line.</summary>
    internal string? OfferPence(string label, Func<int, string, string> finish, bool ownLine = false)
    {
        _quantity = "";
        string PromptText() => label + _quantity;
        return Ask(PromptText(), key => ReadQuantity(key, PromptText, amount => finish(amount, PromptText())), ownLine: ownLine);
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

    /// <summary>A host-only notice for a case the port does not run (for example SPACE placement); DOS has no text for it.</summary>
    internal string? Acknowledge(string message) => Ask(
        $"{message} [key]",
        _ => message);

    /// <summary>
    /// ab39 (the king's screens) prints DS:19d2 at column 1, row 24 and accepts only Space or Enter; the texts are placed at their columns and rows (21e7).
    /// The command line stays on <paramref name="line"/>.
    /// </summary>
    internal string? KingScreen(IEnumerable<OutTextCell> cells, string line, Action? complete = null) => Ask(
        OutText.ContinuePrompt,
        key =>
        {
            if (key is not (' ' or '\r'))
            {
                return null;
            }

            complete?.Invoke();
            return line;
        },
        cells: cells,
        ownLine: true,
        framed: true);

    /// <summary>
    /// 2141 after a screen of placed text (the princess, the time machine without its gems): any key ends it.
    /// </summary>
    internal string? Wait(IEnumerable<OutTextCell> cells, string line, Action? complete = null) => Ask(
        "",
        key =>
        {
            if (key == '\0')
            {
                return null;
            }

            complete?.Invoke();
            return line;
        },
        cells: cells,
        ownLine: true,
        framed: true);

    /// <summary>
    /// 50c6: the inscription fills the view and the gain text is printed at the cursor of the message area before
    /// 2141 waits for a key.
    /// </summary>
    internal string? Landmark(string text, IEnumerable<string> inscription, Action? complete = null) => Ask(
        text,
        key =>
        {
            if (key == '\0')
            {
                return null;
            }

            complete?.Invoke();
            return "";
        },
        inscription,
        ownLine: true,
        framed: true);

    internal string? OfferKing(Func<char, string?> offer) =>
        Ask(OutText.OfferSecond, key => offer(Upper(key)), ownLine: true);

    // 622c shows its text, polls once (2141) and ends on the word printed at the cursor; the port waits for a key.
    internal string? TavernScreen(string word, IEnumerable<string> lines, Func<string?> next) =>
        Ask(At(_line, _column, word), _ => next() is { } result ? At(_line, _column, result) : null, lines, framed: true);

    // bc20 leaves the first six characters of DS:26a3 ("Ready ") on the line; bb99, bbc6 and bbf3 add their label at
    // column 7 and ba63 ends the line with the name; an unknown key prints DS:26be.
    private static string ReadyLine(string label) => OutText.ReadyPrompt[..6] + label;

    private static string ReadyLabel(OutItemKind kind) => kind switch
    {
        OutItemKind.Weapon => OutText.ReadyWeapon,
        OutItemKind.Armour => OutText.ReadyArmour,
        _ => OutText.ReadySpell
    };

    private static char Upper(char key) => char.ToUpperInvariant(key);
}
