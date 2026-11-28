using Nacha.Tests.Support;

namespace Nacha.Tests.RoundTrip;

public class RoundTripTests
{
    public static IEnumerable<object[]> Files => Fixtures.AllFileData();

    [Theory]
    [MemberData(nameof(Files))]
    public void WriteOfParse_EqualsInput_ByteExact(string fixture)
    {
        var text = Fixtures.Read(fixture);

        var written = NachaWriter.Write(NachaParser.Parse(text));

        Assert.Equal(text, written);
        Assert.Equal(0, written.Length % 95);
        Assert.All(Ach.Lines(written), r => Assert.Equal(94, r.Length));
    }

    [Theory]
    [MemberData(nameof(Files))]
    public void CrLfInput_NormalizesToSameRecords(string fixture)
    {
        var text = Fixtures.Read(fixture);
        var crlf = text.Replace("\n", "\r\n", StringComparison.Ordinal);

        var file = NachaParser.Parse(crlf);

        Assert.Equal(text, Ach.Normalize(NachaWriter.Write(file)));
        Assert.Equal(crlf, NachaWriter.Write(file, new NachaWriterOptions { LineEnding = NachaLineEnding.CrLf }));
    }

    [Theory]
    [MemberData(nameof(Files))]
    public void RecordsOnlyForm_RoundTrips(string fixture)
    {
        var text = Fixtures.Read(fixture);
        var recordsOnly = text.Replace("\n", string.Empty, StringComparison.Ordinal);

        var file = NachaParser.Parse(recordsOnly);

        Assert.Equal(recordsOnly, NachaWriter.Write(file, new NachaWriterOptions { LineEnding = NachaLineEnding.None }));
        Assert.Equal(text, NachaWriter.Write(file));
    }

    [Theory]
    [MemberData(nameof(Files))]
    public void NoTrailingNewline_Parses_AndWriterCanOmitIt(string fixture)
    {
        var text = Fixtures.Read(fixture);
        var trimmed = text.TrimEnd('\n');

        var file = NachaParser.Parse(trimmed);

        Assert.Equal(trimmed, NachaWriter.Write(file, new NachaWriterOptions { TerminateLastRecord = false }));
        Assert.Equal(text, NachaWriter.Write(file));
    }

    [Theory]
    [MemberData(nameof(Files))]
    public void BytesAndStreamPaths_RoundTrip(string fixture)
    {
        var text = Fixtures.Read(fixture);
        var bytes = Ach.Ascii(text);

        var fromBytes = NachaParser.Parse(bytes);
        using var stream = new MemoryStream(bytes);
        var fromStream = NachaParser.Parse(stream);

        Assert.Equal(bytes, NachaWriter.WriteBytes(fromBytes));
        Assert.Equal(bytes, NachaWriter.WriteBytes(fromStream));
        Assert.Equal(text, NachaWriter.Write(fromStream));
    }

    [Theory]
    [MemberData(nameof(Files))]
    public void WriteIsIdempotent_AndParsedModelsAreEqual(string fixture)
    {
        var first = NachaParser.Parse(Fixtures.Read(fixture));
        var text = NachaWriter.Write(first);
        var second = NachaParser.Parse(text);

        Assert.Equal(text, NachaWriter.Write(second));
        Assert.Equal(first.Header, second.Header);
        Assert.Equal(first.Control, second.Control);
        Assert.Equal(first.Batches.Select(b => b.Header), second.Batches.Select(b => b.Header));
        Assert.Equal(first.Batches.Select(b => b.Control), second.Batches.Select(b => b.Control));
    }

    [Theory]
    [MemberData(nameof(Files))]
    public void WriterRecomputesControls_MutationCheck(string fixture)
    {
        var text = Fixtures.Read(fixture);
        var lines = Ach.Lines(text);
        var batchControlLine = Array.FindIndex(lines, l => l[0] == '8');
        var tampered = Ach.Tamper(text, batchControlLine, 20, "000000999999");

        var file = NachaParser.Parse(tampered);
        var rewritten = NachaWriter.Write(file);

        Assert.NotEqual(tampered, rewritten);
        Assert.Equal(text, rewritten);
        Assert.Equal(999999L, file.Batches[0].Control.TotalDebitCents);
    }

