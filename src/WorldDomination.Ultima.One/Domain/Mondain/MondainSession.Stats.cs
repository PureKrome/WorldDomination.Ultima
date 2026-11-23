namespace WorldDomination.Ultima.One.Domain.Mondain;

public sealed partial class MondainSession
{
    /// <summary>The Z)tats screens of the last command, or null if it was not Z. The host shows them before play resumes.</summary>
    public MondainStats? Stats { get; private set; }

    /// <summary>
    /// Z)tats (21d4 → 478e): prints "Ztats", shows the inventory screens, then the turn goes on and the arena is
    /// redrawn (DS:204e).
    /// </summary>
    public MondainAction Ztats() => Dispatch(() =>
    {
        Line(MondainText.Ztats);
        Stats = MondainStats.Build(_arena, _record);
        RedrawArena();
        return MondainAction.Ztats;
    });
}
