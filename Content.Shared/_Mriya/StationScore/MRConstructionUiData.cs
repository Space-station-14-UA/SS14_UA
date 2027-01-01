using Robust.Shared.Serialization;
using Robust.Shared.Utility;

namespace Content.Shared._Mriya.StationScore;

// MR. Construction terminal: passive bonuses, choices, hint tasks and history sent to the window.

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
