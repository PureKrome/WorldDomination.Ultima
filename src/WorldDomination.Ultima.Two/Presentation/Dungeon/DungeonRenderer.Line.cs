namespace WorldDomination.Ultima.Two.Presentation.Dungeon;

public sealed partial class DungeonRenderer
{
    // 67b3: the line from (x0, y0) to (x1, y1), all bytes. The start point is not plotted, the end point is, and (x0, y0) is left at the last point plotted, so a routine
    // can chain lines by setting only what changes. Differences are taken in bytes and the error sum wraps at 256 as the original's does. A zero-length line draws nothing.
    private void Line()
    {
        if (_x1 == _x0 && _y1 == _y0)
        {
            return;
        }

        bool right = _x1 >= _x0;
        byte lengthX = (byte)(_x1 - _x0);
        byte stepX = 1;
        if (!right)
        {
            lengthX = (byte)((lengthX ^ 0xff) + 1);
            stepX = 0xff;
        }

        bool down = _y1 >= _y0;
        byte lengthY = (byte)(_y1 - _y0);
        byte stepY = 1;
        if (!down)
        {
            lengthY = (byte)((lengthY ^ 0xff) + 1);
            stepY = 0xff;
        }

        if (lengthX >= lengthY)
        {
            byte error = (byte)(lengthX >> 1);
            byte count = lengthX;
            do
            {
                error = (byte)(error + lengthY);
                if (error >= lengthX)
                {
                    error = (byte)(error - lengthX);
                    _y0 = (byte)(_y0 + stepY);
                }

                _x0 = (byte)(_x0 + stepX);
                Plot();
                count--;
            }
            while (count != 0);
        }
        else
        {
            byte error = (byte)(lengthY >> 1);
            byte count = lengthY;
            do
            {
                error = (byte)(error + lengthX);
                if (error >= lengthY)
                {
                    error = (byte)(error - lengthY);
                    _x0 = (byte)(_x0 + stepX);
                }

                _y0 = (byte)(_y0 + stepY);
                Plot();
                count--;
            }
            while (count != 0);
        }
    }

    // 4b76 at (x0, y0).
    private void Plot() => _video.OrPixel(_x0 + Origin, _y0 + Origin);
}
