using Nacha.Tests.Support;

namespace Nacha.Tests.Parsing;

public class ParseErrorTests
{
    private static readonly string Ppd = Fixtures.Read("ppd-credits.ach");

    private static string[] Rec() => Ach.Lines(Ppd);

    private static string Build(Action<List<string>> edit)
    {
        var lines = Rec().ToList();
        edit(lines);
        return string.Join("\n", lines) + "\n";
    }

    public static IEnumerable<object[]> Cases()
    {
        yield return Case("short record", Build(l => l[2] = l[2][..93]), NachaErrorCode.RecordLength, 3, "93");
        yield return Case("long record", Build(l => l[2] += "X"), NachaErrorCode.RecordLength, 3, "95");
        yield return Case("blank line in the middle", Build(l => l.Insert(3, string.Empty)), NachaErrorCode.RecordLength, 4, "0");
        yield return Case("whitespace line", Build(l => l.Insert(3, " ")), NachaErrorCode.RecordLength, 4, "1");
        yield return Case("unknown type X", Build(l => l[2] = "X" + l[2][1..]), NachaErrorCode.UnknownRecordType, 3, "'X'");
        yield return Case("unknown type 0", Build(l => l[4] = "0" + l[4][1..]), NachaErrorCode.UnknownRecordType, 5, "'0'");
        yield return Case("unknown type 4", Build(l => l[5] = "4" + l[5][1..]), NachaErrorCode.UnknownRecordType, 6, "'4'");
        yield return Case("lowercase type", Build(l => l[1] = "p" + l[1][1..]), NachaErrorCode.UnknownRecordType, 2, "'p'");
        yield return Case("non-numeric amount", Build(l => l[2] = l[2][..29] + "00001A0000" + l[2][39..]), NachaErrorCode.NonNumericField, 3, "Amount");
        yield return Case("space in amount", Build(l => l[2] = l[2][..29] + " 000150000" + l[2][39..]), NachaErrorCode.NonNumericField, 3, "Amount");
        yield return Case("signed amount", Build(l => l[2] = l[2][..29] + "-000150000" + l[2][39..]), NachaErrorCode.NonNumericField, 3, "Amount");
        yield return Case("non-numeric transaction code", Build(l => l[2] = l[2][..1] + "2X" + l[2][3..]), NachaErrorCode.NonNumericField, 3, "Transaction Code");
        yield return Case("non-numeric routing", Build(l => l[3] = l[3][..3] + "0210O002" + l[3][11..]), NachaErrorCode.NonNumericField, 4, "Receiving DFI Identification");
        yield return Case("non-numeric check digit", Build(l => l[3] = l[3][..11] + "X" + l[3][12..]), NachaErrorCode.NonNumericField, 4, "Check Digit");
        yield return Case("non-numeric trace", Build(l => l[3] = l[3][..79] + "12345678000000A" ), NachaErrorCode.NonNumericField, 4, "Trace Number");
        yield return Case("non-numeric service class", Build(l => l[1] = l[1][..1] + "2A0" + l[1][4..]), NachaErrorCode.NonNumericField, 2, "Service Class Code");
        yield return Case("non-numeric ODFI", Build(l => l[1] = l[1][..79] + "1234567X" + l[1][87..]), NachaErrorCode.NonNumericField, 2, "Originating DFI Identification");
        yield return Case("non-numeric batch number", Build(l => l[1] = l[1][..87] + "000000X"), NachaErrorCode.NonNumericField, 2, "Batch Number");
        yield return Case("non-numeric priority", Build(l => l[0] = l[0][..1] + "0X" + l[0][3..]), NachaErrorCode.NonNumericField, 1, "Priority Code");
        yield return Case("non-numeric batch control hash", Build(l => l[6] = l[6][..10] + "123401560X" + l[6][20..]), NachaErrorCode.NonNumericField, 7, "Entry Hash");
        yield return Case("non-numeric file control batch count", Build(l => l[7] = l[7][..1] + "00000X" + l[7][7..]), NachaErrorCode.NonNumericField, 8, "Batch Count");
        yield return Case("non-numeric addenda sequence", Build(l => l[4] = l[4][..83] + "00A1" + l[4][87..]), NachaErrorCode.NonNumericField, 5, "Addenda Sequence Number");
        yield return Case("bad addenda indicator", Build(l => l[2] = l[2][..78] + "X" + l[2][79..]), NachaErrorCode.InvalidFieldValue, 3, "Addenda Record Indicator");
        yield return Case("addenda indicator 2", Build(l => l[2] = l[2][..78] + "2" + l[2][79..]), NachaErrorCode.InvalidFieldValue, 3, "Addenda Record Indicator");
        yield return Case("batch without control", Build(l => l.RemoveAt(6)), NachaErrorCode.MissingControl, 7, "batch");
        yield return Case("file without control", Build(l => l.RemoveRange(7, 3)), NachaErrorCode.MissingControl, 7, "file control");
        yield return Case("batch open at end of input", Build(l => l.RemoveRange(6, 4)), NachaErrorCode.MissingControl, 6, "batch");
        yield return Case("file header only", Build(l => l.RemoveRange(1, 9)), NachaErrorCode.MissingControl, 1, "file control");
        yield return Case("missing file header", Build(l => l.RemoveAt(0)), NachaErrorCode.RecordOutOfSequence, 1, "file header");
        yield return Case("entry before batch header", Build(l => l.RemoveAt(1)), NachaErrorCode.RecordOutOfSequence, 2, "entry detail");
        yield return Case("addenda right after batch header", Build(l => l.Insert(2, l[4])), NachaErrorCode.RecordOutOfSequence, 3, "addenda");
        yield return Case("addenda before any batch", Build(l => l.Insert(1, l[4])), NachaErrorCode.RecordOutOfSequence, 2, "addenda");
        yield return Case("duplicate file header", Build(l => l.Insert(1, l[0])), NachaErrorCode.RecordOutOfSequence, 2, "file header");
        yield return Case("batch header inside batch", Build(l => l.Insert(3, l[1])), NachaErrorCode.RecordOutOfSequence, 4, "batch header");
        yield return Case("batch control without batch", Build(l => l.Insert(1, l[6])), NachaErrorCode.RecordOutOfSequence, 2, "batch control");
        yield return Case("entry after file control", Build(l => l.Insert(8, l[2])), NachaErrorCode.RecordOutOfSequence, 9, "after the file control");
        yield return Case("second file control", Build(l => l.Insert(8, l[7])), NachaErrorCode.RecordOutOfSequence, 9, "after the file control");
        yield return Case("partial filler", Build(l => l[8] = new string('9', 93) + "8"), NachaErrorCode.RecordOutOfSequence, 9, "filler");
        yield return Case("record size 095", Build(l => l[0] = l[0][..34] + "095" + l[0][37..]), NachaErrorCode.UnsupportedFileFormat, 1, "Record Size");
        yield return Case("blocking factor 12", Build(l => l[0] = l[0][..37] + "12" + l[0][39..]), NachaErrorCode.UnsupportedFileFormat, 1, "Blocking Factor");
        yield return Case("format code 2", Build(l => l[0] = l[0][..39] + "2" + l[0][40..]), NachaErrorCode.UnsupportedFileFormat, 1, "Format Code");
        yield return Case("IAT batch", Build(l => l[1] = l[1][..50] + "IAT" + l[1][53..]), NachaErrorCode.IatNotSupported, 2, "IAT batches are not supported in this version");
        yield return Case("IAT batch with garbage layout", Build(l => l[1] = "5" + new string('Z', 49) + "IAT" + new string('Y', 41)), NachaErrorCode.IatNotSupported, 2, "IAT");
        yield return Case("non-ascii character", Build(l => l[2] = l[2][..54] + "J\u00E9NE" + l[2][58..]), NachaErrorCode.InvalidCharacter, 3, "character");
        yield return Case("tab character", Build(l => l[2] = l[2][..54] + "\t" + l[2][55..]), NachaErrorCode.InvalidCharacter, 3, "character");
        yield return Case("em dash", Build(l => l[1] = l[1][..4] + "\u2014" + l[1][5..]), NachaErrorCode.InvalidCharacter, 2, "character");
    }

