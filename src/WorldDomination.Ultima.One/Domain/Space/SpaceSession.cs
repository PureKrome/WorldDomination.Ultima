using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Saves;

namespace WorldDomination.Ultima.One.Domain.Space;

/// <summary>Owns the player record and verified transitions for one SPACE visit.</summary>
public sealed class SpaceSession
{
    private const int HitPointsOffset = 0x16, CoinsOffset = 0x24, ExperienceOffset = 0x26, FoodOffset = 0x28;
    private const int ArmorOffset = 0x2e, MinimumDockingArmor = 4, DockingCost = 500;
    private const int KillsOffset = 0xa6, ShuttleFuelOffset = 0xb0, ShuttleShieldsOffset = 0xb2;
    private const int Shuttle = 0, EarthX = 60, EarthY = 75, LandingRadius = 25;
    private const int MinimumSpeed = 1, MaximumSpeed = 8, FuelPerSpeedStep = 4;
    private const int InitialSpeed = 5, RotationCost = 2, ThrustCost = 5, ShieldDamageDivisor = 4, ShieldDamageBase = 5;
    internal const int ShotCost = 10;
    internal const int JumpCost = 100;
    private const int KillExperience = 100, AceKills = 20, EnemyDamage = 321;
    private const int SoundOffset = 0x38;
    private const short MaximumExperience = 9999, MaximumCoins = 9999;
    private readonly OutTransfer _departure;
    private readonly byte[] _record;

    /// <summary>Starts aboard the shuttle and checks the initial shields as SPACE does before the key loop.</summary>
    public SpaceSession(OutSpaceDeparture departure)
    {
        ArgumentNullException.ThrowIfNull(departure);
        _departure = departure.Transfer;
        _record = _departure.Record.Bytes.ToArray();
        Fuel = ReadWord(ShuttleFuelOffset);
        Shields = ReadWord(ShuttleShieldsOffset);
        CheckShields();
    }

    /// <summary>Gets the current ship's fuel, not the stored shuttle reserve.</summary>
    public short Fuel { get; private set; }

    /// <summary>Gets the current ship's shields.</summary>
    public short Shields { get; private set; }

    /// <summary>Gets the completed SPACE-to-OUT transfer, or null while in SPACE.</summary>
    public OutTransfer? PendingReturn { get; private set; }

    internal int ShipType { get; set; } = Shuttle;
    internal bool FrontView { get; set; }
    internal int Speed { get; private set; } = InitialSpeed;
    internal SpaceFlight Flight { get; } = new();
    internal SpaceSector Sector { get; set; } = new(default, default);
    internal int Enemies { get => Sector.Enemies; set => Sector.Enemies = value; }
    private int EntrySpeed { get; set; }
    internal short RecordSeed => ReadWord(0x32);
    internal short Experience => ReadWord(ExperienceOffset);
    internal short Kills => ReadWord(KillsOffset);
    internal bool ToggleSound()
    {
        short enabled = (short)(ReadWord(SoundOffset) == 0 ? 1 : 0);
        WriteWord(SoundOffset, enabled);
        return enabled != 0;
    }

    // SPACE 350a: first feature, then Earth, then ordinary collision damage and reverse velocity.
    internal void ResolveCollision((int X, int Y) sector)
    {
        var (x, y) = Sector.Hazard;
        if (x != 0 && Math.Abs(Flight.X - x) < LandingRadius && Math.Abs(Flight.Y - y) < LandingRadius)
        {
            Return(fatal: true, clearReserve: false);
            return;
        }

        ResolveEarthApproach(sector.X, sector.Y, Flight.X, Flight.Y, overlap: true);
        if (PendingReturn is null && !DamageShields())
        {
            Flight.Bounce();
        }
    }

    private bool DamageShields()
    {
        int damage = Shields / ShieldDamageDivisor + ShieldDamageBase;
        Shields = (short)Math.Max(0, Shields - damage);
        if (Shields == 0)
        {
            Return(fatal: true, clearReserve: false);
            return true;
        }

        return false;
    }

    // SPACE 3be1: exact zero, not a signed <= comparison.
    internal void CheckShields()
    {
        if (PendingReturn is null && Shields == 0)
        {
            Return(fatal: true, clearReserve: true);
        }
    }

    // SPACE 16d3–1775: the station approach is resolved by 3741 before steering can spend fuel.
    internal bool SteerFlight(byte key, bool atBerth)
    {
        if (PendingReturn is not null || FrontView || Fuel == 0)
        {
            return false;
        }

        SpaceCommand command = SpaceKeyboard.Decode(key, frontView: false);
        int cost = command switch
        {
            SpaceCommand.Left or SpaceCommand.Right => RotationCost,
            SpaceCommand.Up or SpaceCommand.Down => ThrustCost,
            _ => 0
        };
        if (cost == 0)
        {
            return false;
        }

        if (atBerth && command != SpaceCommand.Down)
        {
            DamageShields();
            return false;
        }

        Fuel -= (short)Math.Min(Fuel, cost);
        Flight.ApplySteering(command);
        return true;
    }

