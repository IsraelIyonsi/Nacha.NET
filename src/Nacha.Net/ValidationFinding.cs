namespace Nacha;

/// <summary>One validation or structural problem, with a stable code and a location.</summary>
/// <param name="Code">The rule that produced the finding.</param>
/// <param name="Message">A human-readable description including expected and actual values.</param>
/// <param name="BatchIndex">The 0-based batch index, or null for file-level findings.</param>
/// <param name="EntryIndex">The 0-based entry index within the batch, or null for batch or file level findings.</param>
/// <param name="RecordNumber">The 1-based record number for structural findings, otherwise null.</param>
public sealed record ValidationFinding(
    NachaErrorCode Code,
    string Message,
    int? BatchIndex = null,
    int? EntryIndex = null,
    int? RecordNumber = null);
