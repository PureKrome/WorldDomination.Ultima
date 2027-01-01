using static WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests.CampaignFixture;
using static WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests.CommandZoneFixture;
using static WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests.InteriorFixture;
using static WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests.OutVerbatimFixture;

namespace WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

/// <summary>
/// <para>
/// OUT commands in zones where they only refuse or report: 5550 G, 559a H, 564b I, 581a K, 59d7 O, 7b4c V, 7cf2 U,
/// 7d6b X and 52ab E. The command table at CS:8f13 returns each of them to 9054, so every one takes a turn.
/// Synthetic data only.
/// </para>
/// <para>
/// Decision U1-16: the command lines and message lines OUT prints are the DOS strings at their DS offsets, ported
/// into source. These tests prove each call site prints the right one. Synthetic data only.
/// </para>
/// </summary>
public sealed class EnterTests
{
    [Theory]
    [InlineData(41, new[] { "        You feel a strong magic", "            surrounding you!" })]
    [InlineData(47, new[] { "            The sign reads:", "", "         \"GO EAST TO GO EAST!\"" })]
    public void Enter_GivenALandmark_ShouldShowTheInscriptionRowsBeforeTheResult(int location, string[] inscription)
    {
        // Arrange. 4ea2 places each string at its column and row; 50c6 then prints the result under it.
        var session = CampaignFixture.Start(CampaignFixture.Player(InteriorDataFixture.At(location)));

        // Act.
        _ = session.Enter();

        // Assert.
        session.InteractionLines.ShouldBe(inscription);
        session.InteractionFramesBox.ShouldBeTrue(); // 4ea2 calls 21c2: the framed clear.
    }

    [Fact]
    public void Enter_GivenLandmarksThatGainOrHaveNoEffect_ShouldRequestSoundFiveForAGainAndSixForNoEffect()
    {
        // Arrange. 50c6: sound 5 after a gain, DS:0b9d with sound 6 when nothing changes; the no-gain landmark is silent.
        byte[] player = CampaignFixture.Player(InteriorDataFixture.At(43));
        CampaignFixture.Word(player, 0x38, 1);
        CampaignFixture.Word(player, 0x62, 1);
        var session = CampaignFixture.Start(player);
        session.TakeSounds();

        // Act.
        _ = session.Enter();
        string gainScreen = session.InteractionText; // DS:0b8d or DS:0b82 and the rest are printed at the message cursor.
        Keys(session, " ");
        int[] gain = [.. session.TakeSounds()];
        _ = session.Enter();
        string repeat = session.InteractionText;
        Keys(session, " ");
        int[] noEffect = [.. session.TakeSounds()];
        InteriorDataFixture.MoveTo(session, InteriorDataFixture.At(47));
        session.TakeSounds();
        _ = session.Enter();
        Keys(session, " ");
        int[] silent = [.. session.TakeSounds()];

        // Assert.
        gain.ShouldBe([5]);
        gainScreen.ShouldContain(OutText.YouFind + " Mace" + OutText.Exclaim); // 50c6 weapon gain: DS:0b82, article, name, DS:018d.
        noEffect.ShouldBe([6]);
        repeat.ShouldContain(OutText.NoEffect);
        silent.ShouldBeEmpty();
    }

    [Fact]
    public void Enter_GivenWeaponAndNoGainLandmarks_ShouldSuppressTheWeaponOnlyOnAConsecutiveRevisit()
    {
        // Arrange.
        byte[] player = CampaignFixture.Player(InteriorDataFixture.At(43));
        CampaignFixture.Word(player, 0x62, 1);
        var session = CampaignFixture.Start(player);

        // Act.
        _ = session.Enter();
        Keys(session, " ");
        _ = session.Enter();
        Keys(session, " ");
        int consecutive = CampaignFixture.Read(session, 0x66);
        InteriorDataFixture.MoveTo(session, InteriorDataFixture.At(47));
        _ = session.Enter();
        Keys(session, " ");
        int last = CampaignFixture.Read(session, 0xa8);
        InteriorDataFixture.MoveTo(session, InteriorDataFixture.At(43));
        _ = session.Enter();
        Keys(session, " ");

        // Assert.
        consecutive.ShouldBe(0);
        last.ShouldBe(6);
        CampaignFixture.Read(session, 0x62).ShouldBe(1);
        CampaignFixture.Read(session, 0x64).ShouldBe(1);
        CampaignFixture.Read(session, 0x66).ShouldBe(1);
        CampaignFixture.Read(session, 0xa8).ShouldBe(2);
        session.HitPoints.ShouldBe(150);
    }

