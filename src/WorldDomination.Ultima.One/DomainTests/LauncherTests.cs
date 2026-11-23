using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.One.DomainTests;

public class LauncherTests
{
    [Fact]
    public void Read_WrongLayoutTruncatedOrInvalidRowPointers_ThrowsInvalidDataException()
    {
        // Arrange.
        var valid = TestExecutable();
        var invalidRowPointers = TestExecutable();
        WriteWord(invalidRowPointers, 0x40d0 + 0x4320, 0xffff);

        // Act.
        var notExecutable = Record.Exception(() => LauncherAssets.Read("not an executable"u8));
        var truncatedEarly = Record.Exception(() => LauncherAssets.Read(valid.AsSpan(0, 0x4000)));
        var truncatedLate = Record.Exception(() => LauncherAssets.Read(valid.AsSpan(0, 0x8000)));
        var badRows = Record.Exception(() => LauncherAssets.Read(invalidRowPointers));

        // Assert.
        notExecutable.ShouldBeOfType<InvalidDataException>();
        truncatedEarly.ShouldBeOfType<InvalidDataException>();
        truncatedLate.ShouldBeOfType<InvalidDataException>();
        badRows.ShouldBeOfType<InvalidDataException>();
    }

    [Fact]
    public void Tick_FizzleAndCurtain_UseOriginalSplitAndFixup()
    {
        // Arrange.
        var session = Start();
        NextPhase(session, LauncherPhase.LogoPause);

        // Act.
        var fizzle = new[] { Pixel(session, 89, 51), Pixel(session, 218, 20), Pixel(session, 219, 20), Pixel(session, 218, 83) };
        NextPhase(session, LauncherPhase.Presents);
        NextPhase(session, LauncherPhase.FirstIntro);
        session.PressKey(DosKey.Enter);
        session.Tick();
        var phaseAfterKey = session.Phase;
        session.Tick();
        var curtain = new[] { Pixel(session, 218, 20), Pixel(session, 219, 20), Pixel(session, 218, 83) };

        // Assert.
        fizzle[0].ShouldBe((byte)9);
        fizzle[1].ShouldBe((byte)9); // Last pixel of the left table.
        fizzle[2].ShouldBe((byte)9); // First pixel of the right table.
        fizzle[3].ShouldBe((byte)0); // Fizzle only covers 62 rows.
        phaseAfterKey.ShouldBe(LauncherPhase.Curtain);
        curtain[0].ShouldBe((byte)9);
        curtain[1].ShouldBe((byte)0);
        curtain[2].ShouldBe((byte)9); // Curtain paints both ends before the middle.
    }

    [Theory]
    [InlineData(0x0d, 0, true)]
    [InlineData(0x20, 0, true)]
    [InlineData(0, 0x4b, true)]
    [InlineData(0, 0x4d, true)]
    [InlineData(0, 0x48, true)]
    [InlineData(0, 0x50, true)]
    [InlineData(0, 0x3b, true)]
    [InlineData(0, 0x44, true)]
    [InlineData(0, 0x3a, false)]
    [InlineData(0, 0x45, false)]
    [InlineData(0, 0x47, false)]
    [InlineData(0, 0x49, false)]
    [InlineData(0, 0x52, false)]
    [InlineData(0, 0x00, false)]
    public void IsAccepted_FollowsPollKeyFilter(int ascii, int scan, bool expected)
    {
        // Arrange.
        var key = new DosKey((byte)ascii, (byte)scan);

        // Act.
        bool accepted = key.IsAccepted;

        // Assert.
        accepted.ShouldBe(expected);
    }

    [Fact]
    public void PressKey_IgnoredExtendedKey_DoesNotSkipIntro()
    {
        // Arrange.
        var session = Start();
        NextPhase(session, LauncherPhase.FirstIntro);

        // Act.
        session.PressKey(new DosKey(0, 0x47));
        session.Tick();
        var afterIgnored = session.Phase;
        session.PressKey(new DosKey(0, 0x3b));
        session.Tick();

        // Assert.
        afterIgnored.ShouldBe(LauncherPhase.FirstIntro);
        session.Phase.ShouldBe(LauncherPhase.Curtain);
    }

