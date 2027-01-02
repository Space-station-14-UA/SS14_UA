using Robust.Shared.Serialization;

namespace Content.Shared._Mriya.StationScore;

// MR. Construction map: a handheld station map that shows the rooms the score sees.

[Serializable, NetSerializable]
public enum MRConstructionMapUiKey : byte
{
    Key,
}

[Serializable, NetSerializable]
public sealed class MRConstructionMapRefreshMessage : BoundUserInterfaceMessage;

/// <summary>
/// MR. One room on the map: its floor tiles, the walls and doors around it, and what the score knows about it.
/// </summary>
[Serializable, NetSerializable]
public sealed class MRMapRoomData
{
    public List<Vector2i> Tiles = new();
    public List<Vector2i> Walls = new();
    public MRRoomScoreData Room = new();
}

[Serializable, NetSerializable]
public sealed class MRConstructionMapBoundUserInterfaceState : BoundUserInterfaceState
{
    /// <summary>
    /// MR. The grid the map shows (the one the map is on); null when it is not on a scored station.
    /// </summary>
    public NetEntity? Grid;

    public List<MRMapRoomData> Rooms = new();

    /// <summary>
    /// MR. Score settings the room icons need (light, fill, air and corridor bonuses); it has no rooms.
    /// </summary>
    public MRStationScoreBoundUserInterfaceState Settings = new();
}
