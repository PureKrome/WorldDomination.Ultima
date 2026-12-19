using WorldDomination.Ultima.Two.Domain.Boot;
using WorldDomination.Ultima.Two.Domain.Bugs;
using WorldDomination.Ultima.Two.Domain.Creation;
using WorldDomination.Ultima.Two.Domain.Saves;

namespace WorldDomination.Ultima.Two.DomainTests;

public sealed class BootSessionTests
{
    private const byte Esc = BootSession.Escape;

    private readonly FakePlayerFile _file = new();

    private BootSession NewSession() => new(_file, new GameSpeed());

    private static void Rounds(BootSession session, int count)
    {
        for (int i = 0; i < count; i++)
        {
            session.Step(null);
        }
    }

    private static void Press(BootSession session, string keys)
    {
        foreach (char c in keys)
        {
            session.Step((byte)c);
        }
    }

    private static BootSession ToTitle(FakePlayerFile file)
    {
        var session = new BootSession(file, new GameSpeed());
        session.Step(Esc);
        return session;
    }

    private static PlayerRecord Character(string name, ushort speed = 0x00ff)
    {
        var bytes = new byte[PlayerRecord.RecordSize];
        System.Text.Encoding.ASCII.GetBytes(name).CopyTo(bytes, 0);
        bytes[0x3e] = (byte)(speed & 0xff);
        bytes[0x3f] = (byte)(speed >> 8);
        PlayerRecord.TryRead(bytes, out var record);
        return record!;
    }

    private static PlayerRecord Blank(ushort speed)
    {
        var bytes = new byte[PlayerRecord.RecordSize];
        bytes[0x3e] = (byte)(speed & 0xff);
        bytes[0x3f] = (byte)(speed >> 8);
        PlayerRecord.TryRead(bytes, out var record);
        return record!;
    }

    [Fact]
    public void Constructor_Start_ShowsTheFirstIntroPageAndResetsTheSpeed()
    {
        // Arrange and act.
        var session = NewSession();

        // Assert.
        session.Phase.ShouldBe(BootPhase.IntroOrigin);
        session.Mode.ShouldBe(DisplayMode.Text);
        session.DemoFlag.ShouldBeFalse();
        session.Speed.Value.ShouldBe(GameSpeed.ResetValue);
        session.Screen.RowText(10).Substring(16, 6).ShouldBe("ORIGIN");
        session.Screen.RowText(12).Substring(11, 16).ShouldBe("PROUDLY PRESENTS");
        session.DelayIndex.ShouldBe(0x0a);
    }

    [Fact]
    public void Constructor_NullArguments_Throw()
    {
        // Arrange and act.
        var file = Record.Exception(() => new BootSession(null!, new GameSpeed()));
        var speed = Record.Exception(() => new BootSession(_file, null!));

        // Assert.
        file.ShouldBeOfType<ArgumentNullException>();
        speed.ShouldBeOfType<ArgumentNullException>();
    }

    [Fact]
    public void Step_FirstPageWaits0x6000RoundsThenPollsOnceWithoutDelay()
    {
        // Arrange.
        var session = NewSession();

        // Act.
        Rounds(session, BootScript.IntroWaitRounds - 1);
        var beforeLast = session.Phase;
        session.Step(null);

        // Assert.
        beforeLast.ShouldBe(BootPhase.IntroOrigin);
        session.Phase.ShouldBe(BootPhase.IntroOriginPoll);
        session.DelayIndex.ShouldBeNull();
    }

    [Fact]
    public void Step_ThroughBothTextPages_ReachesThePictureAndTheHold()
    {
        // Arrange.
        var session = NewSession();

        // Act.
        Rounds(session, BootScript.IntroWaitRounds + 1);
        var second = (session.Phase, session.Screen.RowText(8).Substring(16, 7), session.Screen.RowText(14).Substring(12, 15));
        Rounds(session, BootScript.IntroWaitRounds + 1);
        var third = (session.Phase, session.Mode, session.Picture);
        Rounds(session, BootScript.IntroWaitRounds);

        // Assert.
        second.ShouldBe((BootPhase.IntroPartTwo, "PART ][", "BY LORD BRITISH"));
        third.ShouldBe((BootPhase.IntroPicture, DisplayMode.Cga, "PICDRA"));
        session.Phase.ShouldBe(BootPhase.IntroHold);
        session.DelayIndex.ShouldBe(8);
    }

