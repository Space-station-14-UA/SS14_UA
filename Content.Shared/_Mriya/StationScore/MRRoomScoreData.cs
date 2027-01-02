using Robust.Shared.Serialization;

namespace Content.Shared._Mriya.StationScore;

// MR. What the score knows about one room, sent to the terminal and used by hint tasks.

[Serializable, NetSerializable]
public enum MRRoomTypeSource : byte
{
    None,
    Equipment,
    Beacon,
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
    /// MR. Prototype id of the matched room type, null if none.
    /// </summary>
    public string? RoomTypeId;

    /// <summary>
    /// MR. Tiles that were not enclosed when the starting value was taken (all of them without a start value).
    /// </summary>
    public int NewTiles;

    /// <summary>
    /// MR. How the room type was found: by a beacon or by equipment.
    /// </summary>
    public MRRoomTypeSource TypeSource;

    /// <summary>
    /// MR. Why a beacon in the room gave no type (localization id), and the beacon's text.
    /// </summary>
    public string? BeaconProblem;
    public string? BeaconText;
    public int BeaconMinTiles;

    /// <summary>
    /// MR. What a beacon room still lacks for its bonus.
    /// </summary>
    public string? BeaconMissing;
    public bool HasDoor;
    public int Lights;
    public int TrashCount;
    public int PuddleCount;

    /// <summary>
    /// MR. Closest room type that is not complete yet, with what is missing.
    /// </summary>
    public string? ClosestRoomType;
    public List<MRMissingEquipmentData> Missing = new();

    /// <summary>
    /// MR. Equipment of the room type the room is built for (its type, its beacon's type or the closest one):
    /// what is there and what is needed. For the construction map.
    /// </summary>
    public string? EquipmentFor;
    public List<MRMissingEquipmentData> Equipment = new();

    /// <summary>
    /// MR. A corridor: long and narrow, or a hall with many doors. Corridor things (vending machines, plants,
    /// emergency closets...) give it a bonus.
    /// </summary>
    public bool Corridor;
    public int Doors;
    public int CorridorItems;
    public float CorridorBonus;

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

    /// <summary>
    /// MR. Localization id of the complex the room is part of, null if none, and its bonus.
    /// </summary>
    public string? Complex;
    public float ComplexBonus;

    /// <summary>
    /// MR. Fill bonus and penalties for trash, puddles and darkness (0.1 = 10%).
    /// </summary>
    public float DecorBonus;

    /// <summary>
    /// MR. One tile of the room (grid coordinates), for admin commands.
    /// </summary>
    public Vector2i Center;
    public float TrashPenalty;
    public float PuddlePenalty;
    public float DarkPenalty;

    /// <summary>
    /// MR. Breathable air: tiles with good air and the bonus they give (0.2 = +20%).
    /// </summary>
    public int AirTiles;
    public float AirBonus;

    /// <summary>
    /// MR. Lamps the room needs, and the bonus of a bright room.
    /// </summary>
    public int LightsNeeded;
    public float LightBonus;

    /// <summary>
    /// MR. Fill: varied things counted and how many give the full bonus.
    /// </summary>
    public int DecorThings;
    public int DecorNeeded;

    /// <summary>
    /// MR. Size: tiles above <see cref="MaxTiles"/> count only partly; a room type that has its equipment
    /// but too few tiles (its name and minimum).
    /// </summary>
    public bool Oversize;
    public int MaxTiles;
    public string? TooSmallType;
    public int TooSmallMin;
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
