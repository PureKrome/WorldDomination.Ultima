using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.DomainTests.SyntheticParity;

namespace WorldDomination.Ultima.One.DomainTests;

/// <summary>OUT 5db1 S)teal, 5b8a caught check and the 7377 refusal. Synthetic layouts, names and actors only.</summary>
public sealed class StealTests
{
    // Location 9 uses town layout 2; the player enters at (19,17). The fixture's guard stands next to it at (20,17).
    private const int Location = 9, Layout = 2, Data = 0xd680;
    private const byte WorldX = 71, WorldY = 80;
    private const byte ArmourCounter = 0x37, FoodCounter = 0x39, WeaponCounter = 0x3b;
    private const int Fighter = 0, Thief = 3, Weapons = 0x60, Armours = 0x54;
    private static readonly string Caught = OutMessageFixture.Text(0xd63);

    [Fact]
    public void Steal_ThiefAtFoodCounter_FindsBagsOfFoodOrIsCaught()
    {
        // Arrange.
        var session = Start(FoodCounter, Thief);
        int food = session.Food;

        // Act.
        Keys(session, "S");
        string command = session.InteractionText;
        string[] messages = [.. session.TurnMessages];

        // Assert. A thief escapes unless 5b8a rolls below 38.
        command.ShouldBe(OutMessageFixture.Text(0xda0));
        if (messages[0] == Caught)
        {
            session.Food.ShouldBe(food);
            return;
        }

        messages[1].ShouldBe(OutMessageFixture.Text(0xd97));
        int found = int.Parse(messages[0][OutMessageFixture.Text(0xc3a).Length..^OutMessageFixture.Text(0xd8e).Length], System.Globalization.CultureInfo.InvariantCulture);
        found.ShouldBeInRange(2, 31);
        messages[0].ShouldBe(OutMessageFixture.Text(0xc3a) + found + OutMessageFixture.Text(0xd8e));
        session.Food.ShouldBe(food + found);
    }

    [Theory]
    [InlineData("Ice pick", new[] { "#d7dn Ice pick" })]
    [InlineData("QA sword", new[] { "#d7d QA sword" })]
    [InlineData("QA long blade", new[] { "#d7d", "QA long blade" })]
    public void Steal_WeaponCounter_UsesTheArticleAndLineBreakOf5bfa(string name, string[] expected)
    {
        // Arrange.
        OutSession Begin(TimeProvider clock) => Start(WeaponCounter, Thief, exe => Names(exe, 0x277e, 16, name), clock);

        // Act.
        var (session, messages) = Escape(Begin);
        int stolen = Enumerable.Range(1, 15).Sum(weapon => Read(session, Weapons + 2 * weapon));

        // Assert.
        messages.ShouldBe(expected);
        stolen.ShouldBe(1);
    }

    [Fact]
    public void Steal_ArmourCounter_PrefixesAOnlyForArmourFive()
    {
        // Arrange.
        static OutSession Begin(TimeProvider clock) => Start(ArmourCounter, Thief, exe => Names(exe, 0x2968, 6, "QA mail"), clock);

        // Act.
        var (session, messages) = Escape(Begin);
        int armour = Enumerable.Range(1, 5).Single(index => Read(session, Armours + 2 * index) == 1);

        // Assert.
        messages.ShouldBe([OutMessageFixture.Text(0xc3a) + (armour == 5 ? OutMessageFixture.Text(0xd9d) : "") + "QA mail"]);
    }

    [Fact]
    public void Steal_Caught_AlertsGuardsShopsAndEveryLaterSteal()
    {
        // Arrange.
        var session = Start(FoodCounter, Fighter);

        // Act. The adjacent guard attacks on the same turn that 5b8a sets [ad46].
        string[] caught = Attempt(session, "S", messages => messages[0] == Caught);
        int food = session.Food;
        var later = new List<string>();
        for (int i = 0; i < 10; i++)
        {
            Keys(session, "S");
            later.Add(session.TurnMessages[0]);
        }

        int foodAfter = session.Food;
        Keys(session, "T");

        // Assert.
        caught[0].ShouldBe(Caught);
        caught[1].ShouldBe(OutMessageFixture.Text(0x4c5));
        later.ShouldAllBe(message => message == Caught);
        foodAfter.ShouldBe(food);
        session.InteractionText.ShouldBe(OutMessageFixture.Text(0x1269));
        session.TurnMessages[0].ShouldBe(OutMessageFixture.Text(0x1272));
    }

