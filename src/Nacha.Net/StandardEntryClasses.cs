namespace Nacha;

/// <summary>Conversions between SEC text codes and <see cref="StandardEntryClass"/>.</summary>
public static class StandardEntryClasses
{
    /// <summary>The raw code of the unsupported international batch type.</summary>
    public const string IatCode = "IAT";

    private static readonly Dictionary<string, StandardEntryClass> ByCode = new(StringComparer.Ordinal)
    {
        ["PPD"] = StandardEntryClass.Ppd,
        ["CCD"] = StandardEntryClass.Ccd,
        ["WEB"] = StandardEntryClass.Web,
        ["TEL"] = StandardEntryClass.Tel,
        ["CTX"] = StandardEntryClass.Ctx,
        ["ARC"] = StandardEntryClass.Arc,
        ["BOC"] = StandardEntryClass.Boc,
        ["POP"] = StandardEntryClass.Pop,
        ["RCK"] = StandardEntryClass.Rck,
        ["CIE"] = StandardEntryClass.Cie,
        ["COR"] = StandardEntryClass.Cor,
        [IatCode] = StandardEntryClass.Iat,
    };

    /// <summary>Maps a raw SEC code (exact, upper-case) to its enum value.</summary>
    /// <param name="code">The three-letter code.</param>
    /// <returns>The matching value, or <see cref="StandardEntryClass.Other"/>.</returns>
    public static StandardEntryClass FromCode(string? code) =>
        code is not null && ByCode.TryGetValue(code, out var value) ? value : StandardEntryClass.Other;

    /// <summary>Returns the three-letter code for a named class.</summary>
    /// <param name="value">The class.</param>
    /// <returns>The code, or null for <see cref="StandardEntryClass.Other"/>.</returns>
    public static string? ToCode(StandardEntryClass value)
    {
        foreach (var pair in ByCode)
        {
            if (pair.Value == value)
            {
                return pair.Key;
            }
        }

        return null;
    }
}
