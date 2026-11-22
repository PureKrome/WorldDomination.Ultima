namespace WorldDomination.Ultima.One.Domain.Space;

public sealed partial class SpaceFlightSession
{
    private const int BerthCount = 4, StationX = 200, StationY = 100;
    private const int ShuttleSlot = 2;
    private const string ShipPrompt = "Select berth (1-4):";
    private readonly SpaceStationShip[] _ships = new SpaceStationShip[3];
    private int _activeShip = ShuttleSlot;
    private bool _selectingShip, _awaitingDockAck;

    private void InitializeStation()
    {
        // 0e19–0eb2: center-sector overrides. The fourth slot remains empty.
        _ships[0] = ParkedShip(2, 3);
        _ships[1] = ParkedShip(1, 0);
    }

    private SpaceStationShip ParkedShip(int type, int berth)
    {
        var (fuel, shields) = SpaceSession.Capacity(type);
        return new(type, Berth(type, berth), fuel, shields);
    }

    private SpaceBerth Berth(int type, int index)
    {
        int offset = (index * 3 + type) * sizeof(short);
        // 063a reverses the station-side index to the inward facing ship heading.
        return new(
            StationX + _assets.ReadWord(0xaee + offset),
            StationY + _assets.ReadWord(0xb06 + offset),
            (SpaceHeading)(index ^ 1));
    }

    private bool AtBerth(SpaceFlight flight)
    {
        for (int index = 0; index < BerthCount; index++)
        {
            if (Berth(_session.ShipType, index) == new SpaceBerth(flight.X, flight.Y, flight.Heading))
            {
                return true;
            }
        }

        return false;
    }

    private void DrawStationShips()
    {
        for (int i = 0; i < _ships.Length; i++)
        {
            if (i != _activeShip)
            {
                var ship = _ships[i];
                _scene.DrawShip(ship.Type, ship.Pose.Heading, ship.Pose.X, ship.Pose.Y);
            }
        }
    }

    private void ArriveAtStation()
    {
        _session.Flight.Stop();
        _selectingShip = _session.ServiceAtStation();
        _awaitingDockAck = !_selectingShip && PendingReturn is null;
        Message = _selectingShip ? ShipPrompt : "Need 500 coins. Press a key.";
        _emptyPolls = 0;
    }

    private bool HandleStationKey(byte key)
    {
        if (key == 0)
        {
            return false;
        }

        if (_awaitingDockAck)
        {
            _awaitingDockAck = false;
            Message = string.Empty;
            return true;
        }

        if (key is < (byte)'1' or > (byte)'4')
        {
            return false;
        }

        var flight = _session.Flight;
        _ships[_activeShip] = new(
            _session.ShipType,
            new(flight.X, flight.Y, flight.Heading),
            Fuel,
            Shields);
        int selectedBerth = key - '1';
        for (int i = 0; i < _ships.Length; i++)
        {
            var ship = _ships[i];
            var berth = Berth(ship.Type, selectedBerth);
            if (ship.Pose.X == berth.X && ship.Pose.Y == berth.Y)
            {
                _activeShip = i;
                _session.BoardShip(ship.Type, ship.Fuel, ship.Shields);
                flight.SetPose(ship.Pose.X, ship.Pose.Y, ship.Pose.Heading);
                Redraw();
                _selectingShip = false;
                Message = "Down: reverse out of berth";
                return true;
            }
        }

        Message = "Empty berth. Select 1-4:";
        return true;
    }
}
