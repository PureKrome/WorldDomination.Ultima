namespace WorldDomination.Ultima.One.DomainTests.Mondain.MondainCapsTests;

internal static class MondainFurnitureFixture
{
    internal static string Picture(MondainCapRole[] cell) => string.Concat(
        Enumerable.Range(0, 8).Select(row => string.Concat(
            Enumerable.Range(0, 8).Select(column => cell[row * 8 + column] switch
            {
                MondainCapRole.Bright => 'B',
                MondainCapRole.Frame => 'F',
                _ => '.'
            })) + "\n"));
}
