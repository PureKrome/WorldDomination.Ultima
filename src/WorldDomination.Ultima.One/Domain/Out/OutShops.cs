using WorldDomination.Ultima.One.Domain.Out.Interiors;

namespace WorldDomination.Ultima.One.Domain.Out;

/// <summary>What a purchase did; the texts come from the dialogue.</summary>
internal enum OutPurchase { Bought, NoMoney, Nothing }

/// <summary>A vehicle sale: the result, the host notice when the port cannot place it, and the delivery once the window closes.</summary>
internal readonly record struct OutTransportSale(OutPurchase Result, string? Problem = null, Action? Complete = null);

internal sealed class OutShops(OutRecord record)
{
    internal const byte FirstCounter = 0x36, LastCounter = 0x3e;
    internal const int FoodPerLot = 10;
    private const int AdvancedStockTurn = 3000;
    private const int TransportLimit = 15;
    private int _transportCount = record.Objects.Count(item => item.Tile < 18);
    private bool AtTransportLimit => _transportCount == TransportLimit;
    private bool OwnsShuttle => record.Inventory.Owned(OutItemKind.Vehicle, (int)OutVehicle.Shuttle) != 0;

    internal int FoodPrice => 5 - record.Intelligence / 20;

    internal OutPurchase BuyFood(int lots)
    {
        int price = unchecked((short)(FoodPrice * lots));
        if (lots == 0)
        {
            return OutPurchase.Nothing;
        }

        if (price < 0 || price > record.Coins)
        {
            return OutPurchase.NoMoney;
        }

        record.TransactCoins(-price);
        record.AddPurchasedFood(lots * FoodPerLot);
        return OutPurchase.Bought;
    }

    internal static OutItemKind? EquipmentAt(byte counter) => counter switch
    {
        0x36 or 0x37 => OutItemKind.Armour,
        0x3a or 0x3b => OutItemKind.Weapon,
        0x3c => OutItemKind.Spell,
        _ => null
    };

    internal IEnumerable<int> EquipmentStock(OutItemKind kind, InteriorVisit visit, uint turns, bool selling)
    {
        if (selling)
        {
            return kind == OutItemKind.Spell ? [] : Enumerable.Range(1, OutInventory.Count(kind) - 1)
                .Where(index => record.Inventory.Owned(kind, index) != 0);
        }

        int parity = visit.LayoutIndex & 1;
        return kind switch
        {
            OutItemKind.Armour => Enumerable.Range(1, turns > AdvancedStockTurn ? 5 : 3),
            OutItemKind.Weapon => WeaponStock(parity, turns),
            OutItemKind.Spell => Enumerable.Range(1, record.Class == 2 ? 10 : 6)
                .Where(index => (index & 1) != parity),
            _ => []
        };
    }

    private static IEnumerable<int> WeaponStock(int parity, uint turns)
    {
        int first = 2 - parity;
        int tier = turns > AdvancedStockTurn ? 3 : (int)(turns / 1500);
        return Enumerable.Range(0, tier + 2).Select(entry => first + entry * 2);
    }

    internal int EquipmentPrice(OutItemKind kind, int index, bool selling) => kind switch
    {
        OutItemKind.Armour when selling => (record.Charisma / 4) * index,
        OutItemKind.Armour => unchecked((short)(((200 - record.Intelligence) / 4) * index)),
        OutItemKind.Weapon when selling => WeaponPrice(record.Charisma + 40, index, 1),
        OutItemKind.Weapon => WeaponPrice(255 - record.Intelligence, index, 5),
        _ => unchecked((short)(((200 - record.Wisdom) / 32) * index))
    };

    // 63b3/63d4 sign-extend AX before IDIV, discarding the high half of the product.
    private static int WeaponPrice(int factor, int index, int markup) =>
        unchecked((short)(factor * index * index)) / 256 + markup;

    internal bool TradeEquipment(OutItemKind kind, int index, bool selling)
    {
        int price = EquipmentPrice(
            kind,
            index,
            selling);
        if (selling)
        {
            record.TransactCoins(price);
            record.Inventory.ChangeOwned(kind, index, -1);
            if (record.Inventory.Readied(kind) == index)
            {
                record.Inventory.SetReadied(kind, 0);
            }
        }
        else if (record.Coins < price)
        {
            return false;
        }
        else
        {
            record.TransactCoins(-price);
            if (record.Inventory.Owned(kind, index) < byte.MaxValue)
            {
                record.Inventory.ChangeOwned(kind, index, 1);
            }
        }

        return true;
    }

    internal bool TransportClosed(InteriorVisit visit) =>
        !visit.TransportTerrain.Any(count => count != 0) ||
        AtTransportLimit && (OwnsShuttle || visit.TransportTerrain[OutMap.Grass] == 0);

    // 7292 sets the F selection flag even when 7280 skips the displayed offer.
    internal bool AcceptsShuttleChoice(InteriorVisit visit, uint turns) =>
        !TransportClosed(visit) && AdvancedTransportStock(visit, turns);

    private static bool AdvancedTransportStock(InteriorVisit visit, uint turns) =>
        unchecked((int)turns) > AdvancedStockTurn && visit.TransportTerrain[OutMap.Grass] != 0;

    internal IEnumerable<int> TransportStock(InteriorVisit visit, uint turns)
    {
        if (TransportClosed(visit))
        {
            yield break;
        }

        var counts = visit.TransportTerrain;
        if (!AtTransportLimit && (counts[OutMap.Grass] != 0 || counts[OutMap.Woods] != 0))
        {
            yield return (int)OutVehicle.Horse;
            yield return (int)OutVehicle.Cart;
        }

        if (!AtTransportLimit && counts[OutMap.Water] != 0)
        {
            yield return (int)OutVehicle.Raft;
            yield return (int)OutVehicle.Frigate;
        }

        if (!AdvancedTransportStock(visit, turns))
        {
            yield break;
        }

        if (!AtTransportLimit)
        {
            yield return (int)OutVehicle.Aircar;
        }

        if (!OwnsShuttle)
        {
            yield return (int)OutVehicle.Shuttle;
        }
    }

    internal int TransportPrice(int index) => unchecked((short)(((200 - record.Intelligence) / 5) * index * index));

    internal static byte TransportTerrain(InteriorVisit visit, int index) => (OutVehicle)index switch
    {
        OutVehicle.Horse or OutVehicle.Cart => visit.TransportTerrain[OutMap.Woods] != 0 ? OutMap.Woods : OutMap.Grass,
        OutVehicle.Raft or OutVehicle.Frigate => OutMap.Water,
        _ => OutMap.Grass
    };

    internal void ChargeForTransport(int index)
    {
        record.TransactCoins(-TransportPrice(index));
        _transportCount++;
    }

    internal void DeliverTransport(
        InteriorVisit visit,
        int index,
        (int X, int Y) point,
        byte terrain)
    {
        if (index == (int)OutVehicle.Shuttle)
        {
            record.InitializeShuttle();
        }

        record.Inventory.ChangeOwned(OutItemKind.Vehicle, index, 1);
        visit.TransportTerrain[terrain]--;
        int tile = index + 10 + (index > (int)OutVehicle.Frigate ? 1 : 0);
        record.AddObject(new((byte)tile, point, 0), terrain);
    }
}
