namespace WorldDomination.Ultima.Two.PresentationTests.Session.GameSessionTests;

/// <summary>
/// <para>The command text window and the status panel (docs/ultima2/exe/ULTIMAII-textwindow.md).</para>
/// <para>The Z status screen on its key (docs/ultima2/exe/ULTIMAII-commands.md, "Status screen").</para>
/// <para>Issue #302: a step reaches the device as audible samples, through the real player and queue, at every game speed.</para>
/// <para>D)escend, I)gnite, K)limb and X)-it on the maps 0-3 (docs/ultima2/exe/ULTIMAII-dungeon-engine.md, "Level changes, I and X").</para>
/// <para>The speaker during the space flight (docs/ultima2/exe/ULTIMAII-sound.md, "Call sites": <c>6c4c</c>, <c>726b</c>, <c>7276</c>, <c>7289</c>).</para>
/// <para>The commands without the dungeon on their keys (docs/ultima2/exe/ULTIMAII-commands.md). Their rules are tested in the Domain.</para>
/// <para>Which speaker routines each action asks for, in order (docs/ultima2/exe/ULTIMAII-sound.md, "Call sites"). Each entry of the list is one action, one <c>Play</c> call.</para>
/// <para>A tower or dungeon on the keyboard (docs/ultima2/exe/ULTIMAII-dungeon-engine.md). The player enters at (5, 5) on level 0 facing east.</para>
/// <para>The plane on L (docs/ultima2/exe/ULTIMAII-space.md, "The plane on the host"). The plane starts at (20, 20) over grass, which is a landing place.</para>
/// <para>The E, N and T commands on the keyboard (docs/ultima2/exe/ULTIMAII-textwindow.md, "E, N and T").</para>
/// <para>The letters that run the world's handlers in a tower or dungeon (docs/ultima2/exe/ULTIMAII-dungeon-engine.md, "Every letter on maps 4 and 5"). The player stands at (5, 5) facing east.</para>
/// <para>A, C, G and M in a tower or dungeon (docs/ultima2/exe/ULTIMAII-dungeon-engine.md). The player stands at (5, 5) on level 0 facing east.</para>
/// <para>The L command: the flight screen and the touchdown on the keyboard (docs/ultima2/exe/ULTIMAII-space.md, "Host").</para>
/// <para>The flashes of the map view around the combat tones (docs/ultima2/exe/ULTIMAII-combat.md, "Flashes").</para>
/// <para>The wait at the prompt on the host: the moving water and the idle PASS (docs/ultima2/exe/ULTIMAII-idle.md).</para>
/// </summary>
public sealed class PressTests : GameSessionTestsBase
{
    [Fact]
    public void Press_GivenPWithACharacter_ShouldShowThePromptAndTheStatusPanel()
    {
        // Arrange & Act: hit points 4 and food 04 00 00 are below 100.
        var session = StartedWorld();

        // Assert.
        Window(session).ShouldBe(["", "", "", "CMD:"]);
        Status(session).ShouldBe(["H.P.=0004", "FOOD=0400", "EXP.=0000", "GOLD=0000"]);
        ColoursIn(session, 35, 20, 4).ShouldContain(CgaColors.Palette1[2]);
        ColoursIn(session, 35, 22, 4).ShouldNotContain(CgaColors.Palette1[2]);
    }

    [Trait("Speed", "Heavy")]
    [Fact]
    public void Press_GivenTheSpeedSwitchIsOff_ShouldKeepTheFlightFrameByteIdenticalAndTheRowEmpty()
    {
        // Arrange: the same flight with the extra on and off, after the same slowing.
        var off = InOrbit();
        _extras = new GameEnhancements { ShowSpeed = true };
        var on = InOrbit();

        // Act.
        PressAndAdvance(off, BiosKeys.CtrlLeft);

        // Assert.
        off.TextRow(SpeedRow).Trim().ShouldBeEmpty();
        on.TextRow(SpeedRow).TrimEnd().ShouldBe(new string(' ', 30) + "  SPEED 27");
    }

    [Fact]
    public void Press_GivenZ_ShouldShowTheStatusScreen()
    {
        // Arrange.
        var session = StartedWorld(edit: bytes =>
        {
            bytes[0x2d] = 0; // No spell readied.
            bytes.AsSpan(0x40, 0x70).Clear(); // Nothing carried.
        });

        // Act.
        PressAndAdvance(session, BiosKeys.Character('Z'));

        // Assert: the screen is 40 columns of text; column 0 is the margin.
        string[] rows = [.. Enumerable.Range(0, TextScreen.Rows).Select(row => session.TextRow(row).TrimEnd())];
        rows[0].ShouldBe(" A");
        rows[1].ShouldStartWith(" A LEVEL 00 ");
        rows[2].ShouldBeEmpty();
        rows[3].ShouldBe("   WEAPON-HANDS              TORCHES-00");
        rows[4].ShouldBe("   ARMOUR-SKIN                  KEYS-00");
        rows[5].ShouldBe("    SPELL-NONE                 TOOLS-00");
        rows[9].ShouldBe(" WEAPONS:");
        rows[12].ShouldBe(" ARMOUR:");
        rows[14].ShouldBe(" SPELLS:");
        rows[18].ShouldBe(" ITEMS:");
    }

    [Theory]
    [InlineData(GameSpeed.ResetValue)]
    [InlineData(GameSpeed.Floor)]
    [InlineData(GameSpeed.Ceiling)]
    public void Press_GivenAStepAtAnySpeed_ShouldDeliverAudibleSamplesToTheDevice(ushort speed)
    {
        // Arrange.
        var session = StartedWorld(neighbourTile: GrassTile);
        session.Speed.Value = speed;
        session.Speed.Rebuild();
        var device = new CollectingDevice();
        var player = new SpeakerSoundPlayer(device);
        session.Speaker = player;

        // Act. The window feeds the player after every update.
        session.Press(BiosKeys.Down);
        for (int i = 0; i < 40; i++)
        {
            session.Advance(Frame);
            player.Feed();
            device.PendingChunks = 0;
        }

        // Assert.
        device.Samples.ShouldContain(sample => sample != 0);
    }

    [Theory]
    [InlineData('D', "CMD: DESCEND-WHAT?", true)]
    [InlineData('K', "CMD: KLIMB-WHAT?", false)]
    [InlineData('I', "CMD: IGNITE TORCH", false)]
    [InlineData('X', "CMD: X-IT WHAT?", true)]
    public void Press_GivenADungeonLetterInTheWorld_ShouldSayItAndBeepOnlyWhenTheOriginalDoes(char letter, string line, bool beeps)
    {
        // Arrange: a torch, so that I would have one to use.
        var session = StartedWorld(edit: bytes => bytes[Torches] = 1);
        var heard = Listen(session);

        // Act.
        PressAndAdvance(session, BiosKeys.Character(letter));

        // Assert.
        Window(session).ShouldContain(line);
        heard.SelectMany(action => action).Contains("Beep").ShouldBe(beeps);
        session.World!.ToPlayerRecord().ToBytes()[Torches].ShouldBe((byte)1);
        session.World.ToPlayerRecord().ToBytes()[LastKey].ShouldBe((byte)letter);
    }

    [Fact]
    public void Press_GivenLInARocket_ShouldSweepTheSpeakerFromTheFirstPass()
    {
        // Arrange.
        var session = InTheRocket();
        var heard = new TimelineRecorder();
        session.Speaker = heard;

        // Act.
        PressAndAdvance(session, BiosKeys.Character('L'));
        Run(session, 20);

        // Assert: the first note is the start divisor, then it falls by one a star.
        var first = heard.Timelines[0].Notes;
        first[0].Audible.ShouldBeTrue();
        first[0].Divisor.ShouldBe(FlightSweepStart);
        first[1].Divisor.ShouldBe((ushort)(FlightSweepStart - 1));
    }

    [Theory]
    [InlineData('P', "CMD: PASS")]
    [InlineData('H', "CMD: HYPER WHAT?")]
    [InlineData('J', "CMD: JUMP...WHEE...")]
    [InlineData('G', "CMD: GET WHAT?")]
    [InlineData('B', "CMD: BOARD WHAT?")]
    [InlineData('V', "CMD: VIEW WHAT?")]
    public void Press_GivenACommandWithOneLine_ShouldPrintItAndPassTheTurn(char key, string line)
    {
        // Arrange.
        var session = StartedWorld();

        // Act.
        PressAndAdvance(session, BiosKeys.Character(key));

        // Assert: none of them takes the food a PASS on the space bar costs.
        Window(session).ShouldBe(["", "", line, "CMD:"]);
        session.World!.ToPlayerRecord().ToBytes()[Food].ShouldBe((byte)0x04);
    }

    [Fact]
    public void Press_GivenAnIllegalKey_ShouldBeep()
    {
        // Arrange.
        var session = StartedWorld();
        var heard = Listen(session);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('5'));

