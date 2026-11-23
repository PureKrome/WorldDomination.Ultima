using WorldDomination.Ultima.One.Domain.Out.Interiors;

namespace WorldDomination.Ultima.One.Domain.Out;

public sealed partial class OutSession
{
    private const byte CastleAttributeTile = (byte)'3', CastleWeaponTile = (byte)'4', CastleFoodTile = (byte)'5';
    private const int MaximumDroppedAttribute = 99, MaximumDroppedWeapons = 255, SpellSound = 5;

    // 204d D)rop: towns and castles only, otherwise DS:0423 ("Drop?") and sound 1.
    private string? Drop() => _interior is { } visit
        ? _dialogue.Drop(pence => DropPence(visit, pence))
        : Refuse(Text(OutText.DropQuery));

    // 1bc0 after the amount is read (zero is handled by the dialogue).
    private string DropPence(InteriorVisit visit, int pence)
    {
        if (pence > _record.Coins)
        {
            Play(CommandSound);
            return Text(OutText.NotThatMuch); // DS:03e4.
        }

        _record.TransactCoins(-pence);
        return visit.Zone == OutZone.Castle ? DropAtCastle(visit.CounterTile, pence) : DropInTown(visit.CounterTile, pence);
    }

    // 1ae4: DS:03cf and sound 5 on a '3', '4' or '5' tile, otherwise DS:03cb. The draws follow the sound.
    private string DropAtCastle(byte tile, int pence)
    {
        if (tile is not (CastleAttributeTile or CastleWeaponTile or CastleFoodTile))
        {
            return Text(OutText.DropOk);
        }

        Play(SpellSound);
        switch (tile)
        {
            case CastleFoodTile:
                _record.AddPurchasedFood(pence * 3);
                break;
            case CastleWeaponTile when pence > 9:
            {
                int weapon = _survival.Random.Next(1, 15);
                if (_record.Inventory.Owned(OutItemKind.Weapon, weapon) < MaximumDroppedWeapons)
                {
                    _record.Inventory.ChangeOwned(OutItemKind.Weapon, weapon, 1);
                }

                break;
            }
            case CastleAttributeTile:
            {
                int selector = _survival.Random.Next(1, 6);
                _record.AddAttribute(selector, pence / 10);
                if (_record.Attribute(selector) > MaximumDroppedAttribute)
                {
                    _record.AddAttribute(selector, MaximumDroppedAttribute - _record.Attribute(selector));
                }

                break;
            }
        }

        return Text(OutText.DropShazam);
    }

    // 1bc0: only tile '3' pays out. Hit points first, then one 1..255 draw (below 17) for a random spell.
    private string DropInTown(byte tile, int pence)
    {
        if (tile != CastleAttributeTile)
        {
            return Text(OutText.DropOk);
        }

        _record.AddHitPoints(pence * 3 / 2);
        string message = Text(OutText.DropShazam);
        if (_survival.Random.Next(1, 255) < 17)
        {
            int spell = _survival.Random.Next(1, 7);
            if (spell == 3)
            {
                spell = 4;
            }

            // The word written is DS:3afa + 2 * spell, one entry past the 0x80 spell table's index.
            _record.Inventory.ChangeOwned(OutItemKind.Spell, spell + 1, 1);
            message = Text(OutText.Alakazot);
        }

        Play(SpellSound);
        return message;
    }
}
