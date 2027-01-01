namespace WorldDomination.Ultima.Two.DomainTests.Creation.CharacterGenerationTests;

public abstract class CharacterGenerationTestsBase
{
    internal const int NameOffset = 0x00;

    internal const int SexOffset = 0x10;

    internal const int ClassOffset = 0x11;

    internal const int RaceOffset = 0x12;

    internal const int EraOffset = 0x13;

    internal const int StatOffset = 0x15;

    protected readonly TextScreen _screen = new();

    protected readonly GameSpeed _speed = new();

    protected CharacterGeneration NewForm(PlayerRecord? blank = null) => new(blank ?? PlayerRecord.Empty, _speed, _screen);

    internal static void Type(CharacterGeneration form, string keys)
    {
        foreach (char c in keys)
        {
            form.Step((byte)c);
        }
    }

    protected CharacterGeneration ToSex()
    {
        var form = NewForm();
        Type(form, "202010101515");
        return form;
    }

    protected CharacterGeneration ToName()
    {
        var form = ToSex();
        Type(form, "M11");
        return form;
    }

    protected CharacterGeneration ToConfirm()
    {
        var form = ToName();
        Type(form, "HERO");
        form.Step(CharacterGeneration.Enter);
        return form;
    }
}
