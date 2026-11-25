using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Space;
using WorldDomination.Ultima.One.DomainTests.SyntheticParity;

namespace WorldDomination.Ultima.One.DomainTests;

public sealed class OutTradeTests
{
    private const int ObjectZero = 0xb4, ObjectOne = 0xc4;

    // Town 9 (layout 2) stands at (126,36) in the DS:18c8/191c table.
    internal const int Town = 9, TownX = 126, TownY = 36;

    [Theory]
    [InlineData(11, 1)]
    [InlineData(12, 2)]
    [InlineData(13, 3)]
    [InlineData(14, 4)]
    [InlineData(15, 4)]
    [InlineData(16, 5)]
    public void Interact_BoardThenXit_UpdatesRecordWithoutChangingOwnership(int tile, int vehicle)
    {
        // Arrange.
        var player = InteriorDataFixture.Player(49, 40);
        Word(player, 0x96 + vehicle * 2, 1);
        Word(player, ObjectOne, tile);
        Word(player, ObjectOne + 2, 1);
        Word(player, ObjectOne + 4, 49);
        Word(player, ObjectOne + 6, 40);
        var session = Start(player, GrassMap());

        // Act.
        bool board = session.Interact('b');
        byte[] boarded = session.CaptureTransfer().Record.Bytes.ToArray();
        bool xit = session.Interact('x');
        byte[] parked = session.CaptureTransfer().Record.Bytes.ToArray();

        // Assert.
        board.ShouldBeTrue();
        xit.ShouldBeTrue();
        Read(boarded, 0x30).ShouldBe(vehicle);
        Read(boarded, ObjectZero).ShouldBe(tile);
        Read(boarded, 0xaa).ShouldBe(0);
        Read(boarded, ObjectOne + 2).ShouldBe(1); // Inactive bytes were not cleared.
        Read(parked, 0x30).ShouldBe(0);
        Read(parked, ObjectZero).ShouldBe(10);
        Read(parked, ObjectZero + 2).ShouldBe(tile);
        Read(parked, 0xaa).ShouldBe(1);
        Read(parked, ObjectOne).ShouldBe(tile);
        Read(parked, ObjectOne + 2).ShouldBe(tile);
        Read(parked, ObjectOne + 4).ShouldBe(49);
        Read(parked, ObjectOne + 6).ShouldBe(40);
        Read(parked, 0x96 + vehicle * 2).ShouldBe(1);
    }

    [Theory]
    [InlineData(0x36, new[] { "           The Armour Shop of", "        Lord Eldric D'Charbonneux", "" })]
    [InlineData(0x3a, new[] { "           The Weapon Shop of", "        Lord Eldric D'Charbonneux", "" })]
    [InlineData(0x3c, new[] { "         Mad Chad's Magic Shoppe", "" })]
    [InlineData(0x38, new[] { "     Li'l Karelia's Finnish Grocery", "" })]
    [InlineData(0x3e, new[] { "          Scooter's Super Duper", "             Transport, Inc.", "" })]
    public void Interact_ShopTransaction_ShowsTheShopNameBannerAboveTheList(int counter, string[] banner)
    {
        // Arrange. 2ff6, 30c0, 31b1, 3240 and 2f3b draw the name at row 4 (and 5) and return the row where the list starts.
        var player = InteriorDataFixture.Player(Town);
        Word(player, 0x24, 500);
        var session = Start(
            player,
            GrassMap(),
            (byte)counter);
        _ = InteriorDataFixture.EnterEmpty(session);

        // Act.
        Keys(session, "TB");
        var screen = session.InteractionLines;
        bool framed = session.InteractionFramesBox; // 2f3b to 32f8 call 21c2 before the banner.
        Keys(session, " ");
        bool leftOver = session.IsInteracting;

        // Assert. The banner is part of the screen only while the transaction runs.
        screen.Take(banner.Length).ShouldBe(banner);
        framed.ShouldBeTrue();
        session.InteractionLines.ShouldBeEmpty();
        leftOver.ShouldBeFalse();
    }

