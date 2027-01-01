namespace WorldDomination.Ultima.Two.PresentationTests.Saves.SidecarPlayerFileTests;

public sealed class ReadTests : SidecarPlayerFileTestsBase
{
    [Fact]
    public void Read_GivenAnyRecord_ShouldPassThroughToPlayer() => Open().Read().ShouldNotBeNull().HasCharacter.ShouldBeFalse();
}
