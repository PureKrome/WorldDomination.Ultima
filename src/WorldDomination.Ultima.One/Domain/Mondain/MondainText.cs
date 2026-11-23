namespace WorldDomination.Ultima.One.Domain.Mondain;

/// <summary>
/// The strings MONDAIN prints, ported from the data segment of MONDAIN.EXE (DS offsets in the comments).
/// The executable is never read at runtime.
/// </summary>
internal static partial class MondainText
{
    /// <summary>The length of the "Ready " prefix that 4181 prints before the item kind.</summary>
    internal const int ReadyPrefixLength = 6;

    // DS:0x024c
    internal const string Pass = "Pass";
    // DS:0x0251
    internal const string Huh = "Huh?";
    // DS:0x0256
    internal const string Noise = "Noise ";
    // DS:0x025d
    internal const string On = "on";
    // DS:0x0260
    internal const string Off = "off";
    // DS:0x0264
    internal const string Blocked = "Blocked!";
    // DS:0x026d
    internal const string Burned = "Burned! ";
    // DS:0x0276
    internal const string Damage = " damage!";
    // DS:0x027f
    internal const string Missed = "Missed!";
    // DS:0x0287
    internal const string HitMondain = "Hit Mondain! ";
    // DS:0x0295
    internal const string Nothing = "nothing";
    // DS:0x029d
    internal const string AttackWith = "Attack with ";
    // DS:0x02aa
    internal const string WeaponQuestion = "?";
    // DS:0x02ac
    internal const string Colon = ": ";
    // DS:0x02af
    internal const string Empty = "";
    // DS:0x02c2
    internal const string Done = "Done.";
    // DS:0x02c8
    internal const string Interficio = "\"INTERFICIO-NUNC!\"";
    // DS:0x02db
    internal const string SpellDoth = "The spell doth seem";
    // DS:0x02ef
    internal const string SpellStronger = "to make him stronger!";
    // DS:0x0305
    internal const string Failed = "Failed!";
    // DS:0x030d
    internal const string Cast = "Cast ";
    // DS:0x0313
    internal const string UsedUp = "You've used up that spell!";
    // DS:0x032e
    internal const string GetGem = "Get (Gem)";
    // DS:0x0338
    internal const string NothingHere = "..'tis nothing here!";
    // DS:0x034d
    internal const string Ellipsis = "... ";
    // DS:0x0352
    internal const string GemDestroyed = "The Gem is DESTROYED!";
    // DS:0x0368
    internal const string InformAndSearch = "Inform and Search";
    // DS:0x037a
    internal const string AuraDoth = "Mondain's magical aura doth";
    // DS:0x0396
    internal const string AuraDiminished = "seem substantially diminished";
    // DS:0x03b4
    internal const string AuraAbsence = "in the absence of the gem.";
    // DS:0x03cf
    internal const string LooksLike = "...it looks";
    // DS:0x03db
    internal const string CreatingEvil = "as if he is creating the evil";
    // DS:0x03f9
    internal const string GemWord = "gem!";
    // DS:0x04fa
    internal const string ThouArtDead = "THOU ART DEAD!";
    // DS:0x0509
    internal const string DefeatedBy = "   Thou hast been defeated by";
    // DS:0x0527
    internal const string MondainWizard = "      Mondain the Wizard!";
    // DS:0x0541
    internal const string UniverseDoomed = "    THE UNIVERSE IS DOOMED!";
    // DS:0x0576
    internal const string Attacked = "Attacked by Mondain!";
    // DS:0x0570
    internal const string HitPlayer = "Hit! ";
    // DS:0x058b
    internal const string Casts = "Mondain casts ";
    // DS:0x059a
    internal const string MagicMissile = "magic missile!";
    // DS:0x05a9
    internal const string MindBlaster = "mind blaster!";
    // DS:0x05b7
    internal const string StatsReduced = "Hit!  Stats are reduced!";
    // DS:0x05d0
    internal const string PsionicShock = "psionic shock!";
    // DS:0x05df
    internal const string Chanting = "You hear a strange chanting!";
    // DS:0x05fc
    internal const string MondainDead = "Mondain is dead!";
    // DS:0x060d
    internal const string OrIsHe = "...or is he?";
    // DS:0x0c97
    internal const string ReadyPrompt = "Ready Weapon,Armour,Spell:";
    // DS:0x0c7d
    internal const string ReadyWeapon = "weapon: ";
    // DS:0x0c86
    internal const string ReadyArmour = "armour: ";
    // DS:0x0c8f
    internal const string ReadySpell = "spell: ";
    // DS:0x0cb2
    internal const string ReadyNothing = "nothing";
    // DS:0x0447
    internal const string StealWatching = "Steal...he's watching,";
    // DS:0x0475
    internal const string TransactWont = "Transact...Mondain will";
    // DS:0x0c72
    internal const string ReadyTitle = " Ready ";
    // DS:0x0c7a
    internal const string ReadyItemSeparator = ") ";
    // DS:0x0cba
    internal const string LabelHits = "Hits:";
    // DS:0x0cc0
    internal const string LabelFood = "Food:";
    // DS:0x0cc6
    internal const string LabelExperience = "Exp.:";
    // DS:0x0ccc
    internal const string LabelCoin = "Coin:";
    // DS:0x08c3
    internal const string Victorious = "THOU ART VICTORIOUS!";
    // DS:0x08e0
    internal const string RestartPrompt = "Press CONTROL-ALT-DEL to Restart";
    // DS:0x0a82
    internal const string ContinuePrompt = "Press Space to continue: ";

    /// <summary>Refusal strings (117e), keyed by command letter.</summary>
    internal static string Refusal(MondainRefusal refusal) => refusal switch
    {
        MondainRefusal.Board => "Board?", // DS:0x03fe
        MondainRefusal.Drop => "Drop?", // DS:0x0405
        MondainRefusal.Enter => "Enter?", // DS:0x040b
        MondainRefusal.Fire => "Fire?", // DS:0x0412
        MondainRefusal.Hyperjump => "Hyperjump?", // DS:0x0418
        MondainRefusal.Klimb => "Klimb?", // DS:0x0423
        MondainRefusal.Open => "Open?", // DS:0x042a
        MondainRefusal.Quit => "Quit...is not allowed!", // DS:0x0430
        MondainRefusal.Steal => "That would be foolish!", // DS:0x045e
        MondainRefusal.Transact => "not negotiate!", // DS:0x048d
        MondainRefusal.Unlock => "Unlock?", // DS:0x049c
        MondainRefusal.View => "View?", // DS:0x04a4
        MondainRefusal.Xit => "Xit?", // DS:0x04aa
        _ => throw new ArgumentOutOfRangeException(nameof(refusal))
    };
}
