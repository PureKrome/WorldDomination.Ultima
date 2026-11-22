namespace WorldDomination.Ultima.One.Domain.Space;

public sealed partial class SpaceFlightSession
{
    private const int BerthCount = 4;
    private const string ShipPrompt = "Select berth (1-4):";
    private SpaceStationShip?[] Ships => _session.Sector.Ships;
    private int _activeShip = SpaceSectorGrid.ShuttleSlot;
    private bool _selectingShip, _awaitingDockAck;

    private SpaceBerth Berth(int type, int index) => _session.Sector.Berth(_assets, type, index);

    private bool AtBerth(SpaceFlight flight)
    {
        if (_session.Sector.Station == default)
        {
            return false;
        }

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
        for (int i = 0; i < Ships.Length; i++)
        {
            if (i != _activeShip && Ships[i] is { } ship)
            {
                _scene.DrawShip(ship.Type, ship.Pose.Heading, ship.Pose.X, ship.Pose.Y);
            }
        }
    }

    private void ArriveAtStation()
    {
        _session.Flight.Stop();
        bool serviced = _session.ServiceAtStation();
        _selectingShip = serviced && Ships.Count(ship => ship.HasValue) > 1;
        _awaitingDockAck = !serviced && PendingReturn is null;
        Message = _selectingShip ? ShipPrompt : serviced ? "Down: reverse out of berth" : "Need 500 coins. Press a key.";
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

        SaveActiveShip();
        int selectedBerth = key - '1';
        for (int i = 0; i < Ships.Length; i++)
        {
            if (Ships[i] is not { } ship)
            {
                continue;
            }

            var berth = Berth(ship.Type, selectedBerth);
            if (ship.Pose.X == berth.X && ship.Pose.Y == berth.Y)
            {
                _activeShip = i;
                _session.BoardShip(ship.Type, ship.Fuel, ship.Shields);
                _session.Flight.SetPose(ship.Pose.X, ship.Pose.Y, ship.Pose.Heading);
                Redraw();
                _selectingShip = false;
                Message = "Down: reverse out of berth";
                return true;
            }
        }

        Message = "Empty berth. Select 1-4:";
        return true;
    }

    private void SaveActiveShip()
    {
        var flight = _session.Flight;
        Ships[_activeShip] = new(
            _session.ShipType,
            new(flight.X, flight.Y, flight.Heading),
            Fuel,
            Shields);
    }
}
