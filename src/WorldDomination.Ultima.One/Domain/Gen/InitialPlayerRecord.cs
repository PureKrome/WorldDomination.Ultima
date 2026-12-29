using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Saves;

namespace WorldDomination.Ultima.One.Domain.Gen;

internal static class InitialPlayerRecord
{
    // docs/ultima1/formats.md; GEN DS:0a30, CS:118d..12cf.
    internal const int NameFieldSize = 16;
    private const int Race = 0x10;
    private const int Class = 0x12;
    private const int Sex = 0x14;
    private const int HitPoints = 0x16;
    private const int FirstAttribute = 0x18;
    private const int Coins = 0x24;
    private const int Food = 0x28;
    private const int ReadiedWeapon = 0x2a;
    private const int ReadiedArmour = 0x2e;
    private const int Seed = 0x32;
    private const int OverworldX = 0x34;
    private const int OverworldY = 0x36;
    private const int Sound = 0x38;
    private const int SkinOwned = 0x54;
    private const int LeatherOwned = 0x56;
    private const int HandsOwned = 0x60;
    private const int DaggersOwned = 0x62;
    private const int PrayerOwned = 0x80;
    private const int WalkingOwned = 0x96;
    private const int LastLandmark = 0xa8;
    private const int PlayerTile = 0xb4;
    private const int PlayerTerrain = 0xb6;
    private const int PlayerX = 0xb8;
    private const int PlayerY = 0xba;
    private const int StartX = 49;
    private const int StartY = 40;
    private const ushort AlwaysAvailable = ushort.MaxValue;
    private const int WisdomIndex = 4;

    internal static PlayerRecord Create(
        ReadOnlySpan<byte> nameField, int race, int sex, int characterClass, ReadOnlySpan<int> attributes,
        DateTimeOffset localTime)
    {
        // GEN zeroes BSS at CS:005e..0072; the initializer leaves unused bytes untouched.
        var bytes = new byte[PlayerRecord.Size];
        nameField.CopyTo(bytes);
        Write(Race, (ushort)race);
        Write(Class, (ushort)characterClass);
        Write(Sex, (ushort)sex);
        Write(HitPoints, 150);
        for (int i = 0; i < attributes.Length; i++)
        {
            Write(FirstAttribute + i * sizeof(ushort), (ushort)attributes[i]);
        }

        Write(Coins, 100);
        Write(Food, 200);
        Write(ReadiedWeapon, 1);
        Write(ReadiedArmour, 1);
        Write(Seed, (ushort)(TimeSeed(localTime) + attributes[WisdomIndex] + characterClass));
        Write(OverworldX, StartX);
        Write(OverworldY, StartY);
        Write(Sound, 1);
        Write(SkinOwned, AlwaysAvailable);
        Write(LeatherOwned, 1);
        Write(HandsOwned, AlwaysAvailable);
        Write(DaggersOwned, 2);
        Write(PrayerOwned, AlwaysAvailable);
        Write(WalkingOwned, AlwaysAvailable);
        Write(LastLandmark, ushort.MaxValue);
        Write(PlayerTile, 10);
        Write(PlayerTerrain, 1);
        Write(PlayerX, StartX);
        Write(PlayerY, StartY);
        return new PlayerRecord(bytes);

        void Write(int offset, ushort value) => BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(offset), value);
    }

    private static int TimeSeed(DateTimeOffset localTime)
    {
        // GEN CS:3ec4 shifts each register byte separately before summing the words.
        int cx = ((localTime.Hour << 1) << 8) | (localTime.Minute << 2);
        int dx = (unchecked((byte)(localTime.Second << 3)) << 8) | (localTime.Millisecond / 10);
        return (unchecked((ushort)(cx + dx)) ^ 0x91eb) & 0xfff;
    }
}