    [Fact]
    public void Interact_FoodShopBuy_PlacesTheOfferTextsAndPrintsTheLotsAtTheCursor()
    {
        // Arrange. 6de3 places DS:11da, DS:11f9 and DS:1213 under the banner and reads the lots at column 15.
        var player = InteriorDataFixture.Player(Town);
        Word(player, 0x24, 500);
        var session = Start(player, GrassMap(), 0x38);
        _ = InteriorDataFixture.EnterEmpty(session);
        int food = session.Food;

        // Act.
        Keys(session, "TB");
        string[] offer = [.. session.InteractionLines];
        Keys(session, "3");
        string typing = session.InteractionText;
        Keys(session, "\r");
        string[] window = [.. session.InteractionLines];
        bool clearsWindow = session.InteractionClearsWindow; // Read before Space completes the box.
        bool soldFramed = session.InteractionFramesBox;
        string line = session.InteractionText;
        Keys(session, " ");

        // Assert. 5e6c clears the window and places DS:0da6 at column 18, row 9; "packs food" follows the lots.
        offer.ShouldContain(text => text.Contains(OutText.PacksCost, StringComparison.Ordinal)
            && text.Contains(OutText.Pence, StringComparison.Ordinal));
        offer.ShouldContain(text => text.EndsWith(OutText.EachHowMany, StringComparison.Ordinal));
        offer.ShouldContain(text => text.EndsWith(OutText.WishPurchase, StringComparison.Ordinal));
        typing.ShouldEndWith("3");
        window.Last().ShouldBe(new string(' ', 0x12) + OutText.SoldBang);
        clearsWindow.ShouldBeTrue(); // 5e6c clears only its window.
        soldFramed.ShouldBeTrue(); // The entry frame stays on the purchase box.
        window[0].Trim().Length.ShouldBeGreaterThan(0); // Screen() keeps the shop name at row 4, above the Sold! line.
        line.ShouldEndWith("3" + OutText.PacksFood);
        session.Food.ShouldBe(food + 30);
        session.IsInteracting.ShouldBeFalse();
    }

    [Fact]
    public void Interact_FoodShopSell_PrintsTheUsedFoodRefusalThenNothing()
    {
        // Arrange. 6de3 places DS:11c3 at column 9 and prints DS:0220 at the cursor.
        var player = InteriorDataFixture.Player(Town);
        var session = Start(player, GrassMap(), 0x38);
        _ = InteriorDataFixture.EnterEmpty(session);

        // Act.
        Keys(session, "TS");
        string[] window = [.. session.InteractionLines];
        bool clearsWindow = session.InteractionClearsWindow; // Read before Space completes the box.
        Keys(session, " ");

        // Assert.
        window.ShouldContain(new string(' ', 9) + OutText.NoUsedFood);
        session.InteractionText.ShouldEndWith(OutText.NoneLower);
        clearsWindow.ShouldBeFalse(); // NoUsedFood is not a 5e4f box: the view is still cleared in full.
    }

    [Fact]
    public void Interact_ReadyAndStats_UseOwnedIndicesWithoutSpendingInventory()
    {
        // Arrange.
        byte[] player = InteriorDataFixture.Player(49, 40);
        Word(player, 0xaa, 0);
        Word(player, 0x62, 1);
        var session = Start(player, GrassMap());

        // Act.
        Keys(session, "rw");
        var available = session.InteractionCells.Select(cell => cell.Text).ToArray();
        uint pending = session.Turns;
        bool idle = session.PollWithoutKey();
        Keys(session, "Bz");
        var stats = session.InteractionCells.Where(cell => cell.Color == OutTextColor.Readied).Select(cell => cell.Text).ToArray();
        var dagger = session.CaptureTransfer().Record.Bytes.ToArray();
        Keys(session, " rwc");
        var unowned = session.CaptureTransfer().Record.Bytes.ToArray();
        Keys(session, "RWA");
        var hands = session.CaptureTransfer().Record.Bytes.ToArray();

        // Assert.
        pending.ShouldBe(PlayerRecordFixture.Turns);
        idle.ShouldBeFalse();
        available.TakeLast(2).ShouldBe(["a" + ") " + "Hands", "b" + ") " + "Dagger"]);
        stats.ShouldBe(["Dagger..........1"]); // DS:3a74 marks the readied entry; the name is padded to 13 and the value to 4 with dots.
        Read(dagger, 0x2a).ShouldBe(1);
        Read(unowned, 0x2a).ShouldBe(1);
        Read(hands, 0x2a).ShouldBe(0);
        Read(hands, 0x60).ShouldBe(-1);
        Read(hands, 0x62).ShouldBe(1);
        session.Turns.ShouldBe(PlayerRecordFixture.Turns + 4);
    }

