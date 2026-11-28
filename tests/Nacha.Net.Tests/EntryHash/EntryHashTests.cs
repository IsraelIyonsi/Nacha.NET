using Nacha.Tests.Support;

namespace Nacha.Tests.EntryHash;

public class EntryHashTests
{
    private static BatchControl Control(IEnumerable<EntryDetail> entries) =>
        BatchControl.Compute(Make.Header(), entries.ToArray());

    [Fact]
    public void ExactHash_IsSumOfEightDigitRoutingNumbers()
    {
        var entries = new[]
        {
            Make.Entry("09100001", sequence: 1),
            Make.Entry("02100002", sequence: 2),
            Make.Entry("01140153", sequence: 3),
        };

        Assert.Equal(12340156L, Control(entries).EntryHash);
    }

    [Theory]
    [InlineData("00000001", 1L)]
    [InlineData("00000000", 0L)]
    [InlineData("99999999", 99999999L)]
    [InlineData("10000000", 10000000L)]
    public void LeadingZeros_AreNumeric(string routing, long expected)
    {
        Assert.Equal(expected, Control(new[] { Make.Entry(routing) }).EntryHash);
    }

    [Fact]
    public void CheckDigit_IsNotPartOfTheHash()
    {
        var withCorrect = Make.Entry("09100001");
        var withWrongCheck = withCorrect with { CheckDigit = '3' };

        Assert.Equal(9100001L, Control(new[] { withCorrect }).EntryHash);
        Assert.Equal(9100001L, Control(new[] { withWrongCheck }).EntryHash);
    }

    [Fact]
    public void Addenda_DoNotContributeToHash_ButDoToCount()
    {
        var plain = Make.Entry("09100001");
        var withAddenda = Make.Entry("09100001", 100, TransactionCode.CheckingCredit, 1, Make.Odfi, new PaymentRelatedAddenda { PaymentRelatedInformation = "X", EntryDetailSequenceNumber = 1 });

        var a = Control(new[] { plain });
        var b = Control(new[] { withAddenda });

        Assert.Equal(a.EntryHash, b.EntryHash);
        Assert.Equal(1, a.EntryAddendaCount);
        Assert.Equal(2, b.EntryAddendaCount);
    }

    [Fact]
    public void Hash_WrapsModuloTenToTheTenth()
    {
        var entries = Make.Repeat("99999999", 200);

        var control = Control(entries);

        Assert.Equal(9_999_999_800L, control.EntryHash);
    }

    [Fact]
    public void Hash_ExactlyTenToTheTenth_IsZero()
    {
        var entries = Make.Repeat("99999999", 100).Append(Make.Entry("00000100", sequence: 101)).ToArray();

        Assert.Equal(0L, Control(entries).EntryHash);
    }

    [Fact]
    public void Hash_JustBelowModulus_IsNotWrapped()
    {
        var entries = Make.Repeat("99999999", 100).ToArray();

        Assert.Equal(9_999_999_900L, Control(entries).EntryHash);
    }

    [Fact]
    public void FileHash_RollsUpBatchHashes_ThenWraps()
    {
        var batchA = Make.Batch(Make.Repeat("99999999", 200), 1);
        var batchB = Make.Batch(Make.Repeat("99999999", 200), 2);

        var file = Make.File(batchA, batchB);

        Assert.Equal(9_999_999_800L, batchA.Control.EntryHash);
        Assert.Equal(9_999_999_800L, batchB.Control.EntryHash);
        Assert.Equal(9_999_999_600L, file.Control.EntryHash);
        Assert.Equal(400, file.Control.EntryAddendaCount);
    }

    [Fact]
    public void FileHash_EqualsSumOfEntries_NotSumOfWrappedBatchesAlone()
    {
        var batchA = Make.Batch(Make.Repeat("99999999", 150), 1);
        var batchB = Make.Batch(Make.Repeat("99999999", 150), 2);

        var file = Make.File(batchA, batchB);

        var all = (150L * 99999999L * 2) % 10_000_000_000L;
        Assert.Equal(all, file.Control.EntryHash);
        Assert.Equal(9_999_999_700L, file.Control.EntryHash);
        Assert.Equal(14_999_999_850L % 10_000_000_000L, batchA.Control.EntryHash);
    }