    [Fact]
    public void JustificationEdgeCases_RoundTripExactly()
    {
        var trace1 = "12345678" + "0000001";
        var trace2 = "12345678" + "0000002";
        var records = new[]
        {
            Ach.FileHeader(),
            Ach.BatchHeader(serviceClass: 200),
            Ach.Entry(22, "12104288", "ABCDEFGHIJKLMNOPQ", 9999999999L, "  LEAD  X", "jane o'neil-smith #1", 0, trace1, discretionary: "ZZ"),
            Ach.Entry(27, "32227162", "  42", 1, "ABCDEFGHIJKLMNO", "ABCDEFGHIJKLMNOPQRSTUV", 0, trace2, discretionary: "x"),
            Ach.BatchControl(200, 2, 44331450, 1, 9999999999L, "1234567890", "12345678", 1),
            Ach.FileControl(1, 1, 2, 44331450, 1, 9999999999L),
            Ach.Filler(), Ach.Filler(), Ach.Filler(), Ach.Filler(),
        };
        var text = Ach.Join(records);

        var file = NachaParser.Parse(text);

        Assert.Equal(text, NachaWriter.Write(file));
        var entries = file.Batches[0].Entries;
        Assert.Equal("  LEAD  X", entries[0].IndividualIdentificationNumber);
        Assert.Equal("jane o'neil-smith #1", entries[0].IndividualName);
        Assert.Equal("ABCDEFGHIJKLMNOPQ", entries[0].DfiAccountNumber);
        Assert.Equal(9999999999L, entries[0].AmountCents);
        Assert.Equal(99999999.99m, entries[0].Amount);
        Assert.Equal("  42", entries[1].DfiAccountNumber);
        Assert.Equal("ABCDEFGHIJKLMNOPQRSTUV", entries[1].IndividualName);
        Assert.Equal("x", entries[1].DiscretionaryData);
        Assert.True(NachaValidator.Validate(file).IsValid);
    }

    [Fact]
    public void BlankAndFullWidthHeaderFields_RoundTrip()
    {
        var records = new[]
        {
            Ach.FileHeader(destination: "091000019", origin: "1234567890", date: "991231", time: "2359", modifier: '9',
                destinationName: "ABCDEFGHIJKLMNOPQRSTUVW", originName: "12345678901234567890123", reference: "ABCDEFGH"),
            Ach.FileControl(0, 1, 0, 0, 0, 0),
            Ach.Filler(), Ach.Filler(), Ach.Filler(), Ach.Filler(), Ach.Filler(), Ach.Filler(), Ach.Filler(), Ach.Filler(),
        };
        var text = Ach.Join(records);

        var file = NachaParser.Parse(text);

        Assert.Equal(text, NachaWriter.Write(file));
        Assert.Equal('9', file.Header.FileIdModifier);
        Assert.Equal("ABCDEFGHIJKLMNOPQRSTUVW", file.Header.ImmediateDestinationName);
        Assert.Equal("12345678901234567890123", file.Header.ImmediateOriginName);
        Assert.Equal("ABCDEFGH", file.Header.ReferenceCode);
    }

    [Fact]
    public void MessageAuthenticationCodeAndSettlementDate_RoundTrip()
    {
        var text = Fixtures.Read("web.ach");
        var lines = Ach.Lines(text);
        var batchHeader = Array.FindIndex(lines, l => l[0] == '5');
        var batchControl = Array.FindIndex(lines, l => l[0] == '8');
        text = Ach.Tamper(text, batchHeader, 75, "289");
        text = Ach.Tamper(text, batchControl, 54, "MAC1234567890123456");

        var file = NachaParser.Parse(text);

        Assert.Equal("289", file.Batches[0].Header.SettlementDate);
        Assert.Equal("MAC1234567890123456", file.Batches[0].Control.MessageAuthenticationCode);
        Assert.Equal(text, NachaWriter.Write(file));
    }
}
