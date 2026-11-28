using Nacha.Tests.Support;

namespace Nacha.Tests.Documents;

public class DocumentTests
{
    [Fact]
    public void PpdCredits_HeaderAndFileControl()
    {
        var file = NachaParser.Parse(Fixtures.Read("ppd-credits.ach"));

        Assert.Equal(1, file.Header.PriorityCode);
        Assert.Equal("091000019", file.Header.ImmediateDestination);
        Assert.Equal("1234567890", file.Header.ImmediateOrigin);
        Assert.Equal("261015", file.Header.FileCreationDate);
        Assert.Equal("0930", file.Header.FileCreationTime);
        Assert.Equal('A', file.Header.FileIdModifier);
        Assert.Equal(94, file.Header.RecordSize);
        Assert.Equal(10, file.Header.BlockingFactor);
        Assert.Equal(1, file.Header.FormatCode);
        Assert.Equal("FIRST NATIONAL BANK", file.Header.ImmediateDestinationName);
        Assert.Equal("ACME PAYROLL CO", file.Header.ImmediateOriginName);
        Assert.Equal("REF00001", file.Header.ReferenceCode);

        Assert.Equal(1, file.Control.BatchCount);
        Assert.Equal(1, file.Control.BlockCount);
        Assert.Equal(4, file.Control.EntryAddendaCount);
        Assert.Equal(12340156L, file.Control.EntryHash);
        Assert.Equal(0L, file.Control.TotalDebitCents);
        Assert.Equal(435049L, file.Control.TotalCreditCents);
        Assert.Equal(4350.49m, file.Control.TotalCredit);
        Assert.Equal(2, file.FillerRecordCount);
    }

    [Fact]
    public void PpdCredits_BatchAndEntries()
    {
        var file = NachaParser.Parse(Fixtures.Read("ppd-credits.ach"));
        var batch = Assert.Single(file.Batches);

        Assert.Equal(ServiceClassCode.CreditsOnly, batch.Header.ServiceClassCode);
        Assert.Equal("ACME PAYROLL CO", batch.Header.CompanyName);
        Assert.Equal(string.Empty, batch.Header.CompanyDiscretionaryData);
        Assert.Equal("1234567890", batch.Header.CompanyIdentification);
        Assert.Equal("PPD", batch.Header.StandardEntryClassCode);
        Assert.Equal(StandardEntryClass.Ppd, batch.Header.StandardEntryClass);
        Assert.Equal("PAYROLL", batch.Header.CompanyEntryDescription);
        Assert.Equal("261016", batch.Header.EffectiveEntryDate);
        Assert.Equal(string.Empty, batch.Header.SettlementDate);
        Assert.Equal('1', batch.Header.OriginatorStatusCode);
        Assert.Equal("12345678", batch.Header.OriginatingDfiIdentification);
        Assert.Equal(1, batch.Header.BatchNumber);

        Assert.Equal(3, batch.Entries.Count);
        var first = batch.Entries[0];
        Assert.Equal(TransactionCode.CheckingCredit, first.TransactionCode);
        Assert.Equal("09100001", first.ReceivingDfiIdentification);
        Assert.Equal('9', first.CheckDigit);
        Assert.Equal("091000019", first.ReceivingDfiRoutingNumber);
        Assert.Equal("11112222", first.DfiAccountNumber);
        Assert.Equal(150000L, first.AmountCents);
        Assert.Equal(1500.00m, first.Amount);
        Assert.Equal("EMP001", first.IndividualIdentificationNumber);
        Assert.Equal("JANE Q PUBLIC", first.IndividualName);
        Assert.Equal(string.Empty, first.DiscretionaryData);
        Assert.False(first.AddendaRecordIndicator);
        Assert.Equal("123456780000001", first.TraceNumber);
        Assert.Equal("12345678", first.TraceOdfiIdentification);
        Assert.Equal("0000001", first.TraceSequence);
        Assert.Equal(EntryDirection.Credit, first.Direction);
        Assert.Empty(first.Addenda);

        var second = batch.Entries[1];
        Assert.Equal(275050L, second.AmountCents);
        Assert.Equal(2750.50m, second.Amount);
        Assert.True(second.AddendaRecordIndicator);
        var addenda = Assert.IsType<PaymentRelatedAddenda>(Assert.Single(second.Addenda));
        Assert.Equal(AddendaTypeCode.PaymentRelated, addenda.TypeCode);
        Assert.Equal("PAYROLL OCT 2026 BONUS", addenda.PaymentRelatedInformation);
        Assert.Equal(1, addenda.AddendaSequenceNumber);
        Assert.Equal(2, addenda.EntryDetailSequenceNumber);

        var third = batch.Entries[2];
        Assert.Equal(TransactionCode.SavingsCredit, third.TransactionCode);
        Assert.Equal("01140153", third.ReceivingDfiIdentification);
        Assert.Equal('3', third.CheckDigit);
        Assert.Equal(9999L, third.AmountCents);
        Assert.Equal(99.99m, third.Amount);

        Assert.Equal(4, batch.Control.EntryAddendaCount);
        Assert.Equal(12340156L, batch.Control.EntryHash);
        Assert.Equal(435049L, batch.Control.TotalCreditCents);
        Assert.Equal(0L, batch.Control.TotalDebitCents);
        Assert.Equal("1234567890", batch.Control.CompanyIdentification);
        Assert.Equal("12345678", batch.Control.OriginatingDfiIdentification);
        Assert.Equal(ServiceClassCode.CreditsOnly, batch.Control.ServiceClassCode);
    }

