using Robust.Shared.Serialization;
using Robust.Shared.Utility;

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

/// <summary>
/// MR. Command takes the rewards of reached milestones.
/// </summary>
[Serializable, NetSerializable]
public sealed class MRConstructionClaimRewardMessage : BoundUserInterfaceMessage;

/// <summary>
/// MR. Command picks a reward variant of the direction milestone.
/// </summary>
[Serializable, NetSerializable]
public sealed class MRConstructionPickOptionMessage(string option) : BoundUserInterfaceMessage
{
    public readonly string Option = option;
}

[Serializable, NetSerializable]
public sealed class MRStationScoreBoundUserInterfaceState : BoundUserInterfaceState
{
    public bool HasStation;
    public float Score;

    /// <summary>
    /// MR. Station value at round start, already subtracted from <see cref="Score"/> (0 if not used).
    /// </summary>
    public float StartScore;
    public float? NextMilestone;

    /// <summary>
    /// MR. Localization id of the next milestone name, null if it has none.
    /// </summary>
    public string? NextMilestoneName;

    /// <summary>
    /// MR. Hint tasks of the next milestone (DESIGN.md 5.3).
    /// </summary>
    public List<MRHintTaskData> Hints = new();

    /// <summary>
    /// MR. Trash and puddles in rooms now and trash when the starting value was taken.
    /// </summary>
    public int TrashCount;
    public int PuddleCount;
    public int StartTrash;

    /// <summary>
    /// MR. Threshold of the last reached milestone (0 if none), the start of the progress bar.
    /// </summary>
    public float PreviousMilestone;

    /// <summary>
    /// MR. Rewards of reached milestones not taken yet: money and number of crates.
    /// </summary>
    public int RewardMoney;
    public int RewardCrates;
    public int RewardCount;

    /// <summary>
    /// MR. Reward variants of the direction milestone waiting for a pick, and its threshold.
    /// </summary>
    public List<MRDirectionChoiceData> OptionChoices = new();
    public float OptionThreshold;

    /// <summary>
    /// MR. Localization id of the name of the milestone the waiting choice belongs to.
    /// </summary>
    public string? OptionMilestoneName;

    /// <summary>
    /// MR. True if the waiting choice is a random mix after the last milestone of the branch.
    /// </summary>
    public bool OptionIsMix;

    /// <summary>
    /// MR. Passive bonuses of the chosen direction, already included in <see cref="Score"/>.
    /// </summary>
    public float PassiveBonus;
    public List<MRPassiveBonusData> PassiveBonuses = new();

    /// <summary>
    /// MR. Preview of the next milestone (tab "next stage"): base money, room tasks,
    /// reward variants and directions that will be offered there.
    /// </summary>
    public int NextMoney;
    public List<MRRoomTaskData> NextTasks = new();
    public List<MRDirectionChoiceData> NextOptions = new();
    public List<MRDirectionChoiceData> NextDirections = new();

    /// <summary>
    /// MR. Everything command chose this round, oldest first.
    /// </summary>
    public List<MRHistoryEntryData> History = new();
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

    /// <summary>
    /// MR. Bonus for a room fully filled with good air, 0 if the air check is off.
    /// </summary>
    public float AirBonus;

    /// <summary>
    /// MR. For the room icons: the full fill bonus, the bright room bonus and how many times the lamps it takes.
    /// </summary>
    public float MaxDecorBonus;
    public float BrightBonus;
    public float BrightFactor;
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

/// <summary>
/// MR. One passive bonus line: points now and the cap (0 = no cap).
/// </summary>
[Serializable, NetSerializable]
public sealed class MRPassiveBonusData
{
    public string Name = string.Empty;
    public float Value;
    public float Cap;
    public int Count;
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
    public Color Color = Color.Gold;
    public SpriteSpecifier? Icon;

    /// <summary>
    /// MR. What the choice gives right away.
    /// </summary>
    public int Money;
    public int Crates;

    /// <summary>
    /// MR. Entity prototypes given (crates, kits, flatpacks); the terminal lists what is inside.
    /// </summary>
    public List<string> Spawns = new();
}

/// <summary>
/// MR. One hint task with its condition lines. Advice: nothing to check, no checkbox.
/// </summary>
[Serializable, NetSerializable]
public sealed class MRHintTaskData
{
    /// <summary>
    /// MR. Stable key (milestone and task number), keeps the task expanded between updates.
    /// </summary>
    public string Key = string.Empty;
    public string Name = string.Empty;
    public string? Description;

    /// <summary>
    /// MR. Room name for "build the room" tasks (localization id), passed as $room.
    /// </summary>
    public string? Room;
    public bool Advice;
    public bool Done;
    public List<MRHintLineData> Lines = new();
}

/// <summary>
/// MR. One condition line: localization id with $current, $needed and $name; YesNo lines show yes or no.
/// </summary>
[Serializable, NetSerializable]
public sealed class MRHintLineData
{
    public string Text = string.Empty;
    public int Current;
    public int Needed;
    public string? Name;
    public bool YesNo;
    public bool Done;
}

/// <summary>
/// MR. One line of the choice history: a direction, a sub-direction or a reward variant.
/// </summary>
[Serializable, NetSerializable]
public sealed class MRHistoryEntryData
{
    public TimeSpan Time;

    /// <summary>
    /// MR. Localization id of the kind of choice.
    /// </summary>
    public string Kind = string.Empty;
    public string Name = string.Empty;
    public Color Color = Color.Gold;
    public SpriteSpecifier? Icon;
    public string Who = string.Empty;
    public float Threshold;
}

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
