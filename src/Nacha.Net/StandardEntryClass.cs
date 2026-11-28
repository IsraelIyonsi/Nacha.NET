namespace Nacha;

/// <summary>Standard entry class (SEC) of a batch. The raw three-letter code is always preserved on <see cref="BatchHeader.StandardEntryClassCode"/>.</summary>
/// <remarks>The code is preserved verbatim but not validated against an allowlist. Only the IAT layout is specially handled (rejected in this version); other or unknown codes parse with the standard entry layout and surface as <see cref="Other"/> with the raw code retained.</remarks>
public enum StandardEntryClass
{
    /// <summary>A code this library does not name.</summary>
    Other = 0,

    /// <summary>Prearranged payment and deposit.</summary>
    Ppd,

    /// <summary>Corporate credit or debit.</summary>
    Ccd,

    /// <summary>Internet-initiated entry.</summary>
    Web,

    /// <summary>Telephone-initiated entry.</summary>
    Tel,

    /// <summary>Corporate trade exchange.</summary>
    Ctx,

    /// <summary>Accounts receivable entry.</summary>
    Arc,

    /// <summary>Back office conversion.</summary>
    Boc,

    /// <summary>Point of purchase.</summary>
    Pop,

    /// <summary>Re-presented check entry.</summary>
    Rck,

    /// <summary>Customer-initiated entry.</summary>
    Cie,

    /// <summary>Notification of change (COR) batch.</summary>
    Cor,

    /// <summary>International ACH transaction. Not supported by this version.</summary>
    Iat,
}
