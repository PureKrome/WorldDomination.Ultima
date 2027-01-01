using static WorldDomination.Ultima.Two.DomainTests.Combat.ShipFireTests.ShipFireFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Combat.ShipFireTests;

public sealed class CanFireTests
{
    [Fact]
    public void CanFire_GivenEachAvatarTile_ShouldBeTrueOnlyForAShip()
    {
        var state = StartWorld();
        ShipFire.CanFire(state).ShouldBeFalse();

        state.AvatarTile = 0x24;

        ShipFire.CanFire(state).ShouldBeTrue();
    }
}