    [Fact]
    public void WrappedHash_SurvivesWriteParseAndValidates()
    {
        var file = Make.SingleBatchFile(Make.Repeat("99999999", 200));

        var text = NachaWriter.Write(file);
        var parsed = NachaParser.Parse(text);

        Assert.Equal(9_999_999_800L, parsed.Batches[0].Control.EntryHash);
        Assert.Equal(9_999_999_800L, parsed.Control.EntryHash);
        Assert.True(NachaValidator.Validate(parsed).IsValid);
        Assert.Equal(text, NachaWriter.Write(parsed));
    }

    [Fact]
    public void Mutation_ChangingOneRoutingDigit_ShiftsHashByExactlyTheDelta()
    {
        var baseline = Control(new[] { Make.Entry("09100001", sequence: 1), Make.Entry("02100002", sequence: 2) });
        var mutated = Control(new[] { Make.Entry("09100001", sequence: 1), Make.Entry("02100052", sequence: 2) });

        Assert.Equal(11200003L, baseline.EntryHash);
        Assert.Equal(11200053L, mutated.EntryHash);
        Assert.Equal(50L, mutated.EntryHash - baseline.EntryHash);
    }

    [Fact]
    public void EmptyBatch_HasZeroHash()
    {
        var control = Control(Array.Empty<EntryDetail>());

        Assert.Equal(0L, control.EntryHash);
        Assert.Equal(0, control.EntryAddendaCount);
    }

    [Theory]
    [InlineData("09100001", 9)]
    [InlineData("02100002", 1)]
    [InlineData("01140153", 3)]
    [InlineData("12104288", 2)]
    [InlineData("32227162", 7)]
    [InlineData("12345678", 0)]
    [InlineData("00000000", 0)]
    [InlineData("11111111", 8)]
    [InlineData("99999999", 2)]
    public void AbaCheckDigit_ExactValues(string first8, int expected)
    {
        Assert.Equal(expected, AbaRoutingNumber.ComputeCheckDigit(first8));
        Assert.True(AbaRoutingNumber.IsValid(first8 + expected));
        Assert.False(AbaRoutingNumber.IsValid(first8 + ((expected + 1) % 10)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("12345678")]
    [InlineData("1234567890")]
    [InlineData("09100001X")]
    [InlineData("091000018")]
    [InlineData(" 91000019")]
    public void AbaIsValid_RejectsBadInput(string? routing)
    {
        Assert.False(AbaRoutingNumber.IsValid(routing));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1234567")]
    [InlineData("123456789")]
    [InlineData("1234567A")]
    public void AbaComputeCheckDigit_RejectsBadInput(string? first8)
    {
        Assert.False(AbaRoutingNumber.TryComputeCheckDigit(first8, out _));
        Assert.Throws<ArgumentException>(() => AbaRoutingNumber.ComputeCheckDigit(first8!));
    }

    [Fact]
    public void AbaIsValid_KnownRealRoutingNumbers()
    {
        Assert.True(AbaRoutingNumber.IsValid("021000021"));
        Assert.True(AbaRoutingNumber.IsValid("121042882"));
        Assert.True(AbaRoutingNumber.IsValid("322271627"));
        Assert.True(AbaRoutingNumber.IsValid("011401533"));
        Assert.False(AbaRoutingNumber.IsValid("021000022"));
    }

    [Theory]
    [InlineData("10000000", 7)]
    [InlineData("01000000", 3)]
    [InlineData("00100000", 9)]
    [InlineData("00010000", 7)]
    [InlineData("00001000", 3)]
    [InlineData("00000100", 9)]
    [InlineData("00000010", 7)]
    [InlineData("00000001", 3)]
    public void AbaCheckDigit_WeightsAreThreeSevenOne(string first8, int expected)
    {
        Assert.Equal(expected, AbaRoutingNumber.ComputeCheckDigit(first8));
    }
}