    private static object[] Case(string name, string text, NachaErrorCode code, int record, string fragment) =>
        new object[] { name, text, code, record, fragment };

    [Theory]
    [MemberData(nameof(Cases))]
    public void Parse_FailsLoud_WithCodeRecordAndMessage(string name, string text, NachaErrorCode code, int record, string fragment)
    {
        var ex = Assert.Throws<NachaParseException>(() => NachaParser.Parse(text));

        Assert.True(code == ex.Code, $"{name}: expected {code} but got {ex.Code}: {ex.Message}");
        Assert.True(record == ex.RecordNumber, $"{name}: expected record {record} but got {ex.RecordNumber}: {ex.Message}");
        Assert.Contains(fragment, ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains($"record {record}", ex.Message, StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void TryParse_ReturnsFalse_WithMatchingFinding(string name, string text, NachaErrorCode code, int record, string fragment)
    {
        var ok = NachaParser.TryParse(text, out var file, out var report);

        Assert.False(ok, name);
        Assert.Null(file);
        var finding = Assert.Single(report.Findings);
        Assert.Equal(code, finding.Code);
        Assert.Equal(record, finding.RecordNumber);
        Assert.Contains(fragment, finding.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("")]
    [InlineData("\n")]
    [InlineData("\n\n\n")]
    [InlineData("\r\n")]
    public void EmptyInput_Fails(string text)
    {
        var ex = Assert.Throws<NachaParseException>(() => NachaParser.Parse(text));

        Assert.Equal(NachaErrorCode.EmptyInput, ex.Code);
    }

    [Fact]
    public void RecordsOnlyForm_WithPartialLastRecord_FailsOnThatRecord()
    {
        var text = Ppd.Replace("\n", string.Empty, StringComparison.Ordinal);
        text = text[..^1];

        var ex = Assert.Throws<NachaParseException>(() => NachaParser.Parse(text));

        Assert.Equal(NachaErrorCode.RecordLength, ex.Code);
        Assert.Equal(10, ex.RecordNumber);
    }

    [Fact]
    public void LoneCarriageReturn_IsNotAnAcceptedLineEnding()
    {
        var text = Ppd.Replace("\n", "\r", StringComparison.Ordinal);

        var ex = Assert.Throws<NachaParseException>(() => NachaParser.Parse(text));

        Assert.Equal(NachaErrorCode.RecordLength, ex.Code);
    }

    [Fact]
    public void NonAsciiBytes_AreRejected_WithRecordNumber()
    {
        var bytes = Ach.Ascii(Ppd);
        var offset = (95 * 2) + 60;
        bytes[offset] = 0xC3;

        var ex = Assert.Throws<NachaParseException>(() => NachaParser.Parse(bytes));

        Assert.Equal(NachaErrorCode.InvalidCharacter, ex.Code);
        Assert.Equal(3, ex.RecordNumber);
    }

    [Fact]
    public void Utf8Bom_IsIgnored()
    {
        var bytes = new byte[] { 0xEF, 0xBB, 0xBF }.Concat(Ach.Ascii(Ppd)).ToArray();

        var file = NachaParser.Parse(bytes);

        Assert.Equal(12340156L, file.Control.EntryHash);
        Assert.Equal(Ppd, NachaWriter.Write(NachaParser.Parse("\uFEFF" + Ppd)));
    }

    [Fact]
    public void NullArguments_AreRejected()
    {
        Assert.Throws<ArgumentNullException>(() => NachaParser.Parse((string)null!));
        Assert.Throws<ArgumentNullException>(() => NachaParser.Parse((Stream)null!));
        Assert.False(NachaParser.TryParse((string?)null, out var file, out var report));
        Assert.Null(file);
        Assert.Equal(NachaErrorCode.EmptyInput, Assert.Single(report.Findings).Code);
        Assert.False(NachaParser.TryParse((Stream?)null, out file, out report));
        Assert.Equal(NachaErrorCode.EmptyInput, Assert.Single(report.Findings).Code);
    }

    [Fact]
    public void ControlMismatches_DoNotThrow_TheyAreValidationFindings()
    {
        var text = Ach.Tamper(Ppd, 7, 13, "00000099");

        var file = NachaParser.Parse(text);

        Assert.Equal(99, file.Control.EntryAddendaCount);
    }

    [Fact]
    public void ExceptionMessage_NamesRecordAndField()
    {
        var text = Build(l => l[2] = l[2][..29] + "00001A0000" + l[2][39..]);

        var ex = Assert.Throws<NachaParseException>(() => NachaParser.Parse(text));

        Assert.Equal("Amount", ex.FieldName);
        Assert.Equal(3, ex.RecordNumber);
        Assert.Equal("Field must be digits only, found '00001A0000' (record 3, field Amount)", ex.Message);
    }

    [Fact]
    public void ErrorNeverSynthesizesAFile()
    {
        var text = Build(l => l[2] = l[2][..93]);

        Assert.False(NachaParser.TryParse(text, out var file, out _));
        Assert.Null(file);
    }
}
