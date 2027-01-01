namespace WorldDomination.Ultima.Two.DomainTests.Bugs.OriginalBugsTests;

public sealed class FaithfulTests
{
    [Fact]
    public void Faithful_GivenTheDefaultBugs_ShouldHaveEverySwitchOff()
    {
        // Arrange and act.
        var bugs = OriginalBugs.Faithful;

        // Assert.
        bugs.FixRaceShift.ShouldBeFalse();
        bugs.FixNameFirstByte.ShouldBeFalse();
    }
}
