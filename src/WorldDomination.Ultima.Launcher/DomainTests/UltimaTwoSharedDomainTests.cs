using WorldDomination.Ultima.Two.Domain.Launcher;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Saves;

namespace WorldDomination.Ultima.Launcher.DomainTests;

/// <summary>The Ultima II Domain pieces the launcher shares: settings location, game file lookup, map file names and the player record.</summary>
public sealed class UltimaTwoSharedDomainTests
{
    private static readonly string Root = Path.GetFullPath(Path.GetTempPath());

    [Fact]
    public void ResolveRoot_MacOs_IsUnderLibraryApplicationSupport()
    {
        var environment = new SettingsEnvironment(SettingsPlatform.MacOs, null, Root, null);

        SettingsLocation.ResolveRoot(environment).ShouldBe(Path.Combine(Root, "Library", "Application Support"));
    }

    [Fact]
    public void ResolveRoot_LinuxWithAbsoluteXdgConfigHome_UsesIt()
    {
        var environment = new SettingsEnvironment(SettingsPlatform.Linux, null, Root, Root);

        SettingsLocation.ResolveRoot(environment).ShouldBe(Root);
    }

    [Fact]
    public void ResolveRoot_LinuxWithoutUsableXdgConfigHome_FallsBackToDotConfig()
    {
        var environment = new SettingsEnvironment(SettingsPlatform.Linux, null, Root, "relative");

        SettingsLocation.ResolveRoot(environment).ShouldBe(Path.Combine(Root, ".config"));
    }

    [Fact]
    public void Resolve_WindowsWithoutDocuments_IsNull()
    {
        var environment = new SettingsEnvironment(SettingsPlatform.Windows, null, Root, null);

        SettingsLocation.Resolve(environment).ShouldBeNull();
    }

    [Fact]
    public void Resolve_WindowsWithDocuments_EndsWithTheGameSettingsFile()
    {
        var environment = new SettingsEnvironment(SettingsPlatform.Windows, Root, null, null);

        SettingsLocation.Resolve(environment).ShouldBe(Path.Combine(Root, "Games", "world-domination.ultima", "ultima2", "settings.json"));
    }

    [Fact]
    public void Find_TwoNamesDifferingOnlyByCase_ThrowsAmbiguousWithBothCandidates()
    {
        var resolver = new GameFileResolver(_ => ["/game/player", "/game/PLAYER"]);

        var exception = Should.Throw<AmbiguousGameFileException>(() => resolver.Find("/game", "Player"));

        exception.Candidates.ShouldBe(["PLAYER", "player"]);
        exception.Message.ShouldContain("ambiguous");
    }

    [Fact]
    public void Find_OneCaseInsensitiveMatch_ReturnsItsPath()
    {
        var resolver = new GameFileResolver(_ => ["/game/player"]);

        resolver.Find("/game", "PLAYER").ShouldBe(Path.Combine("/game", "player"));
    }

    [Fact]
    public void Find_NoMatch_IsNull()
    {
        var resolver = new GameFileResolver(_ => ["/game/other"]);

        resolver.Find("/game", "PLAYER").ShouldBeNull();
    }

    [Fact]
    public void ForLoad_EraFamily_UsesTheXLetterAndAddsTheDigitBase()
    {
        var set = MapFileNames.ForLoad(MapFileFamily.Era, 2, 0);

        set.ShouldBe(new MapFileSet("MAPX20", "MONX20", "TLKX20"));
    }

    [Fact]
    public void ForLoad_PlanetFamily_UsesTheGLetter()
    {
        var set = MapFileNames.ForLoad(MapFileFamily.Planet, 1, 3);

        set.ShouldBe(new MapFileSet("MAPG13", "MONG13", "TLKG13"));
    }

    [Fact]
    public void ForSave_AlwaysUsesTheEraLetter()
    {
        var set = MapFileNames.ForSave(4, 1);

        set.ShouldBe(new MapFileSet("MAPX41", "MONX41", "TLKX41"));
    }

    [Fact]
    public void Name_TwelveCharactersWithoutNul_ReadsAllTwelve()
    {
        var file = new byte[PlayerRecord.RecordSize];
        "ABCDEFGHIJKL"u8.CopyTo(file);
        file[12] = (byte)'Z';

        PlayerRecord.TryRead(file, out var record).ShouldBeTrue();

        record!.Name.ShouldBe("ABCDEFGHIJKL");
        record.HasCharacter.ShouldBeTrue();
    }

    [Fact]
    public void Empty_HasNoCharacterAndAnEmptyName()
    {
        PlayerRecord.Empty.HasCharacter.ShouldBeFalse();
        PlayerRecord.Empty.Name.ShouldBeEmpty();
    }

    [Fact]
    public void TryRead_ShorterThanTheRecord_ReturnsFalse()
    {
        PlayerRecord.TryRead(new byte[PlayerRecord.RecordSize - 1], out var record).ShouldBeFalse();

        record.ShouldBeNull();
    }

    [Fact]
    public void WriteInto_ShortFile_IsExtendedToTheRecordAndKeepsALongTail()
    {
        PlayerRecord.TryRead("HERO"u8.ToArray().Concat(new byte[PlayerRecord.RecordSize - 4]).ToArray(), out var record).ShouldBeTrue();
        var existing = new byte[PlayerRecord.FileSize];
        existing[PlayerRecord.RecordSize] = 0x1a;

        record!.WriteInto(new byte[10]).Length.ShouldBe(PlayerRecord.RecordSize);
        var written = record.WriteInto(existing);

        written.Length.ShouldBe(PlayerRecord.FileSize);
        written[PlayerRecord.RecordSize].ShouldBe((byte)0x1a);
        written[0].ShouldBe((byte)'H');
        record.ToBytes().Length.ShouldBe(PlayerRecord.RecordSize);
    }
}
