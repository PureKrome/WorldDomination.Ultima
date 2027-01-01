namespace WorldDomination.Ultima.Two.DomainTests.Boot.BootSessionTests;

/// <summary>The port's version footer on the title screen (#307): only row 24 differs from the DOS screen.</summary>
public sealed class StepTests : BootSessionTestsBase
{
    [Fact]
    public void Step_GivenTheFirstPage_ShouldWait0x6000RoundsThenPollOnceWithoutDelay()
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
    public void Step_GivenBothTextPages_ShouldReachThePictureAndTheHold()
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
    public void Step_GivenPageTwoText_ShouldBeAtTheOriginalPositions()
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
    public void Step_GivenEscapeDuringAWait_ShouldGoToTheTitle()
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
    public void Step_GivenAnotherKeyDuringAWait_ShouldNotSkipThePage()
    {
        // Arrange.
        var session = NewSession();

        // Act.
        session.Step((byte)' ');

        // Assert.
        session.Phase.ShouldBe(BootPhase.IntroOrigin);
    }

    [Fact]
    public void Step_GivenEscapeOnThePollAfterAPage_ShouldGoToTheTitle()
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
    public void Step_GivenEscapeOnThePollAfterPageTwo_ShouldGoToTheTitle()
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
    public void Step_GivenEscapeDuringThePicture_ShouldGoToTheTitle()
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
    public void Step_GivenTheHoldAfterThePicture_ShouldIgnoreKeysAndEndAtTheTitle()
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
    public void Step_GivenTheTitle_ShouldDrawEveryOriginalLine()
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
    public void Step_GivenTheTitleWithoutAKey_ShouldWait()
    {
        // Arrange.
        var session = ToTitle(_file);

        // Act.
        session.Step(null);

        // Assert.
        session.Phase.ShouldBe(BootPhase.Title);
    }

    [Fact]
    public void Step_GivenTheTitleAndAnotherKey_ShouldRedrawTheTitleWithoutTheEcho()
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
    public void Step_GivenTheTitleAndLowerCaseD_ShouldStartTheDemo()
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
    public void Step_GivenTheDemoScenes_ShouldAdvanceEvery0xa000RoundsThroughAllFivePictures()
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
    public void Step_GivenADemoSceneChange_ShouldClearTheOldCaptions()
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
    public void Step_GivenTheLastDemoSceneHasPassed_ShouldReturnToTheIntroAndLoopBackIntoTheDemo()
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
    public void Step_GivenEscapeInTheDemo_ShouldGoToTheTitleAndKeepTheDemoFlag()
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
    public void Step_GivenPlayWithACharacter_ShouldLoadItAndSetTheSpeed()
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
    public void Step_GivenPlayWithASavedSpeedOfZero_ShouldResetTheSpeed()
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
    public void Step_GivenPlayWithASavedSpeedAboveTheCeiling_ShouldClampInsteadOfCrashing()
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
    public void Step_GivenPlayWithoutACharacter_ShouldShowTheMessageAndReturnToTheTitleOnAnyKey()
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
    public void Step_GivenPlayWithAMissingFile_ShouldShowWrongDiskAndReturnToTheTitleOnAnyKey()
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
    public void Step_GivenCreateWithACharacterAlreadyThere_ShouldShowTheMessageReturnToTheTitleAndNeverWrite()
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
    public void Step_GivenCreateWithAMissingFile_ShouldShowWrongDiskAndReturnToTheTitle()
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
    public void Step_GivenCreateWithTheFixRaceShiftSetting_ShouldKeepTheRaceByteAfterWrongTypeKeys()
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
    public void Step_GivenCreateOnABlankFile_ShouldStartTheForm()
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
    public void Step_GivenACharacterIsCreatedAndSaved_ShouldWritePlayerAndStartOver()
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
    public void Step_GivenCreationWithoutAKey_ShouldWait()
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
    public void Step_GivenPlayingHasStarted_ShouldIgnoreEverything()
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

    [Fact]
    public void Step_GivenAVersion_ShouldDifferFromDosOnlyOnRow24()
    {
        // Arrange and act.
        var plain = BootSessionVersionFixture.ToTitle(null);
        var versioned = BootSessionVersionFixture.ToTitle("0.1.0");

        // Assert.
        versioned.Phase.ShouldBe(BootPhase.Title);
        for (int row = 0; row < 24; row++)
        {
            versioned.Screen.RowText(row).ShouldBe(plain.Screen.RowText(row));
        }

        plain.Screen.RowText(24).Trim().ShouldBeEmpty();
        versioned.Screen.RowText(24).ShouldBe(new string(' ', 13) + "VERSION 0.1.0" + new string(' ', 14));
        (versioned.Screen.Column, versioned.Screen.Row).ShouldBe((plain.Screen.Column, plain.Screen.Row));
    }
}
