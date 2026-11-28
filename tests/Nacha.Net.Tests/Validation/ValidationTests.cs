using Nacha.Internal;
using Nacha.Tests.Support;

namespace Nacha.Tests.Validation;

public class ValidationTests
{
    private static readonly string Ppd = Fixtures.Read("ppd-credits.ach");

    public static IEnumerable<object[]> Files => Fixtures.AllFileData();

    private sealed record Expect(NachaErrorCode Code, int? Batch, int? Entry);

    private static string ApplyAll(string text, (int Line, int Start, string Value)[] edits)
    {
        foreach (var (line, start, value) in edits)
        {
            text = Ach.Tamper(text, line, start, value);
        }

        return text;
    }

    private static object[] Row(string name, (int Line, int Start, string Value)[] edits, params Expect[] expected) =>
        new object[] { name, ApplyAll(Ppd, edits), expected.Select(e => $"{e.Code}|{e.Batch}|{e.Entry}").ToArray() };

    public static IEnumerable<object[]> Tampered()
    {
        yield return Row("batch entry/addenda count", new[] { (6, 4, "000005") }, new Expect(NachaErrorCode.EntryAddendaCountMismatch, 0, null));
        yield return Row("file entry/addenda count", new[] { (7, 13, "00000005") }, new Expect(NachaErrorCode.EntryAddendaCountMismatch, null, null));
        yield return Row("batch entry hash", new[] { (6, 10, "0012340157") }, new Expect(NachaErrorCode.EntryHashMismatch, 0, null));
        yield return Row("file entry hash", new[] { (7, 21, "0012340155") }, new Expect(NachaErrorCode.EntryHashMismatch, null, null));
        yield return Row("batch total credit", new[] { (6, 32, "000000435050") }, new Expect(NachaErrorCode.TotalCreditMismatch, 0, null));
        yield return Row("batch total debit", new[] { (6, 20, "000000000001") }, new Expect(NachaErrorCode.TotalDebitMismatch, 0, null));
        yield return Row("file total credit", new[] { (7, 43, "000000435048") }, new Expect(NachaErrorCode.TotalCreditMismatch, null, null));
        yield return Row("file total debit", new[] { (7, 31, "000000000100") }, new Expect(NachaErrorCode.TotalDebitMismatch, null, null));
        yield return Row("batch count", new[] { (7, 1, "000002") }, new Expect(NachaErrorCode.BatchCountMismatch, null, null));
        yield return Row("block count", new[] { (7, 7, "000002") }, new Expect(NachaErrorCode.BlockCountMismatch, null, null));
        yield return Row("check digit", new[] { (2, 11, "8") }, new Expect(NachaErrorCode.RoutingCheckDigitInvalid, 0, 0));
        yield return Row("check digit on third entry", new[] { (5, 11, "4") }, new Expect(NachaErrorCode.RoutingCheckDigitInvalid, 0, 2));
        yield return Row(
            "routing digits changed keeps old check digit",
            new[] { (2, 3, "09100002") },
            new Expect(NachaErrorCode.RoutingCheckDigitInvalid, 0, 0),
            new Expect(NachaErrorCode.EntryHashMismatch, 0, null),
            new Expect(NachaErrorCode.EntryHashMismatch, null, null));
        yield return Row("addenda indicator 1 without addenda", new[] { (2, 78, "1") }, new Expect(NachaErrorCode.AddendaIndicatorMismatch, 0, 0));
        yield return Row("addenda present with indicator 0", new[] { (3, 78, "0") }, new Expect(NachaErrorCode.AddendaIndicatorMismatch, 0, 1));
        yield return Row("trace ODFI prefix", new[] { (2, 79, "99999999") }, new Expect(NachaErrorCode.TraceOdfiMismatch, 0, 0));
        yield return Row("control service class", new[] { (6, 1, "225") }, new Expect(NachaErrorCode.BatchControlHeaderMismatch, 0, null));
        yield return Row("control company id", new[] { (6, 44, "0000000000") }, new Expect(NachaErrorCode.BatchControlHeaderMismatch, 0, null));
        yield return Row("control ODFI", new[] { (6, 79, "12345679") }, new Expect(NachaErrorCode.BatchControlHeaderMismatch, 0, null));
        yield return Row("control batch number", new[] { (6, 87, "0000002") }, new Expect(NachaErrorCode.BatchControlHeaderMismatch, 0, null));
        yield return Row("debits only service class with credits", new[] { (1, 1, "225"), (6, 1, "225") }, new Expect(NachaErrorCode.ServiceClassMismatch, 0, null));
        yield return Row("unknown service class", new[] { (1, 1, "999"), (6, 1, "999") }, new Expect(NachaErrorCode.ServiceClassMismatch, 0, null));
        yield return Row("prenote with amount", new[] { (2, 1, "23") }, new Expect(NachaErrorCode.NonZeroAmountOnZeroEntry, 0, 0));
        yield return Row("zero-dollar code with amount", new[] { (2, 1, "24") }, new Expect(NachaErrorCode.NonZeroAmountOnZeroEntry, 0, 0));
        yield return Row(
            "unknown transaction code",
            new[] { (2, 1, "73") },
            new Expect(NachaErrorCode.UnknownTransactionCode, 0, 0),
            new Expect(NachaErrorCode.TotalCreditMismatch, 0, null),
            new Expect(NachaErrorCode.TotalCreditMismatch, null, null));
        yield return Row("addenda sequence number", new[] { (4, 83, "0002") }, new Expect(NachaErrorCode.AddendaSequenceMismatch, 0, 1));
        yield return Row("addenda entry detail sequence", new[] { (4, 87, "0000009") }, new Expect(NachaErrorCode.AddendaSequenceMismatch, 0, 1));
        yield return Row("entry swapped debit for credit", new[] { (2, 1, "27") },
            new Expect(NachaErrorCode.TotalDebitMismatch, 0, null),
            new Expect(NachaErrorCode.TotalCreditMismatch, 0, null),
            new Expect(NachaErrorCode.TotalDebitMismatch, null, null),
            new Expect(NachaErrorCode.TotalCreditMismatch, null, null),
            new Expect(NachaErrorCode.ServiceClassMismatch, 0, null));
    }

