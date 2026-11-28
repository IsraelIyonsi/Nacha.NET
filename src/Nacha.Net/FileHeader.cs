using Nacha.Internal;

namespace Nacha;

/// <summary>The file header record (type 1). Text fields hold the value without trailing padding.</summary>
/// <remarks><see cref="ImmediateDestination"/> and <see cref="ImmediateOrigin"/> follow the NACHA right-justified routing convention (parsed trimmed, written right-justified), so a non-standard left-justified value would not byte-exact round-trip.</remarks>
public sealed record FileHeader
{
    /// <summary>Priority code, normally 1.</summary>
    public int PriorityCode { get; init; } = RecordLayout.DefaultPriorityCode;

    /// <summary>Immediate destination, a leading blank plus the nine-digit routing number, stored without the blank.</summary>
    public string ImmediateDestination { get; init; } = string.Empty;

    /// <summary>Immediate origin, a leading blank or digit plus the nine-digit identification, stored without a leading blank.</summary>
    public string ImmediateOrigin { get; init; } = string.Empty;

    /// <summary>File creation date as YYMMDD. See <see cref="NachaDate"/>.</summary>
    public string FileCreationDate { get; init; } = string.Empty;

    /// <summary>File creation time as HHMM, or empty.</summary>
    public string FileCreationTime { get; init; } = string.Empty;

    /// <summary>File ID modifier, A-Z or 0-9, distinguishing files created on the same day.</summary>
    public char FileIdModifier { get; init; } = RecordLayout.DefaultFileIdModifier;

    /// <summary>Record size, always 94.</summary>
    public int RecordSize { get; init; } = RecordLayout.FileRecordSize;

    /// <summary>Blocking factor, always 10.</summary>
    public int BlockingFactor { get; init; } = RecordLayout.BlockingFactor;

    /// <summary>Format code, always 1.</summary>
    public int FormatCode { get; init; } = RecordLayout.FileFormatCode;

    /// <summary>Name of the receiving bank.</summary>
    public string ImmediateDestinationName { get; init; } = string.Empty;

    /// <summary>Name of the sending party.</summary>
    public string ImmediateOriginName { get; init; } = string.Empty;

    /// <summary>Optional reference code.</summary>
    public string ReferenceCode { get; init; } = string.Empty;
}