    [Fact]
    public void CcdDebits_WithAddendaOnEveryEntry()
    {
        var file = NachaParser.Parse(Fixtures.Read("ccd-debits.ach"));
        var batch = Assert.Single(file.Batches);

        Assert.Equal(ServiceClassCode.DebitsOnly, batch.Header.ServiceClassCode);
        Assert.Equal(StandardEntryClass.Ccd, batch.Header.StandardEntryClass);
        Assert.Equal("ACME COLLECTIONS", batch.Header.CompanyName);
        Assert.Equal("261015", batch.Header.CompanyDescriptiveDate);
        Assert.Equal(2, batch.Entries.Count);
        Assert.All(batch.Entries, e => Assert.Equal(TransactionCode.CheckingDebit, e.TransactionCode));
        Assert.All(batch.Entries, e => Assert.Equal(EntryDirection.Debit, e.Direction));
        Assert.Equal(1250000L, batch.Entries[0].AmountCents);
        Assert.Equal(12500.00m, batch.Entries[0].Amount);
        Assert.Equal("998877665544", batch.Entries[0].DfiAccountNumber);
        Assert.Equal("INVOICE 1001 PAYMENT", ((PaymentRelatedAddenda)batch.Entries[0].Addenda[0]).PaymentRelatedInformation);
        Assert.Equal(50000L, batch.Entries[1].AmountCents);
        Assert.Equal("INVOICE 1002 PAYMENT", ((PaymentRelatedAddenda)batch.Entries[1].Addenda[0]).PaymentRelatedInformation);
        Assert.Equal(2, ((PaymentRelatedAddenda)batch.Entries[1].Addenda[0]).EntryDetailSequenceNumber);
        Assert.Equal(44331450L, batch.Control.EntryHash);
        Assert.Equal(1300000L, batch.Control.TotalDebitCents);
        Assert.Equal(13000.00m, batch.Control.TotalDebit);
        Assert.Equal(0L, batch.Control.TotalCreditCents);
        Assert.Equal(4, file.Control.EntryAddendaCount);
    }

    [Fact]
    public void Web_SingleDebitWithDiscretionaryData()
    {
        var file = NachaParser.Parse(Fixtures.Read("web.ach"));
        var batch = Assert.Single(file.Batches);

        Assert.Equal(StandardEntryClass.Web, batch.Header.StandardEntryClass);
        Assert.Equal("WEB", batch.Header.StandardEntryClassCode);
        Assert.Equal("ONE-TIME", batch.Header.CompanyDiscretionaryData);
        Assert.Equal("9876543210", batch.Header.CompanyIdentification);
        Assert.Equal("PURCHASE", batch.Header.CompanyEntryDescription);
        var entry = Assert.Single(batch.Entries);
        Assert.Equal(4599L, entry.AmountCents);
        Assert.Equal(45.99m, entry.Amount);
        Assert.Equal("WEBORDER-77", entry.IndividualIdentificationNumber);
        Assert.Equal("ALICE JOHNSON", entry.IndividualName);
        Assert.Equal(9100001L, file.Control.EntryHash);
        Assert.Equal(4599L, file.Control.TotalDebitCents);
    }

