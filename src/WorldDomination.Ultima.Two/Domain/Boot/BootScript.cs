namespace WorldDomination.Ultima.Two.Domain.Boot;

/// <summary>
/// The text, positions, picture names and wait lengths of the intro, the title menu and the demo, ported from <c>ULTIMAII.EXE</c> (inline text read from the
/// unmodified bytes). Each member names the address of its string. Evidence: docs/ultima2/exe/ULTIMAII-boot.md.
/// </summary>
public static class BootScript
{
    /// <summary>The rounds of <c>wait_intro</c> (<c>0688</c>: <c>MOV DX,0x6000</c>), each a <see cref="WaitDelayIndex"/> delay and one key poll.</summary>
    public const int IntroWaitRounds = 0x6000;

    /// <summary>The rounds of <c>wait_demo</c> (<c>068f</c>: <c>MOV DX,0xa000</c>).</summary>
    public const int DemoWaitRounds = 0xa000;

    /// <summary>The <c>delay_loop</c> index every wait round uses (<c>0696</c>: <c>MOV BX,0xa</c>).</summary>
    public const int WaitDelayIndex = 0x0a;

    /// <summary>The rounds after the intro picture (<c>0225</c>: <c>MOV SI,5</c>); keys are not read during them.</summary>
    public const int IntroHoldRounds = 5;

    /// <summary>The empty count loop before each hold round's delay (<c>0228</c>: <c>MOV DI,0x2c00</c>).</summary>
    public const int IntroHoldSpinCount = 0x2c00;

    /// <summary>The <c>delay_loop</c> index of each hold round (<c>022e</c>: <c>MOV BX,8</c>).</summary>
    public const int IntroHoldDelayIndex = 0x08;

    /// <summary>The first row of the two caption rows the demo clears between pictures (<c>538f</c>).</summary>
    public const int FirstCaptionRow = 0x17;

    /// <summary>The picture of intro page 3 (<c>0217</c>).</summary>
    public const string IntroPicture = "PICDRA";

    /// <summary>Intro page 1, <c>013f-0172</c>.</summary>
    public static IReadOnlyList<TextLine> IntroOrigin { get; } =
    [
        new TextLine(0x10, 0x0a, "ORIGIN"),
        new TextLine(0x0b, 0x0c, "PROUDLY PRESENTS"),
    ];

    /// <summary>Intro page 2, <c>0181-01fd</c>.</summary>
    public static IReadOnlyList<TextLine> IntroPartTwo { get; } =
    [
        new TextLine(0x10, 0x08, "PART ]["),
        new TextLine(0x09, 0x0a, "OF THE #1 BEST SELLING"),
        new TextLine(0x07, 0x0c, "FANTASY ROLE-PLAYING GAME"),
        new TextLine(0x0c, 0x0e, "BY LORD BRITISH"),
    ];

    /// <summary>The title screen and its menu, <c>0242-0389</c>.</summary>
    public static IReadOnlyList<TextLine> Title { get; } =
    [
        new TextLine(0x0f, 0x01, "ULTIMA ]["),
        new TextLine(0x10, 0x03, "REVENGE"),
        new TextLine(0x10, 0x05, "OF  THE"),
        new TextLine(0x0e, 0x07, "ENCHANTRESS"),
        new TextLine(0x06, 0x16, "(C)-1983,1989 BY LORD BRITISH"),
        new TextLine(0x0f, 0x17, "AND ORIGIN"),
        new TextLine(0x05, 0x0b, "TYPE -"),
        new TextLine(0x06, 0x0d, "'D' - FOR A DEMONSTRATION"),
        new TextLine(0x06, 0x0f, "'P' - PLAY A GAME OF ULTIMA ]["),
        new TextLine(0x06, 0x11, "'C' - CREATE A NEW CHARACTER"),
        new TextLine(0x05, 0x13, "CHOICE:"),
    ];

    /// <summary>The port's version footer on the title screen (port addition, #307): row 24, centred, drawn before <see cref="Title"/> so the cursor still ends after <c>CHOICE:</c>.</summary>
    /// <param name="version">The release version, such as <c>0.1.0</c> (the release tag without its v).</param>
    /// <returns>The line.</returns>
    public static TextLine VersionFooter(string version)
    {
        string text = $"VERSION {version}".ToUpperInvariant();
        return new TextLine(Math.Max(0, (40 - text.Length) / 2), 0x18, text);
    }

    /// <summary>
    /// The five demo scenes, <c>03af-0685</c>. A sixth scene (<c>PICCAS</c>, <c>04a8-0518</c>) is jumped over by <c>04a6</c> and no file for it exists: it is dead code
    /// and is not ported.
    /// </summary>
    public static IReadOnlyList<DemoScene> DemoScenes { get; } =
    [
        new DemoScene("PICOUT", new TextLine(0, 0x17, "        BATTLE STRANGE CREATURES"), new TextLine(0, 0x18, "      ACROSS THE FACE OF THE EARTH")),
        new DemoScene("PICTWN", new TextLine(0, 0x17, "   SEARCH FOR CLUES IN CARELESS WORDS"), new TextLine(2, 0x18, "      SPOKEN AT THE LOCAL PUB")),
        new DemoScene("PICDNG", new TextLine(0, 0x17, "   TRAVERSE DEEP DARK DEADLY DUNGEONS"), new TextLine(1, 0x18, "      AND TALL TERRIFYING TOWERS")),
        new DemoScene("PICSPA", new TextLine(0, 0x17, "      TRAVEL THROUGHOUT THE GALAXY"), new TextLine(1, 0x18, "  TO THE PLANETS OF OUR SOLAR SYSTEM")),
        new DemoScene("PICMIN", new TextLine(0, 0x17, "   AND CONQUER TIME ITSELF TO BATTLE"), new TextLine(8, 0x18, "MINAX THE ENCHANTRESS")),
    ];

    /// <summary>The message when <c>PLAYER</c> holds no character (<c>07b4</c>-<c>07c6</c>), at column 10, row 12 (the same cursor as the read, <c>0767</c>-<c>0773</c>).</summary>
    public static TextLine NoCharacter { get; } = new(0x0a, 0x0c, "NO CHARACTER ON DISK");

    /// <summary>The cursor column of the <c>C</c> read (<c>5403</c>-<c>5407</c>).</summary>
    public const int CreateReadColumn = 0x06;

    /// <summary>The cursor row of the <c>C</c> read (<c>5409</c>-<c>540d</c>).</summary>
    public const int CreateReadRow = 0x0c;

    /// <summary>First line of the refusal when <c>PLAYER</c> already holds a character (<c>5459</c>-<c>5468</c>, text <c>546b</c>).</summary>
    public static TextLine NotABlank { get; } = new(0x0e, 0x0b, "NOT A BLANK");

    /// <summary>Second line of that refusal (<c>5477</c>-<c>5486</c>, text <c>5489</c>); the game then hangs at <c>5a64</c>.</summary>
    public static TextLine PlayerDisk { get; } = new(0x0e, 0x0d, "PLAYER DISK");

    /// <summary>The text of the failed file open (<c>531b</c>), printed from the cursor: a CR and 15 spaces first.</summary>
    public const string WrongDisk = "\r               WRONG DISK";
}
