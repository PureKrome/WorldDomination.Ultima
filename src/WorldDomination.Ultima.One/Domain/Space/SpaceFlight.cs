namespace WorldDomination.Ultima.One.Domain.Space;

// Mutable flight-view kinematics; collision, docking and drawing are separate stages of a poll.
internal sealed class SpaceFlight
{
    private const int ThrustPolls = 10, MaximumVelocity = 9;
    private const int LeftEdge = 20, RightEdge = 275, TopEdge = 10, BottomEdge = 130;

    internal int X { get; private set; } = 260;
    internal int Y { get; private set; } = 90;
    internal int VelocityX { get; private set; }
    internal int VelocityY { get; private set; }
    internal int ExhaustPolls { get; private set; }
    internal SpaceHeading Heading { get; private set; }
    internal bool IsMoving => VelocityX != 0 || VelocityY != 0;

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
        if (ExhaustPolls != 0)
        {
            ExhaustPolls = unchecked((short)(ExhaustPolls - 1));
        }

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
