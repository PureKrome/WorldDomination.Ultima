namespace WorldDomination.Ultima.One.DomainTests.Launcher.DosKeyTests;

public sealed class IsAcceptedTests
{
    [Theory]
    [InlineData(0x0d, 0, true)]
    [InlineData(0x20, 0, true)]
    [InlineData(0, 0x4b, true)]
    [InlineData(0, 0x4d, true)]
    [InlineData(0, 0x48, true)]
    [InlineData(0, 0x50, true)]
    [InlineData(0, 0x3b, true)]
    [InlineData(0, 0x44, true)]
    [InlineData(0, 0x3a, false)]
    [InlineData(0, 0x45, false)]
    [InlineData(0, 0x47, false)]
    [InlineData(0, 0x49, false)]
    [InlineData(0, 0x52, false)]
    [InlineData(0, 0x00, false)]
    public void IsAccepted_GivenEachKey_ShouldFollowThePollKeyFilter(int ascii, int scan, bool expected)
    {
        // Arrange.
        var key = new DosKey((byte)ascii, (byte)scan);

        // Act.
        bool accepted = key.IsAccepted;

        // Assert.
        accepted.ShouldBe(expected);
    }
}
