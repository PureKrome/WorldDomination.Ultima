using WorldDomination.Ultima.One.Domain.Options;

namespace WorldDomination.Ultima.Launcher.Domain.Options;

/// <summary>
/// The options of Ultima II the launcher shows (#285): the fix switches and the optional extras of the port's own settings screen (F1), all off by default, which is the faithful
/// original. Each id is the property name in the port's <c>settings.json</c> (<c>GameSettings</c> in Ultima II), so a value saved here is the value the game reads at its next
/// start. Then come the port's window and display choices (#292: window size, full screen, scaling and pixel shape, the faithful look by default). The port has no volume setting, so none is offered; a test keeps this list in step with the port's settings.
/// </summary>
public static class UltimaTwoOptions
{
    /// <summary>The descriptor for <see cref="OptionsMenu.ForDescriptor"/>.</summary>
    public static OptionsDescriptor Descriptor { get; } = new()
    {
        SchemaVersion = OptionsDescriptor.CurrentSchemaVersion,
        Game = GameCatalog.UltimaTwoId,
        Options =
        [
            Switch("fixRaceShift", "Fix race shift (a wrong type key shifts the race)"),
            Switch("fixNameFirstByte", "Fix name first letter (backspace keeps the first letter)"),
            Switch("fixShopCounterWrap", "Fix shop counter wrap (a full counter wraps 99 to 00)"),
            Switch("fixClericSisterTitle", "Fix cleric sister title (a female cleric is called brother)"),
            Switch("fixPubBuyGossipRoll", "Fix pub gossip roll (a pub drink gives a random gossip)"),
            Switch("fixDungeonDamageSum", "Fix dungeon damage (monster hits can spoil hit points)"),
            Switch("fixDungeonSpawnOnPlayer", "Fix dungeon spawn (monsters appear on the player)"),
            Switch("fixDungeonFrozenTimers", "Fix dungeon timers (block timers pause in dungeons)"),
            Switch("fixDungeonLadderSpell", "Fix ladder spells (they test the cell behind you)"),
            Switch("fixDungeonOfferLevel", "Fix dungeon offer (monsters on other levels take gold)"),
            Switch("fixAttackSlotZero", "Fix attack slot 0 (one balron in Minax's map cannot be hit)"),
            Switch("scrollHelmMap", "Extra: scroll the helm map (up and down scroll the V)iew map)"),
            Switch("showTimePeriod", "Extra: show the time period (row 24 shows the era)"),
            Switch("showMaps", "Extra: show maps (F2 world map, F3 tower and dungeon map)"),
            Switch("conversationLog", "Extra: conversation log (F4 lists what people said)"),
            Switch("showSpeed", "Extra: show the speed (row 24 shows it in the rocket flight)"),
            Switch("steadySound", "Extra: steady sound (sounds keep the fastest-speed timing; untick for the original)", defaultOn: true),
            Choice("windowSize", "Window size", "3x", ("2x", "640 x 480"), ("3x", "960 x 720"), ("4x", "1280 x 960")),
            Switch("fullscreen", "Full screen"),
            Choice("scaling", "Scaling", "fit", ("fit", "Fit window"), ("integer", "Whole-number steps")),
            Choice("aspect", "Pixel shape", "4:3", ("4:3", "4:3 (as on DOS)"), ("square", "Square pixels"))
        ]
    };

    private static OptionDescriptor Choice(string id, string label, string defaultValue, params (string Value, string Label)[] choices) => new()
    {
        Id = id,
        Label = label,
        Kind = OptionKind.Choice,
        Scope = OptionScope.LiveWithReload,
        Default = new OptionValue.Text(defaultValue),
        Choices = [.. choices.Select(choice => new OptionChoice { Value = choice.Value, Label = choice.Label })]
    };

    private static OptionDescriptor Switch(string id, string label, bool defaultOn = false) => new()
    {
        Id = id,
        Label = label,
        Kind = OptionKind.Bool,
        Scope = OptionScope.LiveWithReload,
        Default = new OptionValue.Bool(defaultOn)
    };
}
