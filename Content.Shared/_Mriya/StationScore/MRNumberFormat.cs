using System.Globalization;

namespace Content.Shared._Mriya.StationScore;

/// <summary>
/// MR. Numbers in texts of the mode: a no-break space between thousands (10 000), no decimals.
/// </summary>
public static class MRNumberFormat
{
    private static readonly NumberFormatInfo Info = new()
    {
        NumberGroupSeparator = " ",
        NumberGroupSizes = [3],
        NegativeSign = "-",
    };

    public static string Format(float value)
    {
        return MathF.Round(value).ToString("#,0", Info);
    }
}
