using static WorldDomination.Ultima.Two.DomainTests.Combat.ShipFireTests.ShipFireFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Combat.ShipFireTests;

public sealed class FireTests
{
    [Fact]
    public void Fire_GivenNobodyOnTheNextCell_ShouldMiss()
    {
        var state = StartWorld();
        state.AvatarTile = 0x24;
        Place(state, 3, (byte)(state.X + 2), state.Y, 0x30, 0x40);

        var step = ShipFire.Fire(state, Direction.East, new FixedRandom(0));

        step.Events.ShouldBe([new CombatEvent(CombatEventKind.PlayerMissed)]);
        state.Monsters[2, 3].ShouldBe((byte)0x40);
    }

    [Fact]
    public void Fire_GivenAMonster_ShouldHitForTheRandomByteWithBit5Set()
    {
        // 0x05 or 0x20 = 0x25 hit points off 0x40, with no hit roll.
        var state = StartWorld();
        state.AvatarTile = 0x24;
        Place(state, 3, (byte)(state.X + 1), state.Y, 0x30, 0x40);

        var step = ShipFire.Fire(state, Direction.East, new FixedRandom(0x05));

        state.Monsters[2, 3].ShouldBe((byte)(0x40 - 0x25));
        step.Events.ShouldBe([new CombatEvent(CombatEventKind.MonsterHit, 3, 0x30)]);
    }

    [Fact]
    public void Fire_GivenAWeakMonster_ShouldKillItAndPayTheReward()
    {
        // Damage 0x25 exceeds 0x10 health; the kill rolls gold (0x17 and rand, or 1) and experience.
        var state = StartWorld();
        state.AvatarTile = 0x24;
        Place(state, 3, state.X, (byte)(state.Y - 1), 0x30, 0x10);

        var step = ShipFire.Fire(state, Direction.North, new FixedRandom(0x05, 0x02, 0x01));

        state.Monsters[3, 3].ShouldBe((byte)0);
        step.Events.ShouldContain(e => e.Kind == CombatEventKind.MonsterKilled);
    }

    [Fact]
    public void Fire_GivenATower_ShouldThrow()
    {
        var state = StartWorld();
        state.MapNumber = 4;

        Should.Throw<ArgumentOutOfRangeException>(() => ShipFire.Fire(state, Direction.East, new FixedRandom(0)));
    }
}