    [Fact]
    public void Steal_AwayFromACounter_PrintsNothingHereWithSound1()
    {
        // Arrange.
        var session = Start(0x04, Thief);
        session.TakeSounds();

        // Act.
        Keys(session, "S");

        // Assert.
        session.InteractionText.ShouldBe(OutMessageFixture.Text(0xda0) + OutMessageFixture.Text(0xc14));
        session.TurnMessages.ShouldBeEmpty();
        session.TakeSounds().ShouldBe([1]);
    }

    [Fact]
    public void Steal_Outdoors_PrintsQuestionMarkWithSound1()
    {
        // Arrange.
        byte[] record = InteriorDataFixture.Player(WorldX, WorldY);
        Word(record, 0x38, 1);
        var session = OutSession.Start(new OutHandoff(VideoAdapter.Ega, 2), Files(record, InteriorDataFixture.Layouts(), _ => { }));
        session.TakeSounds();

        // Act.
        bool handled = session.Interact('S');

        // Assert.
        handled.ShouldBeTrue();
        session.InteractionText.ShouldBe(OutMessageFixture.Text(0xda0) + OutMessageFixture.Text(0x235));
        session.TakeSounds().ShouldBe([1]);
    }

    // A caught attempt alerts the guards for the rest of the visit (5b8a), so retry with a fresh session. The RNG
    // seed comes from the clock (to the hundredth), so each retry gets its own fixed time.
    private static (OutSession Session, string[] Messages) Escape(Func<TimeProvider, OutSession> start)
    {
        for (int i = 0; i < 200; i++)
        {
            var session = start(new FixedClock(new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero).AddMilliseconds(10 * i)));
            Keys(session, "S");
            if (session.TurnMessages[0] != Caught)
            {
                return (session, [.. session.TurnMessages]);
            }
        }

        throw new InvalidOperationException("Every attempt was caught.");
    }

    private static string[] Attempt(OutSession session, string key, Func<string[], bool> wanted)
    {
        for (int i = 0; i < 200; i++)
        {
            Keys(session, key);
            string[] messages = [.. session.TurnMessages];
            if (wanted(messages))
            {
                return messages;
            }
        }

        throw new InvalidOperationException("The wanted outcome never happened.");
    }

    private static OutSession Start(byte counter, int role, Action<byte[]>? patch = null, TimeProvider? clock = null)
    {
        byte[] layouts = InteriorDataFixture.Layouts();
        layouts[(Layout * 38 + 19) * 18 + 17] = counter; // The entry cell (19,17).
        byte[] record = InteriorDataFixture.Player(WorldX, WorldY);
        Word(record, 0x38, 1); // Sound on.
        Word(record, 0x12, role);
        Word(record, 0x16, 9999); // Hit points, so the guard cannot end the run.
        var session = OutSession.Start(new OutHandoff(VideoAdapter.Ega, 2), Files(record, layouts, patch ?? (_ => { })), clock);
        session.Enter();
        return session;
    }

    private static Func<string, int, byte[]> Files(byte[] record, byte[] layouts, Action<byte[]> patch)
    {
        byte[] exe = InteriorDataFixture.Executable(Location, WorldX, WorldY, Layout);
        patch(exe);
        return (file, _) => file switch
        {
            "PLAYER2.U1" => record,
            "OUT.EXE" => exe,
            "MAP.BIN" => OverworldDataFixture.CreateMap(),
            "TCD.BIN" => layouts,
            "CGATILES.BIN" or "EGATILES.BIN" or "T1KTILES.BIN" => OverworldDataFixture.CreateMapTiles(VideoAdapter.Ega),
            _ => InteriorDataFixture.Tiles(VideoAdapter.Ega)
        };
    }

    private static void Names(byte[] exe, int table, int count, string name)
    {
        const int Text = 0x3740;
        System.Text.Encoding.ASCII.GetBytes(name + "\0").CopyTo(exe, Data + Text);
        for (int i = 0; i < count; i++)
        {
            Word(exe, Data + table + 2 * i, Text);
        }
    }

    private static void Keys(OutSession session, string keys)
    {
        foreach (char key in keys)
        {
            session.Interact(key).ShouldBeTrue();
        }
    }

    private static int Read(OutSession session, int offset) =>
        BinaryPrimitives.ReadUInt16LittleEndian(session.CaptureTransfer().Record.Bytes[offset..]);

    private static void Word(byte[] bytes, int offset, int value) =>
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(offset), (ushort)value);

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}