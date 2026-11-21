using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Gen;

namespace WorldDomination.Ultima.One.Domain.Out;

internal sealed class OutRecord
{
    // docs/formats.md; OUT 1000:03e9, 8dae. Vitals use signed comparisons.
    private const int HitPointsOffset = 0x16, CoinsOffset = 0x24, ExperienceOffset = 0x26, FoodOffset = 0x28;
    private const int VehicleOffset = 0x30, XOffset = 0x34, YOffset = 0x36, ObjectCountOffset = 0xaa, TurnsOffset = 0xac;
    private const int ObjectTable = 0xb4, ObjectStride = 16, ObjectCapacity = 40, ObjectX = 4, ObjectY = 6;

    internal int HitPoints { get; }
    internal int Coins { get; }
    internal int Experience { get; }
    internal int Food { get; }
    internal OutVehicle Vehicle { get; }
    internal (int X, int Y) Position { get; }
    internal uint Turns { get; }
    internal List<OutObject> Objects { get; }

    internal OutRecord(ReadOnlySpan<byte> bytes, string file)
    {
        var slot = SaveSlot.Read(bytes);
        if (slot.Problem is { } problem)
            throw new InvalidDataException($"{file}: {problem}.");

        HitPoints = Word(bytes, HitPointsOffset);
        Coins = Word(bytes, CoinsOffset);
        Experience = Word(bytes, ExperienceOffset);
        Food = Word(bytes, FoodOffset);
        if (HitPoints < 1 || Food < 1)
            throw new InvalidDataException($"{file}: OUT death/respawn is not yet supported (HP or food is zero or negative).");

        Vehicle = (OutVehicle)Word(bytes, VehicleOffset);
        if (Vehicle is < OutVehicle.Foot or > OutVehicle.TimeMachine)
            throw new InvalidDataException($"{file}: invalid vehicle ID {(int)Vehicle}.");
        Position = (Word(bytes, XOffset), Word(bytes, YOffset));
        if (!OutMap.Contains(Position))
            throw new InvalidDataException($"{file}: player position is outside the overworld.");
        Turns = BinaryPrimitives.ReadUInt32LittleEndian(bytes[TurnsOffset..]);

        // b502/b545: count is the last occupied index; object zero is always included.
        int lastIndex = Word(bytes, ObjectCountOffset);
        if ((uint)lastIndex >= ObjectCapacity)
            throw new InvalidDataException($"{file}: invalid object count {lastIndex}.");

        Objects = new(lastIndex + 1);
        for (int i = 0; i <= lastIndex; i++)
        {
            int offset = ObjectTable + i * ObjectStride;
            int tile = Word(bytes, offset);
            var point = ((int)Word(bytes, offset + ObjectX), (int)Word(bytes, offset + ObjectY));
            if ((uint)tile >= OutTileSet.Count || !OutMap.Contains(point))
                throw new InvalidDataException($"{file}: invalid tile or position for object {i}.");
            Objects.Add(new((byte)tile, point));
        }
    }

    private static short Word(ReadOnlySpan<byte> bytes, int offset) => BinaryPrimitives.ReadInt16LittleEndian(bytes[offset..]);
}
