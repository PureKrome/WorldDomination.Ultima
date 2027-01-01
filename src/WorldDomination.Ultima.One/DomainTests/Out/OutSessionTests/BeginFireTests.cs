using static WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests.OverworldSurvivalFixture;

namespace WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

public sealed class BeginFireTests
{
    [Theory]
    [InlineData(4, OutText.Cannons)]
    [InlineData(5, OutText.Lasers)]
    public void BeginFire_GivenAVehicle_ShouldPromptForDirectionAndSpendTheTurnOnTimeout(int vehicle, string prompt)
    {
        // Arrange. 53da prints DS:0bd0 plus DS:0bdc or DS:0be6, then 1072 waits like A)ttack.
        var session = Start(Player(vehicle));
        session.TakeSounds();

        // Act.
        var result = session.BeginFire();
        Advance(session, 3 * 1500);

        // Assert.
        result.ShouldBe(OutAttackResult.AwaitingDirection);
        session.FirePrompt.ShouldBe(OutText.FireWord + prompt);
        session.IsAiming.ShouldBeFalse();
        session.IsFiring.ShouldBeFalse();
        session.Turns.ShouldBe(StartingTurns + 1);
        session.TakeSounds().ShouldBeEmpty();
    }

    [Theory]
    [InlineData(4, 60, OutAttackResult.Killed, new[] { 8, 2 })] // Range 3 reaches three squares.
    [InlineData(5, 61, OutAttackResult.NoTarget, new[] { 8 })]
    public void BeginFire_GivenAVehicle_ShouldRayThreeSquaresAndPlaySoundEight(
        int vehicle,
        int monsterX,
        OutAttackResult expected,
        int[] sounds)
    {
        // Arrange. A hit needs random(1, 100) <= 80; the fixture seed passes it.
        byte[] record = Player(vehicle);
        Word(record, 0x38, 1);
        AddObject(record, 1, 19, monsterX, 22, 1);
        var session = Start(record);
        session.TakeSounds();

        // Act.
        var result = session.BeginFire(OutDirection.East);

        // Assert.
        result.ShouldBe(expected);
        session.TakeSounds().ShouldBe(sounds);
        session.Turns.ShouldBe(StartingTurns + 1);
    }

    [Fact]
    public void BeginFire_GivenAHitRollAboveEighty_ShouldMissAndLeaveTheMonster()
    {
        // Arrange. Seed 3 draws the damage, then a hit roll above 80, which 0cf3 treats as a miss.
        byte[] record = Player(4);
        Word(record, 0x32, 3);
        Word(record, 0x38, 1);
        AddObject(record, 1, 19, 58, 22, 1);
        var session = Start(record);
        session.TakeSounds();

        // Act.
        var result = session.BeginFire(OutDirection.East);

        // Assert.
        result.ShouldBe(OutAttackResult.Missed);
        session.TakeSounds().Take(1).ShouldBe([8]); // The monster's reply follows on sounds 3 and 2.
        OverworldSurvivalFixture.Read(session.CaptureTransfer().Record.Bytes, 0xaa).ShouldBe(1);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(6)]
    public void BeginFire_GivenNotAFrigateOrAircar_ShouldRefuseWithSoundOneAndSpendTheTurn(int vehicle)
    {
        // Arrange.
        byte[] record = Player(vehicle);
        Word(record, 0x38, 1);
        var session = Start(record);
        session.TakeSounds();

        // Act.
        var result = session.BeginFire(OutDirection.East);

        // Assert. 53da prints DS:0bd0 + DS:0bd6 ("Fire what?") and plays sound 1.
        result.ShouldBe(OutAttackResult.CannotAttack);
        session.FireRefusal.ShouldBe(OutText.FireWord + OutText.FireWhat);
        session.IsAiming.ShouldBeFalse();
        session.TakeSounds().ShouldBe([1]);
        session.Turns.ShouldBe(StartingTurns + 1);
    }

    [Fact]
    public void BeginFire_GivenNoTargetWithSoundOn_ShouldDrawEachStepOfTheRay()
    {
        // Arrange. The aircar's range of three: sound 8 on the first step, ac2b(2) on the other two; nothing is hit.
        byte[] record = Player(5);
        Word(record, 0x38, 1);
        AddObject(record, 1, 19, 61, 22, 1);
        var session = Start(record);

        // Act.
        var result = session.BeginFire(OutDirection.East);
        Advance(session, SoundTicks(8));
        var secondStep = Cell(session, 11, 4);
        int ticks = SoundTicks(8) + RunAnimation(session);

        // Assert.
        result.ShouldBe(OutAttackResult.NoTarget);
        secondStep.ShouldBe(Cell(Start(ObjectView(0x32, 59, 5)), 11, 4));
        ticks.ShouldBe(SoundTicks(8) + 2 + 2);
    }
}
