using System.Text;
using Nacha.Internal;

namespace Nacha;

/// <summary>Line terminator placed between records when writing.</summary>
public enum NachaLineEnding
{
    /// <summary>A single line feed.</summary>
    Lf,

    /// <summary>Carriage return and line feed.</summary>
    CrLf,

    /// <summary>No separator; records are concatenated (the records-only form).</summary>
    None,
}

/// <summary>Formatting choices for <see cref="NachaWriter"/>.</summary>
public sealed class NachaWriterOptions
{
    /// <summary>The line terminator. Defaults to <see cref="NachaLineEnding.Lf"/>.</summary>
    public NachaLineEnding LineEnding { get; init; } = NachaLineEnding.Lf;

    /// <summary>Whether the last record is also followed by the line terminator. Defaults to true. Ignored for <see cref="NachaLineEnding.None"/>.</summary>
    public bool TerminateLastRecord { get; init; } = true;
}

/// <summary>Writes a <see cref="NachaFile"/> as fixed-width 94-character records, recomputing every control field.</summary>
public static class NachaWriter
{
    private static readonly NachaWriterOptions DefaultOptions = new();

    /// <summary>Writes the file with default options (LF line endings, terminated).</summary>
    /// <param name="file">The file to write.</param>
    /// <returns>The file text.</returns>
    /// <exception cref="NachaWriteException">A value does not fit its field, is not printable ASCII, or cannot be totalled.</exception>
    public static string Write(NachaFile file) => Write(file, DefaultOptions);

    /// <summary>Writes the file. Counts, entry hash, totals, block count and filler are recomputed from the entries; stored control values are ignored except the message authentication code.</summary>
    /// <param name="file">The file to write.</param>
    /// <param name="options">Formatting options.</param>
    /// <returns>The file text.</returns>
    /// <exception cref="NachaWriteException">A value does not fit its field, is not printable ASCII, or cannot be totalled.</exception>
    public static string Write(NachaFile file, NachaWriterOptions options)
    {
        ArgumentNullException.ThrowIfNull(file);
        ArgumentNullException.ThrowIfNull(options);
        var records = RecordWriter.Build(file);
        var separator = options.LineEnding switch
        {
            NachaLineEnding.Lf => "\n",
            NachaLineEnding.CrLf => "\r\n",
            _ => string.Empty,
        };
        var builder = new StringBuilder(records.Count * (RecordLayout.RecordLength + separator.Length));
        for (var i = 0; i < records.Count; i++)
        {
            builder.Append(records[i]);
            if (i < records.Count - 1 || options.TerminateLastRecord)
            {
                builder.Append(separator);
            }
        }

        return builder.ToString();
    }

    /// <summary>Writes the file as ASCII bytes with default options.</summary>
    /// <param name="file">The file to write.</param>
    /// <returns>The ASCII bytes.</returns>
    /// <exception cref="NachaWriteException">A value does not fit its field, is not printable ASCII, or cannot be totalled.</exception>
    public static byte[] WriteBytes(NachaFile file) => Encoding.ASCII.GetBytes(Write(file));

    /// <summary>Writes the file as ASCII bytes.</summary>
    /// <param name="file">The file to write.</param>
    /// <param name="options">Formatting options.</param>
    /// <returns>The ASCII bytes.</returns>
    /// <exception cref="NachaWriteException">A value does not fit its field, is not printable ASCII, or cannot be totalled.</exception>
    public static byte[] WriteBytes(NachaFile file, NachaWriterOptions options) => Encoding.ASCII.GetBytes(Write(file, options));
}
