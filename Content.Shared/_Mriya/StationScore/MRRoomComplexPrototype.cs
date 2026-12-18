using Robust.Shared.Prototypes;

namespace Content.Shared._Mriya.StationScore;

/// <summary>
/// MR. Complex of rooms (entertainment, engineering, agro...): finished room types joined by doors
/// directly to each other. Counts only after a chosen direction offered it (milestone "complexes").
/// Every room of the complex gets <see cref="Bonus"/> on top of its multiplier.
/// </summary>
[Prototype("mrRoomComplex")]
public sealed partial class MRRoomComplexPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public LocId Name;

    /// <summary>
    /// MR. Room types that can be part of the complex.
    /// </summary>
    [DataField(required: true)]
    public List<ProtoId<MRRoomTypePrototype>> Members = new();

    /// <summary>
    /// MR. Room types that must all be in the complex.
    /// </summary>
    [DataField]
    public List<ProtoId<MRRoomTypePrototype>> Required = new();

    /// <summary>
    /// MR. How many different member room types must be joined by doors.
    /// </summary>
    [DataField]
    public int MinRooms = 3;

    /// <summary>
    /// MR. Extra part of the multiplier for every room of the complex, e.g. 0.25 = +25%.
    /// </summary>
    [DataField]
    public float Bonus = 0.25f;
}
