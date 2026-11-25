using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.One.Domain.Out.Dungeons;

// Coordinates here are DOS screen coordinates. Plot removes the host's eight-pixel border.
internal ref struct DungeonView(Span<byte> pixels, VideoAdapter adapter, List<string>? labels = null)
{
    internal const int MaxDepth = 5;
    private const int Cube = 9, Mimic = 11, InvisibleSeeker = 20;
    private const int Left = 16, Right = 303, Top = 8, Bottom = 151;
    private readonly Span<byte> _pixels = pixels;
    private readonly byte _ink = adapter == VideoAdapter.Cga ? (byte)3 : (byte)15;
    private readonly byte _field = adapter == VideoAdapter.Cga ? (byte)1 : (byte)12;

    internal void Draw(DungeonRun run)
    {
        _pixels[..(OutSession.ViewWidth * OutSession.ViewHeight)].Clear();
        var (x, y) = run.Position;
        var (dx, dy) = DungeonRun.Delta(run.Facing);
        var grid = run.Grid;
        bool doorway = grid[x, y] == DungeonCell.Door;
        if (grid[x, y] is DungeonCell.Wall or DungeonCell.SecretDoor
            || (doorway && DungeonLevel.StopsSight(grid[x + dx, y + dy])))
        {
            FrontWall(0);
            if (doorway)
            {
                DrawItem(grid.ItemAt(x, y), 1);
            }

            return;
        }

        int depth = 1;
        while (depth < MaxDepth && !StopsForwardSight(grid, (x + dx * depth, y + dy * depth)))
        {
            depth++;
        }

        if (doorway)
        {
            FrontDoor(0);
        }

        DrawCorridor(run, depth, doorway);
    }

    internal static bool StopsForwardSight(DungeonLevel grid, (int X, int Y) cell) =>
        DungeonLevel.StopsSight(grid.TerrainAt(cell)) || IsVisibleMonster(grid.MonsterAt(cell));

    internal static bool IsVisibleMonster(int type) =>
        type is not (DungeonLevel.Empty or Cube or Mimic or InvisibleSeeker);

    private void DrawCorridor(DungeonRun run, int depth, bool doorway)
    {
        var (x, y) = run.Position;
        var (dx, dy) = DungeonRun.Delta(run.Facing);
        var grid = run.Grid;
        bool? previousLeft = null, previousRight = null;
        bool farLeft = false, farRight = false;
        for (int n = depth; n >= 1; n--)
        {
            int cx = x + dx * (n - 1), cy = y + dy * (n - 1);
            if (!doorway || n > 1)
            {
                var left = grid[cx + dy, cy - dx];
                var right = grid[cx - dy, cy + dx];
                farLeft = n == depth ? DungeonLevel.StopsSight(left) : farLeft;
                farRight = n == depth ? DungeonLevel.StopsSight(right) : farRight;
                DrawSideAndEdge(left, n, true, ref previousLeft);
                DrawSideAndEdge(right, n, false, ref previousRight);
            }

            DrawCell(grid, cx + dx, cy + dy, n, dy != 0);
        }

        if (!doorway)
        {
            DrawCell(grid, x, y, 0, dy != 0);
        }

        // OUT 4420–44f7: flank a visible monster one segment deeper unless it is on a door.
        var end = (X: x + dx * depth, Y: y + dy * depth);
        if (depth < MaxDepth && grid.TerrainAt(end) != DungeonCell.Door && IsVisibleMonster(grid.MonsterAt(end)))
        {
            var left = grid[end.X + dy, end.Y - dx];
            var right = grid[end.X - dy, end.Y + dx];
            DrawSide(left, depth + 1, true);
            DrawSide(right, depth + 1, false);
            farLeft = !DungeonLevel.StopsSight(left);
            farRight = !DungeonLevel.StopsSight(right);
        }

        if (farLeft)
        {
            Edge(depth, true);
        }

        if (farRight)
        {
            Edge(depth, false);
        }

        if (doorway)
        {
            DrawItem(grid.ItemAt(x, y), 1);
        }
    }

    private void DrawSideAndEdge(
        DungeonCell cell,
        int depth,
        bool left,
        ref bool? previous)
    {
        DrawSide(cell, depth, left);
        bool solid = DungeonLevel.StopsSight(cell);
        if (previous.HasValue && previous.Value != solid)
        {
            Edge(depth, left);
        }

        previous = solid;
    }

    private void DrawCell(
        DungeonLevel grid,
        int x,
        int y,
        int depth,
        bool northSouth)
    {
        int monster = grid.MonsterAt((x, y));
        if (monster != DungeonLevel.Empty)
        {
            DrawActor(
                grid[x, y],
                monster,
                depth);
            DrawItem(grid.ItemAt(x, y), depth + 1);
            return;
        }

        switch (grid[x, y])
        {
            case DungeonCell.Wall:
            case DungeonCell.SecretDoor:
                FrontWall(depth);
                break;
            case DungeonCell.Door:
                FrontDoor(depth);
                break;
            // OUT 365e–36f1 skip ladders at sprite depth 6; item callers do not.
            case DungeonCell.LadderDown when depth < MaxDepth:
            case DungeonCell.LadderUp when depth < MaxDepth:
                bool up = grid[x, y] == DungeonCell.LadderUp;
                Sprite(up ? DungeonData.Up : DungeonData.Down, depth + 1);
                Sprite(northSouth ? DungeonData.Vertical : DungeonData.Horizontal, depth + 1);
                break;
            case DungeonCell.Field:
                ForceField(depth);
                break;
        }

        DrawItem(grid.ItemAt(x, y), depth + 1);
    }

    private void DrawActor(
        DungeonCell terrain,
        int monster,
        int depth)
    {
        if (DungeonLevel.StopsSight(terrain))
        {
            FrontWall(depth);
        }
        else if (terrain is DungeonCell.LadderUp or DungeonCell.LadderDown)
        {
            Sprite(terrain == DungeonCell.LadderUp ? DungeonData.Up : DungeonData.Down, depth + 1);
        }

        if (depth >= MaxDepth)
        {
            return;
        }

        // 3ba5: the table name (not print_monster_name) goes to the message area before the sprite.
        labels?.Add(DungeonData.MonsterName(monster));
        if (monster == Cube)
        {
            FrontWall(depth);
            Edge(depth, true);
            Edge(depth, false);
        }
        else if (DungeonData.ValidSprite(monster))
        {
            Sprite(monster, Math.Max(1, depth));
        }
    }

    private void DrawItem(int item, int depth)
    {
        if (item is 4 or 5)
        {
            labels?.Add(item == 4 ? OutText.Chest : OutText.Coffin); // 3c13 and 3bf5 name the item first.
            Sprite(item == 4 ? DungeonData.Chest : DungeonData.Coffin, depth);
        }
    }

    private static int SideX(int inset, bool left) => left ? Left + inset : Right - inset;

    private void Edge(int depth, bool left)
    {
        var (x, y) = DungeonData.Inset(depth);
        int side = SideX(x, left);
        Line((side, Top + y), (side, Bottom - y), _ink);
    }

    private void DrawSide(DungeonCell cell, int depth, bool left)
    {
        var (nearX, nearY) = DungeonData.Inset(depth - 1);
        var (farX, farY) = DungeonData.Inset(depth);
        bool solid = DungeonLevel.StopsSight(cell);
        int startX = SideX(nearX, left), endX = SideX(farX, left);
        int startY = solid ? nearY : farY;
        Line((startX, Top + startY), (endX, Top + farY), _ink);
        Line((startX, Bottom - startY), (endX, Bottom - farY), _ink);
        if (cell != DungeonCell.Door)
        {
            return;
        }

        int dx = Math.Abs(farX - nearX) / 9, dy = Math.Abs(farY - nearY) / 5;
        int jamb = SideX(nearX + dx * 2, left);
        int hinge = SideX(nearX + dx * 6, left);
        var basePoint = (jamb, Bottom - 1 - nearY - dy);
        var topPoint = (jamb, Top + farY - dy);
        var topHinge = (hinge, Top + farY + dy);
        var baseHinge = (hinge, Bottom - farY + dy * 2 - (depth == 1 ? 2 : 0));
        Line(basePoint, topPoint, _ink);
        Line(topPoint, topHinge, _ink);
        Line(topHinge, baseHinge, _ink);
    }

    private void FrontWall(int depth)
    {
        var (x, y) = DungeonData.Inset(depth);
        int near = depth == 0 ? 8 : 0;
        Line((Left + x + near, Top + y + near), (Right - x - near, Top + y + near), _ink);
        Line((Left + x + near, Bottom - y - near), (Right - x - near, Bottom - y - near), _ink);
    }

    private void FrontDoor(int depth)
    {
        if (depth == MaxDepth)
        {
            return;
        }

        FrontWall(depth);
        int bottom = Bottom - DungeonData.Inset(depth).Y - (depth == 0 ? 8 : 0);
        var (x, y) = DungeonData.Inset(depth + 1);
        Line((Right - x, bottom), (Left + x, bottom), depth == 0 ? (byte)0 : _ink);
        Line((Left + x, bottom), (Left + x, Top + y), _ink);
        Line((Left + x, Top + y), (Right - x, Top + y), _ink);
        Line((Right - x, Top + y), (Right - x, bottom), _ink);
    }

    private void ForceField(int depth)
    {
        var (x, y) = DungeonData.Inset(depth);
        int spacing = Math.Abs(Top + y - (Bottom - y)) / 4;
        for (int n = 1; n <= 3; n++)
        {
            int row = Top + y + n * spacing + depth / 2;
            Line((Left + x, row), (Right - x, row), _field);
        }
    }

    private void Sprite(int id, int depth)
    {
        // OUT ac91 caps the origin index at four, then uses shift five at that index.
        int index = Math.Min(depth, MaxDepth) - 1;
        int origin = DungeonData.SpriteOrigin(index);
        int shift = index == MaxDepth - 1 ? MaxDepth : index;
        var bytes = DungeonData.Sprite(id);
        (int X, int Y) previous = default;
        int i = 0;
        while (bytes[i] != DungeonData.SpriteEnd)
        {
            bool penUp = bytes[i] == DungeonData.PenUp;
            if (penUp)
            {
                i++;
            }

            var point = (160 + ((sbyte)bytes[i++] >> shift), origin + ((sbyte)bytes[i++] >> shift));
            Line(penUp ? point : previous, point, _ink);
            previous = point;
        }
    }

    private void Line((int X, int Y) from, (int X, int Y) to, byte color)
    {
        int dx = Math.Abs(to.X - from.X), dy = Math.Abs(to.Y - from.Y);
        int sx = Math.Sign(to.X - from.X), sy = Math.Sign(to.Y - from.Y);
        int major = Math.Max(dx, dy), minor = Math.Min(dx, dy);
        int error = 2 * minor - major;
        for (int i = 0; i <= major; i++)
        {
            int x = from.X - 8, y = from.Y - 8;
            if ((uint)x < OutSession.ViewWidth && (uint)y < OutSession.ViewHeight)
            {
                _pixels[y * OutSession.ViewWidth + x] = color;
            }

            bool diagonal = error >= 0;
            from.X += diagonal || dx >= dy ? sx : 0;
            from.Y += diagonal || dy > dx ? sy : 0;
            error += 2 * (diagonal ? minor - major : minor);
        }
    }
}