    [Theory]
    [MemberData(nameof(Tampered))]
    public void TamperedFile_ProducesExactlyTheExpectedFindings(string name, string text, string[] expected)
    {
        Assert.True(NachaParser.TryParse(text, out var file, out var report), name);
        Assert.NotNull(file);

        var actual = report.Findings.Select(f => $"{f.Code}|{f.BatchIndex}|{f.EntryIndex}").OrderBy(s => s, StringComparer.Ordinal).ToArray();
        Assert.Equal(expected.OrderBy(s => s, StringComparer.Ordinal).ToArray(), actual);
        Assert.Equal(actual, NachaValidator.Validate(file!).Findings.Select(f => $"{f.Code}|{f.BatchIndex}|{f.EntryIndex}").OrderBy(s => s, StringComparer.Ordinal).ToArray());
        Assert.False(report.IsValid);
        Assert.True(report.HasFindings);
    }

    [Theory]
    [MemberData(nameof(Files))]
    public void WellFormedFixtures_AreValid(string fixture)
    {
        var text = Fixtures.Read(fixture);

        Assert.True(NachaParser.TryParse(text, out var file, out var report));
        Assert.True(report.IsValid, string.Join("; ", report.Findings.Select(f => f.Message)));
        Assert.Empty(report.Findings);
        Assert.True(NachaValidator.Validate(file!).IsValid);
    }

    [Theory]
    [MemberData(nameof(Files))]
    public void EachRuleAlone_AcceptsWellFormedFixtures(string fixture)
    {
        var file = NachaParser.Parse(Fixtures.Read(fixture));

        foreach (var rule in ValidationRules.All)
        {
            var findings = new List<ValidationFinding>();
            rule.Check(file, findings);
            Assert.True(findings.Count == 0, $"{rule.GetType().Name} flagged {fixture}");
        }
    }

    [Fact]
    public void EveryNonStructuralCodeHasARule()
    {
        var structural = new[]
        {
            NachaErrorCode.EmptyInput, NachaErrorCode.RecordLength, NachaErrorCode.InvalidCharacter,
            NachaErrorCode.UnknownRecordType, NachaErrorCode.RecordOutOfSequence, NachaErrorCode.NonNumericField,
            NachaErrorCode.InvalidFieldValue, NachaErrorCode.MissingControl, NachaErrorCode.UnsupportedFileFormat,
            NachaErrorCode.IatNotSupported,
        };
        var covered = ValidationRules.All.SelectMany(r => r.Codes).ToHashSet();

        var expected = Enum.GetValues<NachaErrorCode>().Except(structural).ToHashSet();

        Assert.Equal(expected.OrderBy(c => c), covered.OrderBy(c => c));
        Assert.Equal(ValidationRules.All.Count, ValidationRules.All.Select(r => r.GetType()).Distinct().Count());
    }

