using System.Buffers.Binary;
using System.Text;
using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Saves;

namespace WorldDomination.Ultima.One.Domain.Out;

internal sealed class OutRecord
{
    // docs/ultima1/formats.md; OUT 1000:03e9, 8dae. Vitals use signed comparisons.
    private const int HitPointsOffset = 0x16, CoinsOffset = 0x24, ExperienceOffset = 0x26, FoodOffset = 0x28;
    private const int StrengthOffset = 0x18, AgilityOffset = 0x1a, StaminaOffset = 0x1c;
    private const int IntelligenceOffset = 0x22, WisdomOffset = 0x20, CharismaOffset = 0x1e, ClassOffset = 0x12;
    private const int NameLength = 16, RaceOffset = 0x10, SexOffset = 0x14, StatusMaximum = 9999;
    private const byte FootTile = 10;
    private const int SoundOffset = 0x38;
    private const int SeedOffset = 0x32, XOffset = 0x34, YOffset = 0x36;
    private const int QuestBase = 0x3a, LastLandmarkOffset = 0xa8;
    private const int LastObjectIndexOffset = 0xaa, TurnsOffset = 0xac;
    private const int ShuttleFuelOffset = 0xb0, ShuttleShieldsOffset = 0xb2, NewShuttleReserve = 1000;
    internal const int ObjectCapacity = 40;
    private const int ObjectTable = 0xb4, ObjectStride = 16, ObjectTerrain = 2, ObjectX = 4, ObjectY = 6, ObjectHits = 8;
    private readonly byte[] _bytes;
    private readonly List<OutObject> _objects;

    internal int HitPoints => Word(_bytes, HitPointsOffset);
    internal int Coins => Word(_bytes, CoinsOffset);
    internal int Experience => Word(_bytes, ExperienceOffset);
    internal int Food => Word(_bytes, FoodOffset);
    internal OutInventory Inventory { get; }
    internal bool SoundEnabled => Word(_bytes, SoundOffset) != 0;
    internal OutVehicle Vehicle => (OutVehicle)Inventory.Readied(OutItemKind.Vehicle);
    internal int Strength => Word(_bytes, StrengthOffset);
    internal int Agility => Word(_bytes, AgilityOffset);
    internal int Stamina => Word(_bytes, StaminaOffset);
    internal int Intelligence => Word(_bytes, IntelligenceOffset);
    internal int Charisma => Word(_bytes, CharismaOffset);
    internal int Wisdom => Word(_bytes, WisdomOffset);
    internal string Name
    {
        get
        {
            var bytes = _bytes.AsSpan(0, NameLength);
            int end = bytes.IndexOf((byte)0);
            return Encoding.ASCII.GetString(end < 0 ? bytes : bytes[..end]);
        }
    }

    internal int Race => Word(_bytes, RaceOffset);
    internal int Class => Word(_bytes, ClassOffset);
    internal bool IsFemale => Word(_bytes, SexOffset) != 0;
    internal int VesselsDestroyed => Word(_bytes, 0xa6);
    internal int LastLandmark
    {
        get => Word(_bytes, LastLandmarkOffset);
        set => WriteWord(_bytes, LastLandmarkOffset, value);
    }
    internal int Weapon => Inventory.Readied(OutItemKind.Weapon);
    internal int Armour => Inventory.Readied(OutItemKind.Armour);
    internal ushort Seed { get; }
    internal (int X, int Y) Position { get; private set; }
    internal uint Turns { get; }
    internal IReadOnlyList<OutObject> Objects => _objects;

    internal OutRecord(PlayerRecord record, string file)
    {
        var bytes = record.Bytes;
        var slot = SaveSlot.Read(bytes);
        if (slot.Problem is { } problem)
        {
            throw new InvalidDataException($"{file}: {problem}.");
        }

        _bytes = bytes.ToArray();
        Inventory = new(_bytes);
        Seed = BinaryPrimitives.ReadUInt16LittleEndian(bytes[SeedOffset..]);
        if (Vehicle is < OutVehicle.Foot or > OutVehicle.TimeMachine)
        {
            throw new InvalidDataException($"{file}: invalid vehicle ID {(int)Vehicle}.");
        }

        Position = (Word(bytes, XOffset), Word(bytes, YOffset));
        if (!OutMap.Contains(Position))
        {
            throw new InvalidDataException($"{file}: player position is outside the overworld.");
        }

        Turns = BinaryPrimitives.ReadUInt32LittleEndian(bytes[TurnsOffset..]);

        // b502/b545: count is the last occupied index; object zero is always included.
        int lastIndex = Word(bytes, LastObjectIndexOffset);
        if ((uint)lastIndex >= ObjectCapacity)
        {
            throw new InvalidDataException($"{file}: invalid object count {lastIndex}.");
        }

        _objects = new(lastIndex + 1);
        for (int i = 0; i <= lastIndex; i++)
        {
            int offset = ObjectOffset(i);
            int tile = Word(bytes, offset);
            var point = ((int)Word(bytes, offset + ObjectX), (int)Word(bytes, offset + ObjectY));
            if ((uint)tile >= OutTileSet.Count || !OutMap.Contains(point))
            {
                throw new InvalidDataException($"{file}: invalid tile or position for object {i}.");
            }

            _objects.Add(new((byte)tile, point, Word(bytes, offset + ObjectHits)));
        }
    }

