using System.Reflection;
using Nacha.Tests.Support;

namespace Nacha.Tests.Api;

public class ApiTests
{
    private static readonly string[] ExpectedPublicTypes =
    {
        "AbaRoutingNumber", "Addenda", "AddendaTypeCode", "Batch", "BatchControl", "BatchHeader", "ChangeAddenda",
        "ChangeCodes", "EntryDetail", "EntryDirection", "FileControl", "FileHeader", "NachaAmount", "NachaDate",
        "NachaErrorCode", "NachaFile", "NachaLineEnding", "NachaParseException", "NachaParser", "NachaValidator",
        "NachaWriteException", "NachaWriter", "NachaWriterOptions", "PaymentRelatedAddenda", "RawAddenda",
        "ReturnAddenda", "ReturnReasonCategory", "ReturnReasonCodes", "ServiceClassCode", "StandardEntryClass",
        "StandardEntryClasses", "TransactionCode", "TransactionCodes", "ValidationFinding", "ValidationReport",
    };

    [Fact]
    public void PublicSurface_IsExactlyTheDocumentedTypes()
    {
        var types = typeof(NachaParser).Assembly.GetExportedTypes().Select(t => t.FullName).OrderBy(n => n, StringComparer.Ordinal).ToArray();

        Assert.Equal(ExpectedPublicTypes.Select(n => "Nacha." + n).OrderBy(n => n, StringComparer.Ordinal).ToArray(), types);
    }

    [Fact]
    public void Assembly_HasNoDependenciesBeyondTheFramework()
    {
        var references = typeof(NachaParser).Assembly.GetReferencedAssemblies().Select(a => a.Name!).ToArray();

        Assert.All(references, name => Assert.True(
            name.StartsWith("System", StringComparison.Ordinal) || name == "mscorlib" || name == "netstandard",
            $"Unexpected reference {name}"));
    }

    [Fact]
    public void Parse_StringBytesAndStream_AreEquivalent()
    {
        var text = Fixtures.Read("multi-batch.ach");

        var a = NachaParser.Parse(text);
        var b = NachaParser.Parse(Ach.Ascii(text));
        using var stream = new NonSeekableStream(Ach.Ascii(text));
        var c = NachaParser.Parse(stream);

        Assert.Equal(NachaWriter.Write(a), NachaWriter.Write(b));
        Assert.Equal(NachaWriter.Write(a), NachaWriter.Write(c));
        Assert.Equal(a.Control, c.Control);
        Assert.True(stream.CanRead);
    }

    [Fact]
    public void TryParse_Variants_ReturnTheSameResult()
    {
        var text = Fixtures.Read("ppd-credits.ach");
        using var stream = new MemoryStream(Ach.Ascii(text));

        Assert.True(NachaParser.TryParse(text, out var fromText, out var r1));
        Assert.True(NachaParser.TryParse(Ach.Ascii(text), out var fromBytes, out var r2));
        Assert.True(NachaParser.TryParse(stream, out var fromStream, out var r3));

        Assert.True(r1.IsValid && r2.IsValid && r3.IsValid);
        Assert.Equal(fromText!.Control, fromBytes!.Control);
        Assert.Equal(fromText.Control, fromStream!.Control);
    }

    [Fact]
    public void TryParse_OnStructuralFailure_NeverThrows_AndReportsCode()
    {
        var bytes = Ach.Ascii("not a nacha file at all");
        using var stream = new MemoryStream(bytes);

        Assert.False(NachaParser.TryParse(bytes, out var f1, out var r1));
        Assert.False(NachaParser.TryParse(stream, out var f2, out var r2));

        Assert.Null(f1);
        Assert.Null(f2);
        Assert.Equal(NachaErrorCode.RecordLength, Assert.Single(r1.Findings).Code);
        Assert.Equal(NachaErrorCode.RecordLength, Assert.Single(r2.Findings).Code);
    }

    [Fact]
    public void TryParse_ReportsValidationFindings_OnAStructurallyValidFile()
    {
        var text = Ach.Tamper(Fixtures.Read("ppd-credits.ach"), 6, 10, "0000000001");

        Assert.True(NachaParser.TryParse(text, out var file, out var report));

        Assert.NotNull(file);
        Assert.Equal(NachaErrorCode.EntryHashMismatch, Assert.Single(report.Findings).Code);
    }

    [Fact]
    public void Parse_ReturnsReadOnlyChildLists()
    {
        var file = NachaParser.Parse(Fixtures.Read("ppd-credits.ach"));

        Assert.IsAssignableFrom<IReadOnlyList<Batch>>(file.Batches);
        Assert.IsAssignableFrom<IReadOnlyList<EntryDetail>>(file.Batches[0].Entries);
        Assert.IsAssignableFrom<IReadOnlyList<Addenda>>(file.Batches[0].Entries[1].Addenda);
        Assert.False(file.Batches[0].Entries is List<EntryDetail>);
        Assert.False(file.Batches[0].Entries[1].Addenda is List<Addenda>);
    }

