using BatchControlLayout = Nacha.Internal.RecordLayout.BatchControl;
using BatchHeaderLayout = Nacha.Internal.RecordLayout.BatchHeader;
using EntryLayout = Nacha.Internal.RecordLayout.EntryDetail;
using FileControlLayout = Nacha.Internal.RecordLayout.FileControl;
using FileHeaderLayout = Nacha.Internal.RecordLayout.FileHeader;

namespace Nacha.Internal;

internal static class NachaReader
{
    private enum State
    {
        ExpectFileHeader,
        BetweenBatches,
        InBatch,
        InEntry,
        AfterFileControl,
    }

    public static NachaFile Read(string text)
    {
        var records = RecordSplitter.Split(text);
        var state = State.ExpectFileHeader;
        FileHeader? header = null;
        FileControl? fileControl = null;
        var batches = new List<Batch>();
        BatchHeader? batchHeader = null;
        var batchStart = 0;
        var entries = new List<EntryDetail>();
        EntryDetail? entry = null;
        var addenda = new List<Addenda>();
        var filler = 0;

        for (var i = 0; i < records.Count; i++)
        {
            var number = i + 1;
            var record = records[i];
            var type = record[0];
            var reader = new RecordReader(record, number);
            if (!IsKnownType(type))
            {
                throw new NachaParseException(NachaErrorCode.UnknownRecordType, $"Unknown record type '{type}'", number);
            }

            if (state == State.AfterFileControl)
            {
                if (type == RecordLayout.FileControlType && IsFiller(record))
                {
                    filler++;
                    continue;
                }

                throw new NachaParseException(
                    NachaErrorCode.RecordOutOfSequence,
                    $"Unexpected {TypeName(type)} record after the file control; only all-nines filler records may follow",
                    number);
            }

            switch (type)
            {
                case RecordLayout.FileHeaderType:
                    Require(state == State.ExpectFileHeader, type, number, state, batchStart);
                    header = ParseFileHeader(reader);
                    state = State.BetweenBatches;
                    break;

                case RecordLayout.BatchHeaderType:
                    Require(state == State.BetweenBatches, type, number, state, batchStart);
                    ThrowIfIat(reader);
                    batchHeader = ParseBatchHeader(reader);
                    batchStart = number;
                    entries = new List<EntryDetail>();
                    state = State.InBatch;
                    break;

                case RecordLayout.EntryDetailType:
                    Require(state is State.InBatch or State.InEntry, type, number, state, batchStart);
                    FlushEntry(ref entry, addenda, entries);
                    entry = ParseEntry(reader);
                    addenda = new List<Addenda>();
                    state = State.InEntry;
                    break;

                case RecordLayout.AddendaType:
                    Require(state == State.InEntry, type, number, state, batchStart);
                    addenda.Add(ParseAddenda(reader));
                    break;

                case RecordLayout.BatchControlType:
                    Require(state is State.InBatch or State.InEntry, type, number, state, batchStart);
                    FlushEntry(ref entry, addenda, entries);
                    batches.Add(new Batch(batchHeader!, entries, ParseBatchControl(reader)));
                    batchHeader = null;
                    state = State.BetweenBatches;
                    break;

                default:
                    if (state is State.InBatch or State.InEntry)
                    {
                        throw MissingBatchControl(batchStart, number);
                    }

                    Require(state == State.BetweenBatches, type, number, state, batchStart);
                    fileControl = ParseFileControl(reader);
                    state = State.AfterFileControl;
                    break;
            }
        }

        if (state is State.InBatch or State.InEntry)
        {
            throw MissingBatchControl(batchStart, records.Count);
        }

        if (state != State.AfterFileControl)
        {
            throw new NachaParseException(NachaErrorCode.MissingControl, "File control record missing", records.Count);
        }

        return new NachaFile(header!, batches, fileControl!, filler);
    }

    private static NachaParseException MissingBatchControl(int batchStart, int number) =>
        new(
            NachaErrorCode.MissingControl,
            $"Batch control record missing for the batch that started at record {batchStart}",
            number);

    private static bool IsKnownType(char type) =>
        type is RecordLayout.FileHeaderType or RecordLayout.BatchHeaderType or RecordLayout.EntryDetailType
            or RecordLayout.AddendaType or RecordLayout.BatchControlType or RecordLayout.FileControlType;

    private static bool IsFiller(string record) => record.AsSpan().IndexOfAnyExcept(RecordLayout.FillerChar) < 0;

    private static string TypeName(char type) => type switch
    {
        RecordLayout.FileHeaderType => "file header",
        RecordLayout.BatchHeaderType => "batch header",
        RecordLayout.EntryDetailType => "entry detail",
        RecordLayout.AddendaType => "addenda",
        RecordLayout.BatchControlType => "batch control",
        _ => "file control",
    };

