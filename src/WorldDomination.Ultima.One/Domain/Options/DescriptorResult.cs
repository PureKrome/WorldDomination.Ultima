namespace WorldDomination.Ultima.One.Domain.Options;

/// <summary>The outcome of parsing an options descriptor.</summary>
public abstract record DescriptorResult
{
    private DescriptorResult()
    {
    }

    /// <summary>The descriptor parsed and passed every validation rule.</summary>
    public sealed record Valid(OptionsDescriptor Descriptor) : DescriptorResult;

    /// <summary>The descriptor could not be used; each error is one sentence.</summary>
    public sealed record Invalid(IReadOnlyList<string> Errors) : DescriptorResult;
}
