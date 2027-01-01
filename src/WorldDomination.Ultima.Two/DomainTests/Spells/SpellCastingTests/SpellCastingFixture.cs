namespace WorldDomination.Ultima.Two.DomainTests.Spells.SpellCastingTests;

internal static class SpellCastingFixture
{
    internal const int WandCount = 0xa1;

    internal const int StaffCount = 0xa2;

    internal const int SpellCharges = 0x80;

    internal static OverworldState Start()
    {
        var fixture = new WorldFixture();
        fixture.AddMapSet(2, 0);
        return fixture.Start();
    }
}
