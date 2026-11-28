namespace Nacha;

/// <summary>Thrown when the input is structurally not a NACHA file, with the record number and field where parsing failed.</summary>
public sealed class NachaParseException : FormatException
{
    /// <summary>Creates an exception pointing at a record, and optionally a field.</summary>
    /// <param name="code">The error code.</param>
    /// <param name="message">The error description.</param>
    /// <param name="recordNumber">The 1-based record number, or 0 when no single record applies.</param>
    /// <param name="fieldName">The field being parsed, or null.</param>
    public NachaParseException(NachaErrorCode code, string message, int recordNumber, string? fieldName = null)
        : base(FormatMessage(message, recordNumber, fieldName))
    {
        Code = code;
        RecordNumber = recordNumber;
        FieldName = fieldName;
    }

    /// <summary>The stable error code.</summary>
    public NachaErrorCode Code { get; }

    /// <summary>The 1-based record number, or 0 when unknown.</summary>
    public int RecordNumber { get; }

    /// <summary>The field being parsed when the error occurred, or null.</summary>
    public string? FieldName { get; }

    private static string FormatMessage(string message, int recordNumber, string? fieldName) =>
        fieldName is null
            ? $"{message} (record {recordNumber})"
            : $"{message} (record {recordNumber}, field {fieldName})";
}
