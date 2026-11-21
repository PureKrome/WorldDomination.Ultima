using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.One.DomainTests;

public class LauncherTests
{
    [Fact]
    public void RejectsWrongLayoutTruncatedDataAndInvalidRowPointers()
    {
        var valid = TestExecutable();
        Assert.Throws<InvalidDataException>(() => LauncherAssets.Read("not an executable"u8));
        Assert.Throws<InvalidDataException>(() => LauncherAssets.Read(valid.AsSpan(0, 0x4000)));
        Assert.Throws<InvalidDataException>(() => LauncherAssets.Read(valid.AsSpan(0, 0x8000)));

        WriteWord(valid, 0x40d0 + 0x4320, 0xffff);
        Assert.Throws<InvalidDataException>(() => LauncherAssets.Read(valid));
    }

    [Fact]
    public void FizzleUsesOriginalSplitAndFixupAndTitleUsesCurtainSplit()
    {
        var session = Start();
        NextPhase(session, LauncherPhase.LogoPause);

        Assert.Equal(9, Pixel(session, 89, 51));
        Assert.Equal(9, Pixel(session, 218, 20)); // Last pixel of the left table.
        Assert.Equal(9, Pixel(session, 219, 20)); // First pixel of the right table.
        Assert.Equal(0, Pixel(session, 218, 83)); // Fizzle only covers 62 rows.

        NextPhase(session, LauncherPhase.Presents);
        NextPhase(session, LauncherPhase.FirstIntro);
        session.PressKey();
        session.Tick();
        Assert.Equal(LauncherPhase.Curtain, session.Phase);
        session.Tick();
        Assert.Equal(9, Pixel(session, 218, 20));
        Assert.Equal(0, Pixel(session, 219, 20));
        Assert.Equal(9, Pixel(session, 218, 83)); // Curtain paints both ends before the middle.
    }

    [Fact]
    public void PressDuringCaptionWaitIsConsumedAtFirstTextPoll()
    {
        var session = Start();
        NextPhase(session, LauncherPhase.LogoPause);
        session.PressKey();
        Advance(session, 4);
        Assert.Empty(session.Text);
        session.Tick();
        Assert.Single(session.Text);
        Advance(session, 44);
        Assert.Equal(LauncherPhase.Presents, session.Phase);
        session.Tick();
        Assert.Equal(LauncherPhase.FirstIntro, session.Phase);
        Assert.Equal(3, session.Text.Count);
        session.Tick();
        Assert.Equal(LauncherPhase.Curtain, session.Phase);
    }

    [Fact]
    public void CreditsWaitSixtyTicksAndTheHandoffPreservesTheOriginalArgument()
    {
        var session = Start(originalArgument: "c-custom");
        session.PressKey();
        NextPhase(session, LauncherPhase.Curtain);
        NextPhase(session, LauncherPhase.Credits);
        Assert.Equal(4, session.Text.Count);
        Assert.All(session.Text, line => Assert.Equal(3, line.Color));

        session.PressKey();
        Advance(session, 59);
        Assert.Null(session.Handoff);
        session.Tick();
        Assert.Equal(new GenHandoff(VideoAdapter.Cga, "c-custom"), session.Handoff);
        Assert.False(session.Tick());
    }

    [Fact]
    public void CgaCastleDecodesInterleavedRowsAndPollsAfterTheFlagDelay()
    {
        var bytes = new byte[16_384];
        bytes[0] = 0b_01_10_11_00;
        bytes[0x2000] = 0b_11_00_10_01;
        var session = Start(VideoAdapter.Cga, castle: bytes);
        NextPhase(session, LauncherPhase.Castle);
        Assert.Equal(new byte[] { 1, 2, 3, 0 }, session.Pixels[..4].ToArray());
        Assert.Equal(new byte[] { 3, 0, 2, 1 }, session.Pixels.Slice(320, 4).ToArray());

        session.PressKey();
        Advance(session, 2);
        Assert.Equal(LauncherPhase.Castle, session.Phase);
        session.Tick();
        Assert.Equal(LauncherPhase.Curtain, session.Phase);
    }