        // Assert.
        heard.ShouldBe([["Beep"]]);
    }

    [Theory]
    [InlineData(TowerTile, 4, "CMD: ENTER-TOWER")]
    [InlineData(DungeonTile, 5, "CMD: ENTER-DUNGEON")]
    public void Press_GivenEOnATowerOrDungeon_ShouldEnterItInTheDark(byte tile, byte map, string line)
    {
        // Arrange.
        var session = StartedOn(tile);
        AddDungeon(map);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('E'));

        // Assert: the turn that follows E clears the view and says so.
        session.World!.MapNumber.ShouldBe(map);
        Window(session).ShouldBe(["", line, "IT'S DARK!", "CMD:"]);
        ViewHasInk(session).ShouldBeFalse();
    }

    [Fact]
    public void Press_GivenThePeriodSwitchIsOff_ShouldKeepTheFrameByteIdenticalToTheOriginalAndTheRowEmpty()
    {
        // Arrange: one session never knew the extra, the other has it off after a sign was read.
        var plain = StartedOn(SignTile);
        var withSidecar = WithSidecar(() => StartedOn(SignTile));
        PressAndAdvance(plain, BiosKeys.Character('E'));
        PressAndAdvance(withSidecar, BiosKeys.Character('E'));

        // Assert.
        withSidecar.Pixels.ShouldBe(plain.Pixels);
        plain.TextRow(PeriodRowNumber).Trim().ShouldBeEmpty();
    }

    [Fact]
    public void Press_GivenLInThePlaneWithoutTheButton_ShouldBeepAndStayOnTheGround()
    {
        // Arrange.
        var session = InThePlane(button: false);
        var heard = Listen(session);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('L'));
        Run(session, RoundFrames * 3);

        // Assert.
        string.Join(' ', FlightWindow(session)).ShouldContain("MISSING A BRASS BUTTON!");
        heard.SelectMany(action => action).ShouldContain("Beep");
        (session.World!.X, session.World.Y).ShouldBe(((byte)20, (byte)20));
    }

    [Fact]
    public void Press_GivenENothingToEnter_ShouldSayWhat()
    {
        // Arrange.
        var session = StartedWorld();

        // Act.
        PressAndAdvance(session, BiosKeys.Character('E'));

        // Assert.
        Window(session).ShouldBe(["", "", "CMD: ENTER WHAT?", "CMD:"]);
    }

    [Theory]
    [MemberData(nameof(Letters))]
    public void Press_GivenEveryLetterInADungeon_ShouldBurnOneTurnOfTorchAndKeepTheStoredKey(char letter)
    {
        // Arrange: a lit torch, and a spell that fails so that C stays inside.
        var session = InTheDungeon(edit: bytes =>
        {
            Ready(bytes, 4, 1);
            bytes[Torches] = 1;
        });
        PressAndAdvance(session, BiosKeys.Character('I'));
        byte light = session.World!.StepToggle;
        byte stored = session.World.ToPlayerRecord().ToBytes()[LastKey];

        // Act.
        PressAndAdvance(session, BiosKeys.Character(letter));
        foreach (ushort key in Answers(letter))
        {
            PressAndAdvance(session, key);
        }

        // Assert: [5d] still holds the E of the world loop (only 0936 stores it) and the torch is not cleared.
        session.World.StepToggle.ShouldBe((byte)(light - 1));
        stored.ShouldBe((byte)'E');
        session.World.ToPlayerRecord().ToBytes()[LastKey].ShouldBe(stored);
        Window(session)[3].ShouldBe("CMD:");
    }

    [Theory]
    [InlineData(0x00, "CMD: ATTACK--HIT!", 0x30)]
    [InlineData(0xff, "CMD: ATTACK--MISS", 0x40)]
    public void Press_GivenAInADungeon_ShouldSwingAheadWithoutADirection(byte roll, string line, byte health)
    {
        // Arrange.
        var session = InTheDungeon(random: AfterTheEntryTurn(roll));
        PlaceMonster(session, 6, 5, kind: 1);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('A'));

        // Assert.
        Window(session).ShouldBe(["IT'S DARK!", line, "IT'S DARK!", "CMD:"]);
        session.World!.Monsters[2, 4].ShouldBe(health);
    }

    [Fact]
    public void Press_GivenLOnFoot_ShouldAskWhat()
    {
        // Arrange.
        var session = StartedWorld();

        // Act.
        PressAndAdvance(session, BiosKeys.Character('L'));

        // Assert.
        Window(session).ShouldBe(["", "", "CMD: LAUNCH WHAT?", "CMD:"]);
    }

    [Trait("Speed", "Heavy")]
    [Fact]
    public void Press_GivenTalkingWhileTheSwitchIsOff_ShouldRecordWhatWasSaidOnce()
    {
        // Arrange.
        var session = TalkingToAGuard(logOn: false);

        // Act.
        Talk(session);
        Talk(session);

        // Assert: one entry, kept in the file on disk too.
        var sidecar = _sidecarFile!.GetSidecar(session.World!.ToPlayerRecord());
        sidecar.Conversations.ShouldBe([new Conversation("GUARD", "A GUARD SAYS:\nPAY YOUR TAXES!")]);
        var next = WithSidecar(() => StartedWorld(), keepFolder: true);
        _sidecarFile!.GetSidecar(next.World!.ToPlayerRecord()).Conversations.Count.ShouldBe(1);
    }

    [Fact]
    public void Press_GivenAnArrow_ShouldEchoTheDirectionAndShowTheNextPrompt()
    {
        // Arrange.
        var session = StartedWorld();

        // Act.
        PressAndAdvance(session, BiosKeys.Up);

        // Assert: the step also took 0.19 food.
        Window(session).ShouldBe(["", "", "CMD: NORTH", "CMD:"]);
        Status(session)[1].ShouldBe("FOOD=0399");
    }

    [Trait("Speed", "Heavy")]
    [Fact]
    public void Press_GivenTheSpeedSwitchIsOnAndCtrlLeftAndCtrlRight_ShouldFollowThem()
    {
        // Arrange.
        _extras = new GameEnhancements { ShowSpeed = true };
        var session = InOrbit();

        // Act and assert: 0xff reads as the fastest; 0x2ff and 0x4ff are still delay free; 0x6ff is the first delay.
        for (int i = 0; i < 3; i++)
        {
            PressAndAdvance(session, BiosKeys.CtrlLeft);
        }

        session.TextRow(SpeedRow).TrimEnd().ShouldBe(new string(' ', 30) + "  SPEED 26");
        PressAndAdvance(session, BiosKeys.CtrlLeft);
        session.TextRow(SpeedRow).TrimEnd().ShouldBe(new string(' ', 30) + "  SPEED 25");
        PressAndAdvance(session, BiosKeys.CtrlRight);
        session.TextRow(SpeedRow).TrimEnd().ShouldBe(new string(' ', 30) + "  SPEED 26");
    }

    [Theory]
    [InlineData(GrassTile, "Walk")]
    [InlineData(WaterTile, "Walk,Beep")]
    public void Press_GivenAStepSouthOnFoot_ShouldSoundTheTwoStepsAndBeepWhenItIsRefused(byte south, string expected)
    {
        // Arrange.
        var session = StartedWorld(neighbourTile: south);
        var heard = Listen(session);

        // Act.
        PressAndAdvance(session, BiosKeys.Down);

        // Assert.
        heard.ShouldBe([[.. expected.Split(',')]]);
    }

    [Fact]
    public void Press_GivenEOnASign_ShouldReadTheTextOfTheEra()
    {
        // Arrange: the character is in era 2.
        var session = StartedOn(SignTile);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('E'));

        // Assert.
        Window(session).ShouldBe(["", "CMD: ENTER-THE SIGN READS:", "ANOS: 1423 B.C.", "CMD:"]);
    }

    [Fact]
    public void Press_GivenTheDungeonIsStillBeingExplored_ShouldNotWriteTheExploredCellsUntilTheLadderIsLeft()
    {
        // Arrange.
        var session = WithSidecar(() => InTheDungeon(edit: bytes => bytes[Torches] = 1));
        SetCell(session, 5, 5, LadderUp);
        PressAndAdvance(session, BiosKeys.Character('I'));
        byte x = session.World!.X, y = session.World.Y;
        CellOnDisk(SidecarOnDisk(session), session).ShouldBeFalse();

        // Act.
        PressAndAdvance(session, BiosKeys.Character('K'));

        // Assert.
        session.World.MapNumber.ShouldBe((byte)0);
        var saved = SidecarOnDisk(session);
        saved.ShouldNotBeNull();
        saved.IsMapCellSeen(DungeonMapKey, 0, x, y).ShouldBeTrue();
    }

    [Fact]
    public void Press_GivenLInARocketWithoutFuel_ShouldSayItCannotLaunch()
    {
        // Arrange.
        var session = InTheRocket(fuel: 0);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('L'));

        // Assert.
        Window(session).ShouldBe(["CMD: LAUNCH--ROCKET", "A METALLIC VOICE SAYS:", "SHIP INCAPABLE OF LAUNCH!", "CMD:"]);
    }

    [Fact]
    public void Press_GivenSpaceWhenAMonsterHits_ShouldShowTheDiscOnThePlayerWhileTheHitToneLasts()
    {
        // Arrange.
        var session = StartedWithAHittingMonster();
        var shown = new List<ScreenFlash[]>();

        // Act: the swing 5eac sounds first (no flash), then the disc around 5ef2 (0bb9-0bcc).
        PressAndAdvance(session, BiosKeys.Character(' '));
        shown.Add([.. session.ActiveFlashes]);
        Wait(session, ToneMicroseconds(SpeakerSound.Sweep5eac) + 50_000);
        shown.Add([.. session.ActiveFlashes]);
        Wait(session, ToneMicroseconds(SpeakerSound.Sweep5ef2));
        shown.Add([.. session.ActiveFlashes]);

        // Assert.
        shown[0].ShouldBeEmpty();
        shown[1].ShouldBe([ScreenFlash.PlayerDisc]);
        shown[2].ShouldBeEmpty();
    }

    [Trait("Speed", "Heavy")]
    [Fact]
    public void Press_GivenLInARocket_ShouldSoundEachPassForAsLongAsThePassLasts()
    {
        // Arrange.
        var session = InTheRocket();
        var heard = new TimelineRecorder();
        session.Speaker = heard;

        // Act.
        PressAndAdvance(session, BiosKeys.Character('L'));
        Run(session, FlightFrames);

        // Assert: the notes of every timeline fill it, and a pass is at least the 64 stars.
        heard.Timelines.ShouldAllBe(t => t.Notes.Sum(n => n.Instructions) == t.TotalInstructions);
        heard.Timelines.ShouldAllBe(t => t.TotalInstructions >= CommandTiming.StarPassInstructions);
    }

    [Fact]
    public void Press_GivenThePeriodSwitchIsOn_ShouldShowAQuestionMarkUntilASignWasRead()
    {
        // Arrange.
        _extras = new GameEnhancements { ShowTimePeriod = true };

        // Act.
        var session = StartedOn(SignTile);

        // Assert.
        session.TextRow(PeriodRowNumber).TrimEnd().ShouldBe(new string(' ', 30) + "?");
    }

    [Fact]
    public void Press_GivenAnArrowIntoWater_ShouldSayInvalidMove()
    {
        // Arrange: tile 0 (water) is south of the start.
        var session = StartedWorld(neighbourTile: 0x00);

        // Act.
        PressAndAdvance(session, BiosKeys.Down);

        // Assert.
        Window(session).ShouldBe(["", "", "CMD: SOUTH--INVALID MOVE!", "CMD:"]);
    }

    [Fact]
    public void Press_GivenLInThePlane_ShouldFlyNorthOneCellARoundWithItsEngineSound()
    {
        // Arrange.
        var session = InThePlane();
        var heard = Listen(session);
        byte[] food = session.World!.ToPlayerRecord().ToBytes()[Food..(Food + 3)];

        // Act.
        PressAndAdvance(session, BiosKeys.Character('L'));
        Run(session, RoundFrames * 4);

        // Assert: several cells north, one action of one sound a round, and no food eaten.
        int flown = 20 - session.World.Y;
        flown.ShouldBeGreaterThanOrEqualTo(3);
        session.World.X.ShouldBe((byte)20);
        heard.Count.ShouldBe(flown + 1);
        heard.ShouldAllBe(action => action.SequenceEqual(new[] { "Sequence5ec7" }));
        session.World.ToPlayerRecord().ToBytes()[Food..(Food + 3)].ShouldBe(food);
    }

    [Fact]
    public void Press_GivenXAboardAHorse_ShouldLeaveItOnTheCellAndGoOnFoot()
    {
        // Arrange: board the horse under the player.
        var session = StartedOn(HorseTile);
        byte onFoot = session.World!.AvatarTile;
        PressAndAdvance(session, BiosKeys.Character('B'));
        byte mounted = session.World.AvatarTile;

        // Act.
        PressAndAdvance(session, BiosKeys.Character('X'));

        // Assert.
        mounted.ShouldNotBe(onFoot);
        session.World.AvatarTile.ShouldBe(onFoot);
        session.World.Map.TileAt(session.World.X, session.World.Y).ShouldBe(HorseTile);
        Window(session).ShouldContain("CMD: X-IT");
    }

    [Fact]
    public void Press_GivenIInADungeon_ShouldLightATorchAndDrawTheView()
    {
        // Arrange.
        var session = InTheDungeon(edit: bytes => bytes[Torches] = 1);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('I'));

        // Assert.
        Window(session)[2].ShouldBe("CMD: IGNITE TORCH");
        ViewHasInk(session).ShouldBeTrue();
    }

    [Fact]
    public void Press_GivenAInADungeonAndAKill_ShouldShowTheReward()
    {
        // Arrange: a hit, then the gold and the experience.
        var session = InTheDungeon(random: AfterTheEntryTurn(0x00, 0x11, 0x01));
        PlaceMonster(session, 6, 5, kind: 1);
        session.World!.Monsters[2, 4] = 1;

        // Act.
        PressAndAdvance(session, BiosKeys.Character('A'));

        // Assert.
        Window(session).ShouldBe(["CMD: ATTACK--HIT!", "KILLED--GOLD+11--EXP.+01", "IT'S DARK!", "CMD:"]);
        session.World.Monsters[3, 4].ShouldBe((byte)0);
    }

    [Fact]
    public void Press_GivenZAndAListPastTheWindow_ShouldWrapToTheMargin()
    {
        // Arrange: every item, one of each.
        var session = StartedWorld(edit: bytes => bytes.AsSpan(0xa0, 16).Fill(0x01));

        // Act.
        PressAndAdvance(session, BiosKeys.Character('Z'));

        // Assert: columns 1 to 38, then on from column 1.
        session.TextRow(18).ShouldBe(" ITEMS: RINGS-01 WANDS-01 STAFFS-01 BOO ");
        session.TextRow(19).ShouldStartWith(" TS-01 CLOAKS-01 ");
    }

    [Fact]
    public void Press_GivenRAndTheDigitOfAnOwnedWeapon_ShouldReadyIt()
    {
        // Arrange.
        var session = StartedWorld(edit: bytes => bytes[Weapons + 1] = 1);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('R'));
        PressAndAdvance(session, BiosKeys.Character('1'));

        // Assert.
        Window(session)[1..].ShouldBe(["9-QU, WHICH? 1", "DAGGER READY.", "CMD:"]);
        session.World!.ToPlayerRecord().ToBytes()[ReadiedWeapon].ShouldBe((byte)1);
    }

    [Fact]
    public void Press_GivenEOnAVillage_ShouldEnterIt()
    {
        // Arrange.
        var session = StartedOn(VillageTile);
        AddVillage();

        // Act.
        PressAndAdvance(session, BiosKeys.Character('E'));

        // Assert.
        Window(session).ShouldBe(["", "", "CMD: ENTER-VILLAGE", "CMD:"]);
        session.World!.MapNumber.ShouldBe((byte)1);
    }

    [Trait("Speed", "Heavy")]
    [Fact]
    public void Press_GivenTalkingToTheClueSeller_ShouldRecordTheClueOnceThePriceIsAnswered()
    {
        // Arrange: the clue seller's shop is the north-west quarter of a village, over the counter; the Avatar starts in the south-west.
        _extras = new GameEnhancements { ConversationLog = true };
        var session = WithSidecar(() => InTheVillage(edit: bytes => { bytes[0x22] = 0x09; }));
        var world = session.World!;
        for (int i = 0; i < 40 && world.Y >= 30; i++)
        {
            PressAndAdvance(session, BiosKeys.Up);
            Run(session, 20);
        }

        world.Y.ShouldBeLessThan((byte)30);
        world.Map.SetTile((byte)(world.X + 1), world.Y, 0x7c);
        world.Map.SetTile((byte)(world.X + 2), world.Y, 0x68);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('T'));
        PressAndAdvance(session, BiosKeys.Right);
        Run(session, 200);
        var before = _sidecarFile!.GetSidecar(world.ToPlayerRecord()).Conversations.Count;
        PressAndAdvance(session, BiosKeys.Character('3'));
        Run(session, 20);

        // Assert.
        before.ShouldBe(0);
        _sidecarFile!.GetSidecar(world.ToPlayerRecord()).Conversations.ShouldBe([new Conversation("ORACLE", "BUT DISPELLING MEANS\nTHAT YOU MUST HAVE THE RING.")]);
    }

    [Fact]
    public void Press_GivenSteadySoundIsOnAndASlowBlockedStep_ShouldSoundTheFastestSpeedTimelines()
    {
        // Act.
        var heard = SlowBlockedStep(steady: true);

        // Assert: the walk and the beep are those of the start speed, silent waits included.
        var fast = new GameSpeed();
        heard.Count.ShouldBe(2);
        heard[0].TotalInstructions.ShouldBe(SpeakerRoutines.Footsteps(fast, false, horse: false).TotalInstructions);
        heard[1].TotalInstructions.ShouldBe(SpeakerRoutines.Beep(SpeakerConditions.From(fast, false)).TotalInstructions);
    }

    [Trait("Speed", "Heavy")]
    [Fact]
    public void Press_GivenLInARocket_ShouldFlyToTheEarthOrbitAndShowThePanel()
    {
        // Arrange.
        var session = InTheRocket();

        // Act.
        PressAndAdvance(session, BiosKeys.Character('L'));
        Run(session, FlightFrames);

        // Assert.
        FlightWindow(session).ShouldBe(["", "HYPERWARP ENGAGED!", "YOU ARE ORBITING EARTH.", "CMD:"]);
        Status(session).ShouldBe(["  FUEL=09", "  XENO=06", "  YAKO=06", "  ZABO=06"]);
        session.Pixels.Take(320 * 160).ShouldContain(CgaColors.Palette1[3]);
    }

    [Fact]
    public void Press_GivenAStepOnAHorse_ShouldSoundTheThreeSteps()
    {
        // Arrange: board the horse under the player.
        var session = StartedOn(HorseTile);
        PressAndAdvance(session, BiosKeys.Character('B'));
        var heard = Listen(session);

        // Act.
        PressAndAdvance(session, BiosKeys.Down);

        // Assert.
        heard.ShouldBe([["HorseWalk"]]);
    }

    [Fact]
    public void Press_GivenTheWorldMapSwitchIsOff_ShouldDoNothingWithTheKeyButRememberCells()
    {
        // Arrange.
        var session = WithSidecar(() => StartedOnInEra(2));
        PressAndAdvance(session, BiosKeys.Character(' '));
        int[] before = [.. session.Pixels];

        // Act.
        session.ShowWorldMap();
        session.ShowDungeonMap();

        // Assert.
        session.MapOverlayOpen.ShouldBeFalse();
        session.Pixels.ShouldBe(before);
        _sidecarFile!.GetSidecar(session.World!.ToPlayerRecord()).IsWorldCellSeen(2, 20, 20).ShouldBeTrue();
        _sidecarFile.GetSidecar(session.World.ToPlayerRecord()).IsWorldCellSeen(2, 40, 40).ShouldBeFalse();
    }

    [Theory]
    [InlineData(0, "LEGENDS")]
    [InlineData(1, "PANGEA")]
    [InlineData(2, "B.C.")]
    [InlineData(3, "A.D.")]
    [InlineData(4, "AFTERMATH")]
    public void Press_GivenASignWasRead_ShouldShowTheSymbolAndNameOfTheEra(byte era, string name)
    {
        // Arrange.
        _extras = new GameEnhancements { ShowTimePeriod = true };
        var session = StartedOnInEra(era);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('E'));

        // Assert: the symbol code, then the name, ending at column 39.
        session.TextRow(PeriodRowNumber).TrimEnd().ShouldBe(new string(' ', 30) + (char)(TimePeriodSymbols.FirstCode + era) + name);
        InkIn(session, 30, PeriodRowNumber).ShouldBeTrue();
    }

    [Fact]
    public void Press_GivenALetterThatIsNotACommandKey_ShouldBeIllegalAndPassTheTurn()
    {
        // Arrange.
        var session = StartedWorld();

        // Act.
        PressAndAdvance(session, BiosKeys.Character('?'));

        // Assert.
        Window(session).ShouldBe(["", "", "CMD: -ILLEGAL COMMAND!", "CMD:"]);
    }

    [Fact]
    public void Press_GivenIWithNoTorch_ShouldStayDark()
    {
        // Arrange.
        var session = InTheDungeon();

        // Act.
        PressAndAdvance(session, BiosKeys.Character('I'));

        // Assert.
        Window(session).ShouldBe(["CMD: IGNITE TORCH", "NONE OWNED!", "IT'S DARK!", "CMD:"]);
        ViewHasInk(session).ShouldBeFalse();
    }

    [Trait("Speed", "Heavy")]
    [Fact]
    public void Press_GivenTheSpeedSwitchIsOnInFlight_ShouldNotChangeTheFlightPanelOrTheTextWindow()
    {
        // Arrange.
        var plain = InOrbit();
        _extras = new GameEnhancements { ShowSpeed = true };
        var session = InOrbit();

        // Assert.
        FlightWindow(session).ShouldBe(FlightWindow(plain));
        Status(session).ShouldBe(Status(plain));
    }

    [Fact]
    public void Press_GivenNWithoutAStrangeCoin_ShouldAskHow()
    {
        // Arrange.
        var session = StartedWorld();

        // Act.
        PressAndAdvance(session, BiosKeys.Character('N'));

        // Assert.
        Window(session).ShouldBe(["", "CMD: NEGATE TIME HOW?", "YOU'RE NOT EINSTEIN", "CMD:"]);
    }

    [Fact]
    public void Press_GivenTheAvatarDiesInTheDungeon_ShouldWriteTheExploredCells()
    {
        // Arrange: lit on level 1 and the trap kills, as in the plain trap death test; level 0 was explored by the I turn.
        byte[] script = [.. Enumerable.Repeat((byte)0xff, 186), 0x00, 0xff];
        var session = WithSidecar(() => InTheDungeon(random: new RandomScript(script), edit: bytes => bytes[Torches] = 1));
        SetCell(session, 5, 5, LadderDown);
        PressAndAdvance(session, BiosKeys.Character('I'));
        PressAndAdvance(session, BiosKeys.Character('D'));
        CellOnDisk(SidecarOnDisk(session), session).ShouldBeFalse();

        // Act.
        PressAndAdvance(session, BiosKeys.Up);

        // Assert.
        session.TextRow(TextScreen.ScrollTopRow + 2).ShouldStartWith("A IS DEAD!");
        CellOnDisk(SidecarOnDisk(session), session).ShouldBeTrue();
    }

    [Trait("Speed", "Heavy")]
    [Fact]
    public void Press_GivenLInARocketWithTheSoundOff_ShouldBeSilent()
    {
        // Arrange.
        var session = InTheRocket();
        var heard = new TimelineRecorder();
        session.Speaker = heard;
        PressAndAdvance(session, BiosKeys.CtrlS);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('L'));
        Run(session, FlightFrames);

        // Assert.
        session.SoundOff.ShouldBeTrue();
        heard.Timelines.ShouldBeEmpty();
    }

    [Fact]
    public void Press_GivenAStepIntoTheRingField_ShouldSoundTheRingBeforeTheSteps()
    {
        // Arrange: enough hit points to lose a thousand.
        var session = StartedWorld(neighbourTile: RingFieldTileValue, edit: bytes => bytes[HitPoints] = 0x20);
        var heard = Listen(session);

        // Act.
        PressAndAdvance(session, BiosKeys.Down);

        // Assert.
        heard.Single()[..2].ShouldBe(["Sweep5ef2", "Walk"]);
    }

    [Fact]
    public void Press_GivenErasWithADungeon_ShouldShareTheMemoryOfTheLowestEraWhateverTheWalls()
    {
        // Arrange: eras 1 and 2 hold the same dungeon, era 3 one with another wall.
        var session = WithSidecar(() => InTheDungeonSeeded(_ => { }));

        // Act.
        PressAndAdvance(session, BiosKeys.Character('I'));

        // Assert: the cell is under era 1's key and not under the era 2 key it was played in.
        var sidecar = _sidecarFile!.GetSidecar(session.World!.ToPlayerRecord());
        sidecar.IsMapCellSeen(SharedDungeonKey, 0, session.World.X, session.World.Y).ShouldBeTrue();
        sidecar.IsMapCellSeen(DungeonMapKey, 0, session.World.X, session.World.Y).ShouldBeFalse();
    }

    [Fact]
    public void Press_GivenAKeyOnTheStatusScreen_ShouldReturnToTheMapWithAnEmptyCommandWindow()
    {
        // Arrange.
        var session = StartedWorld();
        PressAndAdvance(session, BiosKeys.Character('P'));
        PressAndAdvance(session, BiosKeys.Character('Z'));

        // Act.
        PressAndAdvance(session, BiosKeys.Character('x'));

        // Assert: the mode change cleared the earlier lines.
        Window(session).ShouldBe(["", "", "", "CMD:"]);
        session.TextRow(TextScreen.ScrollTopRow)[30..].ShouldStartWith("H.P.=");
    }

    [Fact]
    public void Press_GivenWAndTheDigitOfArmourNotOwned_ShouldSaySo()
    {
        // Arrange.
        var session = StartedWorld(edit: bytes => bytes[ArmourCounts + 1] = 0);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('W'));
        PressAndAdvance(session, BiosKeys.Character('1'));

        // Assert.
        Window(session)[1..].ShouldBe(["WHICH? 1", "CLOTH NOT OWNED!", "CMD:"]);
    }

    [Fact]
    public void Press_GivenMInADungeon_ShouldReadyTheSpellThatCCasts()
    {
        // Arrange.
        var session = InTheDungeon(edit: bytes => bytes[Charges + 1] = 1);

        // Act and assert: the digit is waited for, with no idle PASS.
        PressAndAdvance(session, BiosKeys.Character('M'));
        Wait(session, CommandTiming.DungeonIdlePassMicroseconds(session.Speed) + 100_000);
        Window(session)[3].ShouldBe("CMD: MAGIC SPELL READY #");

        PressAndAdvance(session, BiosKeys.Character('1'));
        Window(session).ShouldBe(["CMD: MAGIC SPELL READY #1", "SPELL READY => LIGHT", "IT'S DARK!", "CMD:"]);

        // Act and assert: the light draws the view in the same turn.
        PressAndAdvance(session, BiosKeys.Character('C'));
        Window(session)[2].ShouldBe("CMD: CAST-LIGHT");
        ViewHasInk(session).ShouldBeTrue();
    }

    [Fact]
    public void Press_GivenSpaceWhenAMonsterHits_ShouldDrawTheDiscInTheViewAndRemoveIt()
    {
        // Arrange.
        var session = StartedWithAHittingMonster();
        PressAndAdvance(session, BiosKeys.Character(' '));
        Wait(session, ToneMicroseconds(SpeakerSound.Sweep5eac) + 50_000);
        var during = ViewArea(session);

        // Act.
        Wait(session, ToneMicroseconds(SpeakerSound.Sweep5ef2) + 100_000);
        var after = ViewArea(session);

        // Assert: only the player's cell (16 x 16 at 0x90, 0x50) differs while the disc shows.
        var changed = Enumerable.Range(0, during.Length).Where(i => during[i] != after[i]).ToList();
        changed.ShouldNotBeEmpty();
        changed.ShouldAllBe(i => i % 320 >= 0x90 && i % 320 < 0xa0 && i / 320 >= 0x50 && i / 320 < 0x60);
    }

    [Fact]
    public void Press_GivenTheSpaceBar_ShouldPassAtTheCostOfFood()
    {
        // Arrange.
        var session = StartedWorld();

        // Act.
        PressAndAdvance(session, BiosKeys.Character(' '));

        // Assert: 090c takes BCD 10 from the low food byte: 04 00 00 becomes 03 99 90.
        Window(session).ShouldBe(["", "", "CMD: PASS", "CMD:"]);
        session.World!.ToPlayerRecord().ToBytes()[Food..(Food + 3)].ShouldBe([0x03, 0x99, 0x90]);
    }

    [Trait("Speed", "Heavy")]
    [Fact]
    public void Press_GivenAnArrowInFlight_ShouldSteer()
    {
        // Arrange.
        var session = InOrbit();

        // Act.
        PressAndAdvance(session, BiosKeys.Left);

        // Assert.
        FlightWindow(session)[2..].ShouldBe(["CMD: LEFT", "CMD:"]);
    }

    [Fact]
    public void Press_GivenSteadySoundIsOffAndASlowBlockedStep_ShouldSoundTheLongerOriginalTimelines()
    {
        // Act.
        var heard = SlowBlockedStep(steady: false);

        // Assert.
        var slow = new GameSpeed { Value = _lastSpeedWord };
        slow.Rebuild();
        heard.Count.ShouldBe(2);
        heard[0].TotalInstructions.ShouldBe(SpeakerRoutines.Footsteps(slow, false, horse: false).TotalInstructions);
        heard[1].TotalInstructions.ShouldBe(SpeakerRoutines.Beep(SpeakerConditions.From(slow, false)).TotalInstructions);
        heard[1].TotalInstructions.ShouldBeGreaterThan(SpeakerRoutines.Beep(SpeakerConditions.From(new GameSpeed(), false)).TotalInstructions * 5);
    }

    [Trait("Speed", "Heavy")]
    [Fact]
    public void Press_GivenSpaceWhenTheTorchBurnsOut_ShouldKeepTheViewUntilTheNextTurn()
    {
        // Arrange: a torch burns 150 turns; the one of I is the first.
        var session = InTheDungeon(edit: bytes => bytes[Torches] = 1);
        PressAndAdvance(session, BiosKeys.Character('I'));
        for (int turn = 1; turn < 149; turn++)
        {
            PressAndAdvance(session, BiosKeys.Character(' '));
        }

        // Act and assert: the last turn prints the text over the view that was drawn before it.
        PressAndAdvance(session, BiosKeys.Character(' '));
        Window(session).ShouldBe(["CMD: PASS", "CMD: PASS", "TORCH BURNED OUT!", "CMD:"]);
        ViewHasInk(session).ShouldBeTrue();

        // Act and assert: the next one is dark.
        PressAndAdvance(session, BiosKeys.Character(' '));
        Window(session).ShouldBe(["TORCH BURNED OUT!", "CMD: PASS", "IT'S DARK!", "CMD:"]);
        ViewHasInk(session).ShouldBeFalse();
    }

    [Trait("Speed", "Heavy")]
    [Fact]
    public void Press_GivenTheSpeedSwitchIsOnAndTheFlightEnds_ShouldClearTheSpeed()
    {
        // Arrange.
        _extras = new GameEnhancements { ShowSpeed = true };
        var session = InOrbit();
        AddEarth(tile: 0x08);
        PressAndAdvance(session, BiosKeys.Character('L'));
        Run(session, 60);
        PressAndAdvance(session, BiosKeys.Character('x'));
        Run(session, 10);

        // Assert.
        session.TextRow(SpeedRow).Trim().ShouldBeEmpty();
    }

    [Fact]
    public void Press_GivenNWithAStrangeCoin_ShouldUseItAndStartTheCountdown()
    {
        // Arrange.
        var session = StartedWorld(edit: bytes => bytes[StrangeCoin] = 0x01);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('N'));

        // Assert: the turn that used the coin already counted one down.
        Window(session).ShouldBe(["", "CMD: NEGATE TIME", "YOU RUB A COIN...", "CMD:"]);
        session.World!.NegateTimeTimer.ShouldBe((byte)19);
        session.World.ToPlayerRecord().ToBytes()[StrangeCoin].ShouldBe((byte)0);
    }

    [Fact]
    public void Press_GivenAnArrowInFlight_ShouldTurnThePlane()
    {
        // Arrange.
        var session = InThePlane();
        PressAndAdvance(session, BiosKeys.Character('L'));

        // Act.
        PressAndAdvance(session, BiosKeys.Right);
        Run(session, RoundFrames * 3);

        // Assert.
        session.World!.X.ShouldBeGreaterThan((byte)21);
        session.World.Y.ShouldBe((byte)20);
        string.Join(' ', FlightWindow(session)).ShouldContain("EAST");
    }

    [Theory]
    [InlineData('Z')]
    [InlineData('V')]
    public void Press_GivenAKeyAfterZOrVWhenTheTurnKills_ShouldShowTheMapAgain(char command)
    {
        // Arrange: a helm, one hit point, and a monster beside the player that hits (0x00) without a special (0xff).
        var session = StartedWorld(random: new RandomScript(0xff, 0x00, 0xff), edit: bytes =>
        {
            bytes[Helm] = 1;
            bytes[HitPoints] = 0x00;
            bytes[HitPoints + 1] = 0x01;
        });
        var world = session.World!;
        (world.Monsters[0, 4], world.Monsters[1, 4], world.Monsters[2, 4], world.Monsters[3, 4]) = (21, 20, 0x10, 0x30);
        int[] map = ViewArea(session);
        PressAndAdvance(session, BiosKeys.Character(command));

        // Act.
        PressAndAdvance(session, BiosKeys.Character(' '));

        // Assert.
        Window(session).ShouldContain("A IS DEAD!");
        ViewArea(session).ShouldBe(map);
    }

    [Fact]
    public void Press_GivenTheWorldMapSwitchIsOn_ShouldShowOnlyTheCellsInTheViewAndCloseOnAnyKey()
    {
        // Arrange.
        _extras = new GameEnhancements { ShowMaps = true };
        var session = WithSidecar(() => StartedOnInEra(2));
        PressAndAdvance(session, BiosKeys.Character(' '));
        var sidecar = _sidecarFile!.GetSidecar(session.World!.ToPlayerRecord());
        int[] game = [.. session.Pixels];
        byte food = session.World.ToPlayerRecord().ToBytes()[Food];

        // Act.
        session.ShowWorldMap();

        // Assert: a cell's first pixel is lit exactly when the cell was seen.
        session.MapOverlayOpen.ShouldBeTrue();
        session.TextRow(0).ShouldStartWith("WORLD MAP: B.C.");
        session.TextRow(2).ShouldStartWith("YOU");
        session.TextRow(2).TrimEnd().ShouldEndWith("DARK");
        session.TextRow(6).TrimEnd().ShouldEndWith("SEEN");
        int seen = 0;
        for (int y = 0; y < 64; y++)
        {
            for (int x = 0; x < 64; x++)
            {
                bool lit = session.Pixels[((HelmMap.OverlayOriginY + (y * HelmMap.OverlayRowPixels)) * 320) + HelmMap.OverlayOriginX + (x * 4) + 1] == White;
                lit.ShouldBe(sidecar.IsWorldCellSeen(2, x, y));
                seen += lit ? 1 : 0;
            }
        }

        seen.ShouldBe(200);
        session.Advance(TimeSpan.FromSeconds(5));
        PressAndAdvance(session, BiosKeys.Character('A'));
        session.MapOverlayOpen.ShouldBeFalse();
        session.Pixels.ShouldBe(game);
        session.World.ToPlayerRecord().ToBytes()[Food].ShouldBe(food);
    }

    [Theory]
    [InlineData('E', "CMD: ENTER WHAT?")]
    [InlineData('F', "CMD: FIRE WHAT?")]
    [InlineData('H', "CMD: HYPER WHAT?")]
    [InlineData('J', "CMD: JUMP...WHEE...")]
    [InlineData('L', "CMD: LAUNCH WHAT?")]
    [InlineData('P', "CMD: PASS")]
    [InlineData('V', "CMD: VIEW WHAT?")]
    [InlineData('X', "CMD: X-IT WHAT?")]
    public void Press_GivenAOneLineLetterInADungeon_ShouldSayItAndRunTheTurn(char letter, string line)
    {
        // Arrange.
        var session = InTheDungeon();

        // Act.
        PressAndAdvance(session, BiosKeys.Character(letter));

        // Assert.
        Window(session).ShouldBe(["IT'S DARK!", line, "IT'S DARK!", "CMD:"]);
    }

    [Trait("Speed", "Heavy")]
    [Fact]
    public void Press_GivenLInOrbit_ShouldWalkTheViewAndLandOnGoodGroundOnAKey()
    {
        // Arrange.
        var session = InOrbit();
        AddEarth(tile: 0x08);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('L'));
        Run(session, 60);
        var walking = FlightWindow(session);
        PressAndAdvance(session, BiosKeys.Character('x'));
        Run(session, 10);

        // Assert.
        walking[3].ShouldBe("(PRESS ANY KEY)");
        session.World!.Era.ShouldBe((byte)4);
        Status(session)[0].ShouldStartWith("H.P.=");
        Window(session)[3].ShouldBe("CMD:");
    }

    [Theory]
    [InlineData("A", "Sweep5fe0")]
    [InlineData("F", "Beep")]
    public void Press_GivenAOrFAtNothing_ShouldSoundTheSwingOrTheRefusal(string letter, string expected)
    {
        // Arrange.
        var session = StartedWorld();
        var heard = Listen(session);

        // Act.
        PressAndAdvance(session, BiosKeys.Character(letter[0]));
        if (letter == "A")
        {
            PressAndAdvance(session, BiosKeys.Right);
        }

        // Assert.
        heard.ShouldBe([[expected]]);
    }

    [Theory]
    [InlineData('U', "CMD: UNLOCK DIRECTION-EAST", "NO DOOR THERE!")]
    [InlineData('S', "CMD: STEAL DIRECT-EAST", "NO LUCK!")]
    [InlineData('O', "CMD: OFFER GOLD DIRECT-EAST", "OFFER TO WHOM?")]
    public void Press_GivenACommandAndADirection_ShouldPrintTheDirectionOnce(char key, string first, string second)
    {
        // Arrange.
        var session = StartedWorld();

        // Act.
        PressAndAdvance(session, BiosKeys.Character(key));
        PressAndAdvance(session, BiosKeys.Right);

        // Assert.
        Window(session).ShouldBe(["", first, second, "CMD:"]);
    }

    [Fact]
    public void Press_GivenASignWasRead_ShouldKeepOtherErasAsQuestionMarkAndNotScroll()
    {
        // Arrange.
        _extras = new GameEnhancements { ShowTimePeriod = true };
        var session = StartedOnInEra(3);

        // Act: read the sign, then keep printing in the command window.
        PressAndAdvance(session, BiosKeys.Character('E'));
        PressAndAdvance(session, BiosKeys.Character('E'));
        PressAndAdvance(session, BiosKeys.Character('E'));

        // Assert: the status rows and the period row are where they were, and the window still has its four rows.
        session.TextRow(PeriodRowNumber).TrimEnd().ShouldEndWith("A.D.");
        session.TextRow(PeriodRowNumber)[..30].Trim().ShouldBeEmpty();
        session.TextRow(0x17).ShouldContain("GOLD=");
        Window(session)[^1].ShouldBe("CMD:");
    }

    [Fact]
    public void Press_GivenTheSpeedSwitchIsOn_ShouldNotShowTheSpeedOnTheWorldScreen()
    {
        // Arrange.
        _extras = new GameEnhancements { ShowSpeed = true };
        var session = StartedWorld();

        // Assert.
        session.TextRow(SpeedRow).Trim().ShouldBeEmpty();
    }

    [Fact]
    public void Press_GivenAnOlderSidecarWithOneMemoryForEachEra_ShouldUniteAndKeepIt()
    {
        // Arrange: eras 1, 2 and 3 each remember a cell (era 2 is where a #304 build saved the shared dungeon).
        var session = WithSidecar(() => InTheDungeonSeeded(sidecar =>
        {
            sidecar.MarkMapCellSeen(SharedDungeonKey, 3, 1, 1);
            sidecar.MarkMapCellSeen(DungeonMapKey, 3, 2, 2);
            sidecar.MarkEastWallSeen(DungeonMapKey, 4, 6);
            sidecar.MarkDoorKnown(DungeonMapKey, 4, 7, 7);
            sidecar.MarkMapCellSeen((3 * 8) + 5, 3, 3, 3);
        }));
        var sidecar = _sidecarFile!.GetSidecar(session.World!.ToPlayerRecord());

        PressAndAdvance(session, BiosKeys.Character('I'));
        // Assert: the shared key holds all three, and the old keys are left as they were.
        sidecar.IsMapCellSeen(SharedDungeonKey, 3, 1, 1).ShouldBeTrue();
        sidecar.IsMapCellSeen(SharedDungeonKey, 3, 2, 2).ShouldBeTrue();
        sidecar.IsEastWallSeen(SharedDungeonKey, 4, 6).ShouldBeTrue();
        sidecar.IsDoorKnown(SharedDungeonKey, 4, 7, 7).ShouldBeTrue();
        sidecar.IsMapCellSeen(SharedDungeonKey, 3, 3, 3).ShouldBeTrue();
        sidecar.IsMapCellSeen((3 * 8) + 5, 3, 3, 3).ShouldBeTrue();
        sidecar.IsMapCellSeen(DungeonMapKey, 3, 2, 2).ShouldBeTrue();

        // The union is written on the next save, with the old entries still in the file.
        session.SaveExplored();
        var saved = SidecarOnDisk(session)!;
        saved.IsMapCellSeen(SharedDungeonKey, 3, 2, 2).ShouldBeTrue();
        saved.IsMapCellSeen(DungeonMapKey, 3, 2, 2).ShouldBeTrue();
    }

    [Fact]
    public void Press_GivenLInFlightOverGrass_ShouldLandAndTakeCommandsAgain()
    {
        // Arrange.
        var session = InThePlane();
        PressAndAdvance(session, BiosKeys.Character('L'));

        // Act.
        PressAndAdvance(session, BiosKeys.Character('L'));
        Run(session, RoundFrames * 2);
        byte y = session.World!.Y;
        Run(session, RoundFrames * 3);

        PressAndAdvance(session, BiosKeys.Down);

        // Assert: it stayed where it came down, and an arrow walks it one step again.
        session.World.Y.ShouldBe((byte)(y + 1));
        session.World.AvatarTile.ShouldBe((byte)0x26);
    }

    [Fact]
    public void Press_GivenTAndADirection_ShouldPrintTheAnswerOnce()
    {
        // Arrange.
        var session = StartedWorld();

        // Act.
        PressAndAdvance(session, BiosKeys.Character('T'));
        var waiting = Window(session);
        PressAndAdvance(session, BiosKeys.Right);

        // Assert.
        waiting.ShouldBe(["", "", "", "CMD: TRANSACT-"]);
        Window(session).ShouldBe(["", "CMD: TRANSACT-EAST", "FUNNY, NO RESPONSE!", "CMD:"]);
    }

    [Fact]
    public void Press_GivenTalkingToNobody_ShouldRecordNothing()
    {
        // Arrange.
        _extras = new GameEnhancements { ConversationLog = true };
        var session = WithSidecar(() => StartedWorld());

        // Act.
        Talk(session);

        // Assert.
        _sidecarFile!.GetSidecar(session.World!.ToPlayerRecord()).Conversations.ShouldBeEmpty();
    }

    [Fact]
    public void Press_GivenCAtTheTitleWithABlankFile_ShouldStartTheCharacterForm()
    {
        // Arrange.
        var session = NewSession();
        ToTitle(session);

        // Act.
        Type(session, 'c');

        // Assert.
        session.Phase.ShouldBe(BootPhase.CharacterGeneration);
    }

    [Fact]
    public void Press_GivenSpaceWhenAMonsterHitsWithTheSoundOff_ShouldShowNoFlash()
    {
        // Arrange: the routines return at once, so the original draws and removes the disc in microseconds.
        var session = StartedWithAHittingMonster(soundOff: true);

        // Act.
        PressAndAdvance(session, BiosKeys.Character(' '));

        // Assert.
        session.ActiveFlashes.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(0, 0, 0, "CMD: CAST-NONE", "NEED WAND OR STAFF!")]
    [InlineData(1, 0, 1, "CMD: CAST-LIGHT", "NEED WAND OR STAFF!")]
    [InlineData(1, 1, 0, "CMD: CAST-LIGHT", "NO SPELL!")]
    [InlineData(0, 1, 0, "IT'S DARK!", "CMD: CAST-NONE")]
    [InlineData(4, 1, 1, "IT'S DARK!", "CMD: CAST-PASSWALL-FAILED!")]
    public void Press_GivenCInADungeonThatDoesNothing_ShouldSayWhy(byte spell, byte wands, byte charges, string first, string second)
    {
        // Arrange.
        var session = InTheDungeon(edit: bytes =>
        {
            Ready(bytes, spell, charges);
            bytes[Wands] = wands;
        });

        // Act.
        PressAndAdvance(session, BiosKeys.Character('C'));

        // Assert.
        Window(session).ShouldBe([first, second, "IT'S DARK!", "CMD:"]);
        ViewHasInk(session).ShouldBeFalse();
    }

    [Theory]
    [InlineData(1, "Sweep5fc3,Sweep5e83")]
    [InlineData(0, "Sweep5e83")]
    public void Press_GivenCInTheWorld_ShouldSoundTheChargeAndTheFailure(byte wands, string expected)
    {
        // Arrange: spell 3 is readied with five charges.
        var session = StartedWorld(edit: bytes => bytes[Wands] = wands);
        var heard = Listen(session);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('C'));

        // Assert.
        heard.ShouldBe([[.. expected.Split(',')]]);
    }

    [Fact]
    public void Press_GivenAThenNoDirection_ShouldIgnoreOtherKeysAndGiveUpWithPass()
    {
        // Arrange.
        var session = StartedWorld();

        // Act: x is ignored; the read gives up after about 2.5 seconds, without the food a pass costs.
        PressAndAdvance(session, BiosKeys.Character('A'));
        PressAndAdvance(session, BiosKeys.Character('x'));
        var waiting = Window(session);
        Run(session, 160);

        // Assert.
        waiting.ShouldBe(["", "", "", "CMD: ATTACK--"]);
        Window(session).ShouldBe(["", "", "CMD: ATTACK--PASS", "CMD:"]);
        session.World!.ToPlayerRecord().ToBytes()[Food].ShouldBe((byte)0x04);
    }

    [Trait("Speed", "Heavy")]
    [Fact]
    public void Press_GivenAKeyOverBadGround_ShouldKill()
    {
        // Arrange.
        var session = InOrbit();
        AddEarth(tile: 0x04);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('L'));
        Run(session, 60);
        PressAndAdvance(session, BiosKeys.Character('x'));
        Run(session, 10);

        // Assert.
        Window(session).ShouldContain("A IS DEAD!");
    }

    [Fact]
    public void Press_GivenS_ShouldFlagTheSlotNamedByTheTimeTheDirectionTook()
    {
        // Arrange: 0x08 and 7 is 0, so NO LUCK! calls the guards (113a); they are only called in a village or town.
        var session = InTheVillage(random: new RandomScript(0x08));
        PressAndAdvance(session, BiosKeys.Character('S'));
        Run(session, 30);

        // Act: 32 frames of 16 ms passed in the read, 512000 microseconds, so [20] is 52.
        PressAndAdvance(session, BiosKeys.Right);

        // Assert: slots 0-7 of array 5, and slot 52 counted from its start, which is slot 20 of array 6.
        var monsters = session.World!.Monsters;
        monsters[5, 7].ShouldBe((byte)1);
        monsters[6, 20].ShouldBe((byte)1);
        monsters[6, 19].ShouldBe((byte)0);
        monsters[6, 21].ShouldBe((byte)0);
    }

    [Fact]
    public void Press_GivenBInADungeon_ShouldSayThinkAgain()
    {
        // Arrange.
        var session = InTheDungeon();

        // Act.
        PressAndAdvance(session, BiosKeys.Character('B'));

        // Assert.
        Window(session).ShouldBe(["CMD: BOARD", "THINK AGAIN A", "IT'S DARK!", "CMD:"]);
    }

    [Fact]
    public void Press_GivenTheWorldScreen_ShouldShowTheSpeedForThreeSecondsThenRemoveIt()
    {
        // Arrange.
        _extras = new GameEnhancements { ShowSpeed = true };
        var session = StartedWorld();

        // Act and assert: 0xff is the fastest, and the press is refused for Ctrl+Right, but still shows the speed.
        PressAndAdvance(session, BiosKeys.CtrlRight);
        SpeedText(session).ShouldBe(SpeedRowStart + "  SPEED 27");
        Run(session, 150);
        SpeedText(session).ShouldBe(SpeedRowStart + "  SPEED 27");
        Run(session, 60);
        SpeedText(session).ShouldBeEmpty();
    }

    [Theory]
    [InlineData(BiosKeys.Up, "CMD: ADVANCE", 6, 5)]
    [InlineData(BiosKeys.Down, "CMD: RETREAT", 4, 5)]
    [InlineData(BiosKeys.Left, "CMD: TURN LEFT", 5, 5)]
    [InlineData(BiosKeys.Right, "CMD: TURN RIGHT", 5, 5)]
    public void Press_GivenAnArrowInADungeon_ShouldMoveOrTurn(ushort key, string line, byte x, byte y)
    {
        // Arrange.
        var session = InTheDungeon();

        // Act.
        PressAndAdvance(session, key);

        // Assert.
        Window(session)[1].ShouldBe(line);
        session.World!.X.ShouldBe(x);
        session.World.Y.ShouldBe(y);
    }

    [Fact]
    public void Press_GivenPAtTheTitleWithABlankFile_ShouldSayNoCharacterAndReturnOnAnyKey()
    {
        // Arrange.
        var session = NewSession();
        ToTitle(session);

        // Act.
        Type(session, 'p');
        var shown = session.Phase;
        Type(session, ' ');

        // Assert.
        shown.ShouldBe(BootPhase.NoCharacter);
        session.Phase.ShouldBe(BootPhase.Title);
    }

    [Fact]
    public void Press_GivenTalkingWithoutASidecarFile_ShouldStillKeepTheRun()
    {
        // Arrange.
        _extras = new GameEnhancements { ConversationLog = true };
        var session = InTheVillage();
        Place(session.World!, x: 32, y: 62, tile: 0x60);

        // Act.
        Talk(session);
        session.ShowConversationLog();

        // Assert.
        session.MapOverlayOpen.ShouldBeTrue();
        session.TextRow(2).TrimEnd().ShouldBe("A GUARD SAYS: PAY YOUR TAXES!");
    }

    [Fact]
    public void Press_GivenKOutOfADungeonWhenTheTurnKills_ShouldShowTheWorldMap()
    {
        // Arrange: one hit point, a ladder up under the player on level 0, and a monster waiting on the world map beside the entrance. The E turn takes 62 bytes;
        // then no special (0xff), a hit (0x00).
        byte[] script = [.. Enumerable.Repeat((byte)0xff, 62 + 1), 0x00, 0xff];
        var session = InTheDungeon(random: new RandomScript(script), edit: bytes =>
        {
            bytes[HitPoints] = 0x00;
            bytes[HitPoints + 1] = 0x01;
        });
        SetCell(session, 5, 5, LadderUp);
        var monsters = _store.Files[MapFileNames.ForLoad(MapFileFamily.Era, 2, 0).Monsters];
        (monsters[4], monsters[32 + 4], monsters[64 + 4], monsters[96 + 4]) = (21, 20, 0x10, 0x30);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('K'));

        // Assert.
        Window(session).ShouldContain("A IS DEAD!");
        ViewHasInk(session).ShouldBeTrue();
    }

    [Fact]
    public void Press_GivenTWithNoDirection_ShouldGiveUpWithPass()
    {
        // Arrange.
        var session = StartedWorld();

        // Act.
        PressAndAdvance(session, BiosKeys.Character('T'));
        Run(session, 160);

        // Assert.
        Window(session).ShouldBe(["", "", "CMD: TRANSACT-PASS", "CMD:"]);
    }

    [Fact]
    public void Press_GivenAHitToTheEast_ShouldShowTheDiscOnTheTargetCellForTheHitTone()
    {
        // Arrange: Minax in the next cell with plenty of health survives the blow.
        var session = StartedMinaxFight(health: 0x40, highHitPoints: 0x02);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('A'));
        PressAndAdvance(session, BiosKeys.Right);
        Wait(session, ToneMicroseconds(SpeakerSound.Sweep5fe0) + 50_000);

        // Assert: 2be6 draws it at 0xa0, 0x50 and 2c2a takes it away after 5ed7.
        session.ActiveFlashes.ShouldBe([ScreenFlash.DiscToward(Direction.East)]);
        Wait(session, ToneMicroseconds(SpeakerSound.Sweep5ed7));
        session.ActiveFlashes.ShouldBe([ScreenFlash.Inversion]);
    }

    [Fact]
    public void Press_GivenASignReadWhileTheSwitchIsOff_ShouldRememberItAndShowItWhenSwitchedOn()
    {
        // Arrange: the sign is read with the extra off.
        var session = WithSidecar(() => StartedOnInEra(1));
        PressAndAdvance(session, BiosKeys.Character('E'));
        session.TextRow(PeriodRowNumber).Trim().ShouldBeEmpty();

        // Act: switch it on in the settings screen (the second extra: move to it and flip).
        session.ToggleSettings();
        for (int i = 0; i < SettingsScreen.Switches.Count + 1; i++)
        {
            session.Press(BiosKeys.Down);
        }

        session.Press(BiosKeys.Enter);
        session.ToggleSettings();

        // Assert.
        session.TextRow(PeriodRowNumber).TrimEnd().ShouldEndWith("PANGEA");
    }

    [Fact]
    public void Press_GivenLInFlightElsewhere_ShouldSayNotHereAndFlyOn()
    {
        // Arrange: nothing but water north of the start.
        var session = InThePlane();
        for (byte y = 0; y < 20; y++)
        {
            session.World!.Map.SetTile(20, y, WaterTile);
        }

        PressAndAdvance(session, BiosKeys.Character('L'));
        Run(session, RoundFrames);
        byte before = session.World!.Y;

        // Act.
        PressAndAdvance(session, BiosKeys.Character('L'));
        Run(session, RoundFrames * 2);

        // Assert.
        string.Join(' ', FlightWindow(session)).ShouldContain("LAND--NOT HERE!!!!!");
        session.World.Y.ShouldBeLessThan(before);
    }

    [Fact]
    public void Press_GivenQInADungeon_ShouldRefuseAndWriteNothing()
    {
        // Arrange.
        var session = InTheDungeon();
        byte[] saved = [.. _store.Files["PLAYER"]];

        // Act.
        PressAndAdvance(session, BiosKeys.Character('Q'));

        // Assert.
        Window(session).ShouldBe(["CMD: QUIT OR SAVE GAME.", "ONLY OUTDOORS!", "IT'S DARK!", "CMD:"]);
        _store.Files["PLAYER"].ShouldBe(saved);
    }

    [Trait("Speed", "Heavy")]
    [Fact]
    public void Press_GivenLWithWeakArmour_ShouldExplodeAndReturnToTheTitleOnAKey()
    {
        // Arrange.
        var session = InTheRocket(armour: 0);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('L'));
        Run(session, FlightFrames);
        var exploded = FlightWindow(session);
        PressAndAdvance(session, BiosKeys.Character('x'));

        // Assert.
        exploded.ShouldContain("YOU HAVE EXPLODED!");
        session.Phase.ShouldBe(BootPhase.Title);
    }

    [Fact]
    public void Press_GivenAAttackThatMinaxSurvives_ShouldSoundTheHitTheWarbleAndHerStrikeAsOneAction()
    {
        // Arrange.
        var session = StartedMinaxFight(health: 0x40, highHitPoints: 0x02);
        var heard = Listen(session);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('A'));
        PressAndAdvance(session, BiosKeys.Right);

        // Assert.
        heard.ShouldBe([["Sweep5fe0", "Sweep5ed7", "Sweep5fa6", "Sweep5ef2"]]);
    }

    [Fact]
    public void Press_GivenPWithACharacter_ShouldStartTheWorldAndDrawItsTiles()
    {
        // Arrange.
        var session = StartedWorld();

        // Assert: bitmap 2 (view value 4) is filled with byte 2, so its first pixel row reads 0 0 0 2 (magenta last); the avatar's cell is not the grass.
        session.World.ShouldNotBeNull();
        session.Phase.ShouldBe(BootPhase.Playing);
        session.Pixels[3].ShouldBe(CgaColors.Palette1[2]);
        session.Pixels[0].ShouldBe(CgaColors.Palette1[0]);
        int avatar = session.Pixels[(5 * 16 * 320) + (9 * 16) + 1];
        avatar.ShouldNotBe(session.Pixels[(5 * 16 * 320) + (8 * 16) + 1]);
    }

    [Fact]
    public void Press_GivenTToATlkPerson_ShouldPauseBeforeTheNextPrompt()
    {
        // Arrange: object 0x81 speaks the first string of the village's TLK file.
        var session = InTheVillage();
        var world = session.World!;
        Place(world, x: 32, y: 62, tile: 0x60);
        world.Monsters[5, 4] = 0x81;

        // Act.
        PressAndAdvance(session, BiosKeys.Character('T'));
        session.Press(BiosKeys.Right);
        session.Advance(Frame);
        var paused = Window(session);
        Run(session, 90);

        // Assert.
        paused[3].ShouldBe("HELLO");
        Window(session)[2..].ShouldBe(["HELLO", "CMD:"]);
    }

    [Fact]
    public void Press_GivenAThenADirectionThatKills_ShouldPrintTheHitAndTheReward()
    {
        // Arrange: hit, gold (6 and 0x17) or 1 = 07, experience (1 and 3) + 1 = 02.
        var session = StartedWorld(random: new RandomScript(0x00, 0x06, 0x01, 0xff));
        var world = session.World!;
        world.Monsters[0, 4] = 21;
        world.Monsters[1, 4] = 20;
        world.Monsters[2, 4] = 0x08;
        world.Monsters[3, 4] = 0x30;
        world.Map.SetTile(21, 20, 0x30);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('A'));
        PressAndAdvance(session, BiosKeys.Right);

        // Assert.
        Window(session).ShouldBe(["", "CMD: ATTACK--EAST--HIT!!!", "KILLED--GOLD+07--EXP.+02", "CMD:"]);
        Status(session)[2].ShouldBe("EXP.=0002");
        Status(session)[3].ShouldBe("GOLD=0007");
    }

    [Fact]
    public void Press_GivenTheConversationLogSwitchIsOff_ShouldDoNothingWithTheKey()
    {
        // Arrange.
        var session = TalkingToAGuard(logOn: false);
        Talk(session);
        int[] before = [.. session.Pixels];

        // Act.
        session.ShowConversationLog();

        // Assert.
        session.MapOverlayOpen.ShouldBeFalse();
        session.Pixels.ShouldBe(before);
    }

    [Fact]
    public void Press_GivenUpIntoAWall_ShouldBeBlocked()
    {
        // Arrange.
        var session = InTheDungeon();
        SetCell(session, 6, 5, Wall);

        // Act.
        PressAndAdvance(session, BiosKeys.Up);

        // Assert.
        Window(session)[1].ShouldBe("CMD: ADVANCE-BLOCKED!");
        session.World!.X.ShouldBe((byte)5);
    }

    [Theory]
    [InlineData(0, 1, "CMD: CAST-DOWN LADDER", "TO LEVEL 01")]
    [InlineData(Wall, 0, "IT'S DARK!", "CMD: CAST-DOWN LADDER-FAILED!")]
    public void Press_GivenCDownLadder_ShouldTestTheCellBehindThePlayer(byte behind, byte level, string first, string second)
    {
        // Arrange: the cell behind the player, on level 1 (bugs row 25).
        var session = InTheDungeon(edit: bytes => Ready(bytes, 2, 1));
        SetCell(session, 4, 5 + 16, behind);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('C'));

        // Assert.
        session.World!.DungeonLevel.ShouldBe(level);
        Window(session).ShouldBe([first, second, "IT'S DARK!", "CMD:"]);
    }

    [Fact]
    public void Press_GivenTheWorldScreenAndRepeatedPresses_ShouldFollowEachPressAndRestartTheThreeSeconds()
    {
        // Arrange.
        _extras = new GameEnhancements { ShowSpeed = true };
        var session = StartedWorld();

        // Act.
        for (int i = 0; i < 4; i++)
        {
            PressAndAdvance(session, BiosKeys.CtrlLeft);
        }

        Run(session, 150);
        PressAndAdvance(session, BiosKeys.CtrlLeft);
        Run(session, 150);

        // Assert: 0xff + 5 * 0x200 = 0xaff.
        SpeedText(session).ShouldBe(SpeedRowStart + "  SPEED 24");
    }

    [Trait("Speed", "Heavy")]
    [Fact]
    public void Press_GivenSteadySoundIsOnAndTheEnding_ShouldKeepTheOriginalWaitWhileTheToneIsTheSteadyOne()
    {
        // Act.
        var on = SlowEnding(steady: true);
        var off = SlowEnding(steady: false);

        // Assert: the game's pace is the same, the sound is not.
        on.Frames.ShouldBe(off.Frames);
        on.LongestToneInstructions.ShouldBeLessThan(off.LongestToneInstructions);
    }

    [Fact]
    public void Press_GivenVInADungeonWithAHelm_ShouldUseNone()
    {
        // Arrange.
        var session = InTheDungeon(edit: bytes => bytes[Helm] = 1);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('V'));

        // Assert.
        Window(session)[1].ShouldBe("CMD: VIEW WHAT?");
        session.World!.ToPlayerRecord().ToBytes()[Helm].ShouldBe((byte)1);
    }

    [Fact]
    public void Press_GivenQ_ShouldSaveThePlaceAndStartTheNextPlayThere()
    {
        // Arrange: one step south.
        var session = StartedWorld();
        PressAndAdvance(session, BiosKeys.Down);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('Q'));
        var window = Window(session);
        var again = NewSession();
        _file.Current = SavedPlayer();
        ToTitle(again);
        Type(again, 'p');

        // Assert.
        window[1..].ShouldBe(["CMD: QUIT OR SAVE GAME.", "ONE MOMENT PLEASE!", "CMD:"]);
        (again.World!.X, again.World.Y).ShouldBe(((byte)20, (byte)21));
    }

    [Fact]
    public void Press_GivenSpaceWhenAMonsterHits_ShouldSoundTheAttackAndTheHit()
    {
        // Arrange: no special (0xff), a roll that hits (0x00); 0xff keeps the spawn and the damage roll quiet.
        var session = StartedWorld(random: new RandomScript(0xff, 0x00, 0xff), edit: bytes => bytes[HitPoints] = 0x01);
        session.World!.Monsters[0, 4] = 21;
        session.World.Monsters[1, 4] = 20;
        session.World.Monsters[2, 4] = 0x10;
        session.World.Monsters[3, 4] = 0x30;
        var heard = Listen(session);

        // Act.
        PressAndAdvance(session, BiosKeys.Character(' '));

        // Assert.
        heard.ShouldBe([["Sweep5eac", "Sweep5ef2"]]);
    }

    [Trait("Speed", "Heavy")]
    [Theory]
    [InlineData("545", "YOU ARE ORBITING MERCURY.")]
    [InlineData("123", "YOU ARE IN DEEP SPACE.")]
    public void Press_GivenHAndThreeDigitsInFlight_ShouldHyperwarp(string coordinates, string arrival)
    {
        // Arrange.
        var session = InOrbit();

        // Act.
        Hyperwarp(session, coordinates);

        // Assert: the launch used one unit of fuel and the hyperwarp another.
        FlightWindow(session).ShouldContain(arrival);
        Status(session).ShouldBe(["  FUEL=08", "  XENO=0" + coordinates[0], "  YAKO=0" + coordinates[1], "  ZABO=0" + coordinates[2]]);
    }

    [Fact]
    public void Press_GivenTheWorldMapIsOpen_ShouldMarkThePlayerWithASolidBlock()
    {
        // Arrange: nothing but the starting view is seen, and the tiles have no ink in the cell's last pixel column except through the block.
        _extras = new GameEnhancements { ShowMaps = true };
        var session = WithSidecar(() => StartedOnInEra(2));
        PressAndAdvance(session, BiosKeys.Character(' '));

        // Act.
        session.ShowWorldMap();

        // Assert: all 12 pixels of the player's cell.
        int x = session.World!.X;
        int y = session.World.Y;
        for (int dy = 0; dy < 3; dy++)
        {
            for (int dx = 0; dx < 4; dx++)
            {
                session.Pixels[((HelmMap.OverlayOriginY + (y * 3) + dy) * 320) + HelmMap.OverlayOriginX + (x * 4) + dx].ShouldBe(White);
            }
        }
    }

    [Fact]
    public void Press_GivenAMissInTheWorld_ShouldShowNoFlash()
    {
        // Arrange: nobody to the east.
        var session = StartedWorld();

        // Act.
        PressAndAdvance(session, BiosKeys.Character('A'));
        PressAndAdvance(session, BiosKeys.Right);
        Wait(session, ToneMicroseconds(SpeakerSound.Sweep5fe0) + 50_000);

        // Assert.
        session.ActiveFlashes.ShouldBeEmpty();
    }

    [Fact]
    public void Press_GivenXAboardThePlane_ShouldLeaveItOnTheCell()
    {
        // Arrange.
        var session = InThePlane();
        session.World!.RefreshView(); // As the end of B's turn does.

        // Act.
        PressAndAdvance(session, BiosKeys.Character('X'));

        // Assert.
        session.World!.AvatarTile.ShouldNotBe((byte)0x26);
        session.World.Map.TileAt(20, 20).ShouldBe(ParkedPlaneTile);
    }

    [Fact]
    public void Press_GivenAKnownPeriod_ShouldSurviveANewSessionThroughTheSidecarFile()
    {
        // Arrange.
        _extras = new GameEnhancements { ShowTimePeriod = true };
        var first = WithSidecar(() => StartedOnInEra(4));
        PressAndAdvance(first, BiosKeys.Character('E'));

        // Act: a new run of the same character.
        var second = WithSidecar(() => StartedOnInEra(4), keepFolder: true);

        // Assert.
        Known(second).ShouldBe([false, false, false, false, true]);
        second.TextRow(PeriodRowNumber).TrimEnd().ShouldEndWith("AFTERMATH");
    }

    [Fact]
    public void Press_GivenKOnALadderUpOnLevelZero_ShouldLeaveToTheWorld()
    {
        // Arrange.
        var session = InTheDungeon();
        SetCell(session, 5, 5, LadderUp);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('K'));

        // Assert: the next turn is the world's, at the entrance.
        session.World!.MapNumber.ShouldBe((byte)0);
        (session.World.X, session.World.Y).ShouldBe(((byte)20, (byte)20));
        Window(session)[2].ShouldBe("CMD: KLIMB");
    }

    [Fact]
    public void Press_GivenTheConversationLogSwitchIsOn_ShouldListTheEntriesPauseTheGameAndCloseOnAnyOtherKey()
    {
        // Arrange.
        var session = TalkingToAGuard(logOn: true);
        Talk(session);
        int[] game = [.. session.Pixels];
        byte[] record = session.World!.ToPlayerRecord().ToBytes();

        // Act.
        session.ShowConversationLog();
        session.Advance(TimeSpan.FromSeconds(5));

        // Assert.
        session.MapOverlayOpen.ShouldBeTrue();
        session.TextRow(0).TrimEnd().ShouldBe("CONVERSATION LOG");
        session.TextRow(2).TrimEnd().ShouldBe("A GUARD SAYS: PAY YOUR TAXES!");
        session.TextRow(3).TrimEnd().ShouldBe(string.Empty);
        session.TextRow(24).TrimEnd().ShouldBe("UP/DOWN: SCROLL  ANY OTHER KEY: CLOSE");
        session.Pixels.ShouldNotBe(game);
        PressAndAdvance(session, BiosKeys.Character('A'));
        session.MapOverlayOpen.ShouldBeFalse();
        session.Pixels.ShouldBe(game);
        session.World.ToPlayerRecord().ToBytes().ShouldBe(record);
    }

    [Theory]
    [InlineData(0, "CMD: NEGATE TIME HOW?", "YOU'RE NOT EINSTEIN")]
    [InlineData(1, "CMD: NEGATE TIME", "YOU RUB A COIN...")]
    public void Press_GivenNInADungeon_ShouldNegateOrAsk(byte coins, string first, string second)
    {
        // Arrange.
        var session = InTheDungeon(edit: bytes => bytes[Coins] = coins);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('N'));

        // Assert.
        Window(session).ShouldBe([first, second, "IT'S DARK!", "CMD:"]);
    }

    [Fact]
    public void Press_GivenAKey_ShouldRedrawTheViewAtTheEndOfTheTurn()
    {
        // Arrange: a new tile on the map, not yet drawn.
        var session = StartedWorld();
        session.World!.Map.SetTile(21, 20, 0x30);
        int[] before = ViewArea(session);

        // Act: only the frame that reads the key; more frames would let the idle loop draw the view.
        session.Press(BiosKeys.Character(' '));
        session.Advance(Frame);

        // Assert.
        ViewArea(session).ShouldNotBe(before);
    }

    [Fact]
    public void Press_GivenAnArrowInTheWorld_ShouldMoveTheAvatarOneCell()
    {
        // Arrange.
        var session = StartedWorld();
        byte y = session.World!.Y;

        // Act.
        PressAndAdvance(session, BiosKeys.Down);

        // Assert.
        session.World.Y.ShouldBe((byte)(y + 1));
    }

    [Fact]
    public void Press_GivenTToAWizard_ShouldWaitForTheDigitOfTheMenu()
    {
        // Arrange: the wizard's shop is the south-west quarter of a village, over the counter.
        var session = InTheVillage(edit: bytes => bytes[CharacterClass] = 2);
        var world = session.World!;
        world.Map.SetTile(32, 62, 0x7c);
        world.Map.SetTile(33, 62, 0x68);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('T'));
        PressAndAdvance(session, BiosKeys.Right);
        Run(session, 200);
        var asked = Window(session);
        PressAndAdvance(session, BiosKeys.Character('0'));

        // Assert: no idle PASS and no time-out while the menu waits.
        asked[3].ShouldBe("BIR IKI UC...?");
        Window(session).ShouldContain("UGURLA OLSUN!");
        Window(session)[3].ShouldBe("CMD:");
    }

    [Fact]
    public void Press_GivenADungeonDifferentFromEveryOtherEra_ShouldKeepItsOwnKey()
    {
        // Arrange: only era 2 has a dungeon file.
        var session = WithSidecar(() => InTheDungeon(edit: bytes => bytes[Torches] = 1));

        // Act.
        PressAndAdvance(session, BiosKeys.Character('I'));

        // Assert.
        _sidecarFile!.GetSidecar(session.World!.ToPlayerRecord()).IsMapCellSeen(DungeonMapKey, 0, session.World.X, session.World.Y).ShouldBeTrue();
    }

    [Fact]
    public void Press_GivenTheWorldScreenAndTheTimePeriod_ShouldShowTheSpeedInPriorityAndGiveTheTimePeriodBack()
    {
        // Arrange.
        _extras = new GameEnhancements { ShowSpeed = true, ShowTimePeriod = true };
        var session = StartedOn(SignTile);
        session.TextRow(PeriodRowNumber).TrimEnd().ShouldBe(new string(' ', 30) + "?");

        // Act and assert.
        PressAndAdvance(session, BiosKeys.CtrlLeft);
        SpeedText(session).ShouldBe(SpeedRowStart + "  SPEED 27");
        Run(session, 200);
        session.TextRow(PeriodRowNumber).TrimEnd().ShouldBe(new string(' ', 30) + "?");
    }

    [Fact]
    public void Press_GivenCDownLadderWithTheFix_ShouldTestThePlayersOwnCell()
    {
        // Arrange.
        _bugs = OriginalBugs.Faithful with { FixDungeonLadderSpell = true };
        var session = InTheDungeon(edit: bytes => Ready(bytes, 2, 1));
        SetCell(session, 4, 5 + 16, Wall);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('C'));

        // Assert.
        session.World!.DungeonLevel.ShouldBe((byte)1);
    }

    [Fact]
    public void Press_GivenQ_ShouldSaveTheGameSpeedAndTheKey()
    {
        // Arrange: two steps slower.
        var session = StartedWorld();
        PressAndAdvance(session, BiosKeys.CtrlLeft);
        PressAndAdvance(session, BiosKeys.CtrlLeft);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('Q'));

        // Assert: reset_timer leaves 0x00ff (06ac) and each Ctrl+Left adds 0x0200 (4fa0), so the word at 0x3e is 0x04ff, low byte first; 0x27 holds the last key.
        var saved = _store.Files["PLAYER"];
        saved[0x3e..0x40].ShouldBe([0xff, 0x04]);
        saved[0x27].ShouldBe((byte)'Q');
    }

    [Fact]
    public void Press_GivenLInFlightOverGrass_ShouldEndTheFlightWithoutABeep()
    {
        // Arrange.
        var session = InThePlane();
        PressAndAdvance(session, BiosKeys.Character('L'));
        var heard = Listen(session);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('L'));
        Run(session, RoundFrames * 2);

        // Assert: the key went to the flight, so [5d] still holds the L that started it.
        heard.SelectMany(action => action).ShouldNotContain("Beep");
        Window(session).ShouldContain("CMD: LAND PLANE.");
        session.World!.ToPlayerRecord().ToBytes()[LastKey].ShouldBe((byte)'L');
    }

    [Fact]
    public void Press_GivenAThenADirectionWithNobodyThere_ShouldMiss()
    {
        // Arrange.
        var session = StartedWorld();

        // Act.
        PressAndAdvance(session, BiosKeys.Character('A'));
        PressAndAdvance(session, BiosKeys.Left);

        // Assert.
        Window(session).ShouldBe(["", "", "CMD: ATTACK--WEST--MISS", "CMD:"]);
    }

    [Trait("Speed", "Heavy")]
    [Fact]
    public void Press_GivenHToTheSun_ShouldEndTheFlightAndReturnToTheTitleOnAKey()
    {
        // Arrange.
        var session = InOrbit();

        // Act.
        Hyperwarp(session, "444");
        var burnt = FlightWindow(session);
        var playfield = session.Pixels.Take(320 * 160).Distinct().ToArray();
        PressAndAdvance(session, BiosKeys.Character('x'));

        // Assert.
        burnt.ShouldContain("YOU HIT THE SUN!");
        playfield.ShouldBe([CgaColors.Palette1[0]]);
        session.Phase.ShouldBe(BootPhase.Title);
    }

    [Fact]
    public void Press_GivenAStepWithAMonsterBesideTheAvatar_ShouldLetTheMonsterHit()
    {
        // Arrange: gate 0xff (no special), hit roll 0, spawn 0xff (none), damage roll 0xff.
        var session = StartedWorld(random: new RandomScript(0xff, 0x00, 0xff, 0xff));
        var world = session.World!;
        world.Monsters[0, 4] = 22;
        world.Monsters[1, 4] = 20;
        world.Monsters[2, 4] = 0x40;
        world.Monsters[3, 4] = 0x30;
        world.Map.SetTile(22, 20, 0x30);

        // Act: the avatar steps south and the monster, now two cells away on the diagonal, closes in or strikes.
        PressAndAdvance(session, BiosKeys.Down);

        // Assert: a monster turn ran, so the monster has moved off its cell.
        (world.Monsters[0, 4], world.Monsters[1, 4]).ShouldNotBe(((byte)22, (byte)20));
    }

    [Fact]
    public void Press_GivenDOnALadderDown_ShouldGoDownALevel()
    {
        // Arrange.
        var session = InTheDungeon();
        SetCell(session, 5, 5, LadderDown);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('D'));

        // Assert.
        session.World!.DungeonLevel.ShouldBe((byte)1);
        Window(session).ShouldBe(["CMD: DESCEND", "TO LEVEL 01", "IT'S DARK!", "CMD:"]);
    }

    [Fact]
    public void Press_GivenTheSoundIsOff_ShouldPlayNothing()
    {
        // Arrange.
        var session = StartedWorld();
        PressAndAdvance(session, BiosKeys.CtrlS);
        var heard = Listen(session);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('5'));
        PressAndAdvance(session, BiosKeys.Down);

        // Assert.
        heard.ShouldBeEmpty();
    }

    [Fact]
    public void Press_GivenAnotherPlanet_ShouldShowNoPeriodAndRecordNothing()
    {
        // Arrange: destination 3 (a planet), era byte 3 holds the planet number.
        _extras = new GameEnhancements { ShowTimePeriod = true };
        var session = WithSidecar(() => StartedOnPlanet());

        // Act.
        PressAndAdvance(session, BiosKeys.Character('E'));

        // Assert.
        session.TextRow(PeriodRowNumber).Trim().ShouldBeEmpty();
        Known(session).ShouldAllBe(known => !known);
    }

    [Theory]
    [InlineData('R', "9-QU, WHICH? 0", "HANDS READY.")]
    [InlineData('W', "WHICH? 0", "SKIN READY.")]
    public void Press_GivenRAndWInADungeon_ShouldReadADigit(char letter, string asked, string ready)
    {
        // Arrange.
        var session = InTheDungeon();

        // Act.
        PressAndAdvance(session, BiosKeys.Character(letter));
        PressAndAdvance(session, BiosKeys.Character('0'));

        // Assert.
        Window(session).ShouldBe([asked, ready, "IT'S DARK!", "CMD:"]);
    }

    [Fact]
    public void Press_GivenAKeyWhenTheMonsterLoopKills_ShouldNotRedrawTheView()
    {
        // Arrange: no hundred hit points to lose, Minax within reach in a village, and a new tile on the map, not yet drawn.
        var session = InTheVillage(edit: bytes =>
        {
            bytes[HitPoints] = 0x00;
            bytes[HitPoints + 1] = 0x50;
        });
        var world = session.World!;
        (world.Monsters[0, 4], world.Monsters[1, 4], world.Monsters[2, 4], world.Monsters[3, 4]) = ((byte)(world.X + 1), world.Y, 0x10, 0x40);
        world.Map.SetTile((byte)(world.X + 2), world.Y, 0x30);
        int[] before = ViewArea(session);

        // Act.
        session.Press(BiosKeys.Character(' '));
        session.Advance(Frame);
        Wait(session, 2_000_000); // Minax's strike flashes the disc on the player while its tone lasts (0fb2-0fb8).

        // Assert.
        Window(session).ShouldContain("A IS DEAD!");
        ViewArea(session).ShouldBe(before);
    }

    [Fact]
    public void Press_GivenTowersWithDifferentWalls_ShouldKeepThemApartAndShareEqualOnes()
    {
        // Arrange: in the tower of era 2, era 1 has equal walls and era 3 differs.
        var session = WithSidecar(() =>
        {
            var started = StartedWorld(edit: bytes => bytes[Torches] = 1);
            started.World!.Map.SetTile(20, 20, TowerTile);
            started.World.RefreshView();
            AddDungeonOfEra(2, different: false, map: 4);
            AddDungeonOfEra(1, different: false, map: 4);
            AddDungeonOfEra(3, different: true, map: 4);
            var seeded = _sidecarFile!.GetSidecar(started.World.ToPlayerRecord());
            seeded.MarkMapCellSeen((2 * 8) + 4, 3, 2, 2);
            seeded.MarkMapCellSeen((3 * 8) + 4, 3, 3, 3);
            PressAndAdvance(started, BiosKeys.Character('E'));
            return started;
        });

        // Act.
        PressAndAdvance(session, BiosKeys.Character('I'));

        // Assert: the cell is under era 1's key and era 3's memory is not mixed in.
        var sidecar = _sidecarFile!.GetSidecar(session.World!.ToPlayerRecord());
        sidecar.IsMapCellSeen((1 * 8) + 4, 0, session.World.X, session.World.Y).ShouldBeTrue();
        sidecar.IsMapCellSeen((3 * 8) + 4, 0, session.World.X, session.World.Y).ShouldBeFalse();
        sidecar.IsMapCellSeen((1 * 8) + 4, 3, 2, 2).ShouldBeTrue(); // era 2's memory is united into it
        sidecar.IsMapCellSeen((1 * 8) + 4, 3, 3, 3).ShouldBeFalse(); // era 3's is not
    }

    [Fact]
    public void Press_GivenTheWorldMapAfterTheHelm_ShouldShowTheWholeMapAndRememberIt()
    {
        // Arrange.
        _extras = new GameEnhancements { ShowMaps = true };
        var session = WithSidecar(() => ViewingHelmMap());
        PressAndAdvance(session, BiosKeys.Character(' '));

        // Act.
        session.ShowWorldMap();
        int lit = Enumerable.Range(0, 64 * 64).Count(i => session.Pixels[((HelmMap.OverlayOriginY + (i / 64 * 3)) * 320) + HelmMap.OverlayOriginX + (i % 64 * 4)] == White);
        var next = WithSidecar(() => StartedWorld(), keepFolder: true);

        // Assert: the first pixel of every dense tile is lit, whether or not it was ever in view, and a new session of the character knows the whole era.
        lit.ShouldBe(545); // The 544 dense cells of the helm test map (x <= y / 4), and the player block over a blank cell.
        var loaded = _sidecarFile!.GetSidecar(next.World!.ToPlayerRecord());
        loaded.IsWorldCellSeen(2, 0, 0).ShouldBeTrue();
        loaded.IsWorldCellSeen(2, 63, 63).ShouldBeTrue();
        loaded.IsWorldCellSeen(1, 0, 0).ShouldBeFalse();
    }

    [Theory]
    [InlineData(3, "CMD: CAST-UP LADDER")]
    [InlineData(5, "CMD: CAST-SURFACE")]
    public void Press_GivenCASpellThatLeaves_ShouldGoBackToTheWorld(byte spell, string line)
    {
        // Arrange.
        var session = InTheDungeon(edit: bytes => Ready(bytes, spell, 1));

        // Act.
        PressAndAdvance(session, BiosKeys.Character('C'));

        // Assert.
        session.World!.MapNumber.ShouldBe((byte)0);
        (session.World.X, session.World.Y).ShouldBe(((byte)20, (byte)20));
        Window(session)[2].ShouldBe(line);
    }

    [Fact]
    public void Press_GivenAStepWhileAMonsterParalysesTheLegs_ShouldShowBothTexts()
    {
        // Arrange: the special of tile 0x34 hits (random 0 below 0x20) and sets the movement countdown to 5.
        var session = StartedWorld(random: new RandomScript(0x00, 0x05, 0xff));
        var world = session.World!;
        world.Monsters[0, 4] = 21;
        world.Monsters[1, 4] = 20;
        world.Monsters[2, 4] = 0x40;
        world.Monsters[3, 4] = 0x34;
        world.Map.SetTile(21, 20, 0x34);

        // Act.
        PressAndAdvance(session, BiosKeys.Up);
        var struck = Window(session);
        PressAndAdvance(session, BiosKeys.Up);

        // Assert.
        struck.ShouldBe(["", "CMD: NORTH", "LEGS PARALIZED!", "CMD:"]);
        Window(session)[1..3].ShouldContain("CMD: NORTH--PARALIZED!");
        Window(session).ShouldContain("--INVALID MOVE!");
    }

    [Fact]
    public void Press_GivenTheSpeedSwitchIsOffAndKeyPresses_ShouldChangeNothingOnTheFrame()
    {
        // Arrange: the same world with and without the speed keys pressed (the speed word itself is not on the frame).
        var untouched = StartedWorld();
        var pressed = StartedWorld();

        // Act.
        PressAndAdvance(pressed, BiosKeys.CtrlRight);
        Run(pressed, 5);
        Run(untouched, 8);

        // Assert.
        pressed.Pixels.ShouldBe(untouched.Pixels);
        SpeedText(pressed).ShouldBeEmpty();
    }

    [Fact]
    public void Press_GivenKWithoutALadder_ShouldSayWhat()
    {
        // Arrange.
        var session = InTheDungeon();

        // Act.
        PressAndAdvance(session, BiosKeys.Character('K'));

        // Assert.
        Window(session)[1].ShouldBe("CMD: KLIMB-WHAT?");
    }

    [Theory]
    [InlineData(0x00, true)]
    [InlineData(0xff, false)]
    public void Press_GivenAInADungeonThatHits_ShouldShowTheDiscOnThePlayerOnlyOnAHit(byte roll, bool disc)
    {
        // Arrange: 2e96 is reached after the hit roll only; a miss goes to 2f64.
        var session = InTheDungeon(random: AfterTheEntryTurn(roll));
        PlaceMonster(session, 6, 5, kind: 1);

        // Act: the swing 5fe0 sounds first, then the disc around 5ed7 (owner decision U2-G12: the player's cell).
        PressAndAdvance(session, BiosKeys.Character('A'));
        Wait(session, ToneMicroseconds(SpeakerSound.Sweep5fe0) + 50_000);
        var during = session.ActiveFlashes.ToList();
        Wait(session, ToneMicroseconds(SpeakerSound.Sweep5ed7));

        // Assert.
        during.ShouldBe(disc ? [new ScreenFlash(FlashShape.Disc, 144, 80)] : []);
        session.ActiveFlashes.ShouldBeEmpty();
    }

    [Fact]
    public void Press_GivenE_ShouldSaveItsOwnKeyInTheRecord()
    {
        // Arrange and act: entering a village saves the world first (22fd).
        InTheVillage();

        // Assert.
        _store.Files["PLAYER"][0x27].ShouldBe((byte)'E');
    }

    [Fact]
    public void Press_GivenTheConversationLogIsOpenAndTheArrows_ShouldScrollWithinTheLines()
    {
        // Arrange: 30 people, one line each and a blank line between, so the log (59 lines) is longer than the 21 rows.
        _extras = new GameEnhancements { ConversationLog = true };
        var session = WithSidecar(() => StartedWorld());
        var sidecar = _sidecarFile!.GetSidecar(session.World!.ToPlayerRecord());
        for (int i = 1; i <= 30; i++)
        {
            sidecar.AddConversation($"PERSON {i}", "HELLO");
        }

        // Act and assert.
        session.ShowConversationLog();
        session.TextRow(2).TrimEnd().ShouldBe("PERSON 1: HELLO");
        session.Press(BiosKeys.Up);
        session.TextRow(2).TrimEnd().ShouldBe("PERSON 1: HELLO");
        session.Press(BiosKeys.Down);
        session.TextRow(2).TrimEnd().ShouldBe(string.Empty);
        session.Press(BiosKeys.Down);
        session.TextRow(2).TrimEnd().ShouldBe("PERSON 2: HELLO");
        for (int i = 0; i < 200; i++)
        {
            session.Press(BiosKeys.Down);
        }

        session.MapOverlayOpen.ShouldBeTrue();
        session.TextRow(2).TrimEnd().ShouldBe("PERSON 20: HELLO");
        session.TextRow(2 + 20).TrimEnd().ShouldBe("PERSON 30: HELLO");
        session.Press(BiosKeys.Up);
        session.TextRow(2).TrimEnd().ShouldBe(string.Empty);
        session.TextRow(2 + 20).TrimEnd().ShouldBe(string.Empty);
        session.Press(BiosKeys.Escape);
        session.MapOverlayOpen.ShouldBeFalse();
    }

    [Theory]
    [InlineData("West", -1, 0)]
    [InlineData("South", 0, 1)]
    public void Press_GivenAnArrowInFlight_ShouldFlyThatWay(string arrow, int stepX, int stepY)
    {
        // Arrange.
        var session = InThePlane();
        PressAndAdvance(session, BiosKeys.Character('L'));
        PressAndAdvance(session, arrow == "West" ? BiosKeys.Left : BiosKeys.Down);
        Run(session, RoundFrames);
        (int x, int y) = (session.World!.X, session.World.Y);

        // Act.
        Run(session, RoundFrames);

        // Assert.
        Math.Sign(session.World.X - x).ShouldBe(stepX);
        Math.Sign(session.World.Y - y).ShouldBe(stepY);
    }

    [Fact]
    public void Press_GivenTheSidecarFileCannotBeWritten_ShouldKeepPlayingAndShowThePeriodForTheRun()
    {
        // Arrange: the save folder is a file, so nothing can be written there.
        string blocker = Path.Combine(Path.GetTempPath(), "u2-period-" + Guid.NewGuid().ToString("N"));
        File.WriteAllText(blocker, "x");
        try
        {
            _sidecarFile = new SidecarPlayerFile(_file, Path.Combine(blocker, "save"));
            _extras = new GameEnhancements { ShowTimePeriod = true };
            var session = StartedOnInEra(2);

            // Act.
            PressAndAdvance(session, BiosKeys.Character('E'));

            // Assert.
            session.TextRow(PeriodRowNumber).TrimEnd().ShouldEndWith("B.C.");
        }
        finally
        {
            File.Delete(blocker);
        }
    }

    [Theory]
    [InlineData('S', "CMD: STEAL DIRECT-EAST", "NO LUCK!")]
    [InlineData('T', "CMD: TRANSACT-EAST", "FUNNY, NO RESPONSE!")]
    [InlineData('U', "CMD: UNLOCK DIRECTION-EAST", "NO DOOR THERE!")]
    public void Press_GivenSTAndUInADungeon_ShouldReadADirectionAndFindNothing(char letter, string first, string second)
    {
        // Arrange.
        var session = InTheDungeon();

        // Act.
        PressAndAdvance(session, BiosKeys.Character(letter));
        PressAndAdvance(session, BiosKeys.Right);

        // Assert.
        Window(session).ShouldBe([first, second, "IT'S DARK!", "CMD:"]);
    }

    [Fact]
    public void Press_GivenADigitInADungeon_ShouldBeIllegal()
    {
        // Arrange.
        var session = InTheDungeon();

        // Act.
        PressAndAdvance(session, BiosKeys.Character('5'));

        // Assert.
        Window(session)[1].ShouldBe("CMD: -ILLEGAL COMMAND!");
    }

    [Fact]
    public void Press_GivenQInAVillage_ShouldRefuseIt()
    {
        // Arrange.
        var session = InTheVillage();

        // Act.
        PressAndAdvance(session, BiosKeys.Character('Q'));

        // Assert.
        Window(session)[1..].ShouldBe(["CMD: QUIT OR SAVE GAME.", "ONLY OUTDOORS!", "CMD:"]);
    }

    [Fact]
    public void Press_GivenAThenADirectionInTheWorld_ShouldAttackTheMonsterThere()
    {
        // Arrange: agility 0x50 and a random 0 make the swing hit.
        var session = StartedWorld(random: new RandomScript(0x00, 0xff));
        var world = session.World!;
        world.Monsters[0, 4] = 21;
        world.Monsters[1, 4] = 20;
        world.Monsters[2, 4] = 0x40;
        world.Monsters[3, 4] = 0x30;
        world.Map.SetTile(21, 20, 0x30);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('A'));
        PressAndAdvance(session, BiosKeys.Right);

        // Assert: the monster lost health to the hit.
        world.Monsters[2, 4].ShouldBeLessThan((byte)0x40);
    }

    [Fact]
    public void Press_GivenAStepAgainstAWallInADungeon_ShouldBeep()
    {
        // Arrange.
        var session = InTheDungeon();
        SetCell(session, 6, 5, Wall);
        var heard = Listen(session);

        // Act.
        PressAndAdvance(session, BiosKeys.Up);

        // Assert.
        heard.ShouldBe([["Beep"]]);
    }

    [Fact]
    public void Press_GivenCSurfaceWithoutTheWorldMap_ShouldShowTheDiskMessage()
    {
        // Arrange.
        var session = InTheDungeon(edit: bytes => Ready(bytes, 5, 1));
        _store.Files.Remove(MapFileNames.ForLoad(MapFileFamily.Era, 2, 0).Map);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('C'));

        // Assert: the message screen, whose key returns to the title.
        PressAndAdvance(session, BiosKeys.Character(' '));
        session.Phase.ShouldBe(BootPhase.Title);
    }

    [Fact]
    public void Press_GivenADungeon_ShouldShowTheSpeedAfterAPress()
    {
        // Arrange.
        _extras = new GameEnhancements { ShowSpeed = true };
        var session = StartedOn(DungeonTile);
        AddDungeon(5);
        PressAndAdvance(session, BiosKeys.Character('E'));

        // Act.
        PressAndAdvance(session, BiosKeys.CtrlLeft);

        // Assert.
        SpeedText(session).ShouldBe(SpeedRowStart + "  SPEED 27");
    }

    [Theory]
    [InlineData('D', 1)]
    [InlineData('K', 0)]
    public void Press_GivenDOrKWithoutALadder_ShouldBeepOnlyForD(char letter, int actions)
    {
        // Arrange.
        var session = InTheDungeon();
        var heard = Listen(session);

        // Act.
        PressAndAdvance(session, BiosKeys.Character(letter));

        // Assert.
        heard.Count.ShouldBe(actions);
    }

    [Fact]
    public void Press_GivenAStepWhileASleepSpellHits_ShouldSleepThroughTheNextTurns()
    {
        // Arrange: the special of tile 0x3c sets the action countdown to 3; the first sleeping turn follows at once.
        var session = StartedWorld(random: new RandomScript(0x00, 0x03, 0xff));
        var world = session.World!;
        world.Monsters[0, 4] = 21;
        world.Monsters[1, 4] = 20;
        world.Monsters[2, 4] = 0x40;
        world.Monsters[3, 4] = 0x3c;
        world.Map.SetTile(21, 20, 0x3c);

        // Act.
        session.Press(BiosKeys.Up);
        session.Advance(Frame);
        var asleep = Window(session);
        Run(session, 30);

        // Assert.
        asleep.ShouldBe(["", "CMD: NORTH", "SLEEP SPELL!", "CMD: ZZZZZZZZZZZZZZZZZZZZ"]);
        world.ActionBlockTimer.ShouldBe((byte)0);
        Window(session)[3].ShouldBe("CMD:");
    }

    [Trait("Speed", "Heavy")]
    [Fact]
    public void Press_GivenLInAVillage_ShouldFlyOutAndStopOnTheWorldMap()
    {
        // Arrange: a plane under the player inside the village.
        var session = InTheVillage(edit: bytes =>
        {
            bytes[BrassButton] = 1;
            bytes[PlaneItem] = 1;
        });
        var world = session.World!;
        world.Map.SetTile(world.X, world.Y, ParkedPlaneTile);
        world.RefreshView();
        BoardCommand.Run(world);

        // Act: more rounds than the village is high.
        PressAndAdvance(session, BiosKeys.Character('L'));
        Run(session, RoundFrames * 70);
        (byte x, byte y) = (world.X, world.Y);
        Run(session, RoundFrames * 3);

        // Assert: back where the village was entered, and no longer flying.
        world.MapNumber.ShouldBe((byte)0);
        (world.X, world.Y).ShouldBe((x, y));
        (x, y).ShouldBe(((byte)20, (byte)20));
    }

    [Fact]
    public void Press_GivenTInADungeonAtAMonster_ShouldGetNoResponse()
    {
        // Arrange.
        var session = InTheDungeon();
        PlaceMonster(session, 6, 5, kind: 1);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('T'));
        PressAndAdvance(session, BiosKeys.Right);

        // Assert.
        Window(session)[1].ShouldBe("FUNNY, NO RESPONSE!");
    }

    [Fact]
    public void Press_GivenY_ShouldEchoWhatIsTypedUntilReturn()
    {
        // Arrange.
        var session = StartedWorld();

        // Act.
        PressAndAdvance(session, BiosKeys.Character('Y'));
        PressAndAdvance(session, BiosKeys.Character('h'));
        PressAndAdvance(session, BiosKeys.Character('i'));
        Run(session, 200);
        var typing = Window(session);
        PressAndAdvance(session, BiosKeys.Character('\r'));

        // Assert: nothing times out while the player types.
        typing[2..].ShouldBe(["CMD: YELL WHAT?", "HI"]);
        Window(session)[3].ShouldBe("CMD:");
    }

    [Fact]
    public void Press_GivenThePlane_ShouldShowTheSpeedAfterAPress()
    {
        // Arrange.
        _extras = new GameEnhancements { ShowSpeed = true };
        var session = InThePlane();
        PressAndAdvance(session, BiosKeys.Character('L'));

        // Act.
        PressAndAdvance(session, BiosKeys.CtrlLeft);
        Run(session, 4);

        // Assert.
        SpeedText(session).ShouldBe(SpeedRowStart + "  SPEED 27");
    }

    [Fact]
    public void Press_GivenLOnTheWorldMap_ShouldShowTheKeyOfPatternsAndGoBackOnAnyKeyAndCloseOnTheNext()
    {
        // Arrange.
        _extras = new GameEnhancements { ShowMaps = true };
        var session = WithSidecar(() => StartedOnInEra(2));
        PressAndAdvance(session, BiosKeys.Character(' '));
        session.ShowWorldMap();
        session.TextRow(4).ShouldStartWith("L:");

        // Act and assert: the key page names the patterns and draws each one beside its name.
        PressAndAdvance(session, BiosKeys.Character('L'));
        session.MapOverlayOpen.ShouldBeTrue();
        session.TextRow(0).TrimEnd().ShouldBe("WORLD MAP KEY: B.C.");
        string[] names = ["BLANK: WATER, OR NOT SEEN YET", "MARSH", "GRASS", "WOODS", "MOUNTAINS", "VILLAGE, TOWN, TOWER,", "CASTLE, DUNGEON OR SIGN", "YOU"];
        string page = string.Join('\n', Enumerable.Range(0, 25).Select(row => session.TextRow(row).Trim()));
        names.ShouldAllBe(name => page.Contains(name, StringComparison.Ordinal));
        session.TextRow(24).TrimEnd().ShouldBe("ANY KEY: BACK TO THE MAP");
        int Lit(int row) => Enumerable.Range(16, 16).Sum(x => Enumerable.Range(0, 3).Count(dy => session.Pixels[((((row * 8) + 2) + dy) * 320) + x] == White));
        Lit(5).ShouldBe(8); // Marsh: two pixels in each of four cells.
        Lit(7).ShouldBe(8); // Grass.
        Lit(9).ShouldBe(16); // Woods: four pixels in each cell.
        Lit(11).ShouldBe(32); // Mountains: eight pixels in each cell.
        Lit(3).ShouldBe(0); // Blank has no swatch.
        PressAndAdvance(session, BiosKeys.Character('A'));
        session.MapOverlayOpen.ShouldBeTrue();
        session.TextRow(0).ShouldStartWith("WORLD MAP: B.C.");
        PressAndAdvance(session, BiosKeys.Character('A'));
        session.MapOverlayOpen.ShouldBeFalse();
    }

    [Fact]
    public void Press_GivenCPasswall_ShouldOpenTheWayAhead()
    {
        // Arrange.
        var session = InTheDungeon(edit: bytes => Ready(bytes, 4, 1));
        SetCell(session, 6, 5, Wall);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('C'));
        PressAndAdvance(session, BiosKeys.Up);

        // Assert.
        session.World!.X.ShouldBe((byte)6);
    }

    [Fact]
    public void Press_GivenAInADungeonWithTheSoundOff_ShouldShowNoDisc()
    {
        // Arrange.
        var session = InTheDungeon(random: AfterTheEntryTurn(0x00));
        PlaceMonster(session, 6, 5, kind: 1);
        PressAndAdvance(session, BiosKeys.CtrlS);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('A'));
        Wait(session, ToneMicroseconds(SpeakerSound.Sweep5fe0) + 50_000);

        // Assert.
        session.ActiveFlashes.ShouldBeEmpty();
    }

    [Fact]
    public void Press_GivenMThenADigitInTheWorld_ShouldReadyThatSpell()
    {
        // Arrange.
        var session = StartedWorld();

        // Act: other keys are ignored until a digit arrives.
        PressAndAdvance(session, BiosKeys.Character('M'));
        PressAndAdvance(session, BiosKeys.Character('x'));
        PressAndAdvance(session, BiosKeys.Character('7'));

        // Assert.
        session.World!.ToPlayerRecord().ToBytes()[0x2d].ShouldBe((byte)7);
    }

    [Theory]
    [InlineData(1, 1, "Sweep5fc3")]
    [InlineData(4, 1, "Sweep5fc3,Sweep5e83")]
    [InlineData(1, 0, "Sweep5e83")]
    public void Press_GivenCInADungeon_ShouldSoundTheChargeAndARefusal(byte spell, byte charges, string expected)
    {
        // Arrange.
        var session = InTheDungeon(edit: bytes => Ready(bytes, spell, charges));
        var heard = Listen(session);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('C'));

        // Assert.
        heard.ShouldBe([[.. expected.Split(',')]]);
    }

    [Trait("Speed", "Heavy")]
    [Fact]
    public void Press_GivenLInOrbit_ShouldDrawTheViewOfTheTouchdownWalk()
    {
        // Arrange.
        var session = InOrbit();
        AddEarth(tile: 0x08);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('L'));
        Run(session, 60);

        // Assert.
        ViewHasInk(session).ShouldBeTrue();
    }

    [Fact]
    public void Press_GivenSpaceAndAStrongMagicMonster_ShouldPutThePlayerToSleep()
    {
        // Arrange: 62 random bytes for the entry turn's spawn and 60 for the next one (one slot is taken), then a special strike and two turns of sleep.
        byte[] script = [.. Enumerable.Repeat((byte)0xff, 122), 0x00, 0x02, 0xff];
        var session = InTheDungeon(random: new RandomScript(script));
        PlaceMonster(session, 6, 5, kind: 7);

        // Act.
        PressAndAdvance(session, BiosKeys.Character(' '));

        // Assert: the sleeping turn prints its letters and reads no key.
        Window(session)[0].ShouldBe("IT'S DARK!");
        Window(session)[1].ShouldStartWith("CMD: ZZZZ");

        // Act and assert: it ends by itself and the player can act again.
        Wait(session, 500_000);
        Window(session)[3].ShouldBe("CMD:");
    }

    [Fact]
    public void Press_GivenOInADungeonWithNobodyThere_ShouldAskWhom()
    {
        // Arrange.
        var session = InTheDungeon();

        // Act.
        PressAndAdvance(session, BiosKeys.Character('O'));
        PressAndAdvance(session, BiosKeys.Right);

        // Assert.
        Window(session).ShouldBe(["CMD: OFFER GOLD DIRECT-EAST", "OFFER TO WHOM?", "IT'S DARK!", "CMD:"]);
    }

    [Trait("Speed", "Heavy")]
    [Fact]
    public void Press_GivenTheRocket_ShouldKeepTheSpeedShownAllTheTimeWithoutCuttingItAtThreeSeconds()
    {
        // Arrange.
        _extras = new GameEnhancements { ShowSpeed = true };
        var session = InOrbit();

        // Act.
        Run(session, 400);

        // Assert.
        SpeedText(session).ShouldBe(SpeedRowStart + "  SPEED 27");
    }

    [Fact]
    public void Press_GivenCKill_ShouldShowTheRewardWithoutHit()
    {
        // Arrange.
        var session = InTheDungeon(random: AfterTheEntryTurn(0x11, 0x01), edit: bytes => Ready(bytes, 9, 1));
        PlaceMonster(session, 6, 5, kind: 1);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('C'));

        // Assert.
        Window(session).ShouldBe(["CMD: CAST-KILL", "KILLED--GOLD+11--EXP.+01", "IT'S DARK!", "CMD:"]);
    }

    [Fact]
    public void Press_GivenVWithAHelm_ShouldShowTheMapUntilAKey()
    {
        // Arrange: tile 8 everywhere.
        var session = StartedWorld(edit: bytes => bytes[Helm] = 0x01);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('V'));
        Run(session, 200);
        var viewing = Window(session);
        int lit = session.Pixels[(16 * 320) + 17];
        int outside = session.Pixels[(16 * 320) + 15];
        PressAndAdvance(session, BiosKeys.Character('x'));

        // Assert: the pixel of the first cell is white, the one left of the map is black, and the helm is used up.
        viewing[2..].ShouldBe(["CMD: VIEW", "WITH MAGICAL HELM!"]);
        lit.ShouldBe(CgaColors.Palette1[3]);
        outside.ShouldBe(CgaColors.Palette1[0]);
        Window(session)[3].ShouldBe("CMD:");
        session.World!.ToPlayerRecord().ToBytes()[Helm].ShouldBe((byte)0);
    }

    [Fact]
    public void Press_GivenCInTheWorldWithAReadiedSpell_ShouldUseACharge()
    {
        // Arrange: the character holds a wand and has spell 3 readied with 5 charges.
        var session = StartedWorld();
        var world = session.World!;

        // Act.
        PressAndAdvance(session, BiosKeys.Character('C'));

        // Assert.
        world.ToPlayerRecord().ToBytes()[0x80 + 3].ShouldBe((byte)0x04);
    }

    [Fact]
    public void Press_GivenCAndMInTheWorld_ShouldPrintTheSpellTexts()
    {
        // Arrange: spell 3 is readied.
        var session = StartedWorld();

        // Act.
        PressAndAdvance(session, BiosKeys.Character('C'));
        var cast = Window(session);
        PressAndAdvance(session, BiosKeys.Character('M'));
        PressAndAdvance(session, BiosKeys.Character('7'));

        // Assert.
        cast.ShouldBe(["", "", "CMD: CAST-UP LADDER-FAILED!", "CMD:"]);
        Window(session).ShouldBe(["CMD: CAST-UP LADDER-FAILED!", "CMD: MAGIC SPELL READY #7", "SPELL READY => MAGIC MISSILE", "CMD:"]);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, false)]
    [InlineData(1, true)]
    [InlineData(0, true)]
    public void Press_GivenOInADungeonAtAMonsterOnAnyLevel_ShouldPayItUnlessFixed(byte level, bool fix)
    {
        // Arrange: a monster beside the player by x and y, on this level or the next one (bugs row 26).
        bool refused = fix && level != 0;
        _bugs = OriginalBugs.Faithful with { FixDungeonOfferLevel = fix };
        var session = InTheDungeon(edit: bytes => bytes[GoldHundreds] = 0x01);
        PlaceMonster(session, 6, 5, kind: 1);
        session.World!.Monsters[4, 4] = level;

        // Act.
        PressAndAdvance(session, BiosKeys.Character('O'));
        PressAndAdvance(session, BiosKeys.Right);
        if (!refused)
        {
            PressAndAdvance(session, BiosKeys.Character('1'));
        }

        // Assert.
        if (refused)
        {
            Window(session)[1].ShouldBe("OFFER TO WHOM?");
            session.World.ToPlayerRecord().ToBytes()[GoldHundreds].ShouldBe((byte)0x01);
        }
        else
        {
            Window(session).ShouldBe(["HOW MUCH (*100) ? 1", "THANK YOU VERY MUCH!", "IT'S DARK!", "CMD:"]);
            session.World.ToPlayerRecord().ToBytes()[GoldHundreds].ShouldBe((byte)0x00);
        }
    }

    [Fact]
    public void Press_GivenAShortConversationLogOrAnEmptyOne_ShouldNotScrollAndSaySoWhenEmpty()
    {
        // Arrange.
        _extras = new GameEnhancements { ConversationLog = true };
        var session = WithSidecar(() => StartedWorld());

        // Act.
        session.ShowConversationLog();
        session.Press(BiosKeys.Down);

        // Assert.
        session.TextRow(2).TrimEnd().ShouldBe("NOTHING HEARD YET.");
    }

    [Fact]
    public void Press_GivenAStepUpIntoATrap_ShouldSoundItsFiveSweepsAsOneAction()
    {
        // Arrange: the spawns of the E and D turns (62 bytes each), then a trap byte below level 1.
        byte[] script = [.. Enumerable.Repeat((byte)0xff, 124), 0x00, 0xff];
        var session = InTheDungeon(random: new RandomScript(script), edit: bytes => bytes[Tools] = 2);
        SetCell(session, 5, 5, LadderDown);
        PressAndAdvance(session, BiosKeys.Character('D'));
        var heard = Listen(session);

        // Act.
        PressAndAdvance(session, BiosKeys.Up);

        // Assert.
        heard.ShouldBe([["Sweep5e3b", "Sweep5ef2", "Sweep5ef2", "Sweep5ef2", "Sweep5ef2"]]);
    }

    [Fact]
    public void Press_GivenCtrlLeftInFlight_ShouldRecordTheSlowerSpeed()
    {
        // Arrange.
        var session = InThePlane();
        PressAndAdvance(session, BiosKeys.Character('L'));
        byte[] before = session.World!.ToPlayerRecord().ToBytes();

        // Act.
        PressAndAdvance(session, BiosKeys.CtrlLeft);
        Run(session, RoundFrames * 2);

        // Assert: [74] is at PLAYER offset 0x3e.
        session.World.ToPlayerRecord().ToBytes()[0x3e..0x40].ShouldNotBe(before[0x3e..0x40]);
    }

    [Fact]
    public void Press_GivenTheSoundSwitchIsOnAndCtrlS_ShouldShowTheNewStateForThreeSecondsAndLetTheLaterMessageWin()
    {
        // Arrange.
        _extras = new GameEnhancements { ShowSpeed = true };
        var session = StartedWorld();

        // Act and assert.
        PressCtrlS(session);
        SpeedText(session).ShouldBe(SpeedRowStart + " SOUND OFF");
        session.SoundOff.ShouldBeTrue();
        PressCtrlS(session);
        SpeedText(session).ShouldBe(SpeedRowStart + " SOUND ON");
        PressAndAdvance(session, BiosKeys.CtrlLeft);
        SpeedText(session).ShouldBe(SpeedRowStart + "  SPEED 27");
        PressCtrlS(session);
        Run(session, 150);
        SpeedText(session).ShouldBe(SpeedRowStart + " SOUND OFF");
        Run(session, 60);
        SpeedText(session).ShouldBeEmpty();
    }

    [Fact]
    public void Press_GivenCMagicMissileThatDoesNotKill_ShouldPrintNothingMore()
    {
        // Arrange.
        var session = InTheDungeon(edit: bytes => Ready(bytes, 7, 1));
        PlaceMonster(session, 6, 5, kind: 1);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('C'));

        // Assert: 0x1e and one more.
        Window(session).ShouldBe(["IT'S DARK!", "CMD: CAST-MAGIC MISSILE", "IT'S DARK!", "CMD:"]);
        session.World!.Monsters[2, 4].ShouldBe((byte)0x21);
    }

    [Fact]
    public void Press_GivenFOnFoot_ShouldPassTheTurnWithoutWaitingForADirection()
    {
        // Arrange: a monster next to the player would act in the turn that passes; the avatar is not a ship.
        var session = StartedWorld();
        var world = session.World!;
        byte x = world.X;

        // Act.
        PressAndAdvance(session, BiosKeys.Character('F'));
        PressAndAdvance(session, BiosKeys.Right);

        // Assert: F did not wait for a direction, so Right moved the avatar.
        world.X.ShouldBe((byte)(x + 1));
    }

    [Fact]
    public void Press_GivenSpaceAndAKillingBlow_ShouldShowTheDeath()
    {
        // Arrange: 4 hit points; the strike is ordinary (0x40), hits (0x00) and takes 0x77.
        byte[] script = [.. Enumerable.Repeat((byte)0xff, 122), 0x40, 0x00, 0x77, 0xff];
        var session = InTheDungeon(random: new RandomScript(script));
        PlaceMonster(session, 6, 5, kind: 1);

        // Act.
        PressAndAdvance(session, BiosKeys.Character(' '));

        // Assert.
        Window(session)[2].ShouldBe("A IS DEAD!");
        session.World!.MapNumber.ShouldBe((byte)5);
    }

    [Fact]
    public void Press_GivenTheConversationLogKeyOnAnotherPlanetAtTheTitleOrInSettings_ShouldDoNothing()
    {
        // Arrange.
        _extras = new GameEnhancements { ConversationLog = true };
        var planet = WithSidecar(() => StartedOnPlanet());
        var title = NewSession(null);
        var settings = StartedWorld();
        settings.ToggleSettings();

        // Act.
        planet.ShowConversationLog();
        title.ShowConversationLog();
        settings.ShowConversationLog();

        // Assert.
        planet.MapOverlayOpen.ShouldBeFalse();
        title.MapOverlayOpen.ShouldBeFalse();
        settings.MapOverlayOpen.ShouldBeFalse();
    }

    [Fact]
    public void Press_GivenLOverGroundThatChanges_ShouldFlySlowerThanOverOneTile()
    {
        // Arrange: every other row differs, so each cell flown redraws the whole view.
        var session = InThePlane();
        var map = session.World!.Map;
        for (byte y = 0; y < 64; y += 2)
        {
            for (byte x = 0; x < 64; x++)
            {
                map.SetTile(x, y, 0x0c);
            }
        }

        session.World.RefreshView();
        var heard = Listen(session);

        // Act: 96 frames are 1.6 s, about 44 rounds over one tile and 15 over changing ground.
        PressAndAdvance(session, BiosKeys.Character('L'));
        Run(session, 96);

        // Assert.
        heard.Count.ShouldBeInRange(5, 25);
    }

    [Fact]
    public void Press_GivenFOnFoot_ShouldSayWhat()
    {
        // Arrange.
        var session = StartedWorld();

        // Act.
        PressAndAdvance(session, BiosKeys.Character('F'));

        // Assert.
        Window(session).ShouldBe(["", "", "CMD: FIRE WHAT?", "CMD:"]);
    }

    [Theory]
    [InlineData(0, 0x40, 0x05, "IT CONTAINS GOLD!")]
    [InlineData(0, 0x00, 0x01, "IT CONTAINS A  WEAPON")]
    [InlineData(1, 0x00, 0x00, "IT CONTAINS  ARMOUR EMPTY!")]
    [InlineData(15, 0xff, 0xff, "IT CONTAINS TRI-LITHIUM!")]
    public void Press_GivenGOnAChest_ShouldOpenItOnce(byte level, byte kind, byte amount, string contents)
    {
        // Arrange: ladders lead down to the level of the chest.
        var session = InTheDungeon(random: AfterTurns(1 + level, kind, amount));
        for (int above = 0; above < level; above++)
        {
            SetCell(session, 5, 5 + (16 * above), LadderDown);
            PressAndAdvance(session, BiosKeys.Character('D'));
        }

        SetCell(session, 5, 5 + (16 * level), Chest);

        // Act and assert.
        PressAndAdvance(session, BiosKeys.Character('G'));
        Window(session).ShouldBe(["CMD: GET CHEST!", contents, "IT'S DARK!", "CMD:"]);

        // Act and assert: the chest is gone.
        PressAndAdvance(session, BiosKeys.Character('G'));
        Window(session)[1].ShouldBe("CMD: GET WHAT?");
    }

    [Trait("Speed", "Heavy")]
    [Fact]
    public void Press_GivenSpaceWhenTheTorchBurnsOut_ShouldBeep()
    {
        // Arrange: the turn of I is the first of 150.
        var session = InTheDungeon(edit: bytes => bytes[Torches] = 1);
        PressAndAdvance(session, BiosKeys.Character('I'));
        for (int turn = 1; turn < 149; turn++)
        {
            PressAndAdvance(session, BiosKeys.Character(' '));
        }

        var heard = Listen(session);

        // Act.
        PressAndAdvance(session, BiosKeys.Character(' '));

        // Assert.
        heard.ShouldBe([["Beep"]]);
    }

    [Theory]
    [InlineData(BiosKeys.Up)]
    [InlineData(BiosKeys.Down)]
    public void Press_GivenAnArrowOnTheHelmMapWithoutTheExtra_ShouldCloseItAsTheOriginalDoes(int key)
    {
        // Arrange.
        var session = ViewingHelmMap();

        // Act.
        PressAndAdvance(session, (ushort)key);

        // Assert.
        Window(session)[3].ShouldBe("CMD:");
    }

    [Fact]
    public void Press_GivenLInThePlane_ShouldRedrawTheViewEveryRound()
    {
        // Arrange: stripes, so that every cell flown changes the picture.
        var session = InThePlane();
        for (byte x = 0; x < 64; x++)
        {
            session.World!.Map.SetTile(x, 16, 0x30);
        }

        session.World!.RefreshView();
        PressAndAdvance(session, BiosKeys.Character('L'));
        int[] before = ViewArea(session);

        // Act.
        Run(session, RoundFrames * 3);

        // Assert.
        ViewArea(session).ShouldNotBe(before);
    }

    [Fact]
    public void Press_GivenAnUnportedCommandInTheWorld_ShouldChangeNothing()
    {
        // Arrange.
        var session = StartedWorld();
        byte x = session.World!.X, y = session.World.Y;

        // Act.
        PressAndAdvance(session, BiosKeys.Character('D'));

        // Assert.
        (session.World.X, session.World.Y).ShouldBe((x, y));
    }

    [Fact]
    public void Press_GivenTheSoundSwitchIsOnAndTheTimePeriod_ShouldShowTheSoundInPriorityAndGiveTheTimePeriodBack()
    {
        // Arrange.
        _extras = new GameEnhancements { ShowSpeed = true, ShowTimePeriod = true };
        var session = StartedOn(SignTile);

        // Act and assert.
        PressCtrlS(session);
        SpeedText(session).ShouldBe(SpeedRowStart + " SOUND OFF");
        Run(session, 200);
        SpeedText(session).ShouldBe(SpeedRowStart + "?");
    }

    [Fact]
    public void Press_GivenUpIntoATrapWithoutTools_ShouldKillAndClearTheView()
    {
        // Arrange: lit on level 1, after the spawns of the E, I and D turns (62 bytes each); the trap byte is below the level.
        byte[] script = [.. Enumerable.Repeat((byte)0xff, 186), 0x00, 0xff];
        var session = InTheDungeon(random: new RandomScript(script), edit: bytes => bytes[Torches] = 1);
        SetCell(session, 5, 5, LadderDown);
        PressAndAdvance(session, BiosKeys.Character('I'));
        PressAndAdvance(session, BiosKeys.Character('D'));

        // Act.
        PressAndAdvance(session, BiosKeys.Up);

        // Assert.
        session.TextRow(TextScreen.ScrollTopRow + 2).ShouldStartWith("A IS DEAD!");
        ViewHasInk(session).ShouldBeFalse();
    }

    [Fact]
    public void Press_GivenTheWorldMapWithoutASidecarFile_ShouldStillWorkForTheRun()
    {
        // Arrange.
        _extras = new GameEnhancements { ShowMaps = true };
        var session = StartedOnInEra(2);
        PressAndAdvance(session, BiosKeys.Character(' '));

        // Act.
        session.ShowWorldMap();

        // Assert.
        session.MapOverlayOpen.ShouldBeTrue();
    }

    [Fact]
    public void Press_GivenDownOnTheHelmMapWithTheExtra_ShouldScrollFourRowsAPressAndStopAtTheEnd()
    {
        // Arrange.
        _extras = new GameEnhancements { ScrollHelmMap = true };
        var session = ViewingHelmMap();
        int start = TopRow(session);

        // Act.
        var rows = new List<int>();
        for (int i = 0; i < 8; i++)
        {
            PressAndAdvance(session, BiosKeys.Down);
            rows.Add(TopRow(session));
        }

        // Assert: seven presses reach the last view, the eighth changes nothing, and the map stays open.
        start.ShouldBe(0);
        rows.ShouldBe([4, 8, 12, 16, 20, 24, 28, 28]);
        Window(session)[2..].ShouldBe(["CMD: VIEW", "WITH MAGICAL HELM!"]);
    }

    [Fact]
    public void Press_GivenTheConversationLogKeyWhileAMapIsOpen_ShouldDoNothing()
    {
        // Arrange.
        _extras = new GameEnhancements { ConversationLog = true, ShowMaps = true };
        var session = StartedOnInEra(2);
        session.ShowWorldMap();

        // Act.
        session.ShowConversationLog();

        // Assert: still the map.
        session.TextRow(0).ShouldStartWith("WORLD MAP");
    }

    [Fact]
    public void Press_GivenAStepOntoDamagingTerrainWithTooFewHitPoints_ShouldShowTheDeathTextAndReturnToTheTitleOnAnyKey()
    {
        // Arrange: tile 4 has view value 2, which costs 5 hit points; the character has 4.
        var session = StartedWorld(neighbourTile: 0x04);

        // Act.
        PressAndAdvance(session, BiosKeys.Down);
        string[] rows = Enumerable.Range(TextScreen.ScrollTopRow, 4).Select(r => Row(session, r)).ToArray();
        PressAndAdvance(session, BiosKeys.Character(' '));

        // Assert: from row 23 the three CRs at 0c82 scroll the window three times, the name and " IS DEAD!" are on row 23, and the CR at 0c8c scrolls once more.
        rows[0].Trim().ShouldBeEmpty();
        rows[1].Trim().ShouldBeEmpty();
        rows[2][..10].ShouldBe("# ## #####"); // "A IS DEAD!": ink in every cell but the two spaces.
        rows[3].Trim().ShouldBeEmpty();
        session.Phase.ShouldBe(BootPhase.Title);
    }

    [Fact]
    public void Press_GivenSpaceWhenADungeonMonsterHits_ShouldSoundTheSwingAndTheHit()
    {
        // Arrange: the placed monster's slot gets no spawn try, so the turn takes 60 bytes; then no special (0x40), a hit (0x00) and no damage (0x00).
        byte[] script = [.. Enumerable.Repeat((byte)0xff, 62 + 60), 0x40, 0x00, 0x00, 0xff];
        var session = InTheDungeon(random: new RandomScript(script));
        PlaceMonster(session, 6, 5, kind: 1);
        var heard = Listen(session);

        // Act.
        PressAndAdvance(session, BiosKeys.Character(' '));

        // Assert.
        heard.ShouldBe([["Sweep5eac", "Sweep5ef2"]]);
    }

    [Fact]
    public void Press_GivenYInADungeon_ShouldEchoUntilReturn()
    {
        // Arrange.
        var session = InTheDungeon();

        // Act.
        PressAndAdvance(session, BiosKeys.Character('Y'));
        PressAndAdvance(session, BiosKeys.Character('H'));
        PressAndAdvance(session, BiosKeys.Character('I'));
        PressAndAdvance(session, BiosKeys.Enter);

        // Assert.
        Window(session).ShouldBe(["HI", "", "IT'S DARK!", "CMD:"]);
    }

    [Fact]
    public void Press_GivenLOverWater_ShouldKeepItsPictureStillInFlight()
    {
        // Arrange: water all round, drawn, and rotated once by the prompt since.
        var session = InThePlane();
        var world = session.World!;
        for (byte y = 0; y < 64; y++)
        {
            for (byte x = 0; x < 64; x++)
            {
                world.Map.SetTile(x, y, WaterTile);
            }
        }

        PressAndAdvance(session, BiosKeys.Character(' '));
        int[] before = WaterCell(session);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('L'));
        Run(session, RoundFrames * 2);

        // Assert.
        WaterCell(session).ShouldBe(before);
    }

    [Fact]
    public void Press_GivenLInAVillageWithTheWorldMapUnreadable_ShouldStopAtWrongDisk()
    {
        // Arrange.
        var session = InTheVillage(edit: bytes =>
        {
            bytes[BrassButton] = 1;
            bytes[PlaneItem] = 1;
        });
        var world = session.World!;
        world.Map.SetTile(world.X, world.Y, ParkedPlaneTile);
        world.RefreshView();
        BoardCommand.Run(world);
        _store.Files.Remove(MapFileNames.ForLoad(MapFileFamily.Era, 2, 0).Map);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('L'));
        Run(session, RoundFrames * 70);
        var heard = Listen(session);
        Run(session, RoundFrames * 3);

        // Assert: the message screen is up and the flight no longer sounds.
        heard.ShouldBeEmpty();
        session.TextRow(0).ShouldNotContain("CMD:");
        world.MapNumber.ShouldNotBe((byte)0);
    }

    [Trait("Speed", "Heavy")]
    [Fact]
    public void Press_GivenTheRocketAndCtrlS_ShouldShowTheSoundThenBringTheSpeedBack()
    {
        // Arrange.
        _extras = new GameEnhancements { ShowSpeed = true };
        var session = InOrbit();

        // Act and assert.
        PressCtrlS(session);
        SpeedText(session).ShouldBe(SpeedRowStart + " SOUND OFF");
        Run(session, 200);
        SpeedText(session).ShouldBe(SpeedRowStart + "  SPEED 27");
    }

    [Fact]
    public void Press_GivenTheWorldMapFromInsideAVillage_ShouldShowTheEraMapWithoutAMarkerOrRecordingTheVillage()
    {
        // Arrange: a village (map 1) of era 2 with the world map's file in the store.
        _extras = new GameEnhancements { ShowMaps = true };
        var session = WithSidecar(() => InTheVillage());
        session.World!.MapNumber.ShouldBe((byte)1);
        PressAndAdvance(session, BiosKeys.Character(' '));
        var sidecar = _sidecarFile!.GetSidecar(session.World.ToPlayerRecord());
        int seenBefore = Enumerable.Range(0, 4096).Count(i => sidecar.IsWorldCellSeen(2, i % 64, i / 64));

        // Act: walk about in the village, then open the map.
        PressAndAdvance(session, BiosKeys.Right);
        PressAndAdvance(session, BiosKeys.Right);
        session.ShowWorldMap();

        // Assert.
        session.MapOverlayOpen.ShouldBeTrue();
        Enumerable.Range(0, 4096).Count(i => sidecar.IsWorldCellSeen(2, i % 64, i / 64)).ShouldBe(seenBefore);
    }

    [Trait("Speed", "Heavy")]
    [Fact]
    public void Press_GivenZInADungeonWhenTheTorchBurnsOutAfterTheStatusScreen_ShouldLeaveABlankView()
    {
        // Arrange: a torch burns 150 turns; the turn of I is the first, so 148 more leave one turn of light.
        var session = InTheDungeon(edit: bytes => bytes[Torches] = 1);
        PressAndAdvance(session, BiosKeys.Character('I'));
        for (int turn = 1; turn < 149; turn++)
        {
            PressAndAdvance(session, BiosKeys.Character(' '));
        }

        ViewHasInk(session).ShouldBeTrue();

        // Act: the status screen and the key that leaves it.
        PressAndAdvance(session, BiosKeys.Character('Z'));
        session.TextRow(TextScreen.ScrollTopRow).ShouldNotStartWith("CMD:");
        PressAndAdvance(session, BiosKeys.Character(' '));

        // Assert: coming back is a mode set, so there is no last view to keep.
        Window(session)[2].ShouldBe("TORCH BURNED OUT!");
        ViewHasInk(session).ShouldBeFalse();
    }

    [Fact]
    public void Press_GivenUpIntoATrapWithATool_ShouldUseIt()
    {
        // Arrange.
        byte[] script = [.. Enumerable.Repeat((byte)0xff, 124), 0x00, 0xff];
        var session = InTheDungeon(random: new RandomScript(script), edit: bytes => bytes[Tools] = 2);
        SetCell(session, 5, 5, LadderDown);
        PressAndAdvance(session, BiosKeys.Character('D'));

        // Act.
        PressAndAdvance(session, BiosKeys.Up);

        // Assert.
        session.World!.ToPlayerRecord().ToBytes()[Tools].ShouldBe((byte)1);
        Window(session)[0].ShouldBe("ARGH! A TRAP!");
    }

    [Fact]
    public void Press_GivenUpOnTheHelmMapWithTheExtra_ShouldScrollBackAndStopAtTheTop()
    {
        // Arrange.
        _extras = new GameEnhancements { ScrollHelmMap = true };
        var session = ViewingHelmMap();
        PressAndAdvance(session, BiosKeys.Down);

        // Act.
        PressAndAdvance(session, BiosKeys.Up);
        int back = TopRow(session);
        PressAndAdvance(session, BiosKeys.Up);

        // Assert.
        back.ShouldBe(0);
        TopRow(session).ShouldBe(0);
        Window(session)[2..].ShouldBe(["CMD: VIEW", "WITH MAGICAL HELM!"]);
    }

    [Fact]
    public void Press_GivenTheSoundSwitchIsOffAndCtrlS_ShouldChangeNothingOnTheFrame()
    {
        // Arrange.
        var untouched = StartedWorld();
        var pressed = StartedWorld();

        // Act.
        PressCtrlS(pressed);
        Run(pressed, 5);
        Run(untouched, 8);

        // Assert.
        pressed.Pixels.ShouldBe(untouched.Pixels);
    }

    [Fact]
    public void Press_GivenAnArrowInFlight_ShouldNotStoreItAsTheLastKey()
    {
        // Arrange.
        var session = InThePlane();
        PressAndAdvance(session, BiosKeys.Character('L'));

        // Act.
        PressAndAdvance(session, BiosKeys.Right);
        Run(session, RoundFrames * 2);

        // Assert: [5d] still holds the L that started the flight.
        session.World!.ToPlayerRecord().ToBytes()[LastKey].ShouldBe((byte)'L');
    }

    [Fact]
    public void Press_GivenIWithoutTheSpriteFile_ShouldShowTheDiskMessage()
    {
        // Arrange.
        var session = InTheDungeon(edit: bytes => bytes[Torches] = 1);
        _store.Files.Remove("MONSTERS");

        // Act.
        PressAndAdvance(session, BiosKeys.Character('I'));

        // Assert: the message screen, whose key returns to the title.
        InkIn(session, 0, 11).ShouldBeTrue();
        PressAndAdvance(session, BiosKeys.Character(' '));
        session.Phase.ShouldBe(BootPhase.Title);
    }

    [Theory]
    [InlineData('A', false, SpeakerSound.Sweep5fe0)]
    [InlineData('F', true, SpeakerSound.Sweep5eac)]
    public void Press_GivenAInTheWorldOrFOnTheShipAndAKill_ShouldShowTheMonsterUnderTheDiscAndRemoveItWhenTheDiscGoes(char command, bool ship, SpeakerSound swing)
    {
        // Arrange: 2e96 draws the disc over the view that still has the monster, 2e9c takes it away and then 2ed1-2f00 clear the monster (the world attack and the ship's fire clear it before 2e03 takes the disc away, but the screen is not redrawn until after, so the picture is the same).
        var session = StartedWithAMonsterToTheEast(ship);

        // Act.
        var (before, during, after, discs) = ShootEast(session, command, swing);

        // Assert.
        discs.ShouldBe(1);
        Window(session)[2].ShouldContain("KILLED");
        before.ShouldNotBe(after);
        Differences(during, before).ShouldBe(EastDiscPixels(), ignoreOrder: true);
        session.ActiveFlashes.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(BiosKeys.Left)]
    [InlineData(BiosKeys.Right)]
    [InlineData(BiosKeys.Escape)]
    [InlineData(0x0020)]
    public void Press_GivenAnotherKeyOnTheScrolledHelmMap_ShouldCloseItAndStartTheNextViewAtTheTop(int key)
    {
        // Arrange: two helms.
        _extras = new GameEnhancements { ScrollHelmMap = true };
        var session = ViewingHelmMap(helms: 2);
        byte y = session.World!.Y;
        PressAndAdvance(session, BiosKeys.Down);
        byte helmsWhileScrolled = session.World.ToPlayerRecord().ToBytes()[Helm];

        // Act.
        PressAndAdvance(session, (ushort)key);
        string prompt = Window(session)[3];
        PressAndAdvance(session, BiosKeys.Character('V'));

        // Assert: scrolling costs no helm and does not move the player.
        prompt.ShouldBe("CMD:");
        helmsWhileScrolled.ShouldBe((byte)1);
        session.World.Y.ShouldBe(y);
        TopRow(session).ShouldBe(0);
    }

    [Fact]
    public void Press_GivenTheWorldMapKeyOnAnotherPlanet_ShouldDoNothing()
    {
        // Arrange.
        _extras = new GameEnhancements { ShowMaps = true };
        var session = WithSidecar(() => StartedOnPlanet());

        // Act.
        session.ShowWorldMap();

        // Assert.
        session.MapOverlayOpen.ShouldBeFalse();
    }

    [Fact]
    public void Press_GivenTheWorldMapKeyWhileTheSettingsScreenIsOpen_ShouldDoNothingAndF1ShouldCloseAnOpenMap()
    {
        // Arrange.
        _extras = new GameEnhancements { ShowMaps = true };
        var session = StartedOnInEra(2);
        session.ToggleSettings();

        // Act and assert.
        session.ShowWorldMap();
        session.MapOverlayOpen.ShouldBeFalse();
        session.ToggleSettings();
        session.ShowWorldMap();
        session.MapOverlayOpen.ShouldBeTrue();
        session.ToggleSettings();
        session.MapOverlayOpen.ShouldBeFalse();
        session.SettingsOpen.ShouldBeTrue();
    }

    [Theory]
    [InlineData('A', false, SpeakerSound.Sweep5fe0)]
    [InlineData('F', true, SpeakerSound.Sweep5eac)]
    public void Press_GivenAInTheWorldOrFOnTheShipAndAKillWithTheSoundOff_ShouldShowTheLiveViewAtOnce(char command, bool ship, SpeakerSound swing)
    {
        // Arrange: no disc is shown, so nothing is held and the monster is gone from the view as soon as the live view is drawn.
        var session = StartedWithAMonsterToTheEast(ship, soundOff: true);

        // Act.
        var (before, during, after, discs) = ShootEast(session, command, swing);

        // Assert.
        discs.ShouldBe(0);
        during.ShouldNotBe(before);
        before.ShouldNotBe(after);
    }

    [Fact]
    public void Press_GivenAStepOnAHorseThatStarves_ShouldSoundOnlyTheFirstFootstep()
    {
        // Arrange: on the horse with no food.
        var session = StartedWorld(edit: bytes => Array.Clear(bytes, Food, 3));
        session.World!.Map.SetTile(20, 20, HorseTile);
        session.World.RefreshView();
        BoardCommand.Run(session.World);
        var heard = Listen(session);

        // Act.
        PressAndAdvance(session, BiosKeys.Down);

        // Assert.
        heard.ShouldBe([["Sequence5ec7"]]);
    }

    [Fact]
    public void Press_GivenTheDungeonMapKeyOutdoors_ShouldDoNothing()
    {
        // Arrange.
        _extras = new GameEnhancements { ShowMaps = true };
        var session = StartedOnInEra(2);

        // Act.
        session.ShowDungeonMap();

        // Assert.
        session.MapOverlayOpen.ShouldBeFalse();
    }

    [Theory]
    [InlineData('A', false, SpeakerSound.Sweep5fe0)]
    [InlineData('F', true, SpeakerSound.Sweep5eac)]
    public void Press_GivenAInTheWorldOrFOnTheShipAndAMiss_ShouldShowNoDiscAndNoHeldView(char command, bool ship, SpeakerSound swing)
    {
        // Arrange: nobody to the east.
        var session = StartedWorld(edit: bytes => bytes[FrigateItem] = 1);
        if (ship)
        {
            BoardTheFrigate(session);
        }

        // Act.
        var (_, during, after, discs) = ShootEast(session, command, swing);

        // Assert.
        discs.ShouldBe(0);
        during.ShouldBe(after);
    }

    [Fact]
    public void Press_GivenTheDungeonMapSwitchIsOff_ShouldRecordTheLitCellsButDoNothingWithTheKey()
    {
        // Arrange.
        var session = WithSidecar(() => InTheDungeon(edit: bytes => bytes[Torches] = 1));
        PressAndAdvance(session, BiosKeys.Character('I'));

        // Act.
        session.ShowDungeonMap();

        // Assert.
        session.MapOverlayOpen.ShouldBeFalse();
        var sidecar = _sidecarFile!.GetSidecar(session.World!.ToPlayerRecord());
        sidecar.IsMapCellSeen(DungeonMapKey, 0, session.World.X, session.World.Y).ShouldBeTrue();
        sidecar.IsMapCellSeen(DungeonMapKey, 1, session.World.X, session.World.Y).ShouldBeFalse();
    }

    [Fact]
    public void Press_GivenTheDungeonMapSwitchIsOn_ShouldShowTheSeenCellsAndMoveToOtherLevelsWithTheirOwnMemory()
    {
        // Arrange: lit on level 0.
        _extras = new GameEnhancements { ShowMaps = true };
        var session = WithSidecar(() => InTheDungeon(edit: bytes => bytes[Torches] = 1));
        PressAndAdvance(session, BiosKeys.Character('I'));
        int x = session.World!.X;
        int y = session.World.Y;
        byte food = session.World.ToPlayerRecord().ToBytes()[Food];

        // Act.
        session.ShowDungeonMap();

        // Assert: the title, the player's arrow on its cell, floor cells ahead and nothing where it has not looked.
        session.MapOverlayOpen.ShouldBeTrue();
        session.TextRow(0).ShouldStartWith("DUNGEON MAP   LEVEL 00");
        CellHas(session, x, y, UltimaOnePlayer).ShouldBeTrue();
        CellHas(session, x + 3, y, UltimaOneFloor).ShouldBeTrue();
        CellHas(session, x + 9, y, UltimaOneFloor).ShouldBeFalse();
        CellHas(session, 6, 12, UltimaOneFloor).ShouldBeFalse();

        // The legend is Ultima I's: only the kinds of cell the level shows, a swatch and a name, the player's arrow last.
        session.TextRow(21).ShouldContain("FLOOR");
        session.TextRow(21).ShouldNotContain("MARKER");
        session.TextRow(21).ShouldContain("YOU");
        SwatchHas(session, 21, 0, UltimaOneFloor).ShouldBeTrue();
        session.TextRow(24).ShouldStartWith("PGUP/PGDN: LEVEL");

        // Act: down one level, which nothing has seen yet, then up again.
        session.Press(BiosKeys.PageDown);
        session.TextRow(0).ShouldStartWith("DUNGEON MAP   LEVEL 01");
        Enumerable.Range(0, 16).ShouldAllBe(cx => Enumerable.Range(0, 16).All(cy => !CellHas(session, cx, cy, UltimaOneFloor)));
        Enumerable.Range(21, 3).ShouldAllBe(row => session.TextRow(row).Trim().Length == 0);
        session.Press(BiosKeys.PageUp);
        session.Press(BiosKeys.PageUp);

        // Assert: level 0 is the lowest, the memory is still there, and any other key closes without a turn.
        session.TextRow(0).ShouldStartWith("DUNGEON MAP   LEVEL 00");
        CellHas(session, x, y, UltimaOnePlayer).ShouldBeTrue();
        session.Press(BiosKeys.Character('Z'));
        session.MapOverlayOpen.ShouldBeFalse();
        session.World.ToPlayerRecord().ToBytes()[Food].ShouldBe(food);
    }

    [Fact]
    public void Press_GivenSpaceWhenAMonsterUsesItsSpecialAttack_ShouldSoundIt()
    {
        // Arrange: tile 0x34 beside the player; the special passes (0x00), its timer is 0 and the strike misses (0xff).
        var session = StartedWorld(random: new RandomScript(0x00, 0x00, 0xff));
        session.World!.Monsters[0, 4] = 21;
        session.World.Monsters[1, 4] = 20;
        session.World.Monsters[2, 4] = 0x40;
        session.World.Monsters[3, 4] = 0x34;
        var heard = Listen(session);

        // Act.
        PressAndAdvance(session, BiosKeys.Character(' '));

        // Assert.
        heard.ShouldBe([["Sweep5fc3", "Sweep5eac"]]);
    }

    [Fact]
    public void Press_GivenCtrlSAndSpeedKeys_ShouldReachTheSharedState()
    {
        // Arrange.
        var session = NewSession();

        // Act.
        session.Press(BiosKeys.CtrlS);
        session.Advance(Frame);

        // Assert.
        session.SoundOff.ShouldBeTrue();
    }

    [Fact]
    public void Press_GivenAThenADirectionAtMinaxWithTooLittleHealth_ShouldStartTheEndingWithItsDeathText()
    {
        // Arrange: Minax (tile 0x40) with 8 health beside the avatar; the swing hits (random 0) and does 0x10 damage, so he dies.
        var session = StartedMinaxFight(health: 0x08);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('A'));
        PressAndAdvance(session, BiosKeys.Right);

        // Assert: from row 23 the CRs scroll the window; "     MINAX IS DEAD!!" ends on row 21 and the second line on row 22.
        Row(session, 21)[..5].Trim().ShouldBeEmpty();
        InkIn(session, 5, 21).ShouldBeTrue();
        InkIn(session, 0, 22).ShouldBeTrue();
        Row(session, 23).Trim().ShouldBeEmpty();
        session.Phase.ShouldBe(BootPhase.Playing);
    }

    [Fact]
    public void Press_GivenAInADungeonAndAKill_ShouldShowTheMonsterUnderTheDiscAndRemoveItWhenTheDiscGoes()
    {
        // Arrange: a lit view with the monster ahead and a hit that kills it (2e96 draws the disc before 2ed1 clears the monster).
        var session = LitWithAMonsterAboutToDie([0x00, 0x11, 0x01]);
        MonsterShows(session).ShouldBeTrue();
        PressAndAdvance(session, BiosKeys.Character('A'));

        // Act: during the swing and the disc.
        Wait(session, ToneMicroseconds(SpeakerSound.Sweep5fe0) + 50_000);
        bool during = MonsterShows(session);
        bool disc = session.ActiveFlashes.Count == 1;
        Wait(session, ToneMicroseconds(SpeakerSound.Sweep5ed7));

        // Assert.
        disc.ShouldBeTrue();
        during.ShouldBeTrue();
        session.ActiveFlashes.ShouldBeEmpty();
        MonsterShows(session).ShouldBeFalse();
        session.World!.Monsters[3, 4].ShouldBe((byte)0);
    }

    [Fact]
    public void Press_GivenSpaceWhenThePlayerDiesBeforeTheTail_ShouldNotSoundTheAttack()
    {
        // Arrange: in a village a monster strikes first (slot 31), then Minax's hundred kill a player with less.
        var session = InTheVillage(edit: bytes => bytes[HitPoints] = 0x00, random: new RandomScript(0xff));
        var monsters = session.World!.Monsters;
        (monsters[0, 31], monsters[1, 31]) = ((byte)(session.World.X + 1), session.World.Y);
        (monsters[2, 31], monsters[3, 31], monsters[5, 31]) = (0x40, 0x30, 1);
        (monsters[0, 3], monsters[1, 3], monsters[3, 3]) = ((byte)(session.World.X + 2), session.World.Y, 0x40);
        var heard = Listen(session);

        // Act.
        PressAndAdvance(session, BiosKeys.Character(' '));

        // Assert.
        heard.ShouldBe([["Sweep5ef2"]]);
    }

    [Fact]
    public void Press_GivenAInADungeonAndAKill_ShouldNotWaitAndTakeTheNextKeyAtOnce()
    {
        // Arrange.
        var session = LitWithAMonsterAboutToDie([0x00, 0x11, 0x01]);
        PressAndAdvance(session, BiosKeys.Character('A'));
        Wait(session, ToneMicroseconds(SpeakerSound.Sweep5fe0) + 50_000);
        session.ActiveFlashes.Count.ShouldBe(1);

        // Act: a key while the disc is still showing is answered in the same frame.
        PressAndAdvance(session, BiosKeys.Character(' '));

        // Assert.
        Window(session)[2].ShouldBe("CMD: PASS");
    }

    [Theory]
    [InlineData(2)]
    [InlineData(5)]
    [InlineData(7)]
    public void Press_GivenSpaceWhenADungeonMonsterUsesItsSpecial_ShouldBeep(byte kind)
    {
        // Arrange: the special passes (0x3f); strong magic takes one more byte for its turns.
        byte[] script = [.. Enumerable.Repeat((byte)0xff, 62 + 62 + 60), 0x3f, 0x0d, 0xff];
        var session = InTheDungeon(random: new RandomScript(script), edit: bytes => bytes[Torches] = 1);
        PressAndAdvance(session, BiosKeys.Character('I'));
        PlaceMonster(session, 6, 5, kind);
        var heard = Listen(session);

        // Act.
        PressAndAdvance(session, BiosKeys.Character(' '));

        // Assert.
        heard[0].ShouldBe(["Beep"]);
    }

    [Fact]
    public void Press_GivenTheDungeonMapAndPageDown_ShouldStopAtLevel15()
    {
        // Arrange.
        _extras = new GameEnhancements { ShowMaps = true };
        var session = InTheDungeon(edit: bytes => bytes[Torches] = 1);
        PressAndAdvance(session, BiosKeys.Character('I'));
        session.ShowDungeonMap();

        // Act.
        for (int i = 0; i < 20; i++)
        {
            session.Press(BiosKeys.PageDown);
        }

        // Assert.
        session.TextRow(0).ShouldStartWith("DUNGEON MAP   LEVEL 15");
    }

    [Fact]
    public void Press_GivenAInADungeonAndAMiss_ShouldHoldNothing()
    {
        // Arrange: a miss draws no disc, so the view is the live one at once.
        var session = LitWithAMonsterAboutToDie([0xff]);
        session.World!.Monsters[2, 4] = 0x40; // Healthy, so it stays in the cell after the miss.

        // Act.
        PressAndAdvance(session, BiosKeys.Character('A'));

        // Assert.
        session.ActiveFlashes.ShouldBeEmpty();
        MonsterShows(session).ShouldBeTrue();
    }

    [Fact]
    public void Press_GivenAStepThroughAnEraGate_ShouldSoundTheStepsAndTheWarbleTwice()
    {
        // Arrange.
        var session = StartedWorld(neighbourTile: EraGateTile);
        var here = MapFileNames.ForLoad(MapFileFamily.Era, 2, 0);
        for (byte era = 0; era < 10; era++)
        {
            var there = MapFileNames.ForLoad(MapFileFamily.Era, era, 0);
            _store.Files[there.Map] = [.. _store.Files[here.Map]];
            _store.Files[there.Monsters] = [.. _store.Files[here.Monsters]];
        }

        var heard = Listen(session);

        // Act.
        PressAndAdvance(session, BiosKeys.Down);

        // Assert.
        heard.ShouldBe([["Walk", "Sweep5fa6", "Sweep5fa6"]]);
    }

    // Each cell kind is drawn with Ultima I's map art: a grey wall (a hidden door too), a brown door, blue floor, a green ladder, a magenta marker on floor.
    [Theory]
    [InlineData((byte)0x00, UltimaOneFloor)]
    [InlineData((byte)0x20, UltimaOneLadder)]
    [InlineData((byte)0x10, UltimaOneLadder)]
    [InlineData((byte)0x30, UltimaOneLadder)]
    [InlineData((byte)0x40, UltimaOneMarker)]
    [InlineData((byte)0x80, UltimaOneWall)]
    [InlineData((byte)0xc0, UltimaOneDoor)]
    [InlineData((byte)0xe0, UltimaOneWall)]
    public void Press_GivenTheDungeonMapCellKinds_ShouldDrawThemWithUltimaOnesArt(byte kind, int colour)
    {
        // Arrange: the cell ahead of the player is of the kind.
        _extras = new GameEnhancements { ShowMaps = true };
        var session = InTheDungeon(edit: bytes => bytes[Torches] = 1);
        int x = session.World!.X;
        int y = session.World.Y;
        SetCell(session, x + 1, y, kind);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('I'));
        session.ShowDungeonMap();

        // Assert.
        CellHas(session, x + 1, y, colour).ShouldBeTrue();
    }

    [Fact]
    public void Press_GivenTheDungeonMapLegend_ShouldNameEveryKindShown()
    {
        // Arrange: one of each kind in the corridor ahead.
        _extras = new GameEnhancements { ShowMaps = true };
        var session = InTheDungeon(edit: bytes => bytes[Torches] = 1);
        int x = session.World!.X;
        int y = session.World.Y;
        byte[] kinds = [0x00, 0x40, 0x20, 0x10, 0x30, 0x00, 0xc0, 0x80];
        for (int i = 0; i < kinds.Length; i++)
        {
            SetCell(session, x + 1 + i, y, kinds[i]);
            if (i < 6)
            {
                SetCell(session, x + 1 + i, y - 1, i == 3 ? (byte)0xc0 : (byte)0x80);
                SetCell(session, x + 1 + i, y + 1, 0x80);
            }
        }

        // Act.
        PressAndAdvance(session, BiosKeys.Character('I'));
        session.ShowDungeonMap();

        // Assert: the legend runs to three rows of swatch and name, in the legend order.
        string legend = string.Join('|', Enumerable.Range(21, 3).Select(session.TextRow));
        foreach (string name in new[] { "WALL", "DOOR", "FLOOR", "MARKER", "LADDER DOWN", "LADDER UP", "LADDER BOTH", "YOU" })
        {
            legend.ShouldContain(name);
        }
    }

    [Trait("Speed", "Heavy")]
    [Fact]
    public void Press_GivenTheAKeyDuringTheStampingPasses_ShouldNotTakeItAsTheExitKey()
    {
        // Arrange.
        var session = StartedMinaxFight(health: 0x08);
        PressAndAdvance(session, BiosKeys.Character('A'));
        PressAndAdvance(session, BiosKeys.Right);

        // Act: a key in the middle of the fight is dropped when the closing text appears.
        session.Advance(Frame);
        session.Press(BiosKeys.Character(' '));
        FinishEnding(session);

        // Assert: still showing the ending, not the title.
        session.World.ShouldNotBeNull();
        session.Phase.ShouldBe(BootPhase.Playing);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Press_GivenTheDungeonMapPlayerArrow_ShouldDrawItWhateverWayThePlayerFaces(int turns)
    {
        // Arrange.
        _extras = new GameEnhancements { ShowMaps = true };
        var session = InTheDungeon(edit: bytes => bytes[Torches] = 1);
        PressAndAdvance(session, BiosKeys.Character('I'));
        for (int i = 0; i < turns; i++)
        {
            PressAndAdvance(session, BiosKeys.Left);
        }

        // Act.
        session.ShowDungeonMap();

        // Assert.
        CellHas(session, session.World!.X, session.World.Y, UltimaOnePlayer).ShouldBeTrue();
    }

    [Fact]
    public void Press_GivenAThenADirectionAtMinaxWhoSurvives_ShouldNotStartTheEnding()
    {
        // Arrange: health 0x40 survives the 0x10 damage; Minax jumps away (2c38-2c8f) and the turn passes. 0x0204 hit points survive his strike.
        var session = StartedMinaxFight(health: 0x40, highHitPoints: 0x02);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('A'));
        PressAndAdvance(session, BiosKeys.Right);
        for (int i = 0; i < 80; i++)
        {
            session.Advance(Frame);
        }

        // Assert: Minax jumped to the transposed cell and the world is still the one with its tiles.
        session.World!.Monsters[0, 4].ShouldBe((byte)20);
        session.World.Monsters[1, 4].ShouldBe((byte)21);
        Window(session).ShouldBe(["CMD: ATTACK--EAST--HIT!!!", "SHE'S GONE!!!", "MINAX CRIES: DIE FOOL!", "CMD:"]);
    }

    [Fact]
    public void Press_GivenTheDungeonMapSecretDoorWithAMonsterInIt_ShouldShowAStruckS()
    {
        // Arrange: a secret door ahead with a monster standing in it.
        _extras = new GameEnhancements { ShowMaps = true };
        var session = InTheDungeon(edit: bytes => bytes[Torches] = 1);
        int x = session.World!.X;
        int y = session.World.Y;
        SetCell(session, x + 1, y, 0xe1);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('I'));
        session.ShowDungeonMap();

        // Assert.
        CellHas(session, x + 1, y, unchecked((int)0xFFFFFFFF)).ShouldBeTrue();
        string.Join('|', Enumerable.Range(21, 3).Select(session.TextRow)).ShouldContain("SECRET DOOR");
    }

    [Fact]
    public void Press_GivenAStepWithMinaxWithinThreeCellsAndTooFewHitPoints_ShouldShowTheDeathTextAndReturnToTheTitleOnAnyKey()
    {
        // Arrange: on a town map (the strike belongs to the village, town and castle loop, 1016-1076) an idle Minax two cells away; the character has 4 hit points.
        var session = StartedMinaxFight(health: 0x40, minaxX: 22);

        // Act: the step south takes Minax to |dx| 2, |dy| 1, inside the three cells; his strike takes 100 hit points (0f8e), and the borrow jumps to player_dies (0c62).
        PressAndAdvance(session, BiosKeys.Down);
        string row = Row(session, 22);
        PressAndAdvance(session, BiosKeys.Character(' '));

        // Assert: the death text as for any death (name and IS DEAD!).
        row[..10].ShouldBe("# ## #####");
        session.Phase.ShouldBe(BootPhase.Title);
    }

    [Fact]
    public void Press_GivenTheDungeonMapSecretDoorNobodyHasBeenIn_ShouldStillDrawAWall()
    {
        // Arrange: a secret door ahead, with no monster in it and the Avatar not in it.
        _extras = new GameEnhancements { ShowMaps = true };
        var session = InTheDungeon(edit: bytes => bytes[Torches] = 1);
        int x = session.World!.X;
        int y = session.World.Y;
        SetCell(session, x + 1, y, 0xe0);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('I'));
        session.ShowDungeonMap();

        // Assert: grey wall art, no white S, and no SECRET DOOR in the legend.
        CellHas(session, x + 1, y, unchecked((int)0xFFAAAAAA)).ShouldBeTrue();
        CellHas(session, x + 1, y, unchecked((int)0xFFFFFFFF)).ShouldBeFalse();
        string.Join('|', Enumerable.Range(21, 3).Select(session.TextRow)).ShouldNotContain("SECRET DOOR");
    }

    [Fact]
    public void Press_GivenAStepWithMinaxWithinThreeCellsAndEnoughHitPoints_ShouldTakeOneHundredHitPoints()
    {
        // Arrange: 0x0150 hit points (the high byte [51] is 1).
        var session = StartedMinaxFight(health: 0x40, minaxX: 22, highHitPoints: 0x02);

        // Act.
        PressAndAdvance(session, BiosKeys.Down);

        // Assert: the high byte went 2 -> 1 and the character lives on.
        session.World!.ToPlayerRecord().ToBytes()[HitPoints].ShouldBe((byte)0x01);
    }

    [Fact]
    public void Press_GivenTheDungeonMapEastWall_ShouldDrawItInColumnSixteen()
    {
        // Arrange: the east wall of the player's row is the level's cell (0, y + 1), as the game reads x = 16; it has been seen.
        _extras = new GameEnhancements { ShowMaps = true };
        var session = WithSidecar(() => InTheDungeon(edit: bytes => bytes[Torches] = 1));
        PressAndAdvance(session, BiosKeys.Character('I'));
        int y = session.World!.Y;
        int below = (y + 1) % 16;
        SetCell(session, 0, below, 0x80);
        _sidecarFile!.GetSidecar(session.World.ToPlayerRecord()).MarkEastWallSeen(DungeonMapKey, 0, y);

        // Act.
        session.ShowDungeonMap();

        // Assert.
        CellHas(session, 16, y, unchecked((int)0xFFAAAAAA)).ShouldBeTrue();
        CellHas(session, 0, below, unchecked((int)0xFFAAAAAA)).ShouldBeFalse(); // the same cell seen from the west is a different sighting
    }

    [Fact]
    public void Press_GivenTheDungeonMapInATowerAndPageUp_ShouldGoToTheHigherLevel()
    {
        // Arrange.
        _extras = new GameEnhancements { ShowMaps = true };
        var session = StartedWorld(edit: bytes => bytes[Torches] = 1);
        session.World!.Map.SetTile(20, 20, TowerTile);
        session.World.RefreshView();
        AddDungeon(4);
        PressAndAdvance(session, BiosKeys.Character('E'));
        PressAndAdvance(session, BiosKeys.Character('I'));
        session.ShowDungeonMap();

        // Act.
        session.Press(BiosKeys.PageUp);

        // Assert.
        session.TextRow(0).ShouldStartWith("TOWER MAP   LEVEL 01");
    }

    // The light flight tests below run in 250 ms steps until the flight waits, so the coverage run keeps the space code
    // without the Heavy ones, which run 600 frames of 16 ms per stage.
    [Fact]
    public void Press_GivenLInARocketUntilItOrbits_ShouldShowTheOrbitTextAndThePanel()
    {
        // Arrange.
        var session = InTheRocket();

        // Act.
        PressAndAdvance(session, BiosKeys.Character('L'));
        RunUntil(session, s => FlightWindow(s)[3] == "CMD:" && FlightWindow(s)[2].Length > 0);

        // Assert.
        FlightWindow(session).ShouldBe(["", "HYPERWARP ENGAGED!", "YOU ARE ORBITING EARTH.", "CMD:"]);
        Status(session).ShouldBe(["  FUEL=09", "  XENO=06", "  YAKO=06", "  ZABO=06"]);
        session.Pixels.Take(320 * 160).ShouldContain(CgaColors.Palette1[3]);
    }

    [Fact]
    public void Press_GivenAnArrowWhileOrbiting_ShouldSteer()
    {
        // Arrange.
        var session = ToOrbit();

        // Act.
        PressAndAdvance(session, BiosKeys.Left);

        // Assert.
        FlightWindow(session)[2..].ShouldBe(["CMD: LEFT", "CMD:"]);
    }

    [Fact]
    public void Press_GivenHAndTheCoordinatesOfTheSunWhileOrbiting_ShouldEndTheFlightAndReturnToTheTitleOnAKey()
    {
        // Arrange.
        var session = ToOrbit();

        // Act.
        PressAndAdvance(session, BiosKeys.Character('H'));
        foreach (char digit in "444")
        {
            PressAndAdvance(session, BiosKeys.Character(digit));
        }

        RunUntil(session, s => FlightWindow(s).Contains("YOU HIT THE SUN!"));
        var playfield = session.Pixels.Take(320 * 160).Distinct().ToArray();
        PressAndAdvance(session, BiosKeys.Character('x'));

        // Assert.
        playfield.ShouldBe([CgaColors.Palette1[0]]);
        session.Phase.ShouldBe(BootPhase.Title);
    }

    [Fact]
    public void Press_GivenLWhileOrbitingAndAKeyOverGoodGround_ShouldWalkTheViewAndLand()
    {
        // Arrange.
        var session = ToOrbit();
        AddEarth(tile: 0x08);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('L'));
        Run(session, 60);
        var walking = FlightWindow(session);
        PressAndAdvance(session, BiosKeys.Character('x'));
        Run(session, 10);

        // Assert.
        walking[3].ShouldBe("(PRESS ANY KEY)");
        session.World!.Era.ShouldBe((byte)4);
        Status(session)[0].ShouldStartWith("H.P.=");
        Window(session)[3].ShouldBe("CMD:");
    }

    [Fact]
    public void Press_GivenLWhileOrbitingAndAKeyOverBadGround_ShouldKill()
    {
        // Arrange.
        var session = ToOrbit();
        AddEarth(tile: 0x04);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('L'));
        Run(session, 60);
        PressAndAdvance(session, BiosKeys.Character('x'));
        Run(session, 10);

        // Assert.
        Window(session).ShouldContain("A IS DEAD!");
    }
}
