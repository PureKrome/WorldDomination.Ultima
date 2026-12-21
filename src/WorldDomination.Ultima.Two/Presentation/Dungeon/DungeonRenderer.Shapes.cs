namespace WorldDomination.Ultima.Two.Presentation.Dungeon;

// Routines 6291 to 66cb. The statements were generated one for one from the listing: each "MOV AL,CS:[DI + t]" then "MOV [479..47c],AL" becomes an assignment to a line end
// point and each "CALL 67b3" a Line call. d is DI, the depth. Names describe the geometry of the lines; the address is on each routine. The generator skipped the two nested
// "CALL 6684" at 6600 (end of 6594) and 6678 (end of 660c); they were added by hand after review (bytes e8 81 00 and e8 09 00, checked in the EXE).
public sealed partial class DungeonRenderer
{
    private const int Table6231 = 0x6231;
    private const int Table6239 = 0x6239;
    private const int Table6241 = 0x6241;
    private const int Table6249 = 0x6249;
    private const int Table6251 = 0x6251;
    private const int Table6259 = 0x6259;
    private const int Table6261 = 0x6261;
    private const int Table6269 = 0x6269;
    private const int Table6271 = 0x6271;
    private const int Table6279 = 0x6279;
    private const int Table6281 = 0x6281;
    private const int Table6289 = 0x6289;

    // 1000:6291
    private void OpenLeft(int d)
    {
        _x0 = Pattern(DungeonPatterns.Left, d);
        _x1 = Pattern(DungeonPatterns.Left, d);
        _y0 = Pattern(DungeonPatterns.Top, d);
        _y1 = Pattern(DungeonPatterns.Bottom, d);
        Line();
        _y0 = Pattern(DungeonPatterns.Top + 1, d);
        _y1 = Pattern(DungeonPatterns.Top + 1, d);
        _x1 = Pattern(DungeonPatterns.Left + 1, d);
        Line();
        _y1 = Pattern(DungeonPatterns.Bottom + 1, d);
        Line();
        _x1 = Pattern(DungeonPatterns.Left, d);
        Line();
    }

    // 1000:6304
    private void OpenRight(int d)
    {
        _x0 = Pattern(DungeonPatterns.Right, d);
        _x1 = Pattern(DungeonPatterns.Right, d);
        _y0 = Pattern(DungeonPatterns.Top, d);
        _y1 = Pattern(DungeonPatterns.Bottom, d);
        Line();
        _y0 = Pattern(DungeonPatterns.Top + 1, d);
        _y1 = Pattern(DungeonPatterns.Top + 1, d);
        _x1 = Pattern(DungeonPatterns.Right + 1, d);
        Line();
        _y1 = Pattern(DungeonPatterns.Bottom + 1, d);
        Line();
        _x1 = Pattern(DungeonPatterns.Right, d);
        Line();
    }

    // 1000:6377
    private void LeftWall(int d)
    {
        _x0 = Pattern(DungeonPatterns.Left, d);
        _x1 = Pattern(DungeonPatterns.Left + 1, d);
        _y0 = Pattern(DungeonPatterns.Top, d);
        _y1 = Pattern(DungeonPatterns.Top + 1, d);
        Line();
        _x1 = Pattern(DungeonPatterns.Left, d);
        _y1 = Pattern(DungeonPatterns.Bottom, d);
        _y0 = Pattern(DungeonPatterns.Bottom + 1, d);
        Line();
    }

    // 1000:63ce
    private void RightWall(int d)
    {
        _x0 = Pattern(DungeonPatterns.Right, d);
        _x1 = Pattern(DungeonPatterns.Right + 1, d);
        _y0 = Pattern(DungeonPatterns.Top, d);
        _y1 = Pattern(DungeonPatterns.Top + 1, d);
        Line();
        _x1 = Pattern(DungeonPatterns.Right, d);
        _y1 = Pattern(DungeonPatterns.Bottom, d);
        _y0 = Pattern(DungeonPatterns.Bottom + 1, d);
        Line();
    }

    // 1000:6425
    private void NearPlane(int d)
    {
        _x0 = Pattern(DungeonPatterns.Left, d);
        _y0 = Pattern(DungeonPatterns.Top, d);
        _y1 = Pattern(DungeonPatterns.Top, d);
        _x1 = Pattern(DungeonPatterns.Right, d);
        Line();
        _y1 = Pattern(DungeonPatterns.Bottom, d);
        Line();
        _x1 = Pattern(DungeonPatterns.Left, d);
        Line();
        _y1 = Pattern(DungeonPatterns.Top, d);
        Line();
    }

