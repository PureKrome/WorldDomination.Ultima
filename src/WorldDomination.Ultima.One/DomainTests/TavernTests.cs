using System.Buffers.Binary;
using System.Globalization;
using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Out.Dungeons;
using WorldDomination.Ultima.One.DomainTests.SyntheticParity;

namespace WorldDomination.Ultima.One.DomainTests;

/// <summary>OUT 622c (pub), 5ec9 (seduction, tips), 616f/619c (courtier test) and 32f8 (pub banner). Invented texts only.</summary>
public sealed class TavernTests
{
    private const int Data = 0xd680, CoinsOffset = 0x24, StaminaOffset = 0x1c, WisdomOffset = 0x20, SexOffset = 0x14;
    private const int Banner = 0x7ec, Seduced = 0xddf, Wench = 0xe7a, Lecher = 0xe81;
    private const int Story1 = 0xf85, Story2 = 0x1005;

    // Every string 5ec9/622c/32f8 reads from the executable, replaced by a synthetic marker.
    private static readonly int[] Texts =
    [
        Banner, 0xdcc, Seduced, 0xdf7, 0xe0b, 0xe1a, 0xe2e, 0xe43, 0xe5a, 0xe6c, Wench, Lecher, 0xe89, 0xea6, 0xec3, 0xee2,
        0xef7, 0xf12, 0xf26, 0xf34, 0xf51, 0xf6f, Story1, 0xfa2, 0xfc0, 0xfde, 0xffb, Story2, 0x1023, 0x1041, 0x105a,
        0x1077, 0x1095, 0x10b2
    ];

    [Fact]
    public void Transact_Sell_ShowsTheBannerAndPlentyOfBoozeWithoutChangingState()
    {
        // Arrange.
        var session = Start(coins: 100);
        Keys(session, "TS");

        // Act.
        var screen = session.InteractionLines;
        string prompt = session.InteractionText;
        Keys(session, " ");

        // Assert.
        screen.ShouldBe(
        [
            Text(Banner).PadLeft(0xe + Text(Banner).Length), "", "", "",
            new string(' ', 8) + OutMessageFixture.Text(0x1143),
            new string(' ', 0x11) + OutMessageFixture.Text(0x115b)
        ]);
        prompt.ShouldEndWith(OutMessageFixture.Text(0x220));
        session.InteractionText.ShouldEndWith(OutMessageFixture.Text(0x220));
        Coins(session).ShouldBe(100);
        session.TakeSounds().ShouldBe([]);
    }

    [Fact]
    public void Transact_BuyWithoutCoins_IsBrokeWithNoSound()
    {
        // Arrange.
        var session = Start(coins: 0);
        session.TakeSounds();

        // Act.
        Keys(session, "TB");
        var screen = session.InteractionLines;
        Keys(session, " ");

        // Assert.
        screen.ShouldContain(new string(' ', 0xc) + OutMessageFixture.Text(0x10d0));
        screen.ShouldContain(new string(' ', 8) + OutMessageFixture.Text(0x10e0));
        screen.ShouldContain(new string(' ', 10) + OutMessageFixture.Text(0x10f9));
        session.InteractionText.ShouldEndWith(OutMessageFixture.Text(0x220));
        session.TakeSounds().ShouldBe([]);
    }

    [Fact]
    public void Transact_Buy_CostsOneCoinAndPrintsTheKeeperLines()
    {
        // Arrange. A very low roll cannot be forced, so only the first screen and the cost are asserted here.
        var session = Start(coins: 100);

        // Act.
        Keys(session, "TB");
        var screen = session.InteractionLines;
        string prompt = session.InteractionText;

        // Assert.
        screen.ShouldContain(new string(' ', 8) + OutMessageFixture.Text(0x110e));
        screen.ShouldContain(new string(' ', 9) + OutMessageFixture.Text(0x1128));
        prompt.ShouldEndWith(OutMessageFixture.Text(0x113f));
        Coins(session).ShouldBe(99);
    }