    private static void Require(bool allowed, char type, int number, State state, int batchStart)
    {
        if (allowed)
        {
            return;
        }

        var context = state switch
        {
            State.ExpectFileHeader => "expected the file header record first",
            State.BetweenBatches => "expected a batch header or the file control record",
            State.InBatch => $"expected an entry detail or batch control record for the batch that started at record {batchStart}",
            _ => $"expected an entry detail, addenda or batch control record for the batch that started at record {batchStart}",
        };
        throw new NachaParseException(NachaErrorCode.RecordOutOfSequence, $"Unexpected {TypeName(type)} record; {context}", number);
    }

    private static void FlushEntry(ref EntryDetail? entry, List<Addenda> addenda, List<EntryDetail> entries)
    {
        if (entry is null)
        {
            return;
        }

        entries.Add(entry with { Addenda = Array.AsReadOnly(addenda.ToArray()) });
        entry = null;
    }

    private static void ThrowIfIat(RecordReader reader)
    {
        if (string.Equals(reader.Raw(RecordLayout.BatchHeader.StandardEntryClass), StandardEntryClasses.IatCode, StringComparison.Ordinal))
        {
            throw reader.Error(
                NachaErrorCode.IatNotSupported,
                "IAT batches are not supported in this version",
                RecordLayout.BatchHeader.StandardEntryClass);
        }
    }

    private static FileHeader ParseFileHeader(RecordReader r)
    {
        var header = new FileHeader
        {
            PriorityCode = r.Int(FileHeaderLayout.PriorityCode),
            ImmediateDestination = r.Trimmed(FileHeaderLayout.ImmediateDestination),
            ImmediateOrigin = r.Trimmed(FileHeaderLayout.ImmediateOrigin),
            FileCreationDate = r.Text(FileHeaderLayout.CreationDate),
            FileCreationTime = r.Text(FileHeaderLayout.CreationTime),
            FileIdModifier = r.Char(FileHeaderLayout.IdModifier),
            RecordSize = r.Int(FileHeaderLayout.RecordSize),
            BlockingFactor = r.Int(FileHeaderLayout.BlockingFactor),
            FormatCode = r.Int(FileHeaderLayout.FormatCode),
            ImmediateDestinationName = r.Text(FileHeaderLayout.DestinationName),
            ImmediateOriginName = r.Text(FileHeaderLayout.OriginName),
            ReferenceCode = r.Text(FileHeaderLayout.ReferenceCode),
        };
        RequireValue(r, FileHeaderLayout.RecordSize, header.RecordSize, RecordLayout.FileRecordSize);
        RequireValue(r, FileHeaderLayout.BlockingFactor, header.BlockingFactor, RecordLayout.BlockingFactor);
        RequireValue(r, FileHeaderLayout.FormatCode, header.FormatCode, RecordLayout.FileFormatCode);
        return header;
    }

    private static void RequireValue(RecordReader r, Field field, int actual, int expected)
    {
        if (actual != expected)
        {
            throw r.Error(NachaErrorCode.UnsupportedFileFormat, $"{field.Name} must be {expected} but is {actual}", field);
        }
    }

    private static BatchHeader ParseBatchHeader(RecordReader r)
    {
        return new BatchHeader
        {
            ServiceClassCode = (ServiceClassCode)r.Int(BatchHeaderLayout.ServiceClassCode),
            CompanyName = r.Text(BatchHeaderLayout.CompanyName),
            CompanyDiscretionaryData = r.Text(BatchHeaderLayout.CompanyDiscretionaryData),
            CompanyIdentification = r.Text(BatchHeaderLayout.CompanyIdentification),
            StandardEntryClassCode = r.Raw(BatchHeaderLayout.StandardEntryClass),
            CompanyEntryDescription = r.Text(BatchHeaderLayout.CompanyEntryDescription),
            CompanyDescriptiveDate = r.Text(BatchHeaderLayout.CompanyDescriptiveDate),
            EffectiveEntryDate = r.Text(BatchHeaderLayout.EffectiveEntryDate),
            SettlementDate = r.Text(BatchHeaderLayout.SettlementDate),
            OriginatorStatusCode = r.Char(BatchHeaderLayout.OriginatorStatusCode),
            OriginatingDfiIdentification = r.Digits(BatchHeaderLayout.OriginatingDfi),
            BatchNumber = r.Int(BatchHeaderLayout.BatchNumber),
        };
    }