    // 1000:648d
    private void DoorFront(int d)
    {
        _x0 = Pattern(DungeonPatterns.Left + 1, d);
        _x1 = Pattern(DungeonPatterns.Left + 1, d);
        _y0 = Pattern(DungeonPatterns.Bottom, d);
        _y1 = Pattern(DungeonPatterns.Top + 1, d);
        Line();
        _x1 = Pattern(DungeonPatterns.Right + 1, d);
        Line();
        _y1 = Pattern(DungeonPatterns.Bottom, d);
        Line();
    }

    // 1000:64e2
    private void LeftDoor(int d)
    {
        _x0 = Pattern(Table6231, d);
        _x1 = Pattern(Table6231, d);
        _y0 = Pattern(Table6251, d);
        _y1 = Pattern(DungeonPatterns.Top + 1, d);
        Line();
        _x1 = Pattern(Table6239, d);
        _y1 = Pattern(Table6261, d);
        Line();
        _y1 = Pattern(Table6259, d);
        Line();
    }

    // 1000:653f
    private void RightDoor(int d)
    {
        _x0 = Pattern(Table6241, d);
        _x1 = Pattern(Table6241, d);
        _y0 = Pattern(Table6251, d);
        _y1 = Pattern(DungeonPatterns.Top + 1, d);
        Line();
        _x1 = Pattern(Table6249, d);
        _y1 = Pattern(Table6261, d);
        Line();
        _y1 = Pattern(Table6259, d);
        Line();
    }

    // 1000:6594
    private void FloorLadder(int d)
    {
        _x0 = Pattern(Table6231 + 1, d);
        _x1 = Pattern(Table6239 + 1, d);
        _y0 = Pattern(Table6279, d);
        _y1 = Pattern(Table6281, d);
        Line();
        _x1 = Pattern(Table6249 + 1, d);
        Line();
        _x1 = Pattern(Table6241 + 1, d);
        _y1 = Pattern(Table6279, d);
        Line();
        _x1 = Pattern(Table6231 + 1, d);
        Line();
        LadderRungs(d);
    }

    // 1000:660c
    private void CeilingLadder(int d)
    {
        _x0 = Pattern(Table6231 + 1, d);
        _x1 = Pattern(Table6239 + 1, d);
        _y0 = Pattern(Table6269, d);
        _y1 = Pattern(Table6271, d);
        Line();
        _x1 = Pattern(Table6249 + 1, d);
        Line();
        _x1 = Pattern(Table6241 + 1, d);
        _y1 = Pattern(Table6269, d);
        Line();
        _x1 = Pattern(Table6231 + 1, d);
        Line();
        LadderRungs(d);
    }

    // 1000:6684
    private void LadderRungs(int d)
    {
        _x0 = 0x7f;
        _x1 = 0x7f;
        _y0 = Pattern(Table6269, d);
        _y1 = Pattern(Table6279, d);
        Line();
        _x0 = 0x80;
        _x1 = 0x80;
        _y0 = Pattern(Table6269, d);
        _y1 = Pattern(Table6279, d);
        Line();
    }

    // 1000:66cb
    private void Marker(int d)
    {
        _x0 = Pattern(DungeonPatterns.Left + 2, d);
        _y0 = Pattern(Table6289, d);
        _y1 = Pattern(Table6289, d);
        _x1 = Pattern(DungeonPatterns.Right + 3, d);
        Line();
        _y1 = Pattern(Table6251, d);
        Line();
        _x1 = Pattern(DungeonPatterns.Left + 2, d);
        Line();
        _y1 = Pattern(Table6289, d);
        Line();
        _x1 = Pattern(DungeonPatterns.Left + 3, d);
        _y1 = Pattern(Table6259, d);
        Line();
        _x1 = Pattern(DungeonPatterns.Right + 2, d);
        Line();
        _y1 = Pattern(Table6289, d);
        Line();
        _x1 = Pattern(DungeonPatterns.Right + 3, d);
        _y1 = Pattern(Table6251, d);
        Line();
        _x0 = Pattern(DungeonPatterns.Right + 3, d);
        _y0 = Pattern(Table6289, d);
        _x1 = Pattern(DungeonPatterns.Right + 2, d);
        _y1 = Pattern(Table6259, d);
        Line();
    }

}