    [Fact]
    public void Step_PageTwoText_IsAtTheOriginalPositions()
    {
        // Arrange.
        var session = NewSession();

        // Act.
        Rounds(session, BootScript.IntroWaitRounds + 1);

        // Assert.
        session.Screen.RowText(10).Substring(9, 22).ShouldBe("OF THE #1 BEST SELLING");
        session.Screen.RowText(12).Substring(7, 25).ShouldBe("FANTASY ROLE-PLAYING GAME");
    }

    [Fact]
    public void Step_EscapeDuringAWait_GoesToTheTitle()
    {
        // Arrange.
        var session = NewSession();
        Rounds(session, 10);

        // Act.
        session.Step(Esc);

        // Assert.
        session.Phase.ShouldBe(BootPhase.Title);
        session.Screen.RowText(1).Substring(15, 9).ShouldBe("ULTIMA ][");
    }

    [Fact]
    public void Step_AnotherKeyDuringAWait_DoesNotSkipThePage()
    {
        // Arrange.
        var session = NewSession();

        // Act.
        session.Step((byte)' ');

        // Assert.
        session.Phase.ShouldBe(BootPhase.IntroOrigin);
    }

    [Fact]
    public void Step_EscapeOnThePollAfterAPage_GoesToTheTitle()
    {
        // Arrange.
        var session = NewSession();
        Rounds(session, BootScript.IntroWaitRounds);

        // Act.
        session.Step(Esc);

        // Assert.
        session.Phase.ShouldBe(BootPhase.Title);
    }

    [Fact]
    public void Step_EscapeOnThePollAfterPageTwo_GoesToTheTitle()
    {
        // Arrange.
        var session = NewSession();
        Rounds(session, BootScript.IntroWaitRounds + 1);
        Rounds(session, BootScript.IntroWaitRounds);

        // Act.
        session.Step(Esc);

        // Assert.
        session.Phase.ShouldBe(BootPhase.Title);
    }

    [Fact]
    public void Step_EscapeDuringThePicture_GoesToTheTitle()
    {
        // Arrange.
        var session = NewSession();
        Rounds(session, (BootScript.IntroWaitRounds + 1) * 2);

        // Act.
        session.Step(Esc);

        // Assert.
        session.Phase.ShouldBe(BootPhase.Title);
        session.Mode.ShouldBe(DisplayMode.Text);
        session.Picture.ShouldBeNull();
    }

    [Fact]
    public void Step_HoldAfterThePicture_IgnoresKeysAndEndsAtTheTitle()
    {
        // Arrange.
        var session = NewSession();
        Rounds(session, ((BootScript.IntroWaitRounds + 1) * 2) + BootScript.IntroWaitRounds);

        // Act.
        session.Step(Esc);
        var afterEscape = session.Phase;
        Rounds(session, BootScript.IntroHoldRounds - 2);
        var beforeLast = session.Phase;
        session.Step(null);

        // Assert.
        afterEscape.ShouldBe(BootPhase.IntroHold);
        beforeLast.ShouldBe(BootPhase.IntroHold);
        session.Phase.ShouldBe(BootPhase.Title);
    }

    [Fact]
    public void Step_Title_DrawsEveryOriginalLine()
    {
        // Arrange and act.
        var session = ToTitle(_file);

        // Assert.
        foreach (var line in BootScript.Title)
        {
            session.Screen.RowText(line.Row).Substring(line.Column, line.Text.Length).ShouldBe(line.Text);
        }

        session.Screen.Column.ShouldBe(12);
        session.Screen.Row.ShouldBe(19);
        session.DelayIndex.ShouldBeNull();
    }

    [Fact]
    public void Step_TitleWithoutAKey_Waits()
    {
        // Arrange.
        var session = ToTitle(_file);

        // Act.
        session.Step(null);

        // Assert.
        session.Phase.ShouldBe(BootPhase.Title);
    }