    [Theory]
    [InlineData(VideoAdapter.Ega)]
    [InlineData(VideoAdapter.Tandy)]
    public void PackedCastleAnimatesFlagsAndRestoresPaletteAfterOneHundredFrames(VideoAdapter adapter)
    {
        var bytes = new byte[32_000];
        bytes[160] = 0xab;
        var session = Start(adapter, castle: bytes);
        int normalBlue = session.Palette[1];
        NextPhase(session, LauncherPhase.FirstIntro);
        Advance(session, 74);
        Assert.Equal(LauncherPhase.FirstIntro, session.Phase);
        session.Tick();
        Assert.Equal(LauncherPhase.SecondIntro, session.Phase);
        Advance(session, 74);
        Assert.Equal(LauncherPhase.SecondIntro, session.Phase);
        session.Tick();
        Assert.Equal(LauncherPhase.Castle, session.Phase);
        Assert.Equal(0xFFFFFF, session.Palette[1]);
        Assert.Equal(10, Pixel(session, 0, 1));
        Assert.Equal(11, Pixel(session, 1, 1));

        Advance(session, 3);
        // Seed zero starts with sprite indices 1, 1, 2, 1.
        Assert.Equal(10, Pixel(session, 124, 55));
        Assert.Equal(10, Pixel(session, 197, 55));
        Advance(session, 3);
        Assert.Equal(11, Pixel(session, 124, 55));
        Assert.Equal(10, Pixel(session, 125, 55));
        Assert.Equal(10, Pixel(session, 197, 55));
        Advance(session, 293);
        Assert.Equal(LauncherPhase.Castle, session.Phase);
        session.Tick();
        Assert.Equal(LauncherPhase.Fizzle, session.Phase);
        Assert.Equal(normalBlue, session.Palette[1]);
        Assert.Equal(0, Pixel(session, 125, 55));
    }

    [Fact]
    public void LoadingRemainsOnScreenUntilTheSelectedCastleCanBeDecoded()
    {
        var session = new LauncherSession(LauncherAssets.Read(TestExecutable()), VideoAdapter.Ega, "C");
        Assert.Equal(3, session.Text.Count);
        Assert.Equal(2, Pixel(session, 112, 58));
        var ex = Assert.Throws<InvalidDataException>(() => session.Start(new byte[32_000]));
        Assert.Contains("CASTLE.4", ex.Message);
        Assert.Equal(LauncherPhase.Loading, session.Phase);
        session.Start(new byte[16_384]);
        Assert.Equal(LauncherPhase.Fizzle, session.Phase);
        Assert.Empty(session.Text);
    }

    private static byte[] TestExecutable()
    {
        const int ds = 0x40d0;
        var bytes = new byte[ds + 0x4a00];
        "MZ"u8.CopyTo(bytes);
        WriteWord(bytes, 8, 0x20);
        new byte[] { 0xB8, 0xED, 0x03, 0x8E, 0xD8 }.CopyTo(bytes, 0x200);
        for (int y = 0; y < 64; y++)
        {
            WriteWord(bytes, ds + 0x3262 + y * 2, 0x1000);
            WriteWord(bytes, ds + 0x4320 + y * 2, 0x1100);
        }
        bytes.AsSpan(ds + 0x1000, 199).Fill((byte)' ');
        bytes.AsSpan(ds + 0x1100, 76).Fill((byte)' ');
        bytes[ds + 0x1000 + 198] = (byte)'*';
        bytes[ds + 0x1100] = (byte)'*';

        for (int frame = 0; frame < 3; frame++)
            bytes[ds + 0x124 + 0x40 * frame + frame] = 1;
        WriteWord(bytes, ds + 0x43b4, 0xCA0);
        bytes[ds + 0x49aa + 1] = 1;
        bytes[ds + 0x49bc + 1] = 0x3f;
        foreach (int offset in new[] { 0x26e, 0x277, 0x291, 0x453e, 0x44b2, 0x44cf, 0x44ec, 0x4509, 0x4524, 0x43c0, 0x43e7, 0x440a, 0x441f })
            "Fixture"u8.CopyTo(bytes.AsSpan(ds + offset));
        return bytes;
    }

    private static void WriteWord(byte[] bytes, int offset, ushort value) =>
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(offset), value);

    private static LauncherSession Start(VideoAdapter adapter = VideoAdapter.Ega, string? originalArgument = null, byte[]? castle = null)
    {
        var session = new LauncherSession(LauncherAssets.Read(TestExecutable()), adapter, originalArgument);
        session.Start(castle ?? new byte[session.Adapter == VideoAdapter.Cga ? 16_384 : 32_000]);
        return session;
    }

    private static byte Pixel(LauncherSession session, int x, int y) => session.Pixels[y * 320 + x];

    private static void Advance(LauncherSession session, int ticks)
    {
        for (int i = 0; i < ticks; i++)
            session.Tick();
    }

    private static void NextPhase(LauncherSession session, LauncherPhase expected)
    {
        for (int i = 0; i < 500 && session.Phase != expected; i++)
            session.Tick();
        Assert.Equal(expected, session.Phase);
    }
}