    [Fact]
    public void ExceptionTypes_AreFormatExceptionAndInvalidOperation()
    {
        Assert.IsAssignableFrom<FormatException>(new NachaParseException(NachaErrorCode.RecordLength, "x", 3));
        Assert.IsAssignableFrom<InvalidOperationException>(new NachaWriteException("x"));
        Assert.Equal("x (record 3)", new NachaParseException(NachaErrorCode.RecordLength, "x", 3).Message);
        Assert.Equal("x (record 3, field F)", new NachaParseException(NachaErrorCode.RecordLength, "x", 3, "F").Message);
    }

    [Fact]
    public void EnumValues_AreTheRawCodes()
    {
        Assert.Equal(200, (int)ServiceClassCode.MixedDebitsAndCredits);
        Assert.Equal(220, (int)ServiceClassCode.CreditsOnly);
        Assert.Equal(225, (int)ServiceClassCode.DebitsOnly);
        Assert.Equal(280, (int)ServiceClassCode.AutomatedAccountingAdvices);
        Assert.Equal(22, (int)TransactionCode.CheckingCredit);
        Assert.Equal(23, (int)TransactionCode.CheckingPrenoteCredit);
        Assert.Equal(24, (int)TransactionCode.CheckingZeroDollarCredit);
        Assert.Equal(27, (int)TransactionCode.CheckingDebit);
        Assert.Equal(28, (int)TransactionCode.CheckingPrenoteDebit);
        Assert.Equal(29, (int)TransactionCode.CheckingZeroDollarDebit);
        Assert.Equal(32, (int)TransactionCode.SavingsCredit);
        Assert.Equal(33, (int)TransactionCode.SavingsPrenoteCredit);
        Assert.Equal(34, (int)TransactionCode.SavingsZeroDollarCredit);
        Assert.Equal(37, (int)TransactionCode.SavingsDebit);
        Assert.Equal(38, (int)TransactionCode.SavingsPrenoteDebit);
        Assert.Equal(39, (int)TransactionCode.SavingsZeroDollarDebit);
        Assert.Equal(5, (int)AddendaTypeCode.PaymentRelated);
        Assert.Equal(98, (int)AddendaTypeCode.NotificationOfChange);
        Assert.Equal(99, (int)AddendaTypeCode.Return);
    }

    [Theory]
    [InlineData(21, EntryDirection.Credit)]
    [InlineData(22, EntryDirection.Credit)]
    [InlineData(23, EntryDirection.Credit)]
    [InlineData(24, EntryDirection.Credit)]
    [InlineData(26, EntryDirection.Debit)]
    [InlineData(27, EntryDirection.Debit)]
    [InlineData(28, EntryDirection.Debit)]
    [InlineData(29, EntryDirection.Debit)]
    [InlineData(31, EntryDirection.Credit)]
    [InlineData(32, EntryDirection.Credit)]
    [InlineData(33, EntryDirection.Credit)]
    [InlineData(34, EntryDirection.Credit)]
    [InlineData(36, EntryDirection.Debit)]
    [InlineData(37, EntryDirection.Debit)]
    [InlineData(38, EntryDirection.Debit)]
    [InlineData(39, EntryDirection.Debit)]
    [InlineData(41, EntryDirection.Credit)]
    [InlineData(42, EntryDirection.Credit)]
    [InlineData(43, EntryDirection.Credit)]
    [InlineData(44, EntryDirection.Credit)]
    [InlineData(46, EntryDirection.Debit)]
    [InlineData(47, EntryDirection.Debit)]
    [InlineData(48, EntryDirection.Debit)]
    [InlineData(49, EntryDirection.Debit)]
    [InlineData(51, EntryDirection.Credit)]
    [InlineData(52, EntryDirection.Credit)]
    [InlineData(53, EntryDirection.Credit)]
    [InlineData(54, EntryDirection.Credit)]
    [InlineData(55, EntryDirection.Debit)]
    [InlineData(56, EntryDirection.Debit)]
    public void TransactionCodes_Direction(int code, EntryDirection expected)
    {
        Assert.True(TransactionCodes.TryGetDirection((TransactionCode)code, out var direction));
        Assert.Equal(expected, direction);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(20)]
    [InlineData(25)]
    [InlineData(30)]
    [InlineData(35)]
    [InlineData(40)]
    [InlineData(45)]
    [InlineData(50)]
    [InlineData(57)]
    [InlineData(81)]
    [InlineData(99)]
    [InlineData(-22)]
    public void TransactionCodes_UnknownCodesAreNotClassified(int code)
    {
        Assert.False(TransactionCodes.TryGetDirection((TransactionCode)code, out _));
        Assert.False(TransactionCodes.IsPrenote((TransactionCode)code));
        Assert.False(TransactionCodes.IsZeroDollar((TransactionCode)code));
    }

