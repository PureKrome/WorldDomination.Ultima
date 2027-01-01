using static WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests.MondainAnimationFixture;
using static WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests.MondainMessageFixture;

namespace WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests;

/// <summary>
/// <para>The per-poll frames drawn by 1477: hazard, gem glow and boss body.</para>
/// <para>The lines MONDAIN prints through 3b46 and 30f2, ported from the DOS data segment.</para>
/// </summary>
public sealed class ReadyWeaponTests
{
    [Fact]
    public void ReadyWeapon_GivenAnItemIsReadied_ShouldRestartTheGlowCycle()
    {
        // Arrange. 13a3 sets DS:0190 and DS:0192 back to 1 after the redraw that follows 41cf.
        byte[] player = MondainFixture.Player(100, 800);
        MondainFixture.Word(player, 0x60, 1);
        var encounter = MondainFixture.Start(
            MondainFixture.Fixture(new(12, 4), new(2, 2), 800),
            player);
        encounter.Move(OutDirection.East);
        for (int poll = 0; poll < 3; poll++)
        {
            encounter.PollWithoutKey();
        }

        int midCycle = encounter.DisplayTileAt(Gem);

        // Act.
        encounter.ReadyWeapon(0);

        // Assert.
        midCycle.ShouldBe(8);
        encounter.DisplayTileAt(Gem).ShouldBe(6);
    }

    [Fact]
    public void ReadyWeapon_GivenAnOwnedWeapon_ShouldPrintTheClassAndTheItemName()
    {
        // Arrange. Weapon 1 is owned.
        byte[] player = MondainFixture.Player(100, 800);
        MondainFixture.Word(player, 0x60 + 2, 1);
        var encounter = Begin(new(4, 4), new(7, 7), 800, player);

        // Act.
        encounter.ReadyWeapon(1);

        // Assert.
        encounter.Messages[0].ShouldBe("Ready weapon: Dagger");
    }
}