    internal void EnterFront()
    {
        FrontView = true;
        Speed = EntrySpeed = Flight.EnterFront();
    }

    internal void LeaveFront()
    {
        FrontView = false;
        Flight.LeaveFront(EntrySpeed, Speed);
    }

    internal bool SpendAimFuel()
    {
        if (Fuel < RotationCost)
        {
            return false;
        }

        Fuel -= RotationCost;
        return true;
    }

    // SPACE 31d7 -> 0f25: attack death preserves the stored shuttle reserve.
    internal void TakeEnemyHit()
    {
        Shields = (short)Math.Max(0, Shields - EnemyDamage);
        if (Shields == 0)
        {
            Return(fatal: true, clearReserve: false);
        }
    }

    internal void SpendJumpFuel() => Fuel -= JumpCost;

    // SPACE 3c49 and 1690–16c9.
    internal bool SetSpeed(int speed)
    {
        if (PendingReturn is not null || !FrontView || speed is < MinimumSpeed or > MaximumSpeed)
        {
            return false;
        }

        int cost = FuelPerSpeedStep * Math.Abs(speed - Speed);
        if (Fuel < cost)
        {
            return false;
        }

        Speed = speed;
        Fuel -= (short)cost;
        return true;
    }

    // SPACE 163c, 2252 and 2360–23b2. The combat frame supplies the current target hit test.
    internal SpaceShot Fire(short aimDeltaX, short aimDeltaY, SpaceHitBox? target)
    {
        if (PendingReturn is not null || !FrontView || Fuel < ShotCost)
        {
            return SpaceShot.Blocked;
        }

        Fuel -= ShotCost;
        if (Enemies == 0 || target is not { } box || !box.Contains(aimDeltaX, aimDeltaY))
        {
            return SpaceShot.Missed;
        }

        // The add wraps as a DOS word before the status helper's signed cap.
        short experience = unchecked((short)(Experience + KillExperience));
        WriteWord(ExperienceOffset, Math.Min(experience, MaximumExperience));
        short kills = unchecked((short)(Kills + 1));
        WriteWord(KillsOffset, kills);
        Enemies--;
        return kills == AceKills ? SpaceShot.Ace : SpaceShot.Hit;
    }

    // SPACE 3951 -> 350a -> 2731. The flight renderer supplies the overlap; this is only the Earth branch.
    internal void ResolveEarthApproach(
        int sectorX,
        int sectorY,
        int localX,
        int localY,
        bool overlap)
    {
        if (PendingReturn is not null || FrontView || !overlap ||
            (sectorX, sectorY) != SpaceSectorGrid.Home ||
            localX is <= EarthX - LandingRadius or >= EarthX + LandingRadius ||
            localY is <= EarthY - LandingRadius or >= EarthY + LandingRadius)
        {
            return;
        }

        Return(fatal: ShipType != Shuttle, clearReserve: ShipType != Shuttle);
    }

    // SPACE 35df–3656. Call only after station contact has been resolved; ship selection follows separately.
    internal bool ServiceAtStation()
    {
        if (PendingReturn is not null || FrontView)
        {
            return false;
        }

        if (ReadWord(ArmorOffset) < MinimumDockingArmor)
        {
            Return(fatal: true, clearReserve: false);
            return false;
        }

        short coins = ReadWord(CoinsOffset);
        if (coins < DockingCost)
        {
            return false;
        }

        // SPACE 63f9 clamps the coins after the docking cost is paid and before they are printed.
        WriteWord(CoinsOffset, Math.Min((short)(coins - DockingCost), MaximumCoins));
        (Fuel, Shields) = Capacity(ShipType);
        return true;
    }

    internal static (short Fuel, short Shields) Capacity(int type) => type switch
    {
        Shuttle => ((short)1000, (short)1000),
        1 => ((short)5000, (short)1000),
        2 => ((short)2500, (short)5000),
        _ => throw new ArgumentOutOfRangeException(nameof(type))
    };

    internal void BoardShip(int type, short fuel, short shields)
    {
        ShipType = type;
        Fuel = fuel;
        Shields = shields;
    }

    private void Return(bool fatal, bool clearReserve)
    {
        if (!fatal || clearReserve)
        {
            WriteWord(ShuttleFuelOffset, fatal ? (short)0 : Fuel);
            WriteWord(ShuttleShieldsOffset, fatal ? (short)0 : Shields);
        }

        if (fatal)
        {
            WriteWord(HitPointsOffset, 0);
            WriteWord(FoodOffset, 0);
        }

        PendingReturn = _departure with { Record = new PlayerRecord(_record) };
    }

    private short ReadWord(int offset) => BinaryPrimitives.ReadInt16LittleEndian(_record.AsSpan(offset));

    private void WriteWord(int offset, short value) =>
        BinaryPrimitives.WriteInt16LittleEndian(_record.AsSpan(offset), value);
}
