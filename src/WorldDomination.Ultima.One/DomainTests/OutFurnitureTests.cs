using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.DomainTests.SyntheticParity;

namespace WorldDomination.Ultima.One.DomainTests;

/// <summary>
/// OUT screen furniture: the four-row scrolling message area (add3, ac0a), the prompt marker and caps (a3ea, a48c)
/// and the blinking cursor (c5bc, c655). Synthetic data only.
/// </summary>
public sealed class OutFurnitureTests
{
    private const int Data = 0xd680, CursorTable = 0x3a24;

    private static string T(int offset) => OutMessageFixture.Text(offset);

    [Fact]
    public void Snapshot_PendingAndOpenLines_ScrollTheNewestThreeAboveThePrompt()
    {
        // Arrange. ac0a prints a line and add3 scrolls: finished lines sit on rows 21 to 23, the open text on row 24.
        var area = new OutMessageArea();
        area.Line("one");
        area.Line("two");

        // Act.
        string[] rows = area.Snapshot(["three", "four"], "open");

        // Assert.
        rows.ShouldBe(["two", "three", "four", "open"]);
        area.Snapshot([], "").ShouldBe(["", "one", "two", ""]);
    }

    [Fact]
    public void Snapshot_TwentyNineCharacterLine_KeepsEveryCharacter()
    {
        // Arrange. add3 scrolls columns 0 to 29 and ac0a starts text at column 1, so 29 characters fit exactly.
        var area = new OutMessageArea();
        string full = new('x', 29);

        // Act.
        string[] rows = area.Snapshot([full], full);

        // Assert. The status labels start at column 31 (bdfb), after column 30 which only holds the cursor.
        rows[2].ShouldBe(full);
        rows[3].ShouldBe(full);
        OutMessageArea.ScrolledColumns.ShouldBe(30);
        (1 + OutMessageArea.TextColumns).ShouldBe(OutMessageArea.ScrolledColumns);
    }

    [Fact]
    public void Snapshot_LongLine_IsCutAtColumn29WhereTheTextAreaEnds()
    {
        // Arrange.
        var area = new OutMessageArea();

        // Act.
        string[] rows = area.Snapshot([new string('x', 40)], new string('y', 35));

        // Assert.
        rows[2].ShouldBe(new string('x', 29));
        rows[3].ShouldBe(new string('y', 29));
    }

    [Fact]
    public void MessageRows_RepeatedCommands_ScrollEachFinishedLineUp()
    {
        // Arrange.
        var session = Start();
        string[] first = [.. session.MessageRows];

        // Act.
        session.Pass();
        string[] one = [.. session.MessageRows];
        session.Pass();
        string[] two = [.. session.MessageRows];
        session.Pass();
        session.Pass();
        string[] four = [.. session.MessageRows];

        // Assert. 16c1 ends each line; the four rows keep the newest three above an empty prompt row.
        first.ShouldBe(["", "", "", ""]);
        one.ShouldBe(["", "", OutText.PassWord, ""]);
        two.ShouldBe(["", OutText.PassWord, OutText.PassWord, ""]);
        four.ShouldBe([OutText.PassWord, OutText.PassWord, OutText.PassWord, ""]);
    }

    [Fact]
    public void MessageRows_PromptAndTurnMessages_ShowTheMessagesAboveTheTypedLine()
    {
        // Arrange. Z) shows its title on the command line while it waits; T) away from a counter prints a line below Transact.
        var session = Start();
        session.Interact('Z').ShouldBeTrue();

        // Act and assert. cmd_ztats ends the Ztats line (ac0a); ab39 prints DS:19d2 on row 24 with the cursor after it.
        session.MessageRows[2].ShouldBe("Ztats");
        session.MessageRows[3].ShouldBe(OutText.ContinuePrompt);
        session.CursorCell.ShouldBe((1 + OutText.ContinuePrompt.Length, 24));
        session.Interact(' ').ShouldBeTrue();
        session.CursorCell.ShouldBe((1, 24));
    }

    [Fact]
    public void Notice_HostLine_JoinsTheMessagesLikeAnyOther()
    {
        // Arrange.
        var session = Start();

        // Act.
        session.Notice("host");

        // Assert.
        session.MessageRows.ShouldBe(["", "", "host", ""]);
    }

    [Fact]
    public void Caps_Overworld_HasOnlyThePromptMarker()
    {
        // Arrange and act.
        var session = Start();

        // Assert. 8ec3 draws a3ea at column 0, row 24 on every key poll.
        session.Caps.ShouldBe([new OutCap(0, 24, true)]);
    }

    [Fact]
    public void Caps_AfterCommands_PromptMarkersScrollUpWithTheirCommandLines()
    {
        // Arrange. add3 scrolls column 0 as well, so each command line keeps the marker it was typed after.
        var session = Start();
        session.Pass();

        // Act.
        session.Pass();

        // Assert. The first command has climbed to row 22 and the second is the finished line on row 23.
        session.Caps.ShouldBe([new OutCap(0, 22, true), new OutCap(0, 23, true), new OutCap(0, 24, true)]);
        session.MessageRows.ShouldBe(["", OutText.PassWord, OutText.PassWord, ""]);
    }

