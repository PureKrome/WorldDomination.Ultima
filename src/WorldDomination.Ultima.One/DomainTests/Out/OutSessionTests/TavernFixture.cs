using System.Collections.Frozen;

namespace WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

internal static class TavernFixture
{
    internal const int CoinsOffset = 0x24, StaminaOffset = 0x1c, WisdomOffset = 0x20, SexOffset = 0x14;

    internal const int Banner = 0x7ec, Seduced = 0xddf, Wench = 0xe7a, Lecher = 0xe81;

    internal const int Story1 = 0xf85, Story2 = 0x1005;

    // The DOS strings 5ec9, 622c and 32f8 print, by data segment offset.
    internal static readonly FrozenDictionary<int, string> Texts = new Dictionary<int, string>
    {
        [0x7ec] = "Pub de Varg",
        [0xdcc] = "Thou had best know",
        [0xddf] = "Thou hast been seduced!",
        [0xdf7] = "After a long night,",
        [0xe0b] = "thou art back.",
        [0xe1a] = "about space travel!",
        [0xe2e] = "Thou must destroy at",
        [0xe43] = "least 20 enemy vessels",
        [0xe5a] = "to become an ace!",
        [0xe6c] = "to watch the ",
        [0xe7a] = "wench.",
        [0xe81] = "lecher.",
        [0xe89] = " that the princess will give",
        [0xea6] = " great reward to the one who",
        [0xec3] = "rescues her, and an extra gift",
        [0xee2] = "to an 8th level ace!",
        [0xef7] = "thou must go back in time.",
        [0xf12] = "thou should destroy",
        [0xf26] = "the evil gem!",
        [0xf34] = "   that many lakes and ponds",
        [0xf51] = "  have strong magical powers!",
        [0xf6f] = "this is a great game!",
        [0xf85] = "   that over 1000 years ago,",
        [0xfa2] = "Mondain the Wizard created an",
        [0xfc0] = " evil gem.  With this gem, he",
        [0xfde] = "   is immortal and cannot be",
        [0xffb] = "defeated.",
        [0x1005] = "The quest of --Ultima-- is to",
        [0x1023] = " traverse the lands in search",
        [0x1041] = "of a time machine.  Upon",
        [0x105a] = " finding such a device, thou",
        [0x1077] = "should go back in time to the",
        [0x1095] = " days before Mondain created",
        [0x10b2] = "the evil gem and destroy him!",
    }.ToFrozenDictionary();

    // The two rolls 622c makes after a drink, replayed on the session's own seed: 0 for no tip, else 1..8.
    internal static int Mirror(ushort recordSeed)
    {
        var random = new DungeonRandom(
            unchecked((ushort)(recordSeed + (DungeonRandom.ContentsSeed(DungeonDataFixture.Clock.GetLocalNow()) - 0x6f1) % 999)));
        return random.Next(1, 0xff) >= 0x4b ? 0 : random.Next(0xb, 0x59) / 10;
    }

    internal static ushort Seeded(int tip) => (ushort)Enumerable.Range(0, 65536).First(seed => Mirror((ushort)seed) == tip);

    internal static string Text(int offset) => Texts[offset];

    internal static int Coins(OutSession session) => BinaryPrimitives.ReadInt16LittleEndian(session.CaptureTransfer().Record.Bytes[CoinsOffset..]);

    internal static int Wisdom(OutSession session) => BinaryPrimitives.ReadInt16LittleEndian(session.CaptureTransfer().Record.Bytes[WisdomOffset..]);

    internal static void Keys(OutSession session, string keys)
    {
        foreach (char key in keys)
        {
            session.Interact(key).ShouldBeTrue();
        }
    }

    internal static OutSession Start(
        int coins,
        int stamina = 99,
        int wisdom = 30,
        bool courtier = false,
        int sex = 0,
        ushort seed = 0x1234)
    {
        var player = InteriorDataFixture.Player(OutTradeFixture.Town);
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
        var session = OutSession.Start(
            new OutHandoff(VideoAdapter.Ega, 2),
            (file, _) => file switch
            {
                "PLAYER2.U1" => player,
                "MAP.BIN" => map,
                "TCD.BIN" => layouts,
                "EGATOWN.BIN" => InteriorDataFixture.Tiles(VideoAdapter.Ega),
                _ => DungeonDataFixture.ReadAsset(file)
            },
            DungeonDataFixture.Clock);
        _ = InteriorDataFixture.EnterEmpty(session);
        if (courtier)
        {
            // A courtier east of the entry square.
            InteriorDataFixture.Actor(session, 0, 0x32, 20, 17, 500);
        }

        return session;
    }

    internal static void Word(byte[] bytes, int offset, int value) =>
        BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(offset), (short)value);
}
