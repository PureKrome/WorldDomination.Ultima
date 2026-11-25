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
    private readonly List<int> _sounds = [];

    private readonly Lazy<SpaceAssets> _assets;

    /// <summary>Starts aboard the shuttle and checks the initial shields as SPACE does before the key loop.</summary>
    internal SpaceSession(SpaceAssets assets, OutSpaceDeparture departure)
        : this(() => assets, departure, new())
    {
    }

    // The assets load on first use: a fatal start returns to OUT without opening the flight banks.
    internal SpaceSession(Func<SpaceAssets> loadAssets, OutSpaceDeparture departure, SpaceMessageLog log)
    {
        ArgumentNullException.ThrowIfNull(loadAssets);
        ArgumentNullException.ThrowIfNull(departure);
        _assets = new(loadAssets);
        Log = log;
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

    /// <summary>Gets the HP and food shown in the shield and fuel slots on the fatal path (62d8, 6343), or null.</summary>
    public SpaceFatalReadout? FatalReadout { get; private set; }

    internal SpaceMessageLog Log { get; }
    internal bool ExperienceShown { get; private set; }

    // 3567 calls 63f9 after a paid docking, once any ship choice is made; it prints the capped coins at (36,24).
    internal bool CoinsShown { get; set; }

    // The flight banks, loaded on first use.
    internal SpaceAssets Assets => _assets.Value;

    internal int ShipType { get; set; } = Shuttle;
    internal bool FrontView { get; set; }
    internal int Speed { get; private set; } = InitialSpeed;
    internal SpaceFlight Flight { get; } = new();
    internal SpaceSector Sector { get; set; } = new(default, default);
    internal int Enemies { get => Sector.Enemies; set => Sector.Enemies = value; }
    private int EntrySpeed { get; set; }
    internal short RecordSeed => ReadWord(0x32);
    internal short Experience => ReadWord(ExperienceOffset);
    internal short Coins => ReadWord(CoinsOffset);
    internal short Kills => ReadWord(KillsOffset);
    internal byte[] RecordSnapshot() => _record.ToArray();

    // 0411: requests sound effect id (through 5d26) only while the record's sound flag (0x38) is non-zero.
    internal void Play(int id)
    {
        if (ReadWord(SoundOffset) != 0)
        {
            _sounds.Add(id);
        }
    }

    /// <summary>Returns and clears the sound ids requested since the last call, in DOS order.</summary>
    public IReadOnlyList<int> TakeSounds()
    {
        int[] sounds = [.. _sounds];
        _sounds.Clear();
        return sounds;
    }

    internal bool ToggleSound()
    {
        short enabled = (short)(ReadWord(SoundOffset) == 0 ? 1 : 0);
        WriteWord(SoundOffset, enabled);
        return enabled != 0;
    }

    // SPACE 350a: first feature (2665), then Earth (2731), then ordinary collision damage and reverse velocity.
    internal void ResolveCollision((int X, int Y) sector)
    {
        var (x, y) = Sector.Hazard;
        if (x != 0 && Math.Abs(Flight.X - x) < LandingRadius && Math.Abs(Flight.Y - y) < LandingRadius)
        {
            Log.PrintLine(SpaceTexts.StarMelt);
            Return(fatal: true, clearReserve: false);
            return;
        }

        ResolveEarthApproach(sector.X, sector.Y, Flight.X, Flight.Y, overlap: true);
        if (PendingReturn is null && !DamageShields())
        {
            Flight.Bounce();
        }
    }

    // SPACE 350a and 16d3: "Crunch!" and sound 0, then floor(shields / 4) + 5 damage.
    private bool DamageShields()
    {
        Log.PrintLine(SpaceTexts.Crunch);
        Play(SpaceSounds.Crunch);
        int damage = Shields / ShieldDamageDivisor + ShieldDamageBase;
        Shields = (short)Math.Max(0, Shields - damage);
        return DrainCheck();
    }

    private bool DrainCheck()
    {
        if (Shields != 0)
        {
            return false;
        }

        Log.PrintLine(SpaceTexts.ShieldDrained);
        Return(fatal: true, clearReserve: false);
        return true;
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
        if (PendingReturn is not null || FrontView)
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

        // 16d3 prints the command name (DS:01c4 table) before anything else, even with no fuel.
        Log.PrintLine(SpaceTexts.SteerNames[key]);
        if (Fuel == 0)
        {
            Log.PrintLine(SpaceTexts.NoFuel);
            Log.PrintLine(SpaceTexts.DriftForever);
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
    // 32e4: the text, then sound 2.
    internal void TakeEnemyHit()
    {
        Log.PrintLine(SpaceTexts.YouveBeenHit);
        Play(SpaceSounds.Hit);
        Shields = (short)Math.Max(0, Shields - EnemyDamage);
        DrainCheck();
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
        Play(SpaceSounds.Hit); // 2352: the sound comes before the text.
        Log.PrintLine(SpaceTexts.Hit);
        ExperienceShown = true; // 63ae prints the capped experience at (36,23).
        if (kills == AceKills)
        {
            return SpaceShot.Ace;
        }

        if (kills > AceKills)
        {
            Log.PrintLine(SpaceTexts.StillAce);
        }

        return SpaceShot.Hit;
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

        if (ShipType == Shuttle)
        {
            Log.PrintLine(SpaceTexts.LandedSafely);
            Return(fatal: false, clearReserve: false);
            return;
        }

        Log.PrintLine(SpaceTexts.ShuttlesOnly);
        Log.PrintLine(SpaceTexts.ShuttlesOnlyNext);
        Return(fatal: true, clearReserve: true);
    }

    // SPACE 35df–3656. Call only after station contact has been resolved; ship selection follows separately.
    internal bool ServiceAtStation()
    {
        if (PendingReturn is not null || FrontView)
        {
            return false;
        }

        // 3567 prints the welcome line before either refusal. The caller waits for an acknowledgement (62af) and
        // ends the refusal line after the coin refusal.
        Log.PrintLine(SpaceTexts.Docked);
        if (ReadWord(ArmorOffset) < MinimumDockingArmor)
        {
            Log.PrintLine(SpaceTexts.VacuumFirst);
            Log.PrintLine(SpaceTexts.VacuumNext);
            Return(fatal: true, clearReserve: false);
            return false;
        }

        short coins = ReadWord(CoinsOffset);
        if (coins < DockingCost)
        {
            Log.PrintLine(SpaceTexts.NoFeeFirst);
            Log.PrintLine(SpaceTexts.NoFeeSecond);
            Log.Print(SpaceTexts.NoFeeThird);
            return false;
        }

        // SPACE 63f9 clamps the coins after the docking cost is paid and before they are printed (CoinsShown).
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
            // 0f25 zeroes HP and food, then 62d8 and 6343 print them (clamped to 0-9999, red below 100) in the
            // Shld and Fuel slots just before OUT is launched.
            WriteWord(HitPointsOffset, 0);
            WriteWord(FoodOffset, 0);
            FatalReadout = new(SpaceReadout.Of(ReadWord(HitPointsOffset)), SpaceReadout.Of(ReadWord(FoodOffset)));
        }

        PendingReturn = _departure with { Record = new PlayerRecord(_record) };
    }

    private short ReadWord(int offset) => BinaryPrimitives.ReadInt16LittleEndian(_record.AsSpan(offset));

    private void WriteWord(int offset, short value) =>
        BinaryPrimitives.WriteInt16LittleEndian(_record.AsSpan(offset), value);
}
