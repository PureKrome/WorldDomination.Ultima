namespace WorldDomination.Ultima.Two.DomainTests.Talk.OriginalRandomTests;

public sealed class NextTests
{
    [Fact]
    public void Next_GivenTheTapsOfRandomByte_ShouldFollowThem()
    {
        // Arrange: state [23f..244] = 0,1,2,3,4,5.
        var random = new OriginalRandom([0, 1, 2, 3, 4, 5]);

        // Act: first = [240] + [243] + [244] + 1 = 1 + 4 + 5 + 1 = 11; the new byte is stored before the shift, so the state is 11,11,1,2,3,4 and the next is 11 + 3 + 4 + 1 = 19.
        byte first = random.Next();
        byte second = random.Next();

        // Assert.
        first.ShouldBe((byte)11);
        second.ShouldBe((byte)19);
    }
}
