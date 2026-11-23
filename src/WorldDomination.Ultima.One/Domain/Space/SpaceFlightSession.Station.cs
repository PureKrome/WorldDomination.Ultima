namespace WorldDomination.Ultima.One.Domain.Space;

public sealed partial class SpaceFlightSession
{
    private const int BerthCount = 4;
    private const int DockPolls = 1500;
    private const string ShipPrompt = "Choose thy ship: ";
    private static readonly string[] BerthSides = ["left", "right", "top", "bottom"];
    private int _dockPolls;
    private bool _dockArrival;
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
        _emptyPolls = 0;
        _dockPolls = 0;
        _dockArrival = true;
        if (_selectingShip)
        {
            _session.Log.Print(ShipPrompt);
        }
    }

    // 62af: wait for a key; give up with zero after 1,500 empty polls. The ship choice repeats until a ship is
    // chosen, so a timeout there prompts again; after the coin refusal the docking simply ends.
    private bool HandleStationKey(byte key)
    {
        // The poll that docked already sampled its key before 62af starts polling: that empty sample is not counted.
        bool arrival = _dockArrival;
        _dockArrival = false;
        if (key == 0 && (arrival || ++_dockPolls < DockPolls))
        {
            return false;
        }

        _dockPolls = 0;
        _session.Log.PrintLine(string.Empty);
        if (_awaitingDockAck)
        {
            _awaitingDockAck = false;
            return true;
        }

        // The ship is chosen with an arrow key (6a3f translates them to 1-4), naming the berth's side.
        if (key is >= 1 and <= 4)
        {
            if (SelectShip(key - 1))
            {
                return true;
            }

            _session.Log.PrintLine("That port is not available.");
        }

        _session.Log.Print(ShipPrompt);
        return true;
    }

    private bool SelectShip(int selectedBerth)
    {
        SaveActiveShip();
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
                _session.Log.Print("Thou art in the ");
                _session.Log.Print(BerthSides[selectedBerth]);
                _session.Log.PrintLine(" ship.");
                return true;
            }
        }

        return false;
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