    [Fact]
    public void Caps_LinesPrintedAfterTheCommandLine_HaveNoMarker()
    {
        // Arrange. A line a command prints after its command line is finished by ac0a without a marker.
        var session = Start();
        session.Pass();

        // Act.
        session.Notice("host");

        // Assert. Row 22 is the command line (marked), row 23 the later line (not marked).
        session.Caps.ShouldBe([new OutCap(0, 22, true), new OutCap(0, 24, true)]);
    }

    [Fact]
    public void Caps_UnmarkedLineScrolledUp_StaysUnmarked()
    {
        // Arrange.
        var session = Start();
        session.Pass();
        session.Notice("host");

        // Act.
        session.Pass();

        // Assert. Rows 21 and 23 are command lines; row 22 is the unmarked later line.
        session.Caps.ShouldBe([new OutCap(0, 21, true), new OutCap(0, 23, true), new OutCap(0, 24, true)]);
    }

    [Fact]
    public void Caps_MarkersBeyondTheFourthRow_ScrollOffTheArea()
    {
        // Arrange.
        var session = Start();

        // Act.
        for (int i = 0; i < 6; i++)
        {
            session.Pass();
        }

        // Assert. Only the newest three lines remain above the prompt, each with its marker.
        session.Caps.ShouldBe([new OutCap(0, 21, true), new OutCap(0, 22, true), new OutCap(0, 23, true), new OutCap(0, 24, true)]);
    }

    [Fact]
    public void Caps_Dungeon_AddTheLevelAndFacingCaps()
    {
        // Arrange and act.
        var session = StartDungeon();

        // Assert. 4577 draws (15,0) and (26,0); 3cf3 draws (16,19) and (24,19).
        session.Caps.ShouldBe(
        [
            new OutCap(0, 24, true),
            new OutCap(0xf, 0, true),
            new OutCap(0x1a, 0, false),
            new OutCap(0x10, 0x13, true),
            new OutCap(0x18, 0x13, false)
        ]);
    }

    [Fact]
    public void Pixels_RightAndLeftCap_FollowTheGlyphLinesAndEdge()
    {
        // Act.
        var right = OutCaps.Pixels(true);
        var left = OutCaps.Pixels(false);

        // Assert. a3ea: glyph 0x10 in DS:3a72, lines (0,0)-(7,3) and (7,3)-(0,7) in DS:3a70, edge at x = 0 rows 1 to 6.
        right[0].ShouldBe(OutCapRole.Bright);
        right[3 * 8 + 7].ShouldBe(OutCapRole.Bright);
        right[7 * 8].ShouldBe(OutCapRole.Bright);
        right[2 * 8 + 1].ShouldBe(OutCapRole.Frame);
        right[8 + 0].ShouldBe(OutCapRole.Frame);
        right[7].ShouldBe(OutCapRole.Background);
        // a48c is the mirror image with the edge at x = 7.
        left[7].ShouldBe(OutCapRole.Bright);
        left[3 * 8].ShouldBe(OutCapRole.Bright);
        left[8 + 7].ShouldBe(OutCapRole.Frame);
        left[0].ShouldBe(OutCapRole.Background);
    }

    [Fact]
    public void CursorRows_Phase_ReadsEightBytesFromTheExecutable()
    {
        // Arrange. DS:3a24 holds four shapes of eight rows each.
        var session = Start(exe =>
        {
            for (int i = 0; i < 32; i++)
            {
                exe[Data + CursorTable + i] = (byte)(i + 1);
            }
        });

        // Act and assert.
        session.CursorRows(0).ShouldBe([1, 2, 3, 4, 5, 6, 7, 8]);
        session.CursorRows(3).ShouldBe([25, 26, 27, 28, 29, 30, 31, 32]);
        session.CursorRows(4).ShouldBe([1, 2, 3, 4, 5, 6, 7, 8]);
    }

    private static OutSession Start(Action<byte[]>? patch = null)
    {
        byte[] exe = DungeonDataFixture.Create();
        patch?.Invoke(exe);
        byte[] record = PlayerRecordFixture.Create();
        Word(record, 0xaa, 0);
        Word(record, 0x38, 1);
        var map = new byte[13104];
        map.AsSpan().Fill(0x11);
        return OutSession.Start(
            new(VideoAdapter.Ega, 2),
            (file, _) => file switch
            {
                "PLAYER2.U1" => record,
                "MAP.BIN" => map,
                "OUT.EXE" => exe,
                _ => DungeonDataFixture.ReadAsset(file)
            },
            DungeonDataFixture.Clock);
    }

    private static OutSession StartDungeon()
    {
        byte[] exe = DungeonDataFixture.Create(49, 48, 11);
        byte[] record = PlayerRecordFixture.Create();
        Word(record, 0x32, 0);
        Word(record, 0x34, 48);
        Word(record, 0x36, 11);
        Word(record, 0xb8, 48);
        Word(record, 0xba, 11);
        var session = OutSession.Start(new(VideoAdapter.Ega, 2), (file, _) => file switch
        {
            "PLAYER2.U1" => record,
            "OUT.EXE" => exe,
            _ => DungeonDataFixture.ReadAsset(file)
        }, DungeonDataFixture.Clock);
        session.EnterDungeon();
        return session;
    }

    private static void Word(byte[] bytes, int offset, int value) =>
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(offset), (ushort)value);
}
