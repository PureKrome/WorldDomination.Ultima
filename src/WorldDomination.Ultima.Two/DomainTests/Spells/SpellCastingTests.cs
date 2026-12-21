using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Spells;
using WorldDomination.Ultima.Two.DomainTests.Overworld;

namespace WorldDomination.Ultima.Two.DomainTests.Spells;

public sealed class SpellCastingTests
{
    private const int WandCount = 0xa1;
    private const int StaffCount = 0xa2;
    private const int SpellCharges = 0x80;

    private static OverworldState Start()
    {
        var fixture = new WorldFixture();
        fixture.AddMapSet(2, 0);
        return fixture.Start();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    [InlineData(9)]
    public void ReadySpell_AnyDigit_IsStoredAsTheReadiedSpell(int digit)
    {
        var state = Start();

        SpellCasting.ReadySpell(state, digit);

        SpellCasting.ReadiedSpell(state).ShouldBe((byte)digit);
    }

    [Fact]
    public void ReadySpell_TenOrMore_Throws()
    {
        var state = Start();

        Should.Throw<ArgumentOutOfRangeException>(() => SpellCasting.ReadySpell(state, 10));
    }

    [Fact]
    public void Cast_WithoutWandOrStaff_RefusesAndKeepsTheCharge()
    {
        var state = Start();
        SpellCasting.ReadySpell(state, 1);
        state.PlayerBytes[SpellCharges + 1] = 0x03;

        var outcome = SpellCasting.Cast(state);

        outcome.ShouldBe(SpellCastOutcome.NeedWandOrStaff);
        state.PlayerBytes[SpellCharges + 1].ShouldBe((byte)0x03);
    }

    [Fact]
    public void Cast_WandAndStaffAddingTo256_CountsAsNone()
    {
        var state = Start();
        state.PlayerBytes[WandCount] = 0x80;
        state.PlayerBytes[StaffCount] = 0x80;
        SpellCasting.ReadySpell(state, 1);

        SpellCasting.Cast(state).ShouldBe(SpellCastOutcome.NeedWandOrStaff);
    }

    [Fact]
    public void Cast_NoSpellReadied_EndsTheCommand()
    {
        var state = Start();
        state.PlayerBytes[WandCount] = 0x01;

        SpellCasting.Cast(state).ShouldBe(SpellCastOutcome.NothingReady);
    }

    [Fact]
    public void Cast_SpellWithoutCharges_IsRefused()
    {
        var state = Start();
        state.PlayerBytes[StaffCount] = 0x01;
        SpellCasting.ReadySpell(state, 4);

        SpellCasting.Cast(state).ShouldBe(SpellCastOutcome.NoCharge);
    }

    [Theory]
    [InlineData(0x10, 0x09)]
    [InlineData(0x01, 0x00)]
    [InlineData(0x45, 0x44)]
    public void Cast_OutsideTheDungeon_UsesOneBcdChargeAndFails(byte before, byte after)
    {
        var state = Start();
        state.PlayerBytes[WandCount] = 0x01;
        SpellCasting.ReadySpell(state, 7);
        state.PlayerBytes[SpellCharges + 7] = before;

        var outcome = SpellCasting.Cast(state);

        outcome.ShouldBe(SpellCastOutcome.Failed);
        state.PlayerBytes[SpellCharges + 7].ShouldBe(after);
    }

    [Fact]
    public void Cast_InATower_Throws()
    {
        var state = Start();
        state.MapNumber = 4;

        Should.Throw<ArgumentOutOfRangeException>(() => SpellCasting.Cast(state));
    }
}
