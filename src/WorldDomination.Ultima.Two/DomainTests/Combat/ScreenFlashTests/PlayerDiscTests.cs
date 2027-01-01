namespace WorldDomination.Ultima.Two.DomainTests.Combat.ScreenFlashTests;

public sealed class PlayerDiscTests
{
    [Fact]
    public void PlayerDisc_GivenTheDefaultDisc_ShouldBeTheCentreCell()
    {
        // Assert: 5255 loads AX = 0x90, BX = 0x50.
        ScreenFlash.PlayerDisc.ShouldBe(new ScreenFlash(FlashShape.Disc, 0x90, 0x50));
    }
}