    /// <summary>Applies a character edit (U1-18) to the record in place; the object views read these same bytes, so they see it at once.</summary>
    internal CharacterEditResult Edit(CharacterEdit edit) => CharacterEditor.Apply(_bytes, edit);

    internal int Read(CharacterField field) => CharacterEditor.Read(_bytes, field);

    /// <summary>OUT 58bd: flips the sound word between 0 and 1 and returns the new state.</summary>
    internal bool ToggleSound()
    {
        bool enabled = !SoundEnabled;
        WriteWord(_bytes, SoundOffset, enabled ? 1 : 0);
        return enabled;
    }

    internal void ClampStatus()
    {
        SetVitals(HitPoints, Food);
        WriteWord(_bytes, ExperienceOffset, Math.Min(Experience, StatusMaximum));
        WriteWord(_bytes, CoinsOffset, Math.Min(Coins, StatusMaximum));
    }

    internal void SetVitals(int hits, int food)
    {
        WriteWord(_bytes, HitPointsOffset, Math.Clamp(hits, 0, StatusMaximum));
        WriteWord(_bytes, FoodOffset, Math.Clamp(food, 0, StatusMaximum));
    }

    internal void Earn(int coins, int experience)
    {
        WriteWord(_bytes, CoinsOffset, Math.Min(Coins + coins, StatusMaximum));
        WriteWord(_bytes, ExperienceOffset, Math.Min(Experience + experience, StatusMaximum));
    }

    internal void SetIntelligence(int value) => WriteWord(_bytes, IntelligenceOffset, value);

    internal int Quest(int castle) => Word(_bytes, QuestBase + 2 * castle);

    internal void SetQuest(int castle, int state) => WriteWord(_bytes, QuestBase + 2 * castle, state);

    // 50c6 indexes the words immediately following HP by the DS:3708 selector.
    internal int Attribute(int selector) => Word(_bytes, HitPointsOffset + 2 * selector);

    internal void AddAttribute(int selector, int amount) =>
        WriteWord(_bytes, HitPointsOffset + 2 * selector, Attribute(selector) + amount);

    internal void AddHitPoints(int amount) => SetVitals(unchecked((short)(HitPoints + amount)), Food);

    internal void TransactCoins(int delta) =>
        WriteWord(_bytes, CoinsOffset, Math.Min(unchecked((int)(short)(Coins + delta)), StatusMaximum));

    internal void AddPurchasedFood(int amount) =>
        WriteWord(_bytes, FoodOffset, Math.Clamp(unchecked((int)(short)(Food + amount)), 0, StatusMaximum));

    internal void BeginDeath()
    {
        SetVitals(0, 0);
        WriteWord(_bytes, CoinsOffset, 0);
    }

    internal void RestoreEquipment()
    {
        if (Vehicle != OutVehicle.Foot)
        {
            Inventory.ChangeOwned(OutItemKind.Vehicle, (int)Vehicle, -1);
            Inventory.SetReadied(OutItemKind.Vehicle, (int)OutVehicle.Foot);
        }

        for (int index = 1; index < OutInventory.Count(OutItemKind.Weapon); index++)
        {
            Inventory.ChangeOwned(OutItemKind.Weapon, index, -Inventory.Owned(OutItemKind.Weapon, index));
        }

        Inventory.SetReadied(OutItemKind.Weapon, 0);
        Inventory.SetReadied(OutItemKind.Spell, 0);
        Inventory.SetReadied(OutItemKind.Armour, 0);
    }

    internal void Board(byte tile, OutVehicle vehicle)
    {
        SetPlayerTile(tile);
        RemoveObjectAt(Position);
        Inventory.SetReadied(OutItemKind.Vehicle, (int)vehicle);
    }