    [Fact]
    public void Enter_GivenATownEntrance_ShouldListTheCityNameAfterTheEnteringLine()
    {
        // Arrange.
        var session = CommandZoneFixture.Start(Overworld, onTown: true);

        // Act.
        var result = session.Enter();

        // Assert.
        result.ShouldBe(new OutEnterResult.Entered(OutZone.Town, "Arnold"));
        session.TurnMessages.ShouldBe([OutText.TheCityOf + "Arnold"]);
    }

    [Theory]
    [InlineData(Overworld)]
    [InlineData(Town)]
    public void Enter_GivenNothingToEnter_ShouldPlaySoundOneAndTakeATurn(int zone)
    {
        // Arrange.
        var session = CommandZoneFixture.Start(zone);
        uint turns = session.Turns;
        session.TakeSounds();

        // Act.
        var result = session.Enter();

        // Assert.
        result.ShouldBeOfType<OutEnterResult.NothingToEnter>();
        session.TakeSounds().ShouldContain(1);
        session.Turns.ShouldBe(turns + 1);
    }

    [Theory]
    [InlineData(32, 9, OutZone.Town)]
    [InlineData(33, 0, OutZone.Castle)]
    [InlineData(40, 1, OutZone.Castle)]
    public void Enter_GivenExitAndReentry_ShouldRecreateTheLocalVisitAndPreserveTheOverworldRecord(
        int location,
        int layout,
        OutZone zone)
    {
        // Arrange.
        var session = InteriorFixture.Start(location);
        var before = session.CaptureTransfer().Record.Bytes.ToArray();
        byte[] expected = (byte[])before.Clone();
        bool castle = zone == OutZone.Castle;
        BinaryPrimitives.WriteUInt32LittleEndian(expected.AsSpan(0xac), PlayerRecordFixture.Turns + (castle ? 4u : 5u));

        // Act.
        var entered = InteriorDataFixture.Enter(session);
        var spawn = session.InteriorPosition;
        byte[] first = View(session);
        var north = session.Move(OutDirection.North);
        var step = session.Move(castle ? OutDirection.North : OutDirection.West);
        var approach = castle ? step : session.Move(OutDirection.South);
        var exit = session.Move(castle ? OutDirection.West : OutDirection.South);
        var restored = session.Position;
        var localAfterExit = session.InteriorPosition;
        var zoneAfterExit = session.Zone;
        var after = session.CaptureTransfer().Record.Bytes.ToArray();
        var reentered = InteriorDataFixture.Enter(session);
        byte[] second = View(session);

        // Assert.
        entered.ShouldBe(new OutEnterResult.Entered(zone, Name(location)));
        north.ShouldBe(OutMoveResult.Moved);
        step.ShouldBe(OutMoveResult.Moved);
        approach.ShouldBe(OutMoveResult.Moved);
        exit.ShouldBe(OutMoveResult.ExitedInterior);
        restored.ShouldBe(Point(location));
        localAfterExit.ShouldBeNull();
        zoneAfterExit.ShouldBe(OutZone.Overworld);
        after.ShouldBe(expected);
        reentered.ShouldBe(entered);
        session.InteriorPosition.ShouldBe(spawn);
        second.ShouldBe(first);
        if (castle)
        {
            spawn.ShouldBe((0, 9));
            Pixel(first, 1, 9).ShouldBe((byte)1);
            int doorY = layout == 0 ? 14 : 4;
            Pixel(first, 31, doorY).ShouldBe((byte)11);
            Pixel(first, 35, doorY).ShouldBe((byte)11);
        }
    }

