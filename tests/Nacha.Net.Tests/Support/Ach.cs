using System.Text;

namespace Nacha.Tests.Support;

/// <summary>Independent record builders written straight from the spec field order (no shared layout code with the library).</summary>
internal static class Ach
{
    public const int RecordLength = 94;

    public static string A(string value, int width) => value.PadRight(width);

    public static string N(long value, int width) => value.ToString(System.Globalization.CultureInfo.InvariantCulture).PadLeft(width, '0');

    public static int CheckDigit(string routing8)
    {
        int[] weights = { 3, 7, 1, 3, 7, 1, 3, 7 };
        var sum = 0;
        for (var i = 0; i < 8; i++)
        {
            sum += (routing8[i] - '0') * weights[i];
        }

        return (10 - (sum % 10)) % 10;
    }

    public static string FileHeader(
        string destination = "091000019",
        string origin = "1234567890",
        string date = "261015",
        string time = "0930",
        char modifier = 'A',
        string destinationName = "FIRST NATIONAL BANK",
        string originName = "ACME PAYROLL CO",
        string reference = "REF00001") =>
        "1" + "01" + " " + destination + origin + date + time + modifier + "094" + "10" + "1"
        + A(destinationName, 23) + A(originName, 23) + A(reference, 8);

    public static string BatchHeader(
        int serviceClass = 220,
        string company = "ACME PAYROLL CO",
        string discretionary = "",
        string companyId = "1234567890",
        string sec = "PPD",
        string description = "PAYROLL",
        string descriptiveDate = "",
        string effective = "261016",
        string settlement = "",
        char status = '1',
        string odfi = "12345678",
        int batchNumber = 1) =>
        "5" + serviceClass + A(company, 16) + A(discretionary, 20) + A(companyId, 10) + sec + A(description, 10)
        + A(descriptiveDate, 6) + effective + A(settlement, 3) + status + odfi + N(batchNumber, 7);

    public static string Entry(
        int code,
        string routing8,
        string account,
        long cents,
        string id,
        string name,
        int indicator,
        string trace,
        char? checkDigit = null,
        string discretionary = "") =>
        "6" + code + routing8 + (checkDigit ?? (char)('0' + CheckDigit(routing8))) + A(account, 17) + N(cents, 10)
        + A(id, 15) + A(name, 22) + A(discretionary, 2) + indicator + trace;

    public static string Addenda05(string info, int sequence, int entrySequence) =>
        "705" + A(info, 80) + N(sequence, 4) + N(entrySequence, 7);

    public static string Addenda99(string reason, string originalTrace, string originalRdfi, string info, string trace, string deathDate = "") =>
        "799" + reason + originalTrace + A(deathDate, 6) + originalRdfi + A(info, 44) + trace;

    public static string Addenda98(string originalTrace, string originalRdfi, string code, string data, string trace) =>
        "798" + originalTrace + A(string.Empty, 6) + originalRdfi + code + A(data, 29) + A(string.Empty, 15) + trace;

    public static string BatchControl(int serviceClass, int count, long hash, long debit, long credit, string companyId, string odfi, int batchNumber, string mac = "") =>
        "8" + serviceClass + N(count, 6) + N(hash, 10) + N(debit, 12) + N(credit, 12) + A(companyId, 10) + A(mac, 19)
        + A(string.Empty, 6) + odfi + N(batchNumber, 7);

    public static string FileControl(int batches, int blocks, int count, long hash, long debit, long credit) =>
        "9" + N(batches, 6) + N(blocks, 6) + N(count, 8) + N(hash, 10) + N(debit, 12) + N(credit, 12) + A(string.Empty, 39);

    public static string Filler() => new('9', RecordLength);

    public static string Join(IEnumerable<string> records, string newline = "\n") =>
        string.Concat(records.Select(r => r + newline));

    public static string Normalize(string text) => text.Replace("\r\n", "\n", StringComparison.Ordinal);

    public static string[] Lines(string text) =>
        Normalize(text).Split('\n', StringSplitOptions.RemoveEmptyEntries);

    public static string Tamper(string text, int line, int start, string replacement)
    {
        var lines = Lines(text);
        var record = lines[line];
        lines[line] = record[..start] + replacement + record[(start + replacement.Length)..];
        return Join(lines);
    }

    public static string DropLine(string text, int line)
    {
        var lines = Lines(text).ToList();
        lines.RemoveAt(line);
        return Join(lines);
    }

    public static string InsertLine(string text, int line, string record)
    {
        var lines = Lines(text).ToList();
        lines.Insert(line, record);
        return Join(lines);
    }

    public static byte[] Ascii(string text) => Encoding.ASCII.GetBytes(text);
}

internal static class Fixtures
{
    public static string Read(string name) =>
        Ach.Normalize(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", name)));

    public static readonly string[] AllFiles =
    {
        "ppd-credits.ach", "ccd-debits.ach", "web.ach", "mixed-batch.ach", "multi-batch.ach", "returns.ach", "noc.ach",
    };

    public static IEnumerable<object[]> AllFileData() => AllFiles.Select(f => new object[] { f });
}
