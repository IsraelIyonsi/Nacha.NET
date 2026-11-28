using System.Globalization;

namespace Nacha.Internal;

internal static class RecordSplitter
{
    private const char ByteOrderMark = '\uFEFF';
    private const char LineFeed = '\n';
    private const char CarriageReturn = '\r';
    private const byte AsciiLimit = 0x80;
    private static readonly byte[] Utf8Bom = { 0xEF, 0xBB, 0xBF };

    public static List<string> Split(string text)
    {
        if (text.Length > 0 && text[0] == ByteOrderMark)
        {
            text = text[1..];
        }

        var records = text.AsSpan().IndexOfAny(LineFeed, CarriageReturn) < 0
            ? Chunk(text)
            : SplitLines(text);

        while (records.Count > 0 && records[^1].Length == 0)
        {
            records.RemoveAt(records.Count - 1);
        }

        if (records.Count == 0)
        {
            throw new NachaParseException(NachaErrorCode.EmptyInput, "The input contains no records", 0);
        }

        for (var i = 0; i < records.Count; i++)
        {
            Validate(records[i], i + 1);
        }

        return records;
    }

    public static string DecodeAscii(ReadOnlySpan<byte> data)
    {
        if (data.StartsWith(Utf8Bom))
        {
            data = data[Utf8Bom.Length..];
        }

        var bad = data.IndexOfAnyExceptInRange((byte)0, (byte)(AsciiLimit - 1));
        if (bad >= 0)
        {
            var record = RecordNumberAt(data, bad);
            throw new NachaParseException(
                NachaErrorCode.InvalidCharacter,
                $"Record contains a non-ASCII byte 0x{data[bad].ToString("X2", CultureInfo.InvariantCulture)}",
                record);
        }

        return System.Text.Encoding.ASCII.GetString(data);
    }

    private static int RecordNumberAt(ReadOnlySpan<byte> data, int offset)
    {
        if (data.IndexOf((byte)LineFeed) < 0)
        {
            return (offset / RecordLayout.RecordLength) + 1;
        }

        return data[..offset].Count((byte)LineFeed) + 1;
    }

    private static List<string> Chunk(string text)
    {
        var records = new List<string>();
        for (var start = 0; start < text.Length; start += RecordLayout.RecordLength)
        {
            records.Add(text.Substring(start, Math.Min(RecordLayout.RecordLength, text.Length - start)));
        }

        return records;
    }

    private static List<string> SplitLines(string text)
    {
        var records = new List<string>();
        var start = 0;
        while (start <= text.Length)
        {
            var end = text.IndexOf(LineFeed, start);
            if (end < 0)
            {
                end = text.Length;
            }

            var length = end - start;
            if (length > 0 && text[end - 1] == CarriageReturn)
            {
                length--;
            }

            records.Add(text.Substring(start, length));
            start = end + 1;
        }

        return records;
    }

    private static void Validate(string record, int number)
    {
        if (record.Length != RecordLayout.RecordLength)
        {
            throw new NachaParseException(
                NachaErrorCode.RecordLength,
                $"Record must be {RecordLayout.RecordLength} characters but is {record.Length}",
                number);
        }

        for (var i = 0; i < record.Length; i++)
        {
            var c = record[i];
            if (c < RecordLayout.FirstPrintable || c > RecordLayout.LastPrintable)
            {
                throw new NachaParseException(
                    NachaErrorCode.InvalidCharacter,
                    $"Record contains a character outside printable ASCII (U+{((int)c).ToString("X4", CultureInfo.InvariantCulture)}) at position {i + 1}",
                    number);
            }
        }
    }
}