    private static EntryDetail ParseEntry(RecordReader r)
    {
        return new EntryDetail
        {
            TransactionCode = (TransactionCode)r.Int(EntryLayout.TransactionCode),
            ReceivingDfiIdentification = r.Digits(EntryLayout.ReceivingDfi),
            CheckDigit = r.Digits(EntryLayout.CheckDigit)[0],
            DfiAccountNumber = r.Text(EntryLayout.DfiAccountNumber),
            AmountCents = r.Long(EntryLayout.Amount),
            IndividualIdentificationNumber = r.Text(EntryLayout.IndividualIdentification),
            IndividualName = r.Text(EntryLayout.IndividualName),
            DiscretionaryData = r.Text(EntryLayout.DiscretionaryData),
            AddendaRecordIndicator = ParseIndicator(r),
            TraceNumber = r.Digits(EntryLayout.TraceNumber),
        };
    }

    private static bool ParseIndicator(RecordReader r)
    {
        var field = EntryLayout.AddendaIndicator;
        return r.Char(field) switch
        {
            RecordLayout.AddendaIndicatorNo => false,
            RecordLayout.AddendaIndicatorYes => true,
            var other => throw r.Error(NachaErrorCode.InvalidFieldValue, $"Addenda record indicator must be 0 or 1, found '{other}'", field),
        };
    }

    private static Addenda ParseAddenda(RecordReader r)
    {
        var typeCode = r.Int(RecordLayout.Addenda.TypeCode);
        return typeCode switch
        {
            RecordLayout.TypeCodePaymentRelated => new PaymentRelatedAddenda
            {
                PaymentRelatedInformation = r.Text(RecordLayout.PaymentRelated.Information),
                AddendaSequenceNumber = r.Int(RecordLayout.PaymentRelated.SequenceNumber),
                EntryDetailSequenceNumber = r.Int(RecordLayout.PaymentRelated.EntryDetailSequence),
            },
            RecordLayout.TypeCodeNotificationOfChange => new ChangeAddenda
            {
                OriginalEntryTraceNumber = r.Digits(RecordLayout.Change.OriginalTrace),
                OriginalReceivingDfiIdentification = r.Digits(RecordLayout.Change.OriginalRdfi),
                ChangeCode = r.Text(RecordLayout.Change.ChangeCode),
                CorrectedData = r.Text(RecordLayout.Change.CorrectedData),
                TraceNumber = r.Digits(RecordLayout.Change.TraceNumber),
            },
            RecordLayout.TypeCodeReturn => new ReturnAddenda
            {
                ReturnReasonCode = r.Text(RecordLayout.Return.ReasonCode),
                OriginalEntryTraceNumber = r.Digits(RecordLayout.Return.OriginalTrace),
                DateOfDeath = r.Text(RecordLayout.Return.DateOfDeath),
                OriginalReceivingDfiIdentification = r.Digits(RecordLayout.Return.OriginalRdfi),
                AddendaInformation = r.Text(RecordLayout.Return.AddendaInformation),
                TraceNumber = r.Digits(RecordLayout.Return.TraceNumber),
            },
            _ => new RawAddenda((AddendaTypeCode)typeCode) { Body = r.Text(RecordLayout.Addenda.Body) },
        };
    }

    private static BatchControl ParseBatchControl(RecordReader r)
    {
        return new BatchControl
        {
            ServiceClassCode = (ServiceClassCode)r.Int(BatchControlLayout.ServiceClassCode),
            EntryAddendaCount = r.Int(BatchControlLayout.EntryAddendaCount),
            EntryHash = r.Long(BatchControlLayout.EntryHash),
            TotalDebitCents = r.Long(BatchControlLayout.TotalDebit),
            TotalCreditCents = r.Long(BatchControlLayout.TotalCredit),
            CompanyIdentification = r.Text(BatchControlLayout.CompanyIdentification),
            MessageAuthenticationCode = r.Text(BatchControlLayout.MessageAuthenticationCode),
            OriginatingDfiIdentification = r.Digits(BatchControlLayout.OriginatingDfi),
            BatchNumber = r.Int(BatchControlLayout.BatchNumber),
        };
    }

    private static FileControl ParseFileControl(RecordReader r)
    {
        return new FileControl
        {
            BatchCount = r.Int(FileControlLayout.BatchCount),
            BlockCount = r.Int(FileControlLayout.BlockCount),
            EntryAddendaCount = r.Int(FileControlLayout.EntryAddendaCount),
            EntryHash = r.Long(FileControlLayout.EntryHash),
            TotalDebitCents = r.Long(FileControlLayout.TotalDebit),
            TotalCreditCents = r.Long(FileControlLayout.TotalCredit),
        };
    }
}
