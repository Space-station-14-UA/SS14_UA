using Robust.Shared.Serialization;

namespace Content.Shared._Mriya.StationScore;

// MR. Station score terminal UI.

[Serializable, NetSerializable]
public enum MRStationScoreUiKey : byte
{
    Key,
}

[Serializable, NetSerializable]
public sealed class MRStationScoreRefreshMessage : BoundUserInterfaceMessage;

[Serializable, NetSerializable]
public sealed class MRConstructionChooseDirectionMessage(string direction) : BoundUserInterfaceMessage
{
    public readonly string Direction = direction;
}

[Serializable, NetSerializable]
public sealed class MRStationScoreBoundUserInterfaceState : BoundUserInterfaceState
{
    public bool HasStation;
    public float Score;
    public float? NextMilestone;
    public int TileCount;
    public int EnclosedTileCount;
    public float EnclosedMultiplier;
    public TimeSpan CalculatedAt;
    public List<MRRoomScoreData> Rooms = new();

    // MR. Progression (milestones and direction).
    public int ReachedMilestones;
    public int TotalMilestones;

    /// <summary>
    /// MR. Localization id of the chosen direction name, null if not chosen.
    /// </summary>
    public string? ChosenDirection;

    /// <summary>
    /// MR. Not empty while the crew has to choose a direction.
    /// </summary>
    public List<MRDirectionChoiceData> DirectionChoices = new();
}

[Serializable, NetSerializable]
public sealed class MRDirectionChoiceData
{
    public string Id = string.Empty;
    public string Name = string.Empty;
    public string Description = string.Empty;
}

[Serializable, NetSerializable]
public sealed class MRRoomScoreData
{
    public int Tiles;
    public float Score;

    /// <summary>
    /// MR. Localization id of the matched room type, null if none.
    /// </summary>
    public string? RoomType;
    public float Multiplier = 1f;

    /// <summary>
    /// MR. Closest room type that is not complete yet, with what is missing.
    /// </summary>
    public string? ClosestRoomType;
    public List<MRMissingEquipmentData> Missing = new();
}

[Serializable, NetSerializable]
public sealed class MRMissingEquipmentData
{
    public string Name = string.Empty;
    public int Needed;
    public int Found;
    public int Unpowered;
}
