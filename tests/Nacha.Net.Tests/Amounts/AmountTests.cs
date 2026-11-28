using Nacha.Tests.Support;

namespace Nacha.Tests.Amounts;

public class AmountTests
{
    [Theory]
    [InlineData(0L, "0.00")]
    [InlineData(1L, "0.01")]
    [InlineData(9L, "0.09")]
    [InlineData(99L, "0.99")]
    [InlineData(100L, "1.00")]
    [InlineData(101L, "1.01")]
    [InlineData(123456789L, "1234567.89")]
    [InlineData(9999999999L, "99999999.99")]
    public void ParsedAmount_IsExactCents_AndExactDecimal(long cents, string expected)
    {
        var record = Ach.Entry(22, "09100001", "1", cents, "ID", "NAME", 0, Make.Odfi + "0000001");
        var text = Ach.Join(new[]
        {
            Ach.FileHeader(), Ach.BatchHeader(serviceClass: 200), record,
            Ach.BatchControl(200, 1, 9100001, 0, cents, "1234567890", Make.Odfi, 1),
            Ach.FileControl(1, 1, 1, 9100001, 0, cents),
            Ach.Filler(), Ach.Filler(), Ach.Filler(), Ach.Filler(), Ach.Filler(),
        });

        var file = NachaParser.Parse(text);
        var entry = file.Batches[0].Entries[0];

        Assert.Equal(cents, entry.AmountCents);
        Assert.Equal(decimal.Parse(expected, System.Globalization.CultureInfo.InvariantCulture), entry.Amount);
        Assert.Equal(cents, (long)(entry.Amount * 100m));
        Assert.Equal(cents, file.Control.TotalCreditCents);
        Assert.Equal(text, NachaWriter.Write(file));
        Assert.True(NachaValidator.Validate(file).IsValid);
    }

    [Theory]
    [InlineData(0L, "0.00")]
    [InlineData(1L, "0.01")]
    [InlineData(12345L, "123.45")]
    [InlineData(9999999999L, "99999999.99")]
    public void NachaAmount_ToDecimal_IsExact(long cents, string expected)
    {
        Assert.Equal(decimal.Parse(expected, System.Globalization.CultureInfo.InvariantCulture), NachaAmount.ToDecimal(cents));
    }

    [Theory]
    [InlineData("0", 0L)]
    [InlineData("0.01", 1L)]
    [InlineData("1.00", 100L)]
    [InlineData("1.5", 150L)]
    [InlineData("19.99", 1999L)]
    [InlineData("99999999.99", 9999999999L)]
    public void NachaAmount_FromDecimal_IsExact(string amount, long expected)
    {
        Assert.Equal(expected, NachaAmount.FromDecimal(decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture)));
    }

    [Theory]
    [InlineData("0.001")]
    [InlineData("0.015")]
    [InlineData("-0.01")]
    [InlineData("100000000.00")]
    [InlineData("99999999.995")]
    public void NachaAmount_FromDecimal_RejectsInsteadOfRounding(string amount)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => NachaAmount.FromDecimal(decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture)));
    }

    [Fact]
    public void NachaAmount_FromDecimal_HugeValuesThrowArgumentOutOfRangeNotOverflow()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => NachaAmount.FromDecimal(decimal.MaxValue));
        Assert.Throws<ArgumentOutOfRangeException>(() => NachaAmount.FromDecimal(decimal.MinValue));
        Assert.Throws<ArgumentOutOfRangeException>(() => NachaAmount.FromDecimal(100000000.00m));
        Assert.Equal(9999999999L, NachaAmount.FromDecimal(99999999.99m));
    }

    [Fact]
    public void MaxEntryCents_IsTenNines()
    {
        Assert.Equal(9999999999L, NachaAmount.MaxEntryCents);
    }

    [Theory]
    [InlineData(10_000_000_000L)]
    [InlineData(10_000_000_001L)]
    [InlineData(long.MaxValue)]
    [InlineData(-1L)]
    [InlineData(long.MinValue)]
    public void Write_RejectsAmountsThatDoNotFitTenDigits(long cents)
    {
        var file = Make.SingleBatchFile(new[] { Make.Entry("09100001", cents) });

        var ex = Assert.Throws<NachaWriteException>(() => NachaWriter.Write(file));

        Assert.Contains("Amount", ex.Message, StringComparison.Ordinal);
        Assert.Throws<NachaWriteException>(() => NachaWriter.WriteBytes(file));
    }

    [Fact]
    public void Write_AcceptsMaxTenDigitAmount()
    {
        var file = Make.SingleBatchFile(new[] { Make.Entry("09100001", 9_999_999_999L) });

        var lines = Ach.Lines(NachaWriter.Write(file));

        Assert.Equal("9999999999", lines[2].Substring(29, 10));
    }

    [Fact]
    public void ZeroDollarPrenote_IsValid_AndWritesZeroes()
    {
        var file = Make.SingleBatchFile(new[] { Make.Entry("09100001", 0, TransactionCode.CheckingPrenoteCredit) });

        var text = NachaWriter.Write(file);

        Assert.Equal("0000000000", Ach.Lines(text)[2].Substring(29, 10));
        Assert.True(NachaValidator.Validate(NachaParser.Parse(text)).IsValid);
    }

    [Fact]
    public void BatchTotalBeyondTwelveDigits_IsRejectedOnWrite()
    {
        var entries = Make.Repeat("09100001", 101, 9_999_999_999L);
        var file = Make.SingleBatchFile(entries);

        var ex = Assert.Throws<NachaWriteException>(() => NachaWriter.Write(file));

        Assert.Contains("Total Credit", ex.Message, StringComparison.Ordinal);
        Assert.Equal(1_009_999_999_899L, file.Batches[0].Control.TotalCreditCents);
    }

    [Fact]
    public void BatchTotalAtTwelveDigits_IsAccepted()
    {
        var entries = Make.Repeat("09100001", 100, 9_999_999_999L, TransactionCode.CheckingDebit);
        var file = Make.SingleBatchFile(entries);

        var text = NachaWriter.Write(file);
        var parsed = NachaParser.Parse(text);

        Assert.Equal(999_999_999_900L, parsed.Batches[0].Control.TotalDebitCents);
        Assert.Equal(999_999_999_900L, parsed.Control.TotalDebitCents);
        Assert.Equal(0L, parsed.Control.TotalCreditCents);
        Assert.True(NachaValidator.Validate(parsed).IsValid);
    }

    [Fact]
    public void TotalsAreSummedPerDirection_NotNetted()
    {
        var entries = new[]
        {
            Make.Entry("09100001", 1000, TransactionCode.CheckingCredit, 1),
            Make.Entry("09100001", 1000, TransactionCode.CheckingDebit, 2),
            Make.Entry("09100001", 1, TransactionCode.SavingsCredit, 3),
        };

        var control = BatchControl.Compute(Make.Header(), entries);

        Assert.Equal(1000L, control.TotalDebitCents);
        Assert.Equal(1001L, control.TotalCreditCents);
        Assert.Equal(10.00m, control.TotalDebit);
        Assert.Equal(10.01m, control.TotalCredit);
    }
}
