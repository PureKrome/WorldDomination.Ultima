namespace WorldDomination.Ultima.Two.Domain.Boot;

/// <summary>One scene of the demo (<c>03af-0685</c>): a CGA picture and the two caption lines printed over its bottom rows.</summary>
/// <param name="Picture">The picture file, a 0x4000-byte dump of the two CGA banks, named by the 8-byte inline name after <c>file_io_fcb_inline</c>.</param>
/// <param name="Top">The caption on row 23.</param>
/// <param name="Bottom">The caption on row 24.</param>
public sealed record DemoScene(string Picture, TextLine Top, TextLine Bottom);
