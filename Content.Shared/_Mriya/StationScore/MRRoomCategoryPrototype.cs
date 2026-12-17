using Robust.Shared.Prototypes;

namespace Content.Shared._Mriya.StationScore;

/// <summary>
/// MR. A room category recognized by content (bar, chemistry, library...).
/// Each typical item has a weight; a room is recognized by how much of the weight it has
/// (completeness) and how little of other categories is mixed in (purity).
/// </summary>
[Prototype("mrRoomCategory")]
public sealed partial class MRRoomCategoryPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public LocId Name;

    /// <summary>
    /// MR. Multiplier of a full and pure room. The real one is this × completeness × purity.
    /// </summary>
    [DataField]
    public float Multiplier = 1.8f;

    [DataField(required: true)]
    public List<MRRoomCategoryItem> Items = new();
}

[DataDefinition]
public sealed partial class MRRoomCategoryItem
{
    /// <summary>
    /// MR. Matching entity prototype. Children of this prototype match too.
    /// </summary>
    [DataField(required: true)]
    public EntProtoId Prototype;

    [DataField(required: true)]
    public float Weight;

    /// <summary>
    /// MR. This many pieces give the full weight; more pieces add nothing.
    /// </summary>
    [DataField]
    public int Cap = 1;
}

/// <summary>
/// MR. Two categories that are usually connected by a door. Neighbouring rooms of these categories get a bonus.
/// </summary>
[DataDefinition]
public sealed partial class MRRoomAdjacencyPair
{
    [DataField(required: true)]
    public ProtoId<MRRoomCategoryPrototype> A;

    [DataField(required: true)]
    public ProtoId<MRRoomCategoryPrototype> B;

    /// <summary>
    /// MR. Key in <see cref="MRStationScoreConfigPrototype.AdjacencyBonus"/> (high, medium, low).
    /// </summary>
    [DataField(required: true)]
    public string Evidence = string.Empty;
}
