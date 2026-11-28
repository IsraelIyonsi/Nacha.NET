using Nacha.Internal;
using Nacha.Tests.Support;

namespace Nacha.Tests.Blocking;

public class BlockingTests
{
    [Theory]
    [InlineData(0, 4, 1, 6)]
    [InlineData(1, 5, 1, 5)]
    [InlineData(5, 9, 1, 1)]
    [InlineData(6, 10, 1, 0)]
    [InlineData(7, 11, 2, 9)]
    [InlineData(15, 19, 2, 1)]
    [InlineData(16, 20, 2, 0)]
    [InlineData(17, 21, 3, 9)]
    [InlineData(96, 100, 10, 0)]
    [InlineData(97, 101, 11, 9)]
    public void SingleBatch_FillerAndBlockCount(int entries, int totalRecords, int blocks, int filler)
    {
        var file = Make.SingleBatchFile(Make.Repeat("09100001", entries));

        var text = Ach.Normalize(NachaWriter.Write(file));
        var lines = text.Split('\n', StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal(blocks * 10, lines.Length);
        Assert.Equal(totalRecords + filler, lines.Length);
        Assert.Equal(blocks, file.Control.BlockCount);
        Assert.Equal(filler, lines.Count(l => l == new string('9', 94)));
        Assert.Equal(blocks, int.Parse(lines[totalRecords - 1].AsSpan(7, 6)));
        Assert.All(lines.Skip(totalRecords), l => Assert.Equal(new string('9', 94), l));
        Assert.Equal('9', lines[totalRecords - 1][0]);
        Assert.NotEqual(new string('9', 94), lines[totalRecords - 1]);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(10, 1)]
    [InlineData(11, 2)]
    [InlineData(20, 2)]
    [InlineData(21, 3)]
    [InlineData(0, 0)]
    public void ControlMath_BlockCount_IsCeilingOfTenths(int records, int blocks)
    {
        Assert.Equal(blocks, ControlMath.BlockCount(records));
    }

    [Fact]
    public void MultiBatch_CountsEveryRecordKind()
    {
        var a = Make.Batch(Make.Repeat("09100001", 3), 1);
        var withAddenda = Make.Entry("02100002", 100, TransactionCode.CheckingCredit, 9, Make.Odfi, new PaymentRelatedAddenda { EntryDetailSequenceNumber = 9 }, new PaymentRelatedAddenda { AddendaSequenceNumber = 2, EntryDetailSequenceNumber = 9 });
        var b = Make.Batch(new[] { withAddenda }, 2);

        var file = Make.File(a, b);

        Assert.Equal(2 + (2 + 3) + (2 + 3), ControlMath.TotalRecords(file.Batches));
        Assert.Equal(12, ControlMath.TotalRecords(file.Batches));
        Assert.Equal(2, file.Control.BlockCount);
        var lines = Ach.Lines(NachaWriter.Write(file));
        Assert.Equal(20, lines.Length);
        Assert.Equal(8, lines.Count(l => l == new string('9', 94)));
        Assert.Equal(2, file.Control.BatchCount);
        Assert.Equal(6, file.Control.EntryAddendaCount);
    }

    [Fact]
    public void FileMissingFiller_ParsesButReportsPadding()
    {
        var text = Fixtures.Read("ppd-credits.ach");
        var unpadded = Ach.Join(Ach.Lines(text).Take(8));

        Assert.True(NachaParser.TryParse(unpadded, out var file, out var report));

        Assert.Equal(0, file!.FillerRecordCount);
        var finding = Assert.Single(report.Findings);
        Assert.Equal(NachaErrorCode.BlockPaddingMismatch, finding.Code);
        Assert.Equal("Expected 2 filler record(s) but found 0", finding.Message);
        Assert.Equal(text, NachaWriter.Write(file));
    }

    [Fact]
    public void ExtraFiller_IsReportedWithoutLosingTheFile()
    {
        var text = Fixtures.Read("ppd-credits.ach");
        var extra = text + new string('9', 94) + "\n";

        Assert.True(NachaParser.TryParse(extra, out var file, out var report));

        Assert.Equal(3, file!.FillerRecordCount);
        Assert.Equal(NachaErrorCode.BlockPaddingMismatch, Assert.Single(report.Findings).Code);
    }

    [Fact]
    public void ExactMultipleOfTen_NeedsNoFiller()
    {
        var file = Make.SingleBatchFile(Make.Repeat("09100001", 6));
        var text = NachaWriter.Write(file);

        var parsed = NachaParser.Parse(text);

        Assert.Equal(0, parsed.FillerRecordCount);
        Assert.Equal(10, Ach.Lines(text).Length);
        Assert.True(NachaValidator.Validate(parsed).IsValid);
    }

    [Fact]
    public void ConstructedFile_HasNoFillerExpectation()
    {
        var file = Make.SingleBatchFile(Make.Repeat("09100001", 1));

        Assert.Null(file.FillerRecordCount);
        Assert.True(NachaValidator.Validate(file).IsValid);
    }
}
