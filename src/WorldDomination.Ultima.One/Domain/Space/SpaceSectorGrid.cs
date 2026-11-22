namespace WorldDomination.Ultima.One.Domain.Space;

internal sealed class SpaceSectorGrid
{
    internal const int Size = 7, Center = 3, ShuttleSlot = 2;
    internal static (int X, int Y) Home => (Center, Center);
    private readonly SpaceSector[] _sectors = new SpaceSector[Size * Size];

    internal SpaceSectorGrid(short seed, SpaceAssets assets)
    {
        // 0d8e–0d9d: IMUL truncates to AX, then CWD and signed division by two.
        var random = new SpaceCombatRandom(unchecked((ushort)(unchecked((short)(seed * 3)) / 2)));
        for (int x = 0; x < Size; x++)
        {
            for (int y = 0; y < Size; y++)
            {
                _sectors[x * Size + y] = GenerateSector(random, assets);
            }
        }

        var center = new SpaceSector((140, 70), (200, 100));
        center.Park(assets, 0, 2, 3);
        center.Park(assets, 1, 1, 0);
        _sectors[Center * Size + Center] = center;
    }

    internal SpaceSector this[(int X, int Y) position] => _sectors[position.X * Size + position.Y];

    // 09af–0b44: a station needs both coordinate differences to exceed 39.
    private static SpaceSector GenerateSector(SpaceCombatRandom random, SpaceAssets assets)
    {
        int enemies = random.Next(0, 240) / 40;
        (int X, int Y) hazard = default, station = default;
        if (random.Next(1, 200) < 77)
        {
            hazard = (random.Next(50, 200), random.Next(50, 120));
        }

        if (random.Next(1, 200) < 77)
        {
            station = (random.Next(50, 200), random.Next(50, 100));
            if (Math.Abs(station.X - hazard.X) < 40 || Math.Abs(station.Y - hazard.Y) < 40)
            {
                station = default;
            }
        }

        var sector = new SpaceSector(hazard, station) { Enemies = enemies <= 3 ? enemies : 0 };
        if (station != default)
        {
            PopulateStation(sector, random, assets);
        }

        return sector;
    }

    private static void PopulateStation(SpaceSector sector, SpaceCombatRandom random, SpaceAssets assets)
    {
        int count = random.Next(0, 98) % 3;
        if (count == 0)
        {
            return;
        }

        int berth = random.Next(0, 199) % 4;
        int type = random.Next(0, 98) % 3;
        sector.Park(assets, 0, type, berth);
        if (count == 2)
        {
            // 0c72–0caa: the second berth uses modulus three, not four.
            sector.Park(assets, 1, RollOther(random, 199, type), RollOther(random, 98, berth));
        }
    }

    private static int RollOther(SpaceCombatRandom random, int maximum, int excluded)
    {
        int result;
        do
        {
            result = random.Next(0, maximum) % 3;
        }
        while (result == excluded);

        return result;
    }
}
