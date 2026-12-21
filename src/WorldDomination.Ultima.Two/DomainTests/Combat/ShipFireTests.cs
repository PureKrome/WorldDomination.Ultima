using WorldDomination.Ultima.Two.Domain.Combat;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.DomainTests.Overworld;
using WorldDomination.Ultima.Two.DomainTests.Talk;

namespace WorldDomination.Ultima.Two.DomainTests.Combat;

public sealed class ShipFireTests
{
    private static OverworldState StartWorld()
    {
        var fixture = new WorldFixture();
        fixture.AddMapSet(2, 0);
        return fixture.Start();
    }

    private static void Place(OverworldState state, int slot, byte x, byte y, byte tile, byte health)
    {
        state.Monsters[0, slot] = x;
        state.Monsters[1, slot] = y;
        state.Monsters[2, slot] = health;
        state.Monsters[3, slot] = tile;
        state.Monsters[4, slot] = state.Map.TileAt(x, y);
        state.Map.SetTile(x, y, tile);
    }

    [Fact]
    public void CanFire_OnlyWhenTheAvatarIsAShip()
    {
        var state = StartWorld();
        ShipFire.CanFire(state).ShouldBeFalse();

        state.AvatarTile = 0x24;

        ShipFire.CanFire(state).ShouldBeTrue();
    }

    [Fact]
    public void Fire_NobodyOnTheNextCell_Misses()
    {
        var state = StartWorld();
        state.AvatarTile = 0x24;
        Place(state, 3, (byte)(state.X + 2), state.Y, 0x30, 0x40);

        var step = ShipFire.Fire(state, Direction.East, new FixedRandom(0));

        step.Events.ShouldBe([new CombatEvent(CombatEventKind.PlayerMissed)]);
        state.Monsters[2, 3].ShouldBe((byte)0x40);
    }

    [Fact]
    public void Fire_OnAMonster_HitsForTheRandomByteWithBit5Set()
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
    public void Fire_OnAWeakMonster_KillsItAndPaysTheReward()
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
    public void Fire_InATower_Throws()
    {
        var state = StartWorld();
        state.MapNumber = 4;

        Should.Throw<ArgumentOutOfRangeException>(() => ShipFire.Fire(state, Direction.East, new FixedRandom(0)));
    }
}
