using Robust.Shared.Prototypes;

namespace Content.Shared._Mriya.StationScore;

/// <summary>
/// MR. A hint task of a milestone (DESIGN.md 5.3): what to do to earn points, with measurable conditions.
/// Milestones open by score only: tasks are hints. A task with no conditions is shown as advice (no checkbox).
/// </summary>
[DataDefinition]
public sealed partial class MRHintTask
{
    [DataField(required: true)]
    public LocId Name;

    /// <summary>
    /// MR. One sentence: how and why (shown when the task is expanded).
    /// </summary>
    [DataField]
    public LocId? Description;

    [DataField]
    public List<MRHintCondition> Conditions = new();
}

/// <summary>
/// MR. One measurable condition of a hint task. It can show several lines (each with its own checkbox).
/// </summary>
[ImplicitDataDefinitionForInheritors]
public abstract partial class MRHintCondition;

/// <summary>
/// MR. The station is clean: no trash and no puddles in its rooms (what lowers the score).
/// </summary>
public sealed partial class MRHintCleanCondition : MRHintCondition
{
    /// <summary>
    /// MR. Trash still allowed in rooms.
    /// </summary>
    [DataField]
    public int MaxTrash;

    [DataField]
    public int MaxPuddles;
}

/// <summary>
/// MR. Rooms built: enclosed areas of at least <see cref="MinTiles"/> tiles, new since round start
/// (if <see cref="NewOnly"/>), optionally of one of <see cref="RoomTypes"/>, with a door, light, power.
/// With <see cref="Count"/> 1 the lines describe the best room so far (tiles 8 of 12, door, light, power).
/// </summary>
public sealed partial class MRHintRoomsCondition : MRHintCondition
{
    [DataField]
    public int Count = 1;

    /// <summary>
    /// MR. 0: the minimum of the room type (or 1 without a type).
    /// </summary>
    [DataField]
    public int MinTiles;

    [DataField]
    public bool NewOnly = true;

    /// <summary>
    /// MR. Any of these room types counts. Empty: any enclosed room.
    /// </summary>
    [DataField]
    public List<ProtoId<MRRoomTypePrototype>> RoomTypes = new();

    [DataField]
    public bool RequireDoor;

    [DataField]
    public bool RequireLight;

    [DataField]
    public bool RequirePower;
}

/// <summary>
/// MR. Items on the station: at least <see cref="Count"/> entities of these prototypes (parents count).
/// </summary>
public sealed partial class MRHintEntitiesCondition : MRHintCondition
{
    [DataField(required: true)]
    public LocId Name;

    [DataField(required: true)]
    public List<EntProtoId> Prototypes = new();

    [DataField]
    public int Count = 1;

    /// <summary>
    /// MR. Count only what was added after the reward (or direction) was chosen: things already on the map do not count.
    /// </summary>
    [DataField]
    public bool NewOnly = true;

    /// <summary>
    /// MR. Count only things standing on the station floor (not in crates or hands) and not next to the reward point,
    /// so a reward that just arrived does not finish the task by itself.
    /// </summary>
    [DataField]
    public bool Placed = true;

    /// <summary>
    /// MR. With <see cref="Placed"/>: things this close to the reward point (in tiles) do not count.
    /// </summary>
    [DataField]
    public float RewardRadius = 3f;

    /// <summary>
    /// MR. Count only fixed (anchored) things: machines that are set up, not lying around.
    /// </summary>
    [DataField]
    public bool Anchored;
}

/// <summary>
/// MR. A room of a type, named by a station beacon (DESIGN.md 4.3) and fitted with the listed equipment.
/// A beacon alone is not enough when equipment is listed. The lines show the best such room: the beacon,
/// then each piece of equipment found in it. A stack (5 gold ingots) counts as its amount.
/// </summary>
public sealed partial class MRHintRoomCondition : MRHintCondition
{
    [DataField(required: true)]
    public ProtoId<MRRoomTypePrototype> RoomType;

    [DataField]
    public List<MRRoomEquipmentEntry> Equipment = new();

    /// <summary>
    /// MR. Working lamps the room needs (lamps on its walls count too). 0: no lamp line.
    /// </summary>
    [DataField]
    public int Lights;
}

/// <summary>
/// MR. A station direction has been chosen on the terminal.
/// </summary>
public sealed partial class MRHintDirectionCondition : MRHintCondition;