    [Fact]
    public void RoutingCheckDigitRule_RunsAloneOnTamperedFile()
    {
        var file = NachaParser.Parse(Ach.Tamper(Ppd, 2, 11, "8"));
        var findings = new List<ValidationFinding>();

        new RoutingCheckDigitRule().Check(file, findings);

        var finding = Assert.Single(findings);
        Assert.Equal(NachaErrorCode.RoutingCheckDigitInvalid, finding.Code);
        Assert.Equal("Receiving DFI check digit is 8 but the routing number 091000018 requires 9", finding.Message);
    }

    [Fact]
    public void EntryHashRule_ReportsExpectedAndActual()
    {
        var file = NachaParser.Parse(Ach.Tamper(Ppd, 6, 10, "0012340157"));
        var findings = new List<ValidationFinding>();

        new EntryHashRule().Check(file, findings);

        var finding = Assert.Single(findings);
        Assert.Equal("Batch entry hash is 12340157 but the entries sum to 12340156", finding.Message);
    }

    [Fact]
    public void ConstructedFile_WithBadAmounts_IsFlagged()
    {
        var odfi = "12345678";
        var header = new BatchHeader { OriginatingDfiIdentification = odfi, CompanyIdentification = "1234567890", BatchNumber = 1 };
        var good = new EntryDetail { ReceivingDfiIdentification = "09100001", CheckDigit = '9', AmountCents = 100, TraceNumber = odfi + "0000001" };
        var negative = good with { AmountCents = -1, TraceNumber = odfi + "0000002" };
        var tooBig = good with { AmountCents = 10_000_000_000L, TraceNumber = odfi + "0000003" };
        var batch = new Batch(header, new[] { good, negative, tooBig });
        var file = new NachaFile(new FileHeader(), new[] { batch });

        var report = NachaValidator.Validate(file);

        var findings = report.Findings.Where(f => f.Code == NachaErrorCode.AmountOutOfRange).ToArray();
        Assert.Equal(new int?[] { 1, 2 }, findings.Select(f => f.EntryIndex).ToArray());
    }

    [Fact]
    public void ConstructedBatch_WithMalformedRouting_IsRejectedAtConstruction()
    {
        var odfi = "12345678";
        var header = new BatchHeader { OriginatingDfiIdentification = odfi, CompanyIdentification = "1234567890", BatchNumber = 1 };
        var bad = new EntryDetail { ReceivingDfiIdentification = "0910", CheckDigit = '9', AmountCents = 100, TraceNumber = odfi + "0000001" };

        Assert.Throws<NachaWriteException>(() => new Batch(header, new[] { bad }));
    }

    [Fact]
    public void ValidationReport_ContainsHelper()
    {
        var file = NachaParser.Parse(Ach.Tamper(Ppd, 7, 7, "000002"));

        var report = NachaValidator.Validate(file);

        Assert.True(report.Contains(NachaErrorCode.BlockCountMismatch));
        Assert.False(report.Contains(NachaErrorCode.EntryHashMismatch));
    }

    [Fact]
    public void ValidateNull_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => NachaValidator.Validate(null!));
    }

    [Fact]
    public void MultiBatchTamper_PointsAtTheRightBatchAndEntry()
    {
        var text = Fixtures.Read("multi-batch.ach");
        var lines = Ach.Lines(text);
        var secondBatchEntry = Array.FindIndex(lines, 4, l => l[0] == '6');
        text = Ach.Tamper(text, secondBatchEntry, 11, "0");

        Assert.True(NachaParser.TryParse(text, out _, out var report));

        var finding = Assert.Single(report.Findings);
        Assert.Equal(NachaErrorCode.RoutingCheckDigitInvalid, finding.Code);
        Assert.Equal(1, finding.BatchIndex);
        Assert.Equal(0, finding.EntryIndex);
    }

    [Fact]
    public void FileHash_IsTheSumOfBatchHashes()
    {
        var text = Fixtures.Read("multi-batch.ach");
        Assert.True(NachaParser.TryParse(text, out var file, out var report));
        Assert.True(report.IsValid);
        Assert.Equal(file!.Batches[0].Control.EntryHash + file.Batches[1].Control.EntryHash, file.Control.EntryHash);
    }
}
