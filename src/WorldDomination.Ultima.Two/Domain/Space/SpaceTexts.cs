namespace WorldDomination.Ultima.Two.Domain.Space;

/// <summary>The texts of the flight, as printed by <c>print_inline_text</c> (<c>4fdf</c>); <c>\r</c> is the carriage return the original prints as a new line.</summary>
internal static class SpaceTexts
{
    public const string CommandPrompt = "CMD: "; // 6a7d
    public const string Left = "LEFT\r"; // 6ad8
    public const string Right = "RIGHT\r"; // 6af0
    public const string Climb = "CLIMB\r"; // 6b0a
    public const string Dive = "DIVE\r"; // 6b24
    public const string HyperwarpEngaged = "HYPERWARP ENGAGED!\r"; // 6dfd
    public const string ShipOffCourse = "SHIP OFF COURSE!\r"; // 6e93
    public const string NoFuel = "NO FUEL!\r"; // 6ecc
    public const string HyperwarpTo = "HYPERWARP TO:\rXENO="; // 6ef5
    public const string Yako = " YAKO="; // 6f0f
    public const string Zabo = " ZABO="; // 6f1f
    public const string PrepareForHyperwarp = "\rPREPARE FOR HYPERWARP!\r"; // 6f2f
    public const string LandingRequested = "LANDING REQUESTED!\r"; // 7192
    public const string RequestDenied = "REQUEST DENIED!\r"; // 71b3
    public const string Exploded = "\rYOU HAVE EXPLODED!\r\r"; // 6a5b
    public const string HitTheSun = "\r\rYOU HIT THE SUN!\r"; // 7046
    public const string DeepSpace = "YOU ARE IN DEEP SPACE.\r"; // 708e
    public const string Orbiting = "YOU ARE ORBITING "; // 70b6
}