    [Fact]
    public void Transact_Buy_DrawsOneThenTwoRollsAndShowsTheMatchingTip()
    {
        // Arrange and Act. Each record seed gives a different stream; the draw order is 1..255 then 11..89, divided by ten.
        int tips = 0, plain = 0;
        for (int value = 0; value < 4000; value += 7)
        {
            ushort seed = (ushort)value;
            int expected = Mirror(seed);
            var session = Start(coins: 100, seed: seed);
            Keys(session, "TB ");

            // Assert.
            if (expected == 0)
            {
                plain++;
                session.IsInteracting.ShouldBeFalse();
                session.InteractionText.ShouldEndWith(OutMessageFixture.Text(0x113f));
                continue;
            }

            tips++;
            session.IsInteracting.ShouldBeTrue();
            session.InteractionText.ShouldEndWith(OutMessageFixture.Text(0x113f));
            string screen = string.Join('\n', session.InteractionLines);
            screen.ShouldContain(Text(0xdcc));
            screen.ShouldContain(expected switch
            {
                1 => Text(0xe1a),
                2 => Text(0xe6c),
                3 => Text(0xe89),
                4 => Text(0xef7),
                5 => Text(0xf12),
                6 => Text(0xf34),
                7 => Text(0xf6f),
                _ => Text(Story1)
            });
        }

        tips.ShouldBeGreaterThan(0);
        plain.ShouldBeGreaterThan(0);
    }

    [Fact]
    public void Transact_MondainTip_ShowsTwoPagesThenEnds()
    {
        // Arrange.
        ushort seed = Seeded(8);
        var session = Start(coins: 100, seed: seed);

        // Act.
        Keys(session, "TB ");
        var first = session.InteractionLines;
        Keys(session, " ");
        var second = session.InteractionLines;
        Keys(session, " ");

        // Assert.
        first.ShouldContain(l => l.Contains(Text(Story1), StringComparison.Ordinal));
        first.ShouldNotContain(l => l.Contains(Text(Story2), StringComparison.Ordinal));
        second.ShouldContain(l => l.Contains(Text(Story2), StringComparison.Ordinal));
        second.ShouldNotContain(l => l.Contains(Text(0xdcc), StringComparison.Ordinal));
        session.IsInteracting.ShouldBeFalse();
        session.InteractionText.ShouldEndWith(OutMessageFixture.Text(0x113f));
    }

    [Theory]
    [InlineData(0, Wench)]
    [InlineData(1, Lecher)]
    public void Transact_SexTip_AppendsTheDosWordToTheSameRow(int sex, int word)
    {
        // Arrange.
        ushort seed = Seeded(2);
        var session = Start(coins: 100, seed: seed, sex: sex);

        // Act.
        Keys(session, "TB ");

        // Assert.
        session.InteractionLines.ShouldContain(new string(' ', 0xb) + Text(0xe6c) + Text(word));
    }

    [Theory]
    [InlineData(30, 29)]
    [InlineData(5, 5)]
    public void Transact_DrinkingPastStaminaNextToACourtier_HalvesCoinsAndCostsWisdomThenRollsTheTip(int wisdom, int expected)
    {
        // Arrange. Stamina 4 allows one drink; the second one seduces.
        var session = Start(coins: 100, stamina: 4, wisdom: wisdom, courtier: true);
        Keys(session, "TB ");
        session.InteractionLines.ShouldNotContain(l => l.Contains(Text(Seduced), StringComparison.Ordinal));
        while (session.IsInteracting)
        {
            Keys(session, " ");
        }

        // Act. The second drink screen is followed by the seduction screen, which changes nothing until its key.
        Keys(session, "TB");
        var drink = session.InteractionLines;
        Keys(session, " ");
        var seduced = session.InteractionLines;
        int before = Coins(session);
        Keys(session, " ");

        // Assert. Two drinks cost two coins before the halving.
        drink.ShouldNotContain(l => l.Contains(Text(Seduced), StringComparison.Ordinal));
        seduced.ShouldContain(l => l.Contains(Text(Seduced), StringComparison.Ordinal));
        before.ShouldBe(98);
        Coins(session).ShouldBe(49);
        Wisdom(session).ShouldBe(expected);
    }

