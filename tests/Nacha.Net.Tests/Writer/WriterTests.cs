using Nacha.Tests.Support;

namespace Nacha.Tests.Writer;

public class WriterTests
{
    private static NachaFile PpdModel()
    {
        var header = new FileHeader
        {
            ImmediateDestination = "091000019",
            ImmediateOrigin = "1234567890",
            FileCreationDate = "261015",
            FileCreationTime = "0930",
            ImmediateDestinationName = "FIRST NATIONAL BANK",
            ImmediateOriginName = "ACME PAYROLL CO",
            ReferenceCode = "REF00001",
        };
        var batchHeader = new BatchHeader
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
        var entries = new[]
        {
            new EntryDetail { TransactionCode = TransactionCode.CheckingCredit, ReceivingDfiIdentification = "09100001", CheckDigit = '9', DfiAccountNumber = "11112222", AmountCents = 150000, IndividualIdentificationNumber = "EMP001", IndividualName = "JANE Q PUBLIC", TraceNumber = "123456780000001" },
            new EntryDetail
            {
                TransactionCode = TransactionCode.CheckingCredit, ReceivingDfiIdentification = "02100002", CheckDigit = '1', DfiAccountNumber = "33334444", AmountCents = 275050, IndividualIdentificationNumber = "EMP002", IndividualName = "JOHN A DOE", TraceNumber = "123456780000002",
                Addenda = new Addenda[] { new PaymentRelatedAddenda { PaymentRelatedInformation = "PAYROLL OCT 2026 BONUS", AddendaSequenceNumber = 1, EntryDetailSequenceNumber = 2 } },
            },
            new EntryDetail { TransactionCode = TransactionCode.SavingsCredit, ReceivingDfiIdentification = "01140153", CheckDigit = '3', DfiAccountNumber = "555566667", AmountCents = 9999, IndividualIdentificationNumber = "EMP003", IndividualName = "MARY SMITH", TraceNumber = "123456780000003" },
        };
        return new NachaFile(header, new[] { new Batch(batchHeader, entries) });
    }

    [Fact]
    public void ConstructedModel_WritesTheFixtureByteForByte_WithComputedControls()
    {
        var file = PpdModel();

        Assert.Equal(Fixtures.Read("ppd-credits.ach"), NachaWriter.Write(file));
        Assert.Equal(12340156L, file.Control.EntryHash);
        Assert.Equal(435049L, file.Batches[0].Control.TotalCreditCents);
    }

    [Fact]
    public void Justification_AlphaLeftSpacePadded_NumericRightZeroPadded()
    {
        var entry = Make.Entry("09100001", 5, sequence: 3) with { IndividualName = "ab", DfiAccountNumber = "7", DiscretionaryData = "q" };
        var file = Make.SingleBatchFile(new[] { entry });

        var lines = Ach.Lines(NachaWriter.Write(file));

        var expected = Ach.Entry(22, "09100001", "7", 5, "ID3", "ab", 0, Make.Odfi + "0000003", discretionary: "q");
        Assert.Equal(expected, lines[2]);
        Assert.Equal("ab" + new string(' ', 20), lines[2].Substring(54, 22));
        Assert.Equal("7" + new string(' ', 16), lines[2].Substring(12, 17));
        Assert.Equal("0000000005", lines[2].Substring(29, 10));
        Assert.Equal("0000001", lines[1].Substring(87, 7));
    }

    [Fact]
    public void Case_IsNeverForced()
    {
        var entry = Make.Entry("09100001") with { IndividualName = "mixed Case Name" };

        var lines = Ach.Lines(NachaWriter.Write(Make.SingleBatchFile(new[] { entry })));

        Assert.Equal("mixed Case Name".PadRight(22), lines[2].Substring(54, 22));
    }

    [Fact]
    public void ReturnAndChangeAddenda_WriteExactRecords()
    {
        var returnAddenda = new ReturnAddenda { ReturnReasonCode = "R01", OriginalEntryTraceNumber = "123456780000001", OriginalReceivingDfiIdentification = "09100001", AddendaInformation = "INSUFFICIENT FUNDS", TraceNumber = "091000010000001" };
        var changeAddenda = new ChangeAddenda { ChangeCode = "C01", OriginalEntryTraceNumber = "123456780000002", OriginalReceivingDfiIdentification = "09100001", CorrectedData = "99887766", TraceNumber = "091000010000002" };
        var e1 = Make.Entry("12345678", 0, TransactionCode.CheckingReturnOrNocCredit, 1, "09100001", returnAddenda);
        var e2 = Make.Entry("12345678", 0, TransactionCode.CheckingReturnOrNocCredit, 2, "09100001", changeAddenda);

        var lines = Ach.Lines(NachaWriter.Write(Make.File(new Batch(Make.Header(odfi: "09100001"), new[] { e1, e2 }))));

        Assert.Equal(Ach.Addenda99("R01", "123456780000001", "09100001", "INSUFFICIENT FUNDS", "091000010000001"), lines[3]);
        Assert.Equal(Ach.Addenda98("123456780000002", "09100001", "C01", "99887766", "091000010000002"), lines[5]);
        Assert.Equal('1', lines[2][78]);
        Assert.Equal('1', lines[4][78]);
    }