    [Fact]
    public void MixedBatch_ClassifiesEveryTransactionCode()
    {
        var file = NachaParser.Parse(Fixtures.Read("mixed-batch.ach"));
        var batch = Assert.Single(file.Batches);

        Assert.Equal(ServiceClassCode.MixedDebitsAndCredits, batch.Header.ServiceClassCode);
        var codes = batch.Entries.Select(e => (int)e.TransactionCode).ToArray();
        Assert.Equal(new[] { 22, 27, 23, 32, 37, 28 }, codes);
        Assert.Equal(
            new EntryDirection?[] { EntryDirection.Credit, EntryDirection.Debit, EntryDirection.Credit, EntryDirection.Credit, EntryDirection.Debit, EntryDirection.Debit },
            batch.Entries.Select(e => e.Direction).ToArray());
        Assert.Equal(new long[] { 10000, 2500, 0, 777, 123, 0 }, batch.Entries.Select(e => e.AmountCents).ToArray());
        Assert.Equal(65771607L, batch.Control.EntryHash);
        Assert.Equal(2623L, batch.Control.TotalDebitCents);
        Assert.Equal(10777L, batch.Control.TotalCreditCents);
        Assert.Equal(6, batch.Control.EntryAddendaCount);
        Assert.Equal(26.23m, batch.Control.TotalDebit);
        Assert.Equal(107.77m, batch.Control.TotalCredit);
    }

    [Fact]
    public void MultiBatch_KeepsBatchesSeparateAndRollsUpFileControl()
    {
        var file = NachaParser.Parse(Fixtures.Read("multi-batch.ach"));

        Assert.Equal(2, file.Batches.Count);
        Assert.Equal(1, file.Batches[0].Header.BatchNumber);
        Assert.Equal(2, file.Batches[1].Header.BatchNumber);
        Assert.Equal("12345678", file.Batches[0].Header.OriginatingDfiIdentification);
        Assert.Equal("87654321", file.Batches[1].Header.OriginatingDfiIdentification);
        Assert.Equal(2, file.Batches[0].Entries.Count);
        Assert.Equal(2, file.Batches[1].Entries.Count);
        Assert.Single(file.Batches[1].Entries[0].Addenda);
        Assert.Equal(11200003L, file.Batches[0].Control.EntryHash);
        Assert.Equal(44331450L, file.Batches[1].Control.EntryHash);
        Assert.Equal(300000L, file.Batches[0].Control.TotalCreditCents);
        Assert.Equal(300450L, file.Batches[1].Control.TotalDebitCents);
        Assert.Equal(2, file.Control.BatchCount);
        Assert.Equal(2, file.Control.BlockCount);
        Assert.Equal(5, file.Control.EntryAddendaCount);
        Assert.Equal(55531453L, file.Control.EntryHash);
        Assert.Equal(300450L, file.Control.TotalDebitCents);
        Assert.Equal(300000L, file.Control.TotalCreditCents);
        Assert.Equal(9, file.FillerRecordCount);
    }

    [Fact]
    public void Returns_ExposeReasonCodeOriginalTraceAndDescription()
    {
        var file = NachaParser.Parse(Fixtures.Read("returns.ach"));
        var batch = Assert.Single(file.Batches);

        Assert.Equal("123456780", file.Header.ImmediateDestination);
        Assert.Equal("0910000190", file.Header.ImmediateOrigin);
        Assert.Equal(2, batch.Entries.Count);
        Assert.Equal(TransactionCode.CheckingReturnOrNocDebit, batch.Entries[0].TransactionCode);
        Assert.Equal(TransactionCode.CheckingReturnOrNocCredit, batch.Entries[1].TransactionCode);

        var r01 = Assert.IsType<ReturnAddenda>(Assert.Single(batch.Entries[0].Addenda));
        Assert.Equal(AddendaTypeCode.Return, r01.TypeCode);
        Assert.Equal("R01", r01.ReturnReasonCode);
        Assert.Equal("Insufficient Funds", r01.Description);
        Assert.Equal("123456780000001", r01.OriginalEntryTraceNumber);
        Assert.Equal("09100001", r01.OriginalReceivingDfiIdentification);
        Assert.Equal("INSUFFICIENT FUNDS", r01.AddendaInformation);
        Assert.Equal(string.Empty, r01.DateOfDeath);
        Assert.Equal("091000010000001", r01.TraceNumber);

        var r03 = Assert.IsType<ReturnAddenda>(Assert.Single(batch.Entries[1].Addenda));
        Assert.Equal("R03", r03.ReturnReasonCode);
        Assert.Equal("No Account/Unable to Locate Account", r03.Description);
        Assert.Equal("123456780000007", r03.OriginalEntryTraceNumber);
        Assert.Equal("091000010000002", r03.TraceNumber);
        Assert.Equal(24691356L, batch.Control.EntryHash);
        Assert.Equal(150000L, batch.Control.TotalDebitCents);
        Assert.Equal(2500L, batch.Control.TotalCreditCents);
    }

