namespace WorldDomination.Ultima.One.Domain.Mondain;

/// <summary>Data-segment offsets of the executable strings MONDAIN prints. The text itself is read at runtime.</summary>
internal static class MondainText
{
    internal const int Pass = 0x24c, Huh = 0x251, Noise = 0x256, On = 0x25d, Off = 0x260;
    internal const int Blocked = 0x264, Burned = 0x26d, Damage = 0x276, Missed = 0x27f, HitMondain = 0x287;
    internal const int Nothing = 0x295, AttackWith = 0x29d, WeaponQuestion = 0x2aa, Colon = 0x2ac, Empty = 0x2af;
    internal const int Done = 0x2c2, Interficio = 0x2c8, SpellDoth = 0x2db, SpellStronger = 0x2ef;
    internal const int Failed = 0x305, Cast = 0x30d, UsedUp = 0x313;
    internal const int GetGem = 0x32e, NothingHere = 0x338, Ellipsis = 0x34d, GemDestroyed = 0x352;
    internal const int InformAndSearch = 0x368, AuraDoth = 0x37a, AuraDiminished = 0x396, AuraAbsence = 0x3b4;
    internal const int LooksLike = 0x3cf, CreatingEvil = 0x3db, GemWord = 0x3f9;
    internal const int ThouArtDead = 0x4fa, DefeatedBy = 0x509, MondainWizard = 0x527, UniverseDoomed = 0x541;
    internal const int Attacked = 0x576, HitPlayer = 0x570, Casts = 0x58b, MagicMissile = 0x59a, MindBlaster = 0x5a9;
    internal const int StatsReduced = 0x5b7, PsionicShock = 0x5d0, Chanting = 0x5df;
    internal const int MondainDead = 0x5fc, OrIsHe = 0x60d;
    internal const int ReadyPrompt = 0xc97, ReadyWeapon = 0xc7d, ReadyArmour = 0xc86, ReadySpell = 0xc8f;
    internal const int Ztats = 0x1f5d;
    internal const int ReadyNothing = 0xcb2, ReadyPrefixLength = 6, StealWatching = 0x447, TransactWont = 0x475;
    internal const int ReadyTitle = 0xc72, ReadyItemSeparator = 0xc7a;
    internal const int LabelHits = 0xcba, LabelFood = 0xcc0, LabelExperience = 0xcc6, LabelCoin = 0xccc;

    /// <summary>Refusal strings (117e), keyed by command letter.</summary>
    internal static int Refusal(MondainRefusal refusal) => refusal switch
    {
        MondainRefusal.Board => 0x3fe,
        MondainRefusal.Drop => 0x405,
        MondainRefusal.Enter => 0x40b,
        MondainRefusal.Fire => 0x412,
        MondainRefusal.Hyperjump => 0x418,
        MondainRefusal.Klimb => 0x423,
        MondainRefusal.Open => 0x42a,
        MondainRefusal.Quit => 0x430,
        MondainRefusal.Steal => 0x45e,
        MondainRefusal.Transact => 0x48d,
        MondainRefusal.Unlock => 0x49c,
        MondainRefusal.View => 0x4a4,
        MondainRefusal.Xit => 0x4aa,
        _ => throw new ArgumentOutOfRangeException(nameof(refusal))
    };
}