    [Fact]
    public void PressKey_DuringCaptionWait_IsConsumedAtFirstTextPoll()
    {
        // Arrange.
        var session = Start();
        NextPhase(session, LauncherPhase.LogoPause);

        // Act.
        session.PressKey(DosKey.Enter);
        Advance(session, 4);
        int textDuringWait = session.Text.Count;
        session.Tick();
        int textAtFirstPoll = session.Text.Count;
        Advance(session, 44);
        var phaseAfterWait = session.Phase;
        session.Tick();
        var firstIntroPhase = session.Phase;
        int firstIntroText = session.Text.Count;
        session.Tick();

        // Assert.
        textDuringWait.ShouldBe(0);
        textAtFirstPoll.ShouldBe(1);
        phaseAfterWait.ShouldBe(LauncherPhase.Presents);
        firstIntroPhase.ShouldBe(LauncherPhase.FirstIntro);
        firstIntroText.ShouldBe(3);
        session.Phase.ShouldBe(LauncherPhase.Curtain);
    }

    [Fact]
    public void Tick_CreditsAfterSixtyTicks_HandsOffWithOriginalArgument()
    {
        // Arrange.
        var session = Start(originalArgument: "c-custom");
        session.PressKey(DosKey.Enter);
        NextPhase(session, LauncherPhase.Curtain);
        NextPhase(session, LauncherPhase.Credits);
        var creditLines = session.Text.ToList();

        // Act.
        session.PressKey(DosKey.Enter);
        Advance(session, 59);
        var handoffBeforeLastTick = session.Handoff;
        session.Tick();
        bool changedAfterHandoff = session.Tick();

        // Assert.
        creditLines.Count.ShouldBe(4);
        creditLines.ShouldAllBe(line => line.Color == 3);
        handoffBeforeLastTick.ShouldBeNull();
        session.Handoff.ShouldBe(new GenHandoff(VideoAdapter.Cga, "c-custom"));
        changedAfterHandoff.ShouldBeFalse();
    }

    [Fact]
    public void Tick_CgaCastle_DecodesInterleavedRowsAndPollsAfterFlagDelay()
    {
        // Arrange.
        var bytes = new byte[16_384];
        bytes[0] = 0b_01_10_11_00;
        bytes[0x2000] = 0b_11_00_10_01;
        var session = Start(VideoAdapter.Cga, castle: bytes);

        // Act.
        NextPhase(session, LauncherPhase.Castle);
        byte[] firstRow = session.Pixels[..4].ToArray();
        byte[] interleavedRow = session.Pixels.Slice(320, 4).ToArray();
        session.PressKey(DosKey.Enter);
        Advance(session, 2);
        var phaseDuringDelay = session.Phase;
        session.Tick();

        // Assert.
        firstRow.ShouldBe(new byte[] { 1, 2, 3, 0 });
        interleavedRow.ShouldBe(new byte[] { 3, 0, 2, 1 });
        phaseDuringDelay.ShouldBe(LauncherPhase.Castle);
        session.Phase.ShouldBe(LauncherPhase.Curtain);
    }

