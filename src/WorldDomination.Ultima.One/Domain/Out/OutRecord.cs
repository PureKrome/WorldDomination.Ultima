using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Saves;

namespace WorldDomination.Ultima.One.Domain.Out;

internal sealed class OutRecord
{
    // docs/formats.md; OUT 1000:03e9, 8dae. Vitals use signed comparisons.
    private const int HitPointsOffset = 0x16, CoinsOffset = 0x24, ExperienceOffset = 0x26, FoodOffset = 0x28;
    private const int VehicleOffset = 0x30, SeedOffset = 0x32, XOffset = 0x34, YOffset = 0x36;
    private const int LastObjectIndexOffset = 0xaa, TurnsOffset = 0xac;
    private const int ObjectTable = 0xb4, ObjectStride = 16, ObjectCapacity = 40, ObjectX = 4, ObjectY = 6;
    private readonly byte[] _bytes;
    private readonly List<OutObject> _objects;

    internal int HitPoints { get; }
    internal int Coins { get; }
    internal int Experience { get; }
    internal int Food { get; }
    internal OutVehicle Vehicle { get; }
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

        HitPoints = Word(bytes, HitPointsOffset);
        Coins = Word(bytes, CoinsOffset);
        Experience = Word(bytes, ExperienceOffset);
        Food = Word(bytes, FoodOffset);
        if (HitPoints < 1 || Food < 1)
        {
            throw new InvalidDataException($"{file}: OUT death/respawn is not yet supported (HP or food is zero or negative).");
        }

        Vehicle = (OutVehicle)Word(bytes, VehicleOffset);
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

            _objects.Add(new((byte)tile, point));
        }
        _bytes = bytes.ToArray();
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
        int index = _objects.FindIndex(1, obj => obj.Position == point);
        // OUT b58e–b5d8 moves whole entries and leaves the old last entry's bytes in place.
        int bytesToMove = (_objects.Count - 1 - index) * ObjectStride;
        _bytes.AsSpan(ObjectOffset(index + 1), bytesToMove).CopyTo(_bytes.AsSpan(ObjectOffset(index)));
        _objects.RemoveAt(index);
    }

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
