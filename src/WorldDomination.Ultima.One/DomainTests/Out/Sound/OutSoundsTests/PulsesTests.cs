using static WorldDomination.Ultima.One.DomainTests.Space.SpaceSessionTests.SpaceSoundFixture;

namespace WorldDomination.Ultima.One.DomainTests.Out.Sound.OutSoundsTests;

public sealed class PulsesTests
{
    [Theory]
    [InlineData(0, 16, 16000)]
    [InlineData(1, 48, 48 * 0x163)]
    [InlineData(4, 8, 0x83 + 0x88 + 0x8d + 0x92 + 0x97 + 0x9c + 0xa1 + 0xa6)]
    public void Pulses_GivenTheSimpleRoutines_ShouldMatchTheDosLoops(int id, int pulseCount, int totalLoops)
    {
        // Arrange.
        // Act.
        var pulses = OutSounds.Pulses(id);

        // Assert.
        pulses.Count.ShouldBeLessThanOrEqualTo(pulseCount);
        pulses.Sum(pulse => pulse.Loops).ShouldBe(totalLoops);
    }

    [Fact]
    public void Pulses_GivenTheRisingRoutine_ShouldShrinkFromOneSixtyToOne()
    {
        // Arrange.
        // Act.
        var pulses = OutSounds.Pulses(6);

        // Assert.
        pulses.Count.ShouldBe(159);
        pulses[0].ShouldBe(new(false, 0xa0 + 0x9f));
        pulses.Sum(pulse => pulse.Loops).ShouldBe(0xa0 * 0xa1 / 2);
    }

    [Fact]
    public void Pulses_GivenTheFallingRoutine_ShouldGrowToTwoHundredFiftyOneLoops()
    {
        // Arrange.
        // Act.
        var pulses = OutSounds.Pulses(8);

        // Assert.
        pulses[0].Loops.ShouldBe(5);
        pulses.Sum(pulse => pulse.Loops).ShouldBe(Enumerable.Range(1, 0xfb).Sum(bl => 256 - bl));
    }

    [Theory]
    [InlineData(5)]
    [InlineData(7)]
    public void Pulses_GivenTheWarbleRoutines_ShouldHaveLoopsAndEndSilent(int id)
    {
        // Arrange.
        // Act.
        var pulses = OutSounds.Pulses(id);

        // Assert.
        pulses.Count.ShouldBeGreaterThan(100);
        pulses.ShouldAllBe(pulse => pulse.Loops > 0);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(10)]
    public void Pulses_GivenAnUnknownId_ShouldBeSilent(int id)
    {
        // Arrange.
        // Act.
        var pulses = OutSounds.Pulses(id);

        // Assert.
        pulses.ShouldBeEmpty();
    }

    // The effect routines at 5d43-5e15, decoded from the EXE bytes, give these loop totals through the shared table.
    [Fact]
    public void Pulses_GivenSoundsSpaceRequests_ShouldMatchTheDecodedSpaceRoutines()
    {
        // Arrange.
        int sweep200 = Enumerable.Range(1, 200).Sum(step => Loops8((byte)(0x7e + 5 * step)));
        int fall = Enumerable.Range(1, 0xfb).Sum(bl => 256 - bl);

        // Act.
        int[] totals = [.. new[] { Crunch, Error, Hit, Beam, Star }.Select(id => OutSounds.Pulses(id).Sum(p => p.Loops))];

        // Assert.
        totals.ShouldBe([16 * 1000, 48 * 0x163, sweep200, fall, 5 + 10 + 15 + 20]);
    }
}
