using static WorldDomination.Ultima.Two.DomainTests.Spells.SpellCastingTests.SpellCastingFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Spells.SpellCastingTests;

public sealed class CastTests
{
    [Fact]
    public void Cast_GivenNeitherWandNorStaff_ShouldRefuseAndKeepTheCharge()
    {
        var state = Start();
        SpellCasting.ReadySpell(state, 1);
        state.PlayerBytes[SpellCharges + 1] = 0x03;

        var outcome = SpellCasting.Cast(state);

        outcome.ShouldBe(SpellCastOutcome.NeedWandOrStaff);
        state.PlayerBytes[SpellCharges + 1].ShouldBe((byte)0x03);
    }

    [Fact]
    public void Cast_GivenAWandAndStaffAddingTo256_ShouldCountAsNone()
    {
        var state = Start();
        state.PlayerBytes[WandCount] = 0x80;
        state.PlayerBytes[StaffCount] = 0x80;
        SpellCasting.ReadySpell(state, 1);

        SpellCasting.Cast(state).ShouldBe(SpellCastOutcome.NeedWandOrStaff);
    }

    [Fact]
    public void Cast_GivenNoSpellReadied_ShouldEndTheCommand()
    {
        var state = Start();
        state.PlayerBytes[WandCount] = 0x01;

        SpellCasting.Cast(state).ShouldBe(SpellCastOutcome.NothingReady);
    }

    [Fact]
    public void Cast_GivenASpellWithoutCharges_ShouldRefuseIt()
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
    public void Cast_GivenOutsideTheDungeon_ShouldUseOneBcdChargeAndFail(byte before, byte after)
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
    public void Cast_GivenATower_ShouldThrow()
    {
        var state = Start();
        state.MapNumber = 4;

        Should.Throw<ArgumentOutOfRangeException>(() => SpellCasting.Cast(state));
    }
}
