using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Out.Dungeons;
using WorldDomination.Ultima.One.DomainTests.SyntheticParity;

namespace WorldDomination.Ultima.One.DomainTests;

/// <summary>
/// 0953 prints "Hit! " (DS:01ac) before every dungeon kill except the Kill spell (damage 10000, checked at 0a35), which prints
/// "&lt;name&gt; destroyed!" (DS:01b2) with no prefix.
/// </summary>
public sealed class DungeonKillSpellLineTests
{
    private const int ReadiedSpell = 0x2c, SpellsOwned = 0x80, MagicMissile = 3, KillSpell = 10;

    [Fact]
    public void Cast_KillSpellKillsAMonster_PrintsDestroyedWithNoHitPrefix()
    {
        // Arrange.
        var session = Arrange(KillSpell);

        // Act.
        var result = session.NavigateDungeon(DungeonCommand.Cast);

        // Assert.
        result.ShouldBe(DungeonCommandResult.Killed);
        session.TurnMessages.ShouldContain("Ranger destroyed!");
        session.TurnMessages.ShouldNotContain(line => line.StartsWith("Hit! ", StringComparison.Ordinal));
    }

    [Fact]
    public void Cast_NonKillSpellKillsAMonster_PrintsHitAndKilled()
    {
        // Arrange. One hit point left, so any Magic Missile damage kills.
        var session = Arrange(MagicMissile);

        // Act.
        var result = session.NavigateDungeon(DungeonCommand.Cast);

        // Assert.
        result.ShouldBe(DungeonCommandResult.Killed);
        session.TurnMessages.ShouldContain("Hit! Ranger killed!");
    }

    private static OutSession Arrange(int spell)
    {
        byte[] record = DungeonDataFixture.Player();
        BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(ReadiedSpell), (ushort)spell);
        BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(SpellsOwned + (2 * spell)), 5);
        var session = OutSession.Start(
            new OutHandoff(VideoAdapter.Ega, 2),
            (file, _) => file == "PLAYER2.U1" ? record : DungeonDataFixture.ReadAsset(file),
            DungeonDataFixture.Clock);
        session.EnterDungeon();
        DungeonDataFixture.MonsterAhead(session, 0, 1);
        return session;
    }
}