    [Fact]
    public void Interact_TransportPurchase_ConsumesVisitTerrainAndParksAtFirstMatch()
    {
        // Arrange.
        var player = InteriorDataFixture.Player(Town);
        Word(player, 0x22, 25);
        Word(player, 0x24, 500);
        Word(player, 0xaa, 0);
        var map = GrassMap();
        map[(TownY - 1) * 84 + (TownX - 1) / 2] = 0x12; // Woods north-west of the town; odd X is the low nibble.
        var session = Start(player, map, 0x3e);

        // Act.
        _ = InteriorDataFixture.EnterEmpty(session);
        Keys(session, "TBA TBB ");
        var bought = session.CaptureTransfer().Record.Bytes.ToArray();

        // Assert.
        Read(bought, 0x24).ShouldBe(500 - 35 - 140);
        Read(bought, 0x98).ShouldBe(1);
        Read(bought, 0x9a).ShouldBe(1);
        Read(bought, 0x30).ShouldBe(0);
        Read(bought, 0xaa).ShouldBe(2);
        Read(bought, ObjectOne).ShouldBe(11);
        Read(bought, ObjectOne + 2).ShouldBe(2);
        Read(bought, ObjectOne + 4).ShouldBe(TownX - 1);
        Read(bought, ObjectOne + 6).ShouldBe(TownY - 1);
        Read(bought, ObjectOne + 16).ShouldBe(12);
        Read(bought, ObjectOne + 18).ShouldBe(1);
        Read(bought, ObjectOne + 20).ShouldBe(TownX);
        Read(bought, ObjectOne + 22).ShouldBe(TownY - 1);
    }

    [Fact]
    public void Interact_WeaponPurchaseThenSale_UsesSharedInventoryAndUnreadiesSoldItem()
    {
        // Arrange.
        var player = InteriorDataFixture.Player(Town);
        Word(player, 0x1e, 24);
        Word(player, 0x22, 25);
        Word(player, 0x24, 500);
        Word(player, 0xaa, 0);
        var session = Start(player, GrassMap(), 0x3a);

        // Act.
        _ = InteriorDataFixture.EnterEmpty(session);
        Keys(session, "TBC RWC");
        var bought = session.CaptureTransfer().Record.Bytes.ToArray();
        Keys(session, "TSC ");
        var sold = session.CaptureTransfer().Record.Bytes.ToArray();

        // Assert.
        Read(bought, 0x24).ShouldBe(492);
        Read(bought, 0x64).ShouldBe(1);
        Read(bought, 0x2a).ShouldBe(2);
        Read(sold, 0x24).ShouldBe(494);
        Read(sold, 0x64).ShouldBe(0);
        Read(sold, 0x2a).ShouldBe(0);
    }

