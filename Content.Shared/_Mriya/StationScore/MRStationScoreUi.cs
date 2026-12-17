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

    // MR. Thresholds of room recognition by content, to explain the result.
    public float MinCompleteness;
    public float MinPurity;
    public int CategoryMinTiles;
    public float AdjacencyMinCompleteness;
    public float MaxAdjacencyBonus;
    public List<MRRoomScoreData> Rooms = new();

    // MR. Progression (milestones and direction).
    public int ReachedMilestones;
    public int TotalMilestones;

    /// <summary>
    /// MR. Localization ids of chosen directions, in the order they were chosen.
    /// </summary>
    public List<string> DirectionPath = new();

    /// <summary>
    /// MR. Room tasks offered by chosen directions, with their full multiplier.
    /// </summary>
    public List<MRRoomTaskData> Tasks = new();

    /// <summary>
    /// MR. Not empty while the crew has to choose a direction.
    /// </summary>
    public List<MRDirectionChoiceData> DirectionChoices = new();
}

[Serializable, NetSerializable]
public sealed class MRRoomTaskData
{
    public string RoomType = string.Empty;
    public float Multiplier;
    public bool Built;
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

    /// <summary>
    /// MR. Multiplier of the built strict room type (with its direction factor), 1 if none.
    /// </summary>
    public float TypeMultiplier = 1f;

    /// <summary>
    /// MR. Localization id of the category with most weight in the room, null if the room has no category items.
    /// </summary>
    public string? Category;
    public bool CategoryRecognized;
    public float Completeness;
    public float Purity;
    public float CategoryBase;

    /// <summary>
    /// MR. Category multiplier: base × completeness × purity, at least 1. 1 if not recognized.
    /// </summary>
    public float CategoryMultiplier = 1f;
    public bool Powered;

    /// <summary>
    /// MR. Items of the dominant category: what is there and what is missing.
    /// </summary>
    public List<MRCategoryItemData> CategoryItems = new();

    /// <summary>
    /// MR. Other categories mixed into the room, with their part of all category weight.
    /// </summary>
    public List<MRCategoryShareData> OtherCategories = new();

    /// <summary>
    /// MR. Neighbours of a matching category behind a door, with the bonus or why there is none.
    /// </summary>
    public List<MRNeighbourData> Neighbours = new();

    /// <summary>
    /// MR. Total neighbour bonus (already capped), e.g. 0.15 = +15%.
    /// </summary>
    public float AdjacencyBonus;
}

[Serializable, NetSerializable]
public sealed class MRCategoryItemData
{
    public string Prototype = string.Empty;
    public int Found;
    public int Cap;
    public int Unpowered;
    public float Weight;
}

[Serializable, NetSerializable]
public sealed class MRCategoryShareData
{
    public string Category = string.Empty;
    public float Share;
}

[Serializable, NetSerializable]
public enum MRNeighbourStatus : byte
{
    Bonus,
    LowCompleteness,
    NoPower,
}

[Serializable, NetSerializable]
public sealed class MRNeighbourData
{
    public string Category = string.Empty;
    public float Bonus;
    public MRNeighbourStatus Status;
}

[Serializable, NetSerializable]
public sealed class MRMissingEquipmentData
{
    public string Name = string.Empty;
    public int Needed;
    public int Found;
    public int Unpowered;
}