    [Fact]
    public void Step_TitleOtherKey_RedrawsTheTitleWithoutTheEcho()
    {
        // Arrange.
        var session = ToTitle(_file);

        // Act.
        session.Step((byte)'X');

        // Assert.
        session.Phase.ShouldBe(BootPhase.Title);
        session.Screen.RowText(19).Substring(12, 1).ShouldBe(" ");
    }

    [Fact]
    public void Step_TitleLowerCaseD_StartsTheDemo()
    {
        // Arrange.
        var session = ToTitle(_file);

        // Act.
        session.Step((byte)'d');

        // Assert.
        session.Phase.ShouldBe(BootPhase.Demo);
        session.DemoFlag.ShouldBeTrue();
        session.Mode.ShouldBe(DisplayMode.Cga);
        session.Picture.ShouldBe("PICOUT");
        session.Screen.RowText(23).ShouldStartWith("        BATTLE STRANGE CREATURES");
        session.Screen.RowText(24).ShouldStartWith("      ACROSS THE FACE OF THE EARTH");
        session.DelayIndex.ShouldBe(0x0a);
    }

    [Fact]
    public void Step_DemoScenes_AdvanceEvery0xa000RoundsThroughAllFivePictures()
    {
        // Arrange.
        var session = ToTitle(_file);
        session.Step((byte)'D');
        var pictures = new List<string?> { session.Picture };

        // Act.
        for (int scene = 1; scene < BootScript.DemoScenes.Count; scene++)
        {
            Rounds(session, BootScript.DemoWaitRounds);
            pictures.Add(session.Picture);
        }

        // Assert.
        pictures.ShouldBe(["PICOUT", "PICTWN", "PICDNG", "PICSPA", "PICMIN"]);
        session.Screen.RowText(23).ShouldStartWith("   AND CONQUER TIME ITSELF TO BATTLE");
        session.Screen.RowText(24).Substring(8, 21).ShouldBe("MINAX THE ENCHANTRESS");
    }

    [Fact]
    public void Step_DemoSceneChange_ClearsTheOldCaptions()
    {
        // Arrange.
        var session = ToTitle(_file);
        session.Step((byte)'D');

        // Act.
        Rounds(session, BootScript.DemoWaitRounds);

        // Assert.
        session.Screen.RowText(23).ShouldStartWith("   SEARCH FOR CLUES IN CARELESS WORDS");
        session.Screen.RowText(24).Substring(0, 2).ShouldBe("  ");
        session.Screen.RowText(24).Substring(2, 29).ShouldBe("      SPOKEN AT THE LOCAL PUB");
    }

    [Fact]
    public void Step_AfterTheLastDemoScene_ReturnsToTheIntroAndLoopsBackIntoTheDemo()
    {
        // Arrange.
        var session = ToTitle(_file);
        session.Step((byte)'D');
        Rounds(session, BootScript.DemoWaitRounds * BootScript.DemoScenes.Count);
        var intro = (session.Phase, session.Mode, session.DemoFlag);

        // Act.
        Rounds(session, ((BootScript.IntroWaitRounds + 1) * 2) + BootScript.IntroWaitRounds + BootScript.IntroHoldRounds);

        // Assert.
        intro.ShouldBe((BootPhase.IntroOrigin, DisplayMode.Text, true));
        session.Phase.ShouldBe(BootPhase.Demo);
        session.Picture.ShouldBe("PICOUT");
    }

    [Fact]
    public void Step_EscapeInTheDemo_GoesToTheTitleAndKeepsTheDemoFlag()
    {
        // Arrange.
        var session = ToTitle(_file);
        session.Step((byte)'D');
        Rounds(session, 5);

        // Act.
        session.Step(Esc);

        // Assert.
        session.Phase.ShouldBe(BootPhase.Title);
        session.DemoFlag.ShouldBeTrue();
        session.Mode.ShouldBe(DisplayMode.Text);
    }

    [Fact]
    public void Step_PlayWithACharacter_LoadsItAndSetsTheSpeed()
    {
        // Arrange.
        _file.Current = Character("HERO", 0x1000);
        var session = ToTitle(_file);

        // Act.
        session.Step((byte)'p');

        // Assert.
        session.Phase.ShouldBe(BootPhase.Playing);
        session.LoadedRecord.ShouldNotBeNull().Name.ShouldBe("HERO");
        session.Speed.Value.ShouldBe((ushort)0x1000);
        session.Speed.DelayRounds(0x0a).ShouldBe(4);
    }

