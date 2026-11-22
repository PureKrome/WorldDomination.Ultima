namespace WorldDomination.Ultima.One.Domain.Space;

// Mutable flight-view kinematics; collision, docking and drawing are separate stages of a poll.
internal sealed class SpaceFlight
{
    internal const int ArrivalX = 260, ArrivalY = 90;
    private const int ThrustPolls = 10, MaximumVelocity = 9;
    private const int LeftEdge = 20, RightEdge = 275, TopEdge = 10, BottomEdge = 130;

    internal int X { get; private set; } = ArrivalX;
    internal int Y { get; private set; } = ArrivalY;
    internal int VelocityX { get; private set; }
    internal int VelocityY { get; private set; }
    internal int ExhaustPolls { get; private set; }
    internal SpaceHeading Heading { get; private set; }
    internal bool IsMoving => VelocityX != 0 || VelocityY != 0;

    internal (int X, int Y) JumpDirection => IsMoving
        ? (Math.Sign(VelocityX), Math.Sign(VelocityY))
        : Heading switch
        {
            SpaceHeading.Left => (-1, 0),
            SpaceHeading.Right => (1, 0),
            SpaceHeading.Up => (0, -1),
            _ => (0, 1)
        };

    internal void ArriveFromJump()
    {
        SetPose(ArrivalX, ArrivalY, Heading);
        ExhaustPolls = 0;
    }

    internal void Bounce()
    {
        VelocityX = -VelocityX;
        VelocityY = -VelocityY;
    }

    internal void Stop()
    {
        VelocityX = 0;
        VelocityY = 0;
        ExhaustPolls = 0;
    }

    internal void SetPose(int x, int y, SpaceHeading heading)
    {
        X = x;
        Y = y;
        Heading = heading;
    }

    // 111f–11b3, 1031/1072: ceil the initial magnitude, but use DOS word arithmetic on return.
    internal int EnterFront()
    {
        EnsureVelocity();
        return Math.Min(8, (int)Math.Ceiling(Math.Sqrt(VelocityX * VelocityX + VelocityY * VelocityY)));
    }

    internal void LeaveFront(int entrySpeed, int speed)
    {
        int scale = speed * 1000 / entrySpeed;
        VelocityX = ScaleVelocity(VelocityX, scale);
        VelocityY = ScaleVelocity(VelocityY, scale);
        EnsureVelocity();
    }

    internal void CountExhaust()
    {
        if (ExhaustPolls != 0)
        {
            ExhaustPolls = unchecked((short)(ExhaustPolls - 1));
        }
    }

    private void EnsureVelocity()
    {
        if (!IsMoving)
        {
            Accelerate();
        }
    }

    private static int ScaleVelocity(int velocity, int scale)
    {
        short value = unchecked((short)(velocity * scale));
        if (value % 100 > 49)
        {
            value = unchecked((short)(value + 100));
        }

        if (value % 1000 > 499)
        {
            value = unchecked((short)(value + 1000));
        }

        return Math.Min(6, value / 1000);
    }

    // SPACE 1811–1911. Rotation does not turn the velocity vector.
    internal void ApplySteering(SpaceCommand command)
    {
        switch (command)
        {
            case SpaceCommand.Left:
                Heading = Heading switch
                {
                    SpaceHeading.Left => SpaceHeading.Down,
                    SpaceHeading.Right => SpaceHeading.Up,
                    SpaceHeading.Up => SpaceHeading.Left,
                    _ => SpaceHeading.Right
                };
                ExhaustPolls = 0;
                break;
            case SpaceCommand.Right:
                Heading = Heading switch
                {
                    SpaceHeading.Left => SpaceHeading.Up,
                    SpaceHeading.Right => SpaceHeading.Down,
                    SpaceHeading.Up => SpaceHeading.Right,
                    _ => SpaceHeading.Left
                };
                ExhaustPolls = 0;
                break;
            case SpaceCommand.Up:
                Accelerate();
                ExhaustPolls = unchecked((short)(ExhaustPolls + ThrustPolls));
                break;
            case SpaceCommand.Down:
                Accelerate(-1);
                ExhaustPolls = 0;
                break;
        }
    }

    // SPACE 3900–3932: countdown before moving, with independent local wraps that discard overshoot.
    internal void Advance()
    {
        CountExhaust();
        X = Wrap(X + VelocityX, LeftEdge, RightEdge);
        Y = Wrap(Y + VelocityY, TopEdge, BottomEdge);
    }

    private void Accelerate(int step = 1)
    {
        switch (Heading)
        {
            case SpaceHeading.Left:
                VelocityX = ClampVelocity(VelocityX - step);
                break;
            case SpaceHeading.Right:
                VelocityX = ClampVelocity(VelocityX + step);
                break;
            case SpaceHeading.Up:
                VelocityY = ClampVelocity(VelocityY - step);
                break;
            case SpaceHeading.Down:
                VelocityY = ClampVelocity(VelocityY + step);
                break;
        }
    }

    private static int ClampVelocity(int value) => Math.Clamp(value, -MaximumVelocity, MaximumVelocity);

    private static int Wrap(int value, int minimum, int maximum) =>
        value < minimum ? maximum : value > maximum ? minimum : value;
}
