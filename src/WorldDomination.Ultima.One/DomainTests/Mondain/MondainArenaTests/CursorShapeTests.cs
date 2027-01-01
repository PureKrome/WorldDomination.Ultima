namespace WorldDomination.Ultima.One.DomainTests.Mondain.MondainArenaTests;

/// <summary>The screen furniture MONDAIN draws: prompt markers, caps, cursor shapes and the flash.</summary>
public sealed class CursorShapeTests
{
    [Fact]
    public void CursorShape_GivenTheRowBytes_ShouldReadTheLeastSignificantBitLeftmost()
    {
        // Arrange and act. 4b3e reads eight bytes at DS:1fee + 8 x phase; phase 1 starts 3c 18 66.
        var shape = MondainArena.CursorShape(1);

        // Assert.
        shape.Take(8).ShouldBe([false, false, true, true, true, true, false, false]);
        shape.Skip(8).Take(8).ShouldBe([false, false, false, true, true, false, false, false]);
        shape.Skip(16).Take(8).ShouldBe([false, true, true, false, false, true, true, false]);
        MondainArena.CursorShape(4).ShouldAllBe(on => !on);
    }
}