    [Theory]
    [InlineData("TCD.BIN", false, "TCD.BIN: expected at least 6840 bytes.")]
    [InlineData("EGATOWN.BIN", false, "EGATOWN.BIN: expected at least 1632 bytes.")]
    [InlineData("EGATOWN.BIN", true, "Missing synthetic file.")]
    public void Enter_GivenAnUnavailableInteriorAsset_ShouldLeaveOutdoorsAndTakeOneTurn(
        string badFile,
        bool missing,
        string message)
    {
        // Arrange.
        var session = InteriorFixture.Start(
            33,
            overrideAsset: (file, size) => file != badFile ? null
                : missing ? throw new FileNotFoundException(message) : new byte[size - 1]);

        // Act.
        var result = InteriorDataFixture.Enter(session);

        // Assert.
        result.ShouldBe(new OutEnterResult.Unavailable(message));
        session.Zone.ShouldBe(OutZone.Overworld);
        session.InteriorPosition.ShouldBeNull();
        session.Position.ShouldBe(Point(33));
        session.Turns.ShouldBe(PlayerRecordFixture.Turns + 1);
    }

    [Fact]
    public void Enter_GivenPaddedInteriorAssets_ShouldUseLayoutAndTilePrefixes()
    {
        // Arrange.
        var session = InteriorFixture.Start(32, overrideAsset: (file, _) => file == "TCD.BIN"
            ? [.. InteriorDataFixture.Layouts(), 255]
            : [.. InteriorDataFixture.Tiles(VideoAdapter.Ega), 255]);

        // Act.
        var entered = InteriorDataFixture.Enter(session);
        var initial = View(session);

        // Assert.
        entered.ShouldBe(new OutEnterResult.Entered(OutZone.Town, Name(32)));
        Pixel(initial, 37, 17).ShouldBe((byte)13);
    }

    [Theory]
    [InlineData(41, OutZone.Overworld)]
    [InlineData(49, OutZone.Dungeon)]
    public void Enter_GivenANonTownOrCastleLocation_ShouldUseTheExistingLocationDispatch(int location, OutZone expected)
    {
        // Arrange.
        var requested = new List<string>();
        var session = OutSession.Start(
            new OutHandoff(VideoAdapter.Ega, 2),
            (file, _) =>
            {
                requested.Add(file);
                return file switch
                {
                    "PLAYER2.U1" => InteriorDataFixture.Player(InteriorDataFixture.At(location).X, InteriorDataFixture.At(location).Y),
                    _ => DungeonDataFixture.ReadAsset(file)
                };
            },
            DungeonDataFixture.Clock);

        // Act.
        var result = InteriorDataFixture.Enter(session);

        // Assert.
        session.Zone.ShouldBe(expected);
        if (expected == OutZone.Dungeon)
        {
            result.ShouldBe(new OutEnterResult.Entered(OutZone.Dungeon, "The Unholy Hole"));
            session.DungeonFloor.ShouldBe(1);
        }
        else
        {
            result.ShouldBe(new OutEnterResult.Landmark("The Pillars of Protection"));
            session.IsInteracting.ShouldBeTrue();
            session.Interact(' ').ShouldBeTrue();
        }

        requested.ShouldBe(new[] { "PLAYER2.U1", "EGATILES.BIN", "MAP.BIN" });
        session.Turns.ShouldBe(PlayerRecordFixture.Turns + 1);
    }

    [Fact]
    public void Enter_GivenNothingThere_ShouldPrintEnterAndTheQuestionMark()
    {
        // Arrange.
        var session = OutVerbatimFixture.Start(OutVerbatimFixture.Player(0, owned: 0, ShortMonster, hits: 1, objects: 0));

        // Act.
        session.Enter();

        // Assert. 52ab: DS:0bb0, then DS:0235 and sound 1.
        session.CommandLine.ShouldBe(OutText.EnterWord + OutText.Query);
    }
}
