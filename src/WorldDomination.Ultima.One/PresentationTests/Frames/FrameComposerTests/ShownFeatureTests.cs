namespace WorldDomination.Ultima.One.PresentationTests.Frames.FrameComposerTests;

/// <summary>The map's reveals option: how secret doors are shown, the monster marks, and the option itself.</summary>
public sealed class ShownFeatureTests
{
    [Theory]
    [InlineData(DungeonMapFeature.SecretDoor, false, DungeonMapFeature.Wall)]
    [InlineData(DungeonMapFeature.SecretDoor, true, DungeonMapFeature.SecretDoor)]
    [InlineData(DungeonMapFeature.FoundSecretDoor, false, DungeonMapFeature.FoundSecretDoor)]
    [InlineData(DungeonMapFeature.FoundSecretDoor, true, DungeonMapFeature.FoundSecretDoor)]
    [InlineData(DungeonMapFeature.Wall, true, DungeonMapFeature.Wall)]
    [InlineData(DungeonMapFeature.Door, false, DungeonMapFeature.Door)]
    public void ShownFeature_GivenEachMapFeatureAndRevealSetting_ShouldHideOnlyUnfoundSecretDoorsUnlessRevealed(DungeonMapFeature feature, bool reveal, DungeonMapFeature shown)
    {
        // Act.
        var result = FrameComposer.ShownFeature(feature, reveal);

        // Assert.
        result.ShouldBe(shown);
    }
}