    [Theory]
    [InlineData(VideoAdapter.Ega)]
    [InlineData(VideoAdapter.Tandy)]
    public void Tick_PackedCastle_AnimatesFlagsAndRestoresPaletteAfterOneHundredFrames(VideoAdapter adapter)
    {
        // Arrange.
        var bytes = new byte[32_000];
        bytes[160] = 0xab;
        var session = Start(adapter, castle: bytes);
        int normalBlue = session.Palette[1];
        NextPhase(session, LauncherPhase.FirstIntro);

        // Act.
        Advance(session, 74);
        var phaseBeforeFirstIntroEnds = session.Phase;
        session.Tick();
        var secondIntroPhase = session.Phase;
        Advance(session, 74);
        var phaseBeforeSecondIntroEnds = session.Phase;
        session.Tick();
        var castlePhase = session.Phase;
        int castleBlue = session.Palette[1];
        var firstFlagPixels = new[] { Pixel(session, 0, 1), Pixel(session, 1, 1) };
        Advance(session, 3);
        // Seed zero starts with sprite indices 1, 1, 2, 1.
        var firstFrame = new[] { Pixel(session, 124, 55), Pixel(session, 197, 55) };
        Advance(session, 3);
        var secondFrame = new[] { Pixel(session, 124, 55), Pixel(session, 125, 55), Pixel(session, 197, 55) };
        Advance(session, 293);
        var phaseBeforeFizzle = session.Phase;
        session.Tick();

        // Assert.
        phaseBeforeFirstIntroEnds.ShouldBe(LauncherPhase.FirstIntro);
        secondIntroPhase.ShouldBe(LauncherPhase.SecondIntro);
        phaseBeforeSecondIntroEnds.ShouldBe(LauncherPhase.SecondIntro);
        castlePhase.ShouldBe(LauncherPhase.Castle);
        castleBlue.ShouldBe(0xFFFFFF);
        firstFlagPixels.ShouldBe(new byte[] { 10, 11 });
        firstFrame.ShouldBe(new byte[] { 10, 10 });
        secondFrame.ShouldBe(new byte[] { 11, 10, 10 });
        phaseBeforeFizzle.ShouldBe(LauncherPhase.Castle);
        session.Phase.ShouldBe(LauncherPhase.Fizzle);
        session.Palette[1].ShouldBe(normalBlue);
        Pixel(session, 125, 55).ShouldBe((byte)0);
    }

    [Fact]
    public void Start_CastleCannotBeDecoded_RemainsLoading()
    {
        // Arrange.
        var session = new LauncherSession(LauncherAssets.Read(TestExecutable()), VideoAdapter.Ega, "C");
        int loadingText = session.Text.Count;
        byte loadingPixel = Pixel(session, 112, 58);

        // Act.
        var ex = Should.Throw<InvalidDataException>(() => session.Start(new byte[16_191]));
        var phaseAfterFailure = session.Phase;
        session.Start(new byte[16_192]);

        // Assert.
        loadingText.ShouldBe(3);
        loadingPixel.ShouldBe((byte)2);
        ex.Message.ShouldContain("CASTLE.4");
        phaseAfterFailure.ShouldBe(LauncherPhase.Loading);
        session.Phase.ShouldBe(LauncherPhase.Fizzle);
        session.Text.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(VideoAdapter.Cga, 16_192)]
    [InlineData(VideoAdapter.Ega, 32_000)]
    public void DecodeCastle_PaddedPicture_IgnoresTrailingBytes(VideoAdapter adapter, int used)
    {
        // Arrange.
        var padded = new byte[used + 600];
        padded[used - 1] = 3;
        padded.AsSpan(used).Fill(255);

        // Act.
        var pixels = LauncherAssets.DecodeCastle(padded, adapter);

        // Assert.
        pixels.Length.ShouldBe(320 * 200);
        pixels[^1].ShouldBe((byte)3);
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
        {
            bytes[ds + 0x124 + 0x40 * frame + frame] = 1;
        }

        bytes[ds + 0x49aa + 1] = 1;
        bytes[ds + 0x49bc + 1] = 0x3f;
        foreach (int offset in new[] { 0x26e, 0x277, 0x291, 0x453e, 0x44b2, 0x44cf, 0x44ec, 0x4509, 0x4524, 0x43c0, 0x43e7, 0x440a, 0x441f })
        {
            "Fixture"u8.CopyTo(bytes.AsSpan(ds + offset));
        }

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
        {
            session.Tick();
        }
    }

    private static void NextPhase(LauncherSession session, LauncherPhase expected)
    {
        for (int i = 0; i < 500 && session.Phase != expected; i++)
        {
            session.Tick();
        }

        session.Phase.ShouldBe(expected);
    }
}
