namespace WorldDomination.Ultima.Two.Domain.Boot;

/// <summary>
/// The game speed <c>[74]</c> and the delay table <c>[580]</c> that <c>delay_loop</c> (<c>0711</c>) reads. <c>[74]</c> is also bytes <c>0x3e</c>-<c>0x3f</c> of the
/// <c>PLAYER</c> record. Evidence: docs/ultima2/exe/ULTIMAII-boot.md, "Game speed".
/// </summary>
public sealed class GameSpeed
{
    /// <summary>The value <c>reset_timer</c> (<c>06ac</c>) stores: <c>MOV [74],0xff</c>.</summary>
    public const ushort ResetValue = 0x00ff;

    /// <summary>The number of words in the delay table: indices 0 to <c>0x26</c> in steps of 2 (<c>06ed</c>).</summary>
    public const int TableLength = 20;

    /// <summary>The divisor and floor <c>[554]</c>, read from the data image (<c>0x068a</c>).</summary>
    public const ushort Floor = 0x068a;

    /// <summary>The step Ctrl+Left and Ctrl+Right change the speed by (<c>4f91</c>, <c>4fa8</c>).</summary>
    public const ushort Step = 0x0200;

    /// <summary>The slowest speed value Ctrl+Left allows: <c>CMP AX,0x3a00</c>, <c>JA</c> (<c>4fab</c>).</summary>
    public const ushort Ceiling = 0x3a00;

    /// <summary>
    /// The largest speed whose delay table still divides without overflow: the quotient <c>(V - 0x68a) * 0x2000 / 0x68a</c> reaches 0x10000 at <c>V</c> = <c>9 * 0x68a</c> = 0x3ada,
    /// so 0x3ad9 is the last safe value. Speeds 0x3a01-0x3ad9 run in the original and are left alone.
    /// </summary>
    public const ushort SafeLimit = 0x3ad9;

    /// <summary>The 20 base words at <c>DS:0x558</c>, read from the data image (docs/ultima2/exe/ULTIMAII-boot.md).</summary>
    private static readonly ushort[] BaseTable =
    [
        0x0006, 0x02de, 0x2000, 0x0500, 0x0003, 0x0003, 0x0003, 0x0500, 0x000a, 0x1000,
        0x01e0, 0x0140, 0x0240, 0x0200, 0x0800, 0x0001, 0x0000, 0x0000, 0x0000, 0x0000,
    ];

    private readonly ushort[] _delays = new ushort[TableLength];

    /// <summary>Starts like the data image: <c>[74]</c> = 0 and an empty table (<c>[58c]</c> starts at 0).</summary>
    public GameSpeed()
    {
    }

    /// <summary>The speed word <c>[74]</c>.</summary>
    public ushort Value { get; set; }

    /// <summary>The number of speed levels <see cref="Level"/> counts: one per Ctrl+Left step from <see cref="Floor"/> up to <see cref="Ceiling"/>, plus the delay-free level (U2-H7).</summary>
    public const int LevelCount = (Ceiling - Floor) / Step + 2;

    /// <summary>
    /// A friendly reading of <see cref="Value"/> for the optional speed text (U2-H7, #300): 1 is the slowest (the Ctrl+Left ceiling) and <see cref="LevelCount"/> the fastest, where the delay
    /// table is all zero (<see cref="Value"/> below <see cref="Floor"/>, including the start value 0xff). Each level is one <see cref="Step"/>; the words 0x3a01 and above, which a saved
    /// game may carry, read as 1. It does not change <see cref="Value"/>.
    /// </summary>
    public int Level => Value < Floor ? LevelCount : Value >= Ceiling ? 1 : (Ceiling - Value) / Step + 1;

    /// <summary>How many times Ctrl+Right or Ctrl+Left were pressed, whether or not the speed moved (U2-H7): the host shows the speed after a press.</summary>
    public int Presses { get; private set; }

    /// <summary><c>reset_timer</c> (<c>06ac</c>): sets <see cref="Value"/> to <see cref="ResetValue"/>.</summary>
    public void Reset() => Value = ResetValue;

    /// <summary>
    /// <c>update_delay_table</c> (<c>06ed</c>): each word is 0 when <see cref="Value"/> is below <see cref="Floor"/> and otherwise
    /// <c>(Value - Floor) * base / Floor</c> (32-bit product, 16-bit quotient), from index 0x26 down to 0 as the loop does. The original divides with overflow (a DOS
    /// divide error that ends the program) when <see cref="Value"/> is 0x3ada or more; the port always fixes that (no faithful option, U2-01): a value above
    /// <see cref="SafeLimit"/> is brought down to it first, and every smaller value is left as it is.
    /// </summary>
    public void Rebuild()
    {
        if (Value > SafeLimit)
        {
            Value = SafeLimit;
        }

        for (int i = TableLength - 1; i >= 0; i--)
        {
            _delays[i] = Value < Floor ? (ushort)0 : (ushort)((uint)(Value - Floor) * BaseTable[i] / Floor);
        }
    }

    /// <summary>The number of rounds <c>delay_loop</c> (<c>0711</c>) spins for the table byte-offset <paramref name="index"/> (0, 2, ... 0x26): each round is 12 counts.</summary>
    public int DelayRounds(int index)
    {
        if (index < 0 || index >= TableLength * 2 || (index & 1) != 0)
        {
            throw new ArgumentOutOfRangeException(nameof(index), index, "The delay index is an even byte offset below 0x28.");
        }

        return _delays[index / 2];
    }

    /// <summary>
    /// Ctrl+Right (<c>AX</c> = <c>0x7400</c>, <c>4f89</c>-<c>4f9d</c>): subtracts <see cref="Step"/> while the result stays at or above <see cref="Floor"/>, then rebuilds the table.
    /// Returns false when that would go below the floor (nothing changes and the table is not rebuilt). The original does the test on the 16-bit wrapped result, so from
    /// the start speed 0xff it stores 0xfeff and crashes in the rebuild; the port tests the true difference (always fixed, bugs row 10).
    /// </summary>
    public bool Faster()
    {
        Presses++;
        int next = Value - Step;
        if (next < Floor)
        {
            return false;
        }

        Value = (ushort)next;
        Rebuild();
        return true;
    }

    /// <summary>
    /// Ctrl+Left (<c>AX</c> = <c>0x7300</c>, <c>4fa0</c>-<c>4fb3</c>): adds <see cref="Step"/> while the result stays at or below <see cref="Ceiling"/>, then rebuilds the table.
    /// Returns false when the speed is already at the ceiling.
    /// </summary>
    public bool Slower()
    {
        Presses++;
        int next = Value + Step;
        if (next > Ceiling)
        {
            return false;
        }

        Value = (ushort)next;
        Rebuild();
        return true;
    }
}
