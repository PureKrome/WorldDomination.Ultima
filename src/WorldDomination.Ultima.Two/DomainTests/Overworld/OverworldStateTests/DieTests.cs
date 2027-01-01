namespace WorldDomination.Ultima.Two.DomainTests.Overworld.OverworldStateTests;

public sealed class DieTests
{
    [Fact]
    public void Die_GivenARecord_ShouldClearHitPointsFoodExperienceAndGold()
    {
        // Arrange.
        var fixture = new WorldFixture();
        fixture.AddMapSet(2, 0);
        var state = fixture.Start();
        Array.Fill(state.PlayerBytes, (byte)0x11, PlayerOffsets.HitPoints - 1, 11);

        // Act.
        state.Die();

        // Assert: bytes 0x1b-0x23 are cleared, the bytes either side are not.
        state.PlayerBytes[(PlayerOffsets.HitPoints - 1)].ShouldBe((byte)0x11);
        state.PlayerBytes[PlayerOffsets.HitPoints..(PlayerOffsets.HitPoints + 9)].ShouldAllBe(b => b == 0);
        state.PlayerBytes[PlayerOffsets.HitPoints + 9].ShouldBe((byte)0x11);
    }
}
