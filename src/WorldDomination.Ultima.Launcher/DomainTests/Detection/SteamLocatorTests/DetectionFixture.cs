namespace WorldDomination.Ultima.Launcher.DomainTests.Detection.SteamLocatorTests;

internal static class DetectionFixture
{
    internal const string Vdf = """
        "libraryfolders"
        {
        	"0"
        	{
        		"path"		"C:\\Program Files (x86)\\Steam"
        		"label"		""
        		"apps"
        		{
        			"3067480"		"7627076"
        		}
        	}
        	"1"
        	{
        		"path"		"D:\\SteamLibrary"
        	}
        	"2"
        	{
        		"path"		""
        	}
        }
        """;

    internal static string Acf(string installDirectory) => $$"""
        "AppState"
        {
        	"appid"		"3067480"
        	"name"		"Ultima I: The First Age of Darkness"
        	"installdir"		"{{installDirectory}}"
        }
        """;
}