    [Fact]
    public void AddendaIndicator_IsDerivedFromAddenda_NotTrustedFromModel()
    {
        var addenda = new PaymentRelatedAddenda { PaymentRelatedInformation = "X", EntryDetailSequenceNumber = 1 };
        var lying = Make.Entry("09100001", 100, TransactionCode.CheckingCredit, 1, Make.Odfi, addenda) with { AddendaRecordIndicator = false };
        var missing = Make.Entry("09100001", 100, TransactionCode.CheckingCredit, 2) with { AddendaRecordIndicator = true };

        var lines = Ach.Lines(NachaWriter.Write(Make.SingleBatchFile(new[] { lying, missing })));

        Assert.Equal('1', lines[2][78]);
        Assert.Equal('0', lines[4][78]);
    }

    [Fact]
    public void StaleControlsInModel_AreIgnored_AndRecomputed()
    {
        var header = Make.Header();
        var entries = new[] { Make.Entry("09100001", 500), Make.Entry("02100002", 700, TransactionCode.CheckingDebit, 2) };
        var stale = new BatchControl { ServiceClassCode = ServiceClassCode.CreditsOnly, EntryAddendaCount = 99, EntryHash = 1, TotalCreditCents = 1, TotalDebitCents = 1, MessageAuthenticationCode = "KEEPME", BatchNumber = 42, CompanyIdentification = "WRONG", OriginatingDfiIdentification = "00000000" };
        var staleFile = new FileControl { BatchCount = 9, BlockCount = 9, EntryAddendaCount = 9, EntryHash = 9, TotalCreditCents = 9, TotalDebitCents = 9 };
        var file = new NachaFile(Make.FileHeader(), new[] { new Batch(header, entries, stale) }, staleFile);

        var lines = Ach.Lines(NachaWriter.Write(file));

        var expectedBatchControl = Ach.BatchControl(200, 2, 11200003, 700, 500, "1234567890", Make.Odfi, 1, "KEEPME");
        Assert.Equal(expectedBatchControl, lines[4]);
        Assert.Equal(Ach.FileControl(1, 1, 2, 11200003, 700, 500), lines[5]);
    }

