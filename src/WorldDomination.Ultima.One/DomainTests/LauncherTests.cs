using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.One.DomainTests;

public class LauncherTests
{
    [Fact]
    public void LogoPixel_SplitsBetweenLeftAndRightTablesAtOriginalColumn()
    {
        // Arrange.
        var rows = Enumerable.Range(0, LauncherAssets.LogoRows).ToArray();

        // Act.
        var fizzleLeft = rows.Select(row => LauncherAssets.LogoPixel(row, 198, fizzle: true));
        var fizzleRight = rows.Select(row => LauncherAssets.LogoPixel(row, 199, fizzle: true));
        var curtainRight = rows.Select(row => LauncherAssets.LogoPixel(row, 198, fizzle: false));

        // Assert.
        LauncherData.LogoLeft.Length.ShouldBe(64);
        LauncherData.LogoRight.Length.ShouldBe(64);
        LauncherData.LogoLeft.ShouldAllBe(row => row.Length == 199);
        LauncherData.LogoRight.ShouldAllBe(row => row.Length == 76);
        fizzleLeft.ShouldBe(rows.Select(row => LauncherData.LogoLeft[row][198] == '*'));
        fizzleRight.ShouldBe(rows.Select(row => LauncherData.LogoRight[row][0] == '*'));
        curtainRight.ShouldBe(rows.Select(row => LauncherData.LogoRight[row][0] == '*'));
        LauncherAssets.LogoPixel(1, 274, fizzle: false).ShouldBeFalse(); // The NUL terminator is never lit.
    }

    [Fact]
    public void Tick_FizzleAndCurtain_UseOriginalSplitAndFixup()
    {
        // Arrange.
        var session = Start();
        NextPhase(session, LauncherPhase.LogoPause);

        // Act.
        var fizzle = new[] { Pixel(session, 89, 51), Pixel(session, 218, 21), Pixel(session, 219, 21), Pixel(session, 219, 71) };
        NextPhase(session, LauncherPhase.Presents);
        NextPhase(session, LauncherPhase.FirstIntro);
        session.PressKey(DosKey.Enter);
        session.Tick();
        var phaseAfterKey = session.Phase;
        session.Tick();
        var curtain = new[] { Pixel(session, 218, 21), Pixel(session, 219, 71), Pixel(session, 218, 81) };
        NextPhase(session, LauncherPhase.Credits);
        byte middle = Pixel(session, 219, 71);

        // Assert.
        fizzle[0].ShouldBe((byte)9); // Cell zero is unreachable in the LFSR and is plotted explicitly.
        fizzle[1].ShouldBe((byte)9); // Last pixel of the left table.
        fizzle[2].ShouldBe((byte)9); // First pixel of the right table.
        fizzle[3].ShouldBe((byte)0); // Fizzle reads the right table from column 199, the curtain from 198.
        phaseAfterKey.ShouldBe(LauncherPhase.Curtain);
        curtain[0].ShouldBe((byte)9);
        curtain[1].ShouldBe((byte)0);
        curtain[2].ShouldBe((byte)9); // Curtain paints both ends before the middle.
        middle.ShouldBe((byte)9);
    }

    [Fact]
    public void Palette_MatchesPortedRegisters()
    {
        // Arrange.
        var session = Start(VideoAdapter.Ega);

        // Act.
        var normal = session.Palette.ToArray();
        var castle = LauncherAssets.Palette(VideoAdapter.Ega, castle: true).ToArray();

        // Assert.
        normal[1].ShouldBe(0x0000AA);
        normal[15].ShouldBe(0xFFFFFF);
        castle[1].ShouldBe(0x005555); // DS:49BC register 0x18.
        castle[3].ShouldBe(0xFFFFFF);
    }

    [Fact]
    public void Text_UsesPortedDosLines()
    {
        // Arrange.
        var session = Start();

        // Act.
        var loading = new LauncherSession(VideoAdapter.Ega).Text.Select(line => (line.Column, line.Row, line.Value)).ToArray();

        // Assert.
        loading.ShouldBe(
        [
            (16, 8, "Ultima I"),
            (8, 11, "The First Age of Darkness"),
            (0, 21, "Copyright (C) 1987 Origin Systems, Inc."),
        ]);
        session.Text.ShouldBeEmpty();
        LauncherData.FirstIntro[1].Value.ShouldBe("   selling personal computer");
        LauncherData.InitialRandomSeed.ShouldBe((ushort)0);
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
        var firstFrame = new[] { FlagBlock(session, 123), FlagBlock(session, 196) };
        Advance(session, 3);
        var secondFrame = new[] { FlagBlock(session, 123), FlagBlock(session, 196) };
        Advance(session, 293);
        var phaseBeforeFizzle = session.Phase;
        session.Tick();

        // Assert.
        phaseBeforeFirstIntroEnds.ShouldBe(LauncherPhase.FirstIntro);
        secondIntroPhase.ShouldBe(LauncherPhase.SecondIntro);
        phaseBeforeSecondIntroEnds.ShouldBe(LauncherPhase.SecondIntro);
        castlePhase.ShouldBe(LauncherPhase.Castle);
        castleBlue.ShouldBe(0x005555);
        firstFlagPixels.ShouldBe(new byte[] { 10, 11 });
        firstFrame.ShouldBe([ExpectedFlag(1), ExpectedFlag(1)]);
        secondFrame.ShouldBe([ExpectedFlag(2), ExpectedFlag(1)]);
        phaseBeforeFizzle.ShouldBe(LauncherPhase.Castle);
        session.Phase.ShouldBe(LauncherPhase.Fizzle);
        session.Palette[1].ShouldBe(normalBlue);
        Pixel(session, 125, 55).ShouldBe((byte)0);
    }

    [Fact]
    public void Start_CastleCannotBeDecoded_RemainsLoading()
    {
        // Arrange.
        var session = new LauncherSession(VideoAdapter.Ega, "C");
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

    private static LauncherSession Start(VideoAdapter adapter = VideoAdapter.Ega, string? originalArgument = null, byte[]? castle = null)
    {
        var session = new LauncherSession(adapter, originalArgument);
        session.Start(castle ?? new byte[session.Adapter == VideoAdapter.Cga ? 16_384 : 32_000]);
        return session;
    }

    private static byte[] FlagBlock(LauncherSession session, int x0) =>
        [.. Enumerable.Range(0, 49).Select(i => Pixel(session, x0 + i % 7, 55 + i / 7))];

    // The ported 8x8 frames (DS:0124) drawn as 7x7 with EGA colours 10 (lit) and 11 (clear).
    private static byte[] ExpectedFlag(int frame) =>
        [.. Enumerable.Range(0, 49).Select(i => LauncherAssets.FlagPixel(frame, i % 7, i / 7) ? (byte)10 : (byte)11)];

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
