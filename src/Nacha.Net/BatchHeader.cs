using Nacha.Internal;

namespace Nacha;

/// <summary>The batch header record (type 5).</summary>
public sealed record BatchHeader
{
    /// <summary>Service class code (200, 220, 225, 280); unknown codes are preserved.</summary>
    public ServiceClassCode ServiceClassCode { get; init; } = ServiceClassCode.MixedDebitsAndCredits;

    /// <summary>Originator name, up to 16 characters.</summary>
    public string CompanyName { get; init; } = string.Empty;

    /// <summary>Optional company discretionary data, up to 20 characters.</summary>
    public string CompanyDiscretionaryData { get; init; } = string.Empty;

    /// <summary>Company identification, up to 10 characters.</summary>
    public string CompanyIdentification { get; init; } = string.Empty;

    /// <summary>The raw three-letter SEC code exactly as in the file.</summary>
    public string StandardEntryClassCode { get; init; } = RecordLayout.DefaultStandardEntryClass;

    /// <summary>Company entry description, up to 10 characters.</summary>
    public string CompanyEntryDescription { get; init; } = string.Empty;

    /// <summary>Company descriptive date, up to 6 characters, free-form.</summary>
    public string CompanyDescriptiveDate { get; init; } = string.Empty;

    /// <summary>Effective entry date as YYMMDD. See <see cref="NachaDate"/>.</summary>
    public string EffectiveEntryDate { get; init; } = string.Empty;

    /// <summary>Settlement date as a three-digit Julian day; blank on origination.</summary>
    public string SettlementDate { get; init; } = string.Empty;

    /// <summary>Originator status code, normally '1'.</summary>
    public char OriginatorStatusCode { get; init; } = RecordLayout.DefaultOriginatorStatus;

    /// <summary>The eight-digit originating DFI identification.</summary>
    public string OriginatingDfiIdentification { get; init; } = string.Empty;

    /// <summary>The batch number.</summary>
    public int BatchNumber { get; init; }

    /// <summary>The SEC code as an enum; <see cref="StandardEntryClass.Other"/> when the code is not named.</summary>
    public StandardEntryClass StandardEntryClass => StandardEntryClasses.FromCode(StandardEntryClassCode);
}
