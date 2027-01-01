using WorldDomination.Ultima.Two.Domain.Saves;

namespace WorldDomination.Ultima.Two.DomainTests.Saves.PlayerFieldsTests;

/// <summary>The launcher's Ultima II character editor: the field table, BCD reads and writes, the name and the checks (docs/ultima2/formats.md, "Player record").</summary>
public sealed class AllTests
{
    [Fact]
    public void All_GivenEveryField_ShouldBeUniqueInsideTheRecordAndNotOverlap()
    {
        // Arrange.
        var ids = PlayerFields.All.Select(field => field.Id).ToList();
        var bytes = PlayerFields.All.SelectMany(field => Enumerable.Range(field.Offset, field.Bytes)).ToList();

        // Act and assert.
        ids.Distinct(StringComparer.OrdinalIgnoreCase).Count().ShouldBe(ids.Count);
        bytes.Distinct().Count().ShouldBe(bytes.Count);
        bytes.ShouldAllBe(offset => offset >= PlayerRecord.NameLength && offset < PlayerRecord.RecordSize);
        PlayerFields.All.Count(field => field.Group == PlayerFieldGroup.Items).ShouldBe(16);
    }
}
