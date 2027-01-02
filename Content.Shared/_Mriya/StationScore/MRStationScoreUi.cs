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
    public float MaxCorridorBonus;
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