    [Theory]
    [InlineData(23, true, false)]
    [InlineData(28, true, false)]
    [InlineData(33, true, false)]
    [InlineData(38, true, false)]
    [InlineData(43, true, false)]
    [InlineData(48, true, false)]
    [InlineData(53, true, false)]
    [InlineData(24, false, true)]
    [InlineData(29, false, true)]
    [InlineData(34, false, true)]
    [InlineData(39, false, true)]
    [InlineData(44, false, true)]
    [InlineData(49, false, true)]
    [InlineData(54, false, true)]
    [InlineData(22, false, false)]
    [InlineData(27, false, false)]
    [InlineData(21, false, false)]
    [InlineData(55, false, false)]
    public void TransactionCodes_PrenoteAndZeroDollar(int code, bool prenote, bool zero)
    {
        Assert.Equal(prenote, TransactionCodes.IsPrenote((TransactionCode)code));
        Assert.Equal(zero, TransactionCodes.IsZeroDollar((TransactionCode)code));
    }

    [Theory]
    [InlineData("PPD", StandardEntryClass.Ppd)]
    [InlineData("CCD", StandardEntryClass.Ccd)]
    [InlineData("WEB", StandardEntryClass.Web)]
    [InlineData("TEL", StandardEntryClass.Tel)]
    [InlineData("CTX", StandardEntryClass.Ctx)]
    [InlineData("ARC", StandardEntryClass.Arc)]
    [InlineData("BOC", StandardEntryClass.Boc)]
    [InlineData("POP", StandardEntryClass.Pop)]
    [InlineData("RCK", StandardEntryClass.Rck)]
    [InlineData("CIE", StandardEntryClass.Cie)]
    [InlineData("COR", StandardEntryClass.Cor)]
    [InlineData("IAT", StandardEntryClass.Iat)]
    [InlineData("ppd", StandardEntryClass.Other)]
    [InlineData("XYZ", StandardEntryClass.Other)]
    [InlineData("", StandardEntryClass.Other)]
    [InlineData(null, StandardEntryClass.Other)]
    public void StandardEntryClasses_FromCode_IsExact(string? code, StandardEntryClass expected)
    {
        Assert.Equal(expected, StandardEntryClasses.FromCode(code));
    }

    [Fact]
    public void StandardEntryClasses_ToCode_RoundTrips()
    {
        foreach (var value in Enum.GetValues<StandardEntryClass>().Where(v => v != StandardEntryClass.Other))
        {
            var code = StandardEntryClasses.ToCode(value);
            Assert.NotNull(code);
            Assert.Equal(3, code!.Length);
            Assert.Equal(value, StandardEntryClasses.FromCode(code));
        }

        Assert.Null(StandardEntryClasses.ToCode(StandardEntryClass.Other));
        Assert.Equal("IAT", StandardEntryClasses.IatCode);
    }

    [Theory]
    [InlineData("261015", 2026, 10, 15)]
    [InlineData("000229", 2000, 2, 29)]
    [InlineData("240229", 2024, 2, 29)]
    [InlineData("991231", 2099, 12, 31)]
    [InlineData("000101", 2000, 1, 1)]
    public void NachaDate_ParsesAndFormats(string text, int year, int month, int day)
    {
        Assert.True(NachaDate.TryParse(text, out var date));
        Assert.Equal(new DateOnly(year, month, day), date);
        Assert.Equal(text, NachaDate.ToYymmdd(date));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("      ")]
    [InlineData("26101")]
    [InlineData("2610155")]
    [InlineData("26101A")]
    [InlineData("261301")]
    [InlineData("261032")]
    [InlineData("260230")]
    [InlineData("250229")]
    [InlineData("261000")]
    [InlineData("260015")]
    public void NachaDate_RejectsInvalid(string? text)
    {
        Assert.False(NachaDate.TryParse(text, out var date));
        Assert.Equal(default, date);
    }

    [Fact]
    public void NachaDate_ToYymmdd_RejectsOutOfCenturyYears()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => NachaDate.ToYymmdd(new DateOnly(1999, 12, 31)));
        Assert.Throws<ArgumentOutOfRangeException>(() => NachaDate.ToYymmdd(new DateOnly(2100, 1, 1)));
    }

    private sealed class NonSeekableStream : MemoryStream
    {
        public NonSeekableStream(byte[] buffer)
            : base(buffer)
        {
        }

        public override bool CanSeek => false;

        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }
    }
}