    public static IEnumerable<object[]> TooLong()
    {
        yield return new object[] { "CompanyName 17", (Func<NachaFile>)(() => Wrap(h => h with { CompanyName = new string('A', 17) })), "Company Name" };
        yield return new object[] { "CompanyDiscretionary 21", (Func<NachaFile>)(() => Wrap(h => h with { CompanyDiscretionaryData = new string('A', 21) })), "Company Discretionary Data" };
        yield return new object[] { "CompanyId 11", (Func<NachaFile>)(() => Wrap(h => h with { CompanyIdentification = new string('1', 11) })), "Company Identification" };
        yield return new object[] { "Description 11", (Func<NachaFile>)(() => Wrap(h => h with { CompanyEntryDescription = new string('A', 11) })), "Company Entry Description" };
        yield return new object[] { "SEC 4", (Func<NachaFile>)(() => Wrap(h => h with { StandardEntryClassCode = "PPDX" })), "Standard Entry Class" };
        yield return new object[] { "SEC 2", (Func<NachaFile>)(() => Wrap(h => h with { StandardEntryClassCode = "PP" })), "Standard Entry Class" };
        yield return new object[] { "Effective date 7", (Func<NachaFile>)(() => Wrap(h => h with { EffectiveEntryDate = "2610161" })), "Effective Entry Date" };
        yield return new object[] { "Settlement 4", (Func<NachaFile>)(() => Wrap(h => h with { SettlementDate = "1234" })), "Settlement Date" };
        yield return new object[] { "ODFI 7 digits", (Func<NachaFile>)(() => Wrap(h => h with { OriginatingDfiIdentification = "1234567" })), "Originating DFI" };
        yield return new object[] { "ODFI letters", (Func<NachaFile>)(() => Wrap(h => h with { OriginatingDfiIdentification = "1234567A" })), "Originating DFI" };
        yield return new object[] { "Batch number 8 digits", (Func<NachaFile>)(() => Wrap(h => h with { BatchNumber = 10_000_000 })), "Batch Number" };
        yield return new object[] { "Batch number negative", (Func<NachaFile>)(() => Wrap(h => h with { BatchNumber = -1 })), "Batch Number" };
        yield return new object[] { "Service class 4 digits", (Func<NachaFile>)(() => Wrap(h => h with { ServiceClassCode = (ServiceClassCode)1000 })), "Service Class Code" };
        yield return new object[] { "Account 18", (Func<NachaFile>)(() => WrapEntry(e => e with { DfiAccountNumber = new string('1', 18) })), "DFI Account Number" };
        yield return new object[] { "Individual id 16", (Func<NachaFile>)(() => WrapEntry(e => e with { IndividualIdentificationNumber = new string('1', 16) })), "Individual Identification Number" };
        yield return new object[] { "Individual name 23", (Func<NachaFile>)(() => WrapEntry(e => e with { IndividualName = new string('A', 23) })), "Individual Name" };
        yield return new object[] { "Discretionary 3", (Func<NachaFile>)(() => WrapEntry(e => e with { DiscretionaryData = "ABC" })), "Discretionary Data" };
        yield return new object[] { "Trace 14", (Func<NachaFile>)(() => WrapEntry(e => e with { TraceNumber = "12345678000000" })), "Trace Number" };
        yield return new object[] { "Trace 16", (Func<NachaFile>)(() => WrapEntry(e => e with { TraceNumber = "1234567800000011" })), "Trace Number" };
        yield return new object[] { "Trace letters", (Func<NachaFile>)(() => WrapEntry(e => e with { TraceNumber = "12345678000000A" })), "Trace Number" };
        yield return new object[] { "Transaction code 100", (Func<NachaFile>)(() => WrapEntry(e => e with { TransactionCode = (TransactionCode)100 })), "transaction code" };
        yield return new object[] { "Check digit letter", (Func<NachaFile>)(() => WrapEntry(e => e with { CheckDigit = 'X' })), "Check Digit" };
        yield return new object[] { "Priority 100", (Func<NachaFile>)(() => WrapFile(h => h with { PriorityCode = 100 })), "Priority Code" };
        yield return new object[] { "Destination 11", (Func<NachaFile>)(() => WrapFile(h => h with { ImmediateDestination = "12345678901" })), "Immediate Destination" };
        yield return new object[] { "Origin 11", (Func<NachaFile>)(() => WrapFile(h => h with { ImmediateOrigin = "12345678901" })), "Immediate Origin" };
        yield return new object[] { "File date 7", (Func<NachaFile>)(() => WrapFile(h => h with { FileCreationDate = "2610151" })), "File Creation Date" };
        yield return new object[] { "File time 5", (Func<NachaFile>)(() => WrapFile(h => h with { FileCreationTime = "09301" })), "File Creation Time" };
        yield return new object[] { "Dest name 24", (Func<NachaFile>)(() => WrapFile(h => h with { ImmediateDestinationName = new string('A', 24) })), "Immediate Destination Name" };
        yield return new object[] { "Origin name 24", (Func<NachaFile>)(() => WrapFile(h => h with { ImmediateOriginName = new string('A', 24) })), "Immediate Origin Name" };
        yield return new object[] { "Reference 9", (Func<NachaFile>)(() => WrapFile(h => h with { ReferenceCode = new string('A', 9) })), "Reference Code" };
        yield return new object[] { "Record size 95", (Func<NachaFile>)(() => WrapFile(h => h with { RecordSize = 95 })), "Record Size" };
        yield return new object[] { "Blocking 12", (Func<NachaFile>)(() => WrapFile(h => h with { BlockingFactor = 12 })), "Blocking Factor" };
        yield return new object[] { "Format 2", (Func<NachaFile>)(() => WrapFile(h => h with { FormatCode = 2 })), "Format Code" };
        yield return new object[] { "05 info 81", (Func<NachaFile>)(() => WrapEntry(e => e with { Addenda = new Addenda[] { new PaymentRelatedAddenda { PaymentRelatedInformation = new string('A', 81) } } })), "Payment Related Information" };
        yield return new object[] { "05 sequence 5 digits", (Func<NachaFile>)(() => WrapEntry(e => e with { Addenda = new Addenda[] { new PaymentRelatedAddenda { AddendaSequenceNumber = 10_000 } } })), "Addenda Sequence Number" };
        yield return new object[] { "99 reason 4", (Func<NachaFile>)(() => WrapEntry(e => e with { Addenda = new Addenda[] { new ReturnAddenda { ReturnReasonCode = "R011" } } })), "Return Reason Code" };
        yield return new object[] { "98 corrected data 30", (Func<NachaFile>)(() => WrapEntry(e => e with { Addenda = new Addenda[] { new ChangeAddenda { ChangeCode = "C01", OriginalEntryTraceNumber = "123456780000001", OriginalReceivingDfiIdentification = "09100001", TraceNumber = "091000010000001", CorrectedData = new string('A', 30) } } })), "Corrected Data" };
        yield return new object[] { "raw body 92", (Func<NachaFile>)(() => WrapEntry(e => e with { Addenda = new Addenda[] { new RawAddenda(AddendaTypeCode.PointOfSale) { Body = new string('A', 92) } } })), "Addenda Body" };
        yield return new object[] { "MAC 20", (Func<NachaFile>)(() => new NachaFile(Make.FileHeader(), new[] { new Batch(Make.Header(), new[] { Make.Entry("09100001") }, BatchControl.Compute(Make.Header(), new[] { Make.Entry("09100001") }, new string('M', 20))) })), "Message Authentication Code" };
    }

