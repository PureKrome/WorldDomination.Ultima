namespace WorldDomination.Ultima.Two.Domain.Commands;

/// <summary>What <c>B</c>oard stepped onto; the names are the ones the original prints.</summary>
public enum BoardedVehicle
{
    /// <summary>Terrain <c>0x22</c>; avatar tile <c>0x22</c>; printed <c>HORSE</c> (<c>2fd9</c>). No item is needed.</summary>
    Horse,

    /// <summary>Terrain <c>0x24</c>; avatar tile <c>0x24</c>; printed <c>FRIGATE</c> (<c>303c</c>). Needs item 12 (<c>[e2]</c>).</summary>
    Frigate,

    /// <summary>Terrain <c>0x26</c>; avatar tile <c>0x26</c>; printed <c>PLANE</c> (<c>308c</c>). Needs item 9 (<c>[df]</c>).</summary>
    Plane,

    /// <summary>Terrain <c>0x28</c>; avatar tile <c>0x28</c>; printed <c>ROCKET</c> (<c>30ad</c>). Needs the ankh (<c>[dd]</c>).</summary>
    Rocket
}