    internal void InitializeShuttle()
    {
        WriteWord(_bytes, ShuttleFuelOffset, NewShuttleReserve);
        WriteWord(_bytes, ShuttleShieldsOffset, NewShuttleReserve);
    }

    internal void Disembark(byte parkedTerrain)
    {
        byte tile = _objects[0].Tile;
        AddObject(new(tile, Position, 0), parkedTerrain);
        Inventory.SetReadied(OutItemKind.Vehicle, (int)OutVehicle.Foot);
        WriteWord(_bytes, ObjectTable + ObjectTerrain, tile);
        SetPlayerTile(FootTile);
    }

    internal void PlaceOnFoot((int X, int Y) point, byte terrain)
    {
        MovePlayer(point);
        SetPlayerTile(FootTile);
        WriteWord(_bytes, ObjectTable + ObjectTerrain, terrain);
    }

    private void SetPlayerTile(byte tile)
    {
        _objects[0] = _objects[0] with { Tile = tile };
        WriteWord(_bytes, ObjectTable, tile);
    }

    internal void MovePlayer((int X, int Y) point)
    {
        // OUT 066f: movement helpers update the header; 071b–0725 copy X/Y to object zero.
        Position = point;
        _objects[0] = _objects[0] with { Position = point };
        WriteWord(_bytes, XOffset, point.X);
        WriteWord(_bytes, YOffset, point.Y);
        WriteWord(_bytes, ObjectTable + ObjectX, point.X);
        WriteWord(_bytes, ObjectTable + ObjectY, point.Y);
    }

    internal void RemoveObjectAt((int X, int Y) point)
    {
        int index = FindObject(point, first: 1);
        if (index < 1)
        {
            return;
        }

        // OUT b58e–b5d8 moves whole entries and leaves the old last entry's bytes in place.
        int bytesToMove = (_objects.Count - 1 - index) * ObjectStride;
        _bytes.AsSpan(ObjectOffset(index + 1), bytesToMove).CopyTo(_bytes.AsSpan(ObjectOffset(index)));
        _objects.RemoveAt(index);
    }

    internal int FindObject((int X, int Y) point, int first)
    {
        for (int i = first; i < _objects.Count; i++)
        {
            if (_objects[i].Position == point)
            {
                return i;
            }
        }

        return -1;
    }

    internal void AddObject(OutObject item, byte terrain)
    {
        if (_objects.Count == ObjectCapacity)
        {
            return;
        }

        int offset = ObjectOffset(_objects.Count);
        WriteWord(_bytes, offset, item.Tile);
        WriteWord(_bytes, offset + ObjectHits, item.HitPoints);
        _objects.Add(item);
        MoveObject(
            _objects.Count - 1,
            item.Position,
            terrain);
    }

    internal void MoveObject(int index, (int X, int Y) point, byte terrain)
    {
        _objects[index] = _objects[index] with { Position = point };
        int offset = ObjectOffset(index);
        WriteWord(_bytes, offset + ObjectTerrain, terrain);
        WriteWord(_bytes, offset + ObjectX, point.X);
        WriteWord(_bytes, offset + ObjectY, point.Y);
    }

    internal int DamageObject(int index, int damage)
    {
        short remaining = unchecked((short)(_objects[index].HitPoints - damage));
        _objects[index] = _objects[index] with { HitPoints = remaining };
        WriteWord(_bytes, ObjectOffset(index) + ObjectHits, remaining);
        return remaining;
    }

    internal byte ByteBeforeMap(int offset) => _bytes[_bytes.Length + offset];

    internal PlayerRecord Snapshot(uint turns)
    {
        // OUT 5b21–5b31 and 114b–115b snapshot these globals just before writing.
        Span<byte> bytes = stackalloc byte[PlayerRecord.Size];
        _bytes.CopyTo(bytes);
        WriteWord(bytes, LastObjectIndexOffset, _objects.Count - 1);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes[TurnsOffset..], turns);
        return new(bytes);
    }

    private static int ObjectOffset(int index) => ObjectTable + index * ObjectStride;
    private static short Word(ReadOnlySpan<byte> bytes, int offset) => BinaryPrimitives.ReadInt16LittleEndian(bytes[offset..]);
    private static void WriteWord(Span<byte> bytes, int offset, int value) =>
        BinaryPrimitives.WriteInt16LittleEndian(bytes[offset..], (short)value);
}