    private static NachaFile Wrap(Func<BatchHeader, BatchHeader> edit) =>
        Make.File(new Batch(edit(Make.Header()), new[] { Make.Entry("09100001") }));

    private static NachaFile WrapEntry(Func<EntryDetail, EntryDetail> edit) =>
        Make.SingleBatchFile(new[] { edit(Make.Entry("09100001")) });

    private static NachaFile WrapFile(Func<FileHeader, FileHeader> edit) =>
        new(edit(Make.FileHeader()), new[] { Make.Batch(new[] { Make.Entry("09100001") }) });

    [Theory]
    [MemberData(nameof(TooLong))]
    public void Write_RejectsValuesThatDoNotFitTheirField_NamingTheField(string name, Func<NachaFile> build, string field)
    {
        NachaFile file;
        try
        {
            file = build();
        }
        catch (NachaWriteException ex)
        {
            Assert.Contains(field, ex.Message, StringComparison.Ordinal);
            return;
        }

        var ex2 = Assert.Throws<NachaWriteException>(() => NachaWriter.Write(file));
        Assert.True(ex2.Message.Contains(field, StringComparison.Ordinal), $"{name}: {ex2.Message}");
    }

    [Theory]
    [InlineData("caf\u00E9")]
    [InlineData("TAB\there")]
    [InlineData("new\nline")]
    [InlineData("cr\rhere")]
    [InlineData("smart\u2019quote")]
    [InlineData("nul\0")]
    [InlineData("\u2014")]
    public void Write_RejectsNonPrintableAscii(string value)
    {
        var entry = Make.Entry("09100001") with { IndividualName = value };

        var ex = Assert.Throws<NachaWriteException>(() => NachaWriter.Write(Make.SingleBatchFile(new[] { entry })));

        Assert.Contains("Individual Name", ex.Message, StringComparison.Ordinal);
        Assert.Contains("printable ASCII", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Write_AcceptsFullPrintableAsciiRange()
    {
        var all = new string(Enumerable.Range(0x21, 0x7E - 0x21 + 1).Select(i => (char)i).ToArray());
        var entry = Make.Entry("09100001") with { IndividualName = all[..22], DfiAccountNumber = all[22..39] };

        var text = NachaWriter.Write(Make.SingleBatchFile(new[] { entry }));

        var parsed = NachaParser.Parse(text);
        Assert.Equal(all[..22], parsed.Batches[0].Entries[0].IndividualName);
        Assert.Equal(all[22..39], parsed.Batches[0].Entries[0].DfiAccountNumber);
    }

    [Fact]
    public void UnknownTransactionCode_CannotBeTotalled()
    {
        var entry = Make.Entry("09100001", code: (TransactionCode)73);

        var ex = Assert.Throws<NachaWriteException>(() => Make.SingleBatchFile(new[] { entry }));

        Assert.Contains("transaction code", ex.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(NachaLineEnding.Lf, "\n", true)]
    [InlineData(NachaLineEnding.CrLf, "\r\n", true)]
    [InlineData(NachaLineEnding.Lf, "\n", false)]
    [InlineData(NachaLineEnding.CrLf, "\r\n", false)]
    public void LineEndings_AreExact(NachaLineEnding ending, string newline, bool terminate)
    {
        var file = Make.SingleBatchFile(new[] { Make.Entry("09100001") });

        var text = NachaWriter.Write(file, new NachaWriterOptions { LineEnding = ending, TerminateLastRecord = terminate });

        var records = 10;
        Assert.Equal((records * 94) + ((records - (terminate ? 0 : 1)) * newline.Length), text.Length);
        Assert.Equal(terminate, text.EndsWith(newline, StringComparison.Ordinal));
        Assert.Equal(records - (terminate ? 0 : 1), text.Split(newline).Length - 1);
    }

    [Fact]
    public void NoLineEnding_ConcatenatesRecords()
    {
        var file = Make.SingleBatchFile(new[] { Make.Entry("09100001") });

        var text = NachaWriter.Write(file, new NachaWriterOptions { LineEnding = NachaLineEnding.None });

        Assert.Equal(940, text.Length);
        Assert.DoesNotContain('\n', text);
    }

    [Fact]
    public void DefaultOptions_AreLfAndTerminated()
    {
        var options = new NachaWriterOptions();

        Assert.Equal(NachaLineEnding.Lf, options.LineEnding);
        Assert.True(options.TerminateLastRecord);
    }

    [Fact]
    public void WriteBytes_IsAsciiOfWrite()
    {
        var file = PpdModel();

        var bytes = NachaWriter.WriteBytes(file);

        Assert.Equal(System.Text.Encoding.ASCII.GetBytes(NachaWriter.Write(file)), bytes);
        Assert.All(bytes, b => Assert.True(b < 0x80));
        Assert.Equal(950, bytes.Length);
    }

    [Fact]
    public void NullArguments_AreRejected()
    {
        Assert.Throws<ArgumentNullException>(() => NachaWriter.Write(null!));
        Assert.Throws<ArgumentNullException>(() => NachaWriter.WriteBytes(null!));
        Assert.Throws<ArgumentNullException>(() => NachaWriter.Write(PpdModel(), null!));
    }

    [Fact]
    public void Model_IsImmutable_ChildListsAreCopiedAndReadOnly()
    {
        var entries = new[] { Make.Entry("09100001") };
        var batch = new Batch(Make.Header(), entries);

        entries[0] = Make.Entry("02100002");

        Assert.Equal("09100001", batch.Entries[0].ReceivingDfiIdentification);
        Assert.False(batch.Entries is List<EntryDetail>);
        Assert.Throws<NotSupportedException>(() => ((IList<EntryDetail>)batch.Entries).Add(entries[0]));
        var file = new NachaFile(Make.FileHeader(), new[] { batch });
        Assert.Throws<NotSupportedException>(() => ((IList<Batch>)file.Batches).Clear());
    }

    [Fact]
    public void Write_DoesNotMutateTheModel()
    {
        var file = PpdModel();
        var before = file.Batches[0].Control;

        var first = NachaWriter.Write(file);
        var second = NachaWriter.Write(file);

        Assert.Equal(first, second);
        Assert.Same(before, file.Batches[0].Control);
    }

    [Fact]
    public void WriterOutput_ForPrenoteAndMixedFile_MatchesIndependentBuilder()
    {
        var entries = new[]
        {
            Make.Entry("09100001", 0, TransactionCode.CheckingPrenoteCredit, 1),
            Make.Entry("02100002", 2500, TransactionCode.CheckingDebit, 2),
        };
        var file = Make.SingleBatchFile(entries);

        var expected = Ach.Join(new[]
        {
            Ach.FileHeader(destinationName: "BANK", originName: "ACME", reference: ""),
            Ach.BatchHeader(serviceClass: 200, company: "ACME", effective: "261016"),
            Ach.Entry(23, "09100001", "ACCT1", 0, "ID1", "NAME 1", 0, Make.Odfi + "0000001"),
            Ach.Entry(27, "02100002", "ACCT2", 2500, "ID2", "NAME 2", 0, Make.Odfi + "0000002"),
            Ach.BatchControl(200, 2, 11200003, 2500, 0, "1234567890", Make.Odfi, 1),
            Ach.FileControl(1, 1, 2, 11200003, 2500, 0),
            Ach.Filler(), Ach.Filler(), Ach.Filler(), Ach.Filler(),
        });
        Assert.Equal(expected, NachaWriter.Write(file));
    }
}
