using System.Globalization;

namespace Nacha;

/// <summary>Helpers for the YYMMDD dates used in NACHA files. Two-digit years map to 2000-2099.</summary>
public static class NachaDate
{
    private const int Century = 2000;
    private const int YymmddLength = 6;
    private const string Format = "yyMMdd";

    /// <summary>Parses a YYMMDD value.</summary>
    /// <param name="yymmdd">Six digits.</param>
    /// <param name="date">The calendar date when valid.</param>
    /// <returns>True when the text is a valid date.</returns>
    public static bool TryParse(string? yymmdd, out DateOnly date)
    {
        date = default;
        if (yymmdd is null || yymmdd.Length != YymmddLength || !yymmdd.All(char.IsAsciiDigit))
        {
            return false;
        }

        var year = Century + int.Parse(yymmdd.AsSpan(0, 2), NumberStyles.None, CultureInfo.InvariantCulture);
        var month = int.Parse(yymmdd.AsSpan(2, 2), NumberStyles.None, CultureInfo.InvariantCulture);
        var day = int.Parse(yymmdd.AsSpan(4, 2), NumberStyles.None, CultureInfo.InvariantCulture);
        if (month is < 1 or > 12 || day < 1 || day > DateTime.DaysInMonth(year, month))
        {
            return false;
        }

        date = new DateOnly(year, month, day);
        return true;
    }

    /// <summary>Formats a date as YYMMDD.</summary>
    /// <param name="date">The date, within 2000-2099.</param>
    /// <returns>Six digits.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The year is outside 2000-2099.</exception>
    public static string ToYymmdd(DateOnly date)
    {
        const int CenturySpan = 100;
        if (date.Year < Century || date.Year >= Century + CenturySpan)
        {
            throw new ArgumentOutOfRangeException(nameof(date), "Year must be within 2000-2099.");
        }

        return date.ToString(Format, CultureInfo.InvariantCulture);
    }
}
