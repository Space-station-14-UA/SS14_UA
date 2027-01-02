using Robust.Shared.Utility;

namespace Content.Client._Mriya.StationScore.UI;

/// <summary>
/// MR. One icon of a room's state: the picture, its colour and what it means in words.
/// </summary>
public readonly record struct MRRoomIcon(SpriteSpecifier Icon, Color Color, string Text);
