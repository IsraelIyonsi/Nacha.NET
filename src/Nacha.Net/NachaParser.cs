using Nacha.Internal;

namespace Nacha;

/// <summary>Parses NACHA ACH files (fixed 94-character records) into a typed tree.</summary>
public static class NachaParser
{
    /// <summary>Parses a NACHA file. Throws on any structural problem; control totals are not checked, see <see cref="NachaValidator"/>.</summary>
    /// <param name="text">The file text, with LF or CRLF line endings, or the records-only form with no line endings.</param>
    /// <returns>The parsed file.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> is null.</exception>
    /// <exception cref="NachaParseException">The input is structurally invalid, or contains an IAT batch.</exception>
    public static NachaFile Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return NachaReader.Read(text);
    }

    /// <summary>Parses a NACHA file from ASCII bytes. A UTF-8 byte order mark is ignored; any other non-ASCII byte is rejected.</summary>
    /// <param name="data">The file bytes.</param>
    /// <returns>The parsed file.</returns>
    /// <exception cref="NachaParseException">The input is structurally invalid, or contains an IAT batch.</exception>
    public static NachaFile Parse(ReadOnlySpan<byte> data) => NachaReader.Read(RecordSplitter.DecodeAscii(data));

    /// <summary>Parses a NACHA file from a stream, reading it to the end. The stream is not closed.</summary>
    /// <param name="stream">A readable stream.</param>
    /// <returns>The parsed file.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="stream"/> is null.</exception>
    /// <exception cref="NachaParseException">The input is structurally invalid, or contains an IAT batch.</exception>
    public static NachaFile Parse(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        return Parse(buffer.GetBuffer().AsSpan(0, (int)buffer.Length));
    }

    /// <summary>Parses text and validates it, never throwing for bad content.</summary>
    /// <param name="text">The file text.</param>
    /// <param name="file">The parsed file, or null on structural failure.</param>
    /// <param name="report">The validation findings, or the single structural finding on failure.</param>
    /// <returns>True when the file was structurally parsed (check <see cref="ValidationReport.IsValid"/> for rule findings).</returns>
    public static bool TryParse(string? text, out NachaFile? file, out ValidationReport report) =>
        TryRun(text is null ? null : () => Parse(text), out file, out report);

    /// <summary>Parses bytes and validates them, never throwing for bad content.</summary>
    /// <param name="data">The file bytes.</param>
    /// <param name="file">The parsed file, or null on structural failure.</param>
    /// <param name="report">The validation findings, or the single structural finding on failure.</param>
    /// <returns>True when the file was structurally parsed (check <see cref="ValidationReport.IsValid"/> for rule findings).</returns>
    public static bool TryParse(ReadOnlySpan<byte> data, out NachaFile? file, out ValidationReport report)
    {
        try
        {
            file = Parse(data);
        }
        catch (NachaParseException ex)
        {
            file = null;
            report = FailureReport(ex);
            return false;
        }

        report = NachaValidator.Validate(file);
        return true;
    }

    /// <summary>Parses a stream and validates it, never throwing for bad content.</summary>
    /// <param name="stream">A readable stream.</param>
    /// <param name="file">The parsed file, or null on structural failure.</param>
    /// <param name="report">The validation findings, or the single structural finding on failure.</param>
    /// <returns>True when the file was structurally parsed (check <see cref="ValidationReport.IsValid"/> for rule findings).</returns>
    public static bool TryParse(Stream? stream, out NachaFile? file, out ValidationReport report) =>
        TryRun(stream is null ? null : () => Parse(stream), out file, out report);

    private static bool TryRun(Func<NachaFile>? parse, out NachaFile? file, out ValidationReport report)
    {
        if (parse is null)
        {
            file = null;
            report = FailureReport(new NachaParseException(NachaErrorCode.EmptyInput, "The input is null", 0));
            return false;
        }

        try
        {
            file = parse();
        }
        catch (NachaParseException ex)
        {
            file = null;
            report = FailureReport(ex);
            return false;
        }

        report = NachaValidator.Validate(file);
        return true;
    }

    private static ValidationReport FailureReport(NachaParseException ex) =>
        new(new[] { new ValidationFinding(ex.Code, ex.Message, RecordNumber: ex.RecordNumber) });
}