    [Fact]
    public void Step_PlayWithASavedSpeedOfZero_ResetsTheSpeed()
    {
        // Arrange.
        _file.Current = Character("HERO", 0);
        var session = ToTitle(_file);

        // Act.
        session.Step((byte)'P');

        // Assert.
        session.Phase.ShouldBe(BootPhase.Playing);
        session.Speed.Value.ShouldBe(GameSpeed.ResetValue);
    }

    [Fact]
    public void Step_PlayWithASavedSpeedAboveTheCeiling_ClampsInsteadOfCrashing()
    {
        // Arrange.
        _file.Current = Character("HERO", 0xfeff);
        var session = ToTitle(_file);

        // Act.
        session.Step((byte)'P');

        // Assert.
        session.Phase.ShouldBe(BootPhase.Playing);
        session.Speed.Value.ShouldBe(GameSpeed.SafeLimit);
    }

    [Fact]
    public void Step_PlayWithoutACharacter_ShowsTheMessageAndAnyKeyReturnsToTheTitle()
    {
        // Arrange.
        _file.Current = PlayerRecord.Empty;
        var session = ToTitle(_file);

        // Act.
        session.Step((byte)'P');
        var message = session.Screen.RowText(12).Substring(10, 20);
        session.Step(null);
        var afterNoKey = session.Phase;
        session.Step((byte)'A');

        // Assert.
        message.ShouldBe("NO CHARACTER ON DISK");
        afterNoKey.ShouldBe(BootPhase.NoCharacter);
        session.Phase.ShouldBe(BootPhase.Title);
        _file.Writes.ShouldBeEmpty();
    }

    [Fact]
    public void Step_PlayWithAMissingFile_ShowsWrongDiskAndAnyKeyReturnsToTheTitle()
    {
        // Arrange.
        _file.Current = null;
        var session = ToTitle(_file);

        // Act.
        session.Step((byte)'P');
        var wrong = (session.Phase, session.Screen.RowText(13).Substring(15, 10));
        session.Step(Esc);

        // Assert.
        wrong.ShouldBe((BootPhase.WrongDisk, "WRONG DISK"));
        session.Phase.ShouldBe(BootPhase.Title);
    }

    [Fact]
    public void Step_CreateWithACharacterAlreadyThere_ShowsTheMessageReturnsToTheTitleAndNeverWrites()
    {
        // Arrange.
        _file.Current = Character("OLD");
        var session = ToTitle(_file);

        // Act.
        session.Step((byte)'C');
        var shown = (session.Phase, session.Screen.RowText(11).Substring(14, 11), session.Screen.RowText(13).Substring(14, 11));
        session.Step((byte)'Y');

        // Assert.
        shown.ShouldBe((BootPhase.NotABlank, "NOT A BLANK", "PLAYER DISK"));
        session.Phase.ShouldBe(BootPhase.Title);
        _file.Writes.ShouldBeEmpty();
    }

    [Fact]
    public void Step_CreateWithAMissingFile_ShowsWrongDiskAndReturnsToTheTitle()
    {
        // Arrange.
        _file.Current = null;
        var session = ToTitle(_file);

        // Act.
        session.Step((byte)'C');
        var wrong = (session.Phase, session.Screen.RowText(13).Substring(15, 10));
        session.Step((byte)'X');

        // Assert.
        wrong.ShouldBe((BootPhase.WrongDisk, "WRONG DISK"));
        session.Phase.ShouldBe(BootPhase.Title);
    }

    [Fact]
    public void RoundMicroseconds_AtTheStartSpeed_IsTheCountedInstructionsAtTwoMicrosecondsEach()
    {
        // Arrange.
        var session = NewSession();

        // Act.
        double wait = session.RoundMicroseconds.ShouldNotBeNull();
        Rounds(session, (BootScript.IntroWaitRounds + 1) * 2 + BootScript.IntroWaitRounds);
        double hold = session.RoundMicroseconds.ShouldNotBeNull();

        // Assert.
        wait.ShouldBe(40.0);
        session.Phase.ShouldBe(BootPhase.IntroHold);
        hold.ShouldBe(((1 + (2 * 0x2c00) + 1 + 1 + 4 + 2) * 2.0));
    }