    [Fact]
    public void Transact_DrinkingPastStaminaWithoutACourtier_DoesNotSeduce()
    {
        // Arrange.
        var session = Start(coins: 100, stamina: 4, courtier: false);

        // Act.
        for (int drink = 0; drink < 3; drink++)
        {
            Keys(session, "TB ");
            while (session.IsInteracting)
            {
                session.InteractionLines.ShouldNotContain(l => l.Contains(Text(Seduced), StringComparison.Ordinal));
                Keys(session, " ");
            }
        }

        // Assert.
        Coins(session).ShouldBe(97);
    }

    // The two rolls 622c makes after a drink, replayed on the session's own seed: 0 for no tip, else 1..8.
    private static int Mirror(ushort recordSeed)
    {
        var random = new DungeonRandom(
            unchecked((ushort)(recordSeed + (DungeonRandom.ContentsSeed(DungeonDataFixture.Clock.GetLocalNow()) - 0x6f1) % 999)));
        return random.Next(1, 0xff) >= 0x4b ? 0 : random.Next(0xb, 0x59) / 10;
    }

    private static ushort Seeded(int tip) => (ushort)Enumerable.Range(0, 65536).First(seed => Mirror((ushort)seed) == tip);

    private static string Text(int offset) => string.Create(CultureInfo.InvariantCulture, $"<{offset:x}>");

    private static int Coins(OutSession session) => BinaryPrimitives.ReadInt16LittleEndian(session.CaptureTransfer().Record.Bytes[CoinsOffset..]);

    private static int Wisdom(OutSession session) => BinaryPrimitives.ReadInt16LittleEndian(session.CaptureTransfer().Record.Bytes[WisdomOffset..]);

    private static void Keys(OutSession session, string keys)
    {
        foreach (char key in keys)
        {
            session.Interact(key).ShouldBeTrue();
        }
    }

    private static OutSession Start(
        int coins,
        int stamina = 99,
        int wisdom = 30,
        bool courtier = false,
        int sex = 0,
        ushort seed = 0x1234)
    {
        var player = InteriorDataFixture.Player(39, 39);
        Word(player, CoinsOffset, coins);
        Word(player, StaminaOffset, stamina);
        Word(player, WisdomOffset, wisdom);
        Word(player, SexOffset, sex);
        Word(player, 0xaa, 0);
        Word(player, 0x32, seed);
        var map = new byte[168 * 156 / 2];
        Array.Fill(map, (byte)0x11);
        byte[] layouts = InteriorDataFixture.Layouts();
        layouts[(2 * 38 + 19) * 18 + 17] = OutTavern.Counter;
        byte[] executable = OutTradeTests.TownExecutable();
        foreach (int offset in Texts)
        {
            System.Text.Encoding.ASCII.GetBytes(Text(offset) + "\0").CopyTo(executable, Data + offset);
        }

        if (courtier)
        {
            // Slot 0 of layout 2 (the fixture clears them all): a courtier east of the entry square.
            int actor = Data + 0x31dc + 2 * 15 * 8;
            Word(executable, actor, 0x32);
            Word(executable, actor + 2, 20);
            Word(executable, actor + 4, 17);
            Word(executable, actor + 6, 500);
        }

        var session = OutSession.Start(
            new OutHandoff(VideoAdapter.Ega, 2),
            (file, _) => file switch
            {
                "PLAYER2.U1" => player,
                "OUT.EXE" => executable,
                "MAP.BIN" => map,
                "TCD.BIN" => layouts,
                "EGATOWN.BIN" => InteriorDataFixture.Tiles(VideoAdapter.Ega),
                _ => DungeonDataFixture.ReadAsset(file)
            },
            DungeonDataFixture.Clock);
        _ = session.Enter();
        return session;
    }

    private static void Word(byte[] bytes, int offset, int value) =>
        BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(offset), (short)value);
}
