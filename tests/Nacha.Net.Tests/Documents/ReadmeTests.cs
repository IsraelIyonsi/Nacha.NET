using Nacha.Tests.Support;

namespace Nacha.Tests.Documents;

public class ReadmeTests
{
    [Fact]
    public void QuickstartWriteExample_ProducesTheExpectedFileAndRoundTrips()
    {
        var header = new BatchHeader
        {
            ServiceClassCode = ServiceClassCode.CreditsOnly,
            CompanyName = "ACME PAYROLL CO",
            CompanyIdentification = "1234567890",
            StandardEntryClassCode = "PPD",
            CompanyEntryDescription = "PAYROLL",
            EffectiveEntryDate = "261016",
            OriginatingDfiIdentification = "12345678",
            BatchNumber = 1,
        };
        var entry = new EntryDetail
        {
            TransactionCode = TransactionCode.CheckingCredit,
            ReceivingDfiIdentification = "09100001",
            CheckDigit = '9',
            DfiAccountNumber = "11112222",
            AmountCents = 150000,
            IndividualIdentificationNumber = "EMP001",
            IndividualName = "JANE Q PUBLIC",
            TraceNumber = "123456780000001",
        };
        var fileHeader = new FileHeader
        {
            ImmediateDestination = "091000019",
            ImmediateOrigin = "1234567890",
            FileCreationDate = "261015",
            FileCreationTime = "0930",
            ImmediateDestinationName = "FIRST NATIONAL BANK",
            ImmediateOriginName = "ACME PAYROLL CO",
        };

        var built = new NachaFile(fileHeader, new[] { new Batch(header, new[] { entry }) });
        var text = NachaWriter.Write(built);
        var lines = Ach.Lines(text);

        Assert.Equal(10, lines.Length);
        Assert.Equal("62209100001911112222         0000150000EMP001         JANE Q PUBLIC           0123456780000001", lines[2]);
        Assert.Equal("822000000100091000010000000000000000001500001234567890                         123456780000001", lines[3]);
        Assert.Equal("9000001000001000000010009100001000000000000000000150000                                       ", lines[4]);
        Assert.Equal(text, NachaWriter.Write(NachaParser.Parse(text)));
        Assert.True(NachaValidator.Validate(NachaParser.Parse(text)).IsValid);
    }
}