    [Fact]
    public void Interact_WeaponPurchaseThenSale_PlacesSoldAndDoneAtColumnEighteenRowNine()
    {
        // Arrange. 5e6c places DS:0da6 and 5e88 places DS:0dac at column 18, row 9 of the cleared window.
        var player = InteriorDataFixture.Player(39, 39);
        Word(player, 0x1e, 24);
        Word(player, 0x22, 25);
        Word(player, 0x24, 500);
        Word(player, 0xaa, 0);
        var session = Start(player, GrassMap(), 0x3a);
        _ = session.Enter();

        // Act.
        Keys(session, "TBC");
        string[] sold = [.. session.InteractionLines];
        Keys(session, " ");
        Keys(session, "TSC");
        string[] done = [.. session.InteractionLines];

        // Assert.
        sold.Last().ShouldBe(new string(' ', 0x12) + OutText.SoldBang);
        done.Last().ShouldBe(new string(' ', 0x12) + OutText.DoneBang);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(14)]
    [InlineData(15)]
    public void Interact_ArmourAndShuttleRoute_StopsAtFundedSpaceDeparture(int parkedCount)
    {
        // Arrange.
        byte[] player = ShuttleBuyer(3001, 2100, parkedCount);
        var session = Start(
            player,
            GrassMap(),
            0x36,
            northCounter: 0x3e);

        // Act.
        var entered = InteriorDataFixture.EnterEmpty(session);
        Keys(session, "TBE RAE");
        var north = session.Move(OutDirection.North);
        Keys(session, "TB");
        var offers = session.InteractionLines;
        Keys(session, "F");
        byte[] beforeAcknowledgement = session.CaptureTransfer().Record.Bytes.ToArray();
        for (int i = 0; i < 30003; i++)
        {
            _ = session.AdvanceDosTimerTick();
        }

        bool stillWaiting = session.IsInteracting;
        Keys(session, " ");
        byte[] purchased = session.CaptureTransfer().Record.Bytes.ToArray();
        _ = session.Move(OutDirection.South);
        var exited = session.Move(OutDirection.South);
        _ = session.Move(OutDirection.West);
        _ = session.Move(OutDirection.North);
        uint boardingTurn = session.Turns;
        Keys(session, "B");
        var departure = session.PendingSpaceDeparture.ShouldNotBeNull();
        var moveWhilePending = session.Move(OutDirection.East);
        bool tickWhilePending = session.AdvanceDosTimerTick();
        var saveWhilePending = session.Save();

        // Assert.
        entered.ShouldBeOfType<OutEnterResult.Entered>();
        north.ShouldBe(OutMoveResult.Moved);
        offers.Count(line => line.Contains("- ", StringComparison.Ordinal)).ShouldBe(parkedCount == 14 ? 1 : 4);
        // 7052: the letter at column 12, DS:0417 and the name, then DS:1183 and the price four wide at column 23.
        offers.ShouldContain(
            (new string(' ', 12) + "f" + OutText.ListParen + "Shuttle").PadRight(0x17)
            + "- " + "1260");
        stillWaiting.ShouldBeTrue();
        Read(beforeAcknowledgement, 0x24).ShouldBe(668);
        Read(beforeAcknowledgement, 0xa2).ShouldBe(0);
        Read(beforeAcknowledgement, 0xb0).ShouldBe(123);
        Read(beforeAcknowledgement, 0xb2).ShouldBe(456);
        Read(purchased, 0xa2).ShouldBe(1);
        Read(purchased, 0xaa).ShouldBe(parkedCount + 1);
        int parked = ObjectOne + parkedCount * 16;
        Read(purchased, parked).ShouldBe(17);
        Read(purchased, parked + 2).ShouldBe(1);
        Read(purchased, parked + 4).ShouldBe(TownX - 1);
        Read(purchased, parked + 6).ShouldBe(TownY - 1);
        exited.ShouldBe(OutMoveResult.ExitedInterior);
        AssertDeparture(departure, boardingTurn, parkedCount);
        moveWhilePending.ShouldBe(OutMoveResult.Unavailable);
        tickWhilePending.ShouldBeFalse();
        saveWhilePending.ShouldBe("OUT is suspended at the SPACE handoff.");
        session.Turns.ShouldBe(boardingTurn);
        session.InteractionText.ShouldBe(OutText.BoardWord + "Shuttle");
        // ac0a/add3 end the Board line at the departure, so it is on row 23 with its marker when SPACE starts (#139).
        session.MessageRows[2].ShouldBe(OutText.BoardWord + "Shuttle");
        session.Caps.ShouldContain(new OutCap(0, 23, true));
    }

    private static void AssertDeparture(
        OutSpaceDeparture departure,
        uint boardingTurn,
        int parkedCount)
    {
        departure.Transfer.Handoff.ShouldBe(new OutHandoff(VideoAdapter.Ega, 2));
        var record = departure.Transfer.Record.Bytes;
        BinaryPrimitives.ReadUInt32LittleEndian(record[0xac..]).ShouldBe(boardingTurn);
        Read(record, 0x24).ShouldBe(668); // Leaves at least the later 500-coin docking fee.
        Read(record, 0x2e).ShouldBe(4); // Readied vacuum suit.
        Read(record, 0x30).ShouldBe(6);
        Read(record, 0xa2).ShouldBe(1);
        Read(record, 0xaa).ShouldBe(parkedCount);
        Read(record, 0xb0).ShouldBe(1000);
        Read(record, 0xb2).ShouldBe(1000);
        Read(record, ObjectZero).ShouldBe(17);
        Read(record, ObjectZero + 4).ShouldBe(TownX - 1);
        Read(record, ObjectZero + 6).ShouldBe(TownY - 1);
    }