    [Fact]
    public void RoundMicroseconds_PollOnlyPhases_AreNull()
    {
        // Arrange.
        var session = ToTitle(_file);

        // Act and assert.
        session.RoundMicroseconds.ShouldBeNull();
    }

    [Fact]
    public void RoundMicroseconds_AtTheSlowestSpeed_AddsTheDelayLoopWork()
    {
        // Arrange.
        var speed = new GameSpeed();
        var session = new BootSession(_file, speed);
        speed.Value = GameSpeed.Ceiling;
        speed.Rebuild();

        // Act.
        double wait = session.RoundMicroseconds.ShouldNotBeNull();

        // Assert.
        wait.ShouldBe((20 + (28 * 23)) * 2.0);
    }

    [Fact]
    public void Step_CreateWithTheFixRaceShiftSetting_KeepsTheRaceByteAfterWrongTypeKeys()
    {
        // Arrange.
        _file.Current = Blank(0);
        var session = new BootSession(_file, new GameSpeed(), new OriginalBugs { FixRaceShift = true });
        session.Step(Esc);
        session.Step((byte)'C');

        // Act.
        Press(session, "202010101515M2");
        Press(session, "9");
        Press(session, "1");
        Press(session, "HERO");
        session.Step(CharacterGeneration.Enter);
        session.Step((byte)'Y');

        // Assert.
        _file.Writes.ShouldHaveSingleItem().ToBytes()[0x12].ShouldBe((byte)1);
    }

    [Fact]
    public void Step_CreateOnABlankFile_StartsTheForm()
    {
        // Arrange.
        _file.Current = Blank(0x0321);
        var session = ToTitle(_file);

        // Act.
        session.Step((byte)'C');

        // Assert.
        session.Phase.ShouldBe(BootPhase.CharacterGeneration);
        session.Creation.ShouldNotBeNull().Phase.ShouldBe(CreationPhase.Stats);
        session.Screen.RowText(0).ShouldStartWith("          PLAYER GENERATION :");
        session.Speed.Value.ShouldBe((ushort)0x0321);
    }

    [Fact]
    public void Step_CreateAndSaveACharacter_WritesPlayerAndStartsOver()
    {
        // Arrange.
        _file.Current = Blank(0);
        var session = ToTitle(_file);
        session.Step((byte)'C');

        // Act.
        Press(session, "202010101515");
        Press(session, "m");
        Press(session, "11");
        Press(session, "hero");
        session.Step(CharacterGeneration.Enter);
        session.Step((byte)'y');

        // Assert.
        var written = _file.Writes.ShouldHaveSingleItem();
        written.Name.ShouldBe("HERO");
        written.ToBytes()[0x10].ShouldBe((byte)'M');
        session.Phase.ShouldBe(BootPhase.IntroOrigin);
        session.Creation.ShouldBeNull();
        session.DemoFlag.ShouldBeFalse();
        session.Speed.Value.ShouldBe(GameSpeed.ResetValue);
        session.Screen.RowText(10).Substring(16, 6).ShouldBe("ORIGIN");
    }

    [Fact]
    public void Step_CreationWithoutAKey_Waits()
    {
        // Arrange.
        _file.Current = Blank(0);
        var session = ToTitle(_file);
        session.Step((byte)'C');

        // Act.
        session.Step(null);

        // Assert.
        session.Phase.ShouldBe(BootPhase.CharacterGeneration);
    }

    [Fact]
    public void Step_AfterPlayingStarts_IgnoresEverything()
    {
        // Arrange.
        _file.Current = Character("HERO");
        var session = ToTitle(_file);
        session.Step((byte)'P');

        // Act.
        session.Step(Esc);
        session.Step(null);

        // Assert.
        session.Phase.ShouldBe(BootPhase.Playing);
    }

    private sealed class FakePlayerFile : IPlayerFile
    {
        public PlayerRecord? Current { get; set; } = PlayerRecord.Empty;

        public List<PlayerRecord> Writes { get; } = [];

        public PlayerRecord? Read() => Current;

        public void Write(PlayerRecord record) => Writes.Add(record);
    }
}
