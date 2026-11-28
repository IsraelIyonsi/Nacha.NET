namespace Nacha.Tests.Reference;

public class ReferenceDataTests
{
    private static IEnumerable<int> ReturnNumbers() =>
        Enumerable.Range(1, 47).Concat(Enumerable.Range(50, 4)).Concat(new[] { 61, 62 }).Concat(Enumerable.Range(67, 11)).Concat(Enumerable.Range(80, 6));

    private static IEnumerable<int> ChangeNumbers() =>
        Enumerable.Range(1, 14).Concat(Enumerable.Range(61, 9));

    [Fact]
    public void ReturnReasonCodes_StaleGuard_CountAndCompleteness()
    {
        var expected = ReturnNumbers().Select(n => "R" + n.ToString("D2", System.Globalization.CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(70, ReturnReasonCodes.Count);
        Assert.Equal(expected.OrderBy(c => c, StringComparer.Ordinal), ReturnReasonCodes.Codes.OrderBy(c => c, StringComparer.Ordinal));
        Assert.All(ReturnReasonCodes.Codes, code =>
        {
            Assert.Matches("^R[0-9]{2}$", code);
            var number = int.Parse(code.AsSpan(1));
            Assert.InRange(number, 1, 85);
            Assert.True(ReturnReasonCodes.TryGetDescription(code, out var description));
            Assert.False(string.IsNullOrWhiteSpace(description));
            Assert.Equal(description.Trim(), description);
            Assert.All(description, c => Assert.True(c >= ' ' && c <= '~'));
        });
    }

    [Theory]
    [InlineData("R01", "Insufficient Funds")]
    [InlineData("R02", "Account Closed")]
    [InlineData("R03", "No Account/Unable to Locate Account")]
    [InlineData("R04", "Invalid Account Number Structure")]
    [InlineData("R07", "Authorization Revoked by Customer")]
    [InlineData("R08", "Payment Stopped")]
    [InlineData("R09", "Uncollected Funds")]
    [InlineData("R12", "Account Sold to Another DFI")]
    [InlineData("R13", "Invalid ACH Routing Number")]
    [InlineData("R17", "File Record Edit Criteria (Specify)")]
    [InlineData("R51", "Item Related to RCK Entry Is Ineligible or RCK Entry Is Improper")]
    [InlineData("R52", "Stop Payment on Item (RCK)")]
    [InlineData("R53", "Item and RCK Entry Presented for Payment")]
    [InlineData("R16", "Account Frozen/Entry Returned per OFAC Instruction")]
    [InlineData("R20", "Non-Transaction Account")]
    [InlineData("R23", "Credit Entry Refused by Receiver")]
    [InlineData("R24", "Duplicate Entry")]
    [InlineData("R29", "Corporate Customer Advises Not Authorized")]
    [InlineData("R61", "Misrouted Return")]
    [InlineData("R80", "IAT Entry Coding Error")]
    [InlineData("R85", "Incorrectly Coded Outbound International Payment")]
    public void ReturnReasonCodes_KnownEntries(string code, string description)
    {
        Assert.True(ReturnReasonCodes.TryGetDescription(code, out var actual));
        Assert.Equal(description, actual);
    }

    [Theory]
    [InlineData("R00")]
    [InlineData("R48")]
    [InlineData("R49")]
    [InlineData("R54")]
    [InlineData("R60")]
    [InlineData("R63")]
    [InlineData("R78")]
    [InlineData("R86")]
    [InlineData("R99")]
    [InlineData("C01")]
    [InlineData("R1")]
    [InlineData("")]
    [InlineData(null)]
    public void ReturnReasonCodes_UnknownCodes(string? code)
    {
        Assert.False(ReturnReasonCodes.TryGetDescription(code, out var description));
        Assert.Equal(string.Empty, description);
        Assert.False(ReturnReasonCodes.TryGetCategory(code, out _));
    }

    [Fact]
    public void ReturnReasonCodes_LookupIsCaseInsensitive()
    {
        Assert.True(ReturnReasonCodes.TryGetDescription("r01", out var description));
        Assert.Equal("Insufficient Funds", description);
    }

    [Theory]
    [InlineData("R01", ReturnReasonCategory.InsufficientFunds)]
    [InlineData("R09", ReturnReasonCategory.InsufficientFunds)]
    [InlineData("R05", ReturnReasonCategory.Unauthorized)]
    [InlineData("R07", ReturnReasonCategory.Unauthorized)]
    [InlineData("R10", ReturnReasonCategory.Unauthorized)]
    [InlineData("R11", ReturnReasonCategory.Unauthorized)]
    [InlineData("R29", ReturnReasonCategory.Unauthorized)]
    [InlineData("R51", ReturnReasonCategory.Unauthorized)]
    [InlineData("R02", ReturnReasonCategory.Administrative)]
    [InlineData("R03", ReturnReasonCategory.Administrative)]
    [InlineData("R13", ReturnReasonCategory.Administrative)]
    [InlineData("R47", ReturnReasonCategory.Administrative)]
    [InlineData("R61", ReturnReasonCategory.ReturnProcessing)]
    [InlineData("R69", ReturnReasonCategory.ReturnProcessing)]
    [InlineData("R70", ReturnReasonCategory.DishonoredReturn)]
    [InlineData("R77", ReturnReasonCategory.DishonoredReturn)]
    [InlineData("R80", ReturnReasonCategory.International)]
    [InlineData("R85", ReturnReasonCategory.International)]
    public void ReturnReasonCodes_Categories(string code, ReturnReasonCategory expected)
    {
        Assert.True(ReturnReasonCodes.TryGetCategory(code, out var category));
        Assert.Equal(expected, category);
    }

    [Fact]
    public void ChangeCodes_StaleGuard_CountAndCompleteness()
    {
        var expected = ChangeNumbers().Select(n => "C" + n.ToString("D2", System.Globalization.CultureInfo.InvariantCulture)).ToArray();

        Assert.Equal(23, ChangeCodes.Count);
        Assert.Equal(expected.OrderBy(c => c, StringComparer.Ordinal), ChangeCodes.Codes.OrderBy(c => c, StringComparer.Ordinal));
        Assert.All(ChangeCodes.Codes, code =>
        {
            Assert.InRange(int.Parse(code.AsSpan(1)), 1, 69);
            Assert.True(ChangeCodes.TryGetDescription(code, out var description));
            Assert.False(string.IsNullOrWhiteSpace(description));
        });
    }

    [Theory]
    [InlineData("C01", "Incorrect DFI Account Number")]
    [InlineData("C02", "Incorrect Routing Number")]
    [InlineData("C03", "Incorrect Routing Number and Incorrect DFI Account Number")]
    [InlineData("C04", "Incorrect Individual Name/Receiving Company Name")]
    [InlineData("C05", "Incorrect Transaction Code")]
    [InlineData("C06", "Incorrect DFI Account Number and Incorrect Transaction Code")]
    [InlineData("C07", "Incorrect Routing Number, Incorrect DFI Account Number, and Incorrect Transaction Code")]
    [InlineData("C09", "Incorrect Individual Identification Number/Incorrect Receiver Identification Number")]
    [InlineData("C13", "Addenda Format Error")]
    [InlineData("C14", "Incorrect SEC Code for Outbound International Payment")]
    [InlineData("C61", "Misrouted Notification of Change")]
    [InlineData("C62", "Incorrect Trace Number")]
    [InlineData("C63", "Incorrect Company Identification Number")]
    [InlineData("C64", "Incorrect Individual Identification Number")]
    [InlineData("C65", "Incorrectly Formatted Corrected Data")]
    [InlineData("C66", "Incorrect Discretionary Data")]
    [InlineData("C67", "Routing Number Not from Original Entry Detail Record")]
    [InlineData("C68", "DFI Account Number Not from Original Entry Detail Record")]
    [InlineData("C69", "Incorrect Transaction Code")]
    public void ChangeCodes_KnownEntries(string code, string description)
    {
        Assert.True(ChangeCodes.TryGetDescription(code, out var actual));
        Assert.Equal(description, actual);
    }

    [Theory]
    [InlineData("C00")]
    [InlineData("C15")]
    [InlineData("C60")]
    [InlineData("C70")]
    [InlineData("R01")]
    [InlineData("")]
    [InlineData(null)]
    public void ChangeCodes_UnknownCodes(string? code)
    {
        Assert.False(ChangeCodes.TryGetDescription(code, out var description));
        Assert.Equal(string.Empty, description);
    }

    [Fact]
    public void AddendaDescriptions_FallBackToNullForUnknownCodes()
    {
        Assert.Null(new ReturnAddenda { ReturnReasonCode = "R99" }.Description);
        Assert.Null(new ChangeAddenda { ChangeCode = "C99" }.Description);
        Assert.Equal("Account Closed", new ReturnAddenda { ReturnReasonCode = "R02" }.Description);
        Assert.Equal("Incorrect Company Name", new ChangeAddenda { ChangeCode = "C10" }.Description);
    }
}