    [Fact]
    public void Interact_UnaffordableTransport_RequestsSoundOneWithTheCannotAffordBox()
    {
        // Arrange. 5ea4 draws DS:0db2 and plays sound 1.
        byte[] player = ShuttleBuyer(3001, 1259, 0);
        Word(player, 0x38, 1);
        byte[] map = GrassMap();
        Array.Fill(map, (byte)0x11);
        var session = Start(player, map, 0x3e);
        _ = InteriorDataFixture.EnterEmpty(session);
        session.TakeSounds();

        // Act.
        Keys(session, "TBF");
        string[] box = [.. session.InteractionLines];
        int[] sounds = [.. session.TakeSounds()];

        // Assert.
        sounds.ShouldBe([1]);
        box.Last().ShouldBe(new string(' ', 8) + OutText.NotAfford); // 5ea4: column 8, row 9.
        session.InteractionClearsWindow.ShouldBeTrue(); // 5ea4 clears only its window.
        session.InteractionFramesBox.ShouldBeTrue(); // The entry frame stays on the purchase box.
    }

    [Theory]
    [InlineData(2999, 2100, 0, 0x11, 'F', true)]
    [InlineData(3001, 1259, 0, 0x11, 'F', true)]
    [InlineData(3001, 2100, 0, 0x22, 'F', true)]
    [InlineData(3001, 2100, 14, 0x11, 'A', true)]
    [InlineData(3001, 2100, 14, 0x22, 'F', false)]
    public void Interact_DeniedTransportSelection_ChangesOnlyTheTurn(
        uint turns,
        int coins,
        int parkedCount,
        byte packedTerrain,
        char choice,
        bool nothingPrinted)
    {
        // Arrange.
        byte[] player = ShuttleBuyer(turns, coins, parkedCount);
        byte[] map = GrassMap();
        Array.Fill(map, packedTerrain);
        var session = Start(player, map, 0x3e);
        _ = InteriorDataFixture.EnterEmpty(session);
        byte[] expected = session.CaptureTransfer().Record.Bytes.ToArray();
        BinaryPrimitives.WriteUInt32LittleEndian(expected.AsSpan(0xac), turns + 2);

        // Act.
        Keys(session, "TB");
        Keys(session, choice.ToString());
        if (session.IsInteracting)
        {
            Keys(session, " ");
        }

        // Assert.
        // 7377 leaves "Transact-Buy: " on the line; 70cf prints DS:0220 after it, but not for the closed shop.
        string line = (OutText.TransactWord + OutText.BuySellPrompt).PadRight(12)[..12] + OutText.ColonSpace;
        session.InteractionText.ShouldBe(nothingPrinted ? line + OutText.NoneLower : line);
        session.CaptureTransfer().Record.Bytes.ToArray().ShouldBe(expected);
        session.PendingSpaceDeparture.ShouldBeNull();
    }

    [Theory]
    [InlineData(0, 2)]
    [InlineData(14, 1)]
    public void Interact_OwnedShuttle_FIsUnlistedAndAcceptedOnlyOutsideCap(int parkedCount, int resultingOwned)
    {
        // Arrange.
        byte[] player = ShuttleBuyer(3001, 2100, parkedCount);
        Word(player, 0xa2, 1);
        var session = Start(player, GrassMap(), 0x3e);

        // Act.
        _ = InteriorDataFixture.EnterEmpty(session);
        Keys(session, "TB");
        var offers = session.InteractionLines;
        Keys(session, "F");
        if (session.IsInteracting)
        {
            Keys(session, " ");
        }

        // Assert.
        offers.ShouldNotContain("F) Shuttle 1260");
        var snapshot = session.CaptureTransfer().Record.Bytes;
        Read(snapshot, 0xa2).ShouldBe(resultingOwned);
        Read(snapshot, 0x24).ShouldBe(resultingOwned == 2 ? 840 : 2100);
        Read(snapshot, 0xb0).ShouldBe(resultingOwned == 2 ? 1000 : 123);
    }