    [Fact]
    public void Noc_ExposeChangeCodeAndCorrectedData()
    {
        var file = NachaParser.Parse(Fixtures.Read("noc.ach"));
        var batch = Assert.Single(file.Batches);

        Assert.Equal("COR", batch.Header.StandardEntryClassCode);
        Assert.Equal(StandardEntryClass.Cor, batch.Header.StandardEntryClass);
        Assert.All(batch.Entries, e => Assert.Equal(0L, e.AmountCents));

        var c01 = Assert.IsType<ChangeAddenda>(Assert.Single(batch.Entries[0].Addenda));
        Assert.Equal(AddendaTypeCode.NotificationOfChange, c01.TypeCode);
        Assert.Equal("C01", c01.ChangeCode);
        Assert.Equal("Incorrect DFI Account Number", c01.Description);
        Assert.Equal("99887766", c01.CorrectedData);
        Assert.Equal("123456780000001", c01.OriginalEntryTraceNumber);
        Assert.Equal("09100001", c01.OriginalReceivingDfiIdentification);
        Assert.Equal("091000010000001", c01.TraceNumber);

        var c02 = Assert.IsType<ChangeAddenda>(Assert.Single(batch.Entries[1].Addenda));
        Assert.Equal("C02", c02.ChangeCode);
        Assert.Equal("Incorrect Routing Number", c02.Description);
        Assert.Equal("021000021", c02.CorrectedData);
        Assert.Equal("123456780000002", c02.OriginalEntryTraceNumber);
    }

    [Fact]
    public void UnknownAddendaTypeIsPreservedRaw()
    {
        var body = "POS DATA".PadRight(91);
        var lines = Ach.Lines(Fixtures.Read("ppd-credits.ach")).ToList();
        lines[4] = "702" + body;
        var file = NachaParser.Parse(Ach.Join(lines));

        var raw = Assert.IsType<RawAddenda>(file.Batches[0].Entries[1].Addenda[0]);
        Assert.Equal(AddendaTypeCode.PointOfSale, raw.TypeCode);
        Assert.Equal(2, (int)raw.TypeCode);
        Assert.Equal("POS DATA", raw.Body);
    }

    [Fact]
    public void UndefinedCodesAreKeptNumerically()
    {
        var text = Ach.Tamper(Fixtures.Read("ppd-credits.ach"), 1, 1, "299");
        text = Ach.Tamper(text, 2, 1, "73");
        text = Ach.Tamper(text, 1, 50, "ZZZ");
        var file = NachaParser.Parse(text);

        Assert.Equal(299, (int)file.Batches[0].Header.ServiceClassCode);
        Assert.False(Enum.IsDefined(file.Batches[0].Header.ServiceClassCode));
        Assert.Equal(73, (int)file.Batches[0].Entries[0].TransactionCode);
        Assert.Null(file.Batches[0].Entries[0].Direction);
        Assert.Equal("ZZZ", file.Batches[0].Header.StandardEntryClassCode);
        Assert.Equal(StandardEntryClass.Other, file.Batches[0].Header.StandardEntryClass);
    }

    [Fact]
    public void FileWithNoBatchesParses()
    {
        var text = Ach.Join(new[]
        {
            Ach.FileHeader(),
            Ach.FileControl(0, 1, 0, 0, 0, 0),
            Ach.Filler(), Ach.Filler(), Ach.Filler(), Ach.Filler(), Ach.Filler(), Ach.Filler(), Ach.Filler(), Ach.Filler(),
        });
        var file = NachaParser.Parse(text);

        Assert.Empty(file.Batches);
        Assert.Equal(0, file.Control.BatchCount);
        Assert.Equal(8, file.FillerRecordCount);
        Assert.True(NachaValidator.Validate(file).IsValid);
    }
}