    [Fact]
    public void Interact_ShuttleWithFollowingObject_CompactsOpaqueEntryAndKeepsTail()
    {
        // Arrange.
        byte[] player = ShuttleBuyer(3001, 2100, 2);
        Word(player, ObjectOne, 17);
        Word(player, ObjectOne + 4, TownX);
        Word(player, ObjectOne + 6, TownY);
        int tail = ObjectOne + 16;
        player.AsSpan(tail + 10, 6).Fill(0x6d);
        var session = Start(player, GrassMap());
        byte[] expected = (byte[])player.Clone();
        player.AsSpan(tail, 16).CopyTo(expected.AsSpan(ObjectOne));
        Word(expected, 0x30, 6);
        Word(expected, 0xaa, 1);
        Word(expected, ObjectZero, 17);

        // Act.
        Keys(session, "B");

        // Assert.
        var departure = session.PendingSpaceDeparture.ShouldNotBeNull();
        departure.Transfer.Record.Bytes.ToArray().ShouldBe(expected);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ResumeFromTransfer_AfterBoardingShuttle_ReentersOutOrStartsResurrection(bool fatal)
    {
        // Arrange.
        byte[] player = ShuttleBuyer(3001, 2100, 1);
        Word(player, ObjectOne, 17);
        Word(player, ObjectOne + 4, TownX);
        Word(player, ObjectOne + 6, TownY);
        Word(player, 0xa2, 1);
        Word(player, 0xb2, fatal ? 0 : 654);
        var session = Start(player, GrassMap());

        // Act.
        Keys(session, "B");
        var departure = session.PendingSpaceDeparture.ShouldNotBeNull();
        var space = SpaceFlightSession.Start(
            departure,
            () => SpaceFlightFixture.Assets(departure.Transfer.Handoff.Adapter),
            out var returned);
        if (space is not null)
        {
            SpaceFlightSessionTests.Poll(space, 3);
            for (int i = 0; i < 184; i++)
            {
                SpaceFlightSessionTests.Poll(space, 0);
            }

            returned = space.PendingReturn;
        }

        session.ResumeFromTransfer(returned.ShouldNotBeNull());
        bool wasDead = session.IsDead;
        var position = session.Position;
        var afterReturn = session.CaptureTransfer();
        if (fatal)
        {
            for (int i = 0; i < 278; i++)
            {
                _ = session.AdvanceDosTimerTick();
            }
        }

        // Assert.
        session.PendingSpaceDeparture.ShouldBeNull();
        wasDead.ShouldBe(fatal);
        session.IsDead.ShouldBeFalse();
        afterReturn.Handoff.ShouldBe(departure.Transfer.Handoff);
        position.ShouldBe((TownX, TownY));
        session.Turns.ShouldBe(3001u);
        Read(afterReturn.Record.Bytes, 0xb0).ShouldBe(fatal ? 0 : 118);
        Read(afterReturn.Record.Bytes, 0xb2).ShouldBe(fatal ? 0 : 654);
    }

    private static byte[] ShuttleBuyer(
        uint turns,
        int coins,
        int parkedCount)
    {
        byte[] player = InteriorDataFixture.Player(Town);
        Word(player, 0x22, 25);
        Word(player, 0x24, coins);
        Word(player, 0xaa, parkedCount);
        BinaryPrimitives.WriteUInt32LittleEndian(player.AsSpan(0xac), turns);
        Word(player, 0xb0, 123);
        Word(player, 0xb2, 456);
        for (int i = 0; i < parkedCount; i++)
        {
            int offset = ObjectOne + i * 16;
            Word(player, offset, 11);
            Word(player, offset + 2, 1);
            Word(player, offset + 4, 70 + i);
            Word(player, offset + 6, 70);
        }

        return player;
    }

    private static void Keys(OutSession session, string keys)
    {
        foreach (char key in keys)
        {
            session.Interact(key).ShouldBeTrue();
        }
    }

    private static byte[] GrassMap()
    {
        var map = new byte[168 * 156 / 2];
        Array.Fill(map, (byte)0x11);
        return map;
    }

    private static OutSession Start(
        byte[] player,
        byte[] map,
        byte counter = 0,
        byte northCounter = 0x3f)
    {
        byte[] layouts = InteriorDataFixture.Layouts();
        layouts[(2 * 38 + 19) * 18 + 17] = counter;
        layouts[(2 * 38 + 19) * 18 + 16] = northCounter;
        return OutSession.Start(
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
    }

    private static int Read(ReadOnlySpan<byte> bytes, int offset) =>
        BinaryPrimitives.ReadInt16LittleEndian(bytes[offset..]);

    private static void Word(byte[] bytes, int offset, int value) =>
        BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(offset), (short)value);
}
