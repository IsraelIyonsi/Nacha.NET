using BatchControlLayout = Nacha.Internal.RecordLayout.BatchControl;
using BatchHeaderLayout = Nacha.Internal.RecordLayout.BatchHeader;
using ChangeLayout = Nacha.Internal.RecordLayout.Change;
using EntryLayout = Nacha.Internal.RecordLayout.EntryDetail;
using FileControlLayout = Nacha.Internal.RecordLayout.FileControl;
using FileHeaderLayout = Nacha.Internal.RecordLayout.FileHeader;
using PaymentLayout = Nacha.Internal.RecordLayout.PaymentRelated;
using ReturnLayout = Nacha.Internal.RecordLayout.Return;

namespace Nacha.Internal;

internal static class RecordWriter
{
    public static List<string> Build(NachaFile file)
    {
        var records = new List<string> { FileHeaderRecord(file.Header) };
        foreach (var batch in file.Batches)
        {
            records.Add(BatchHeaderRecord(batch.Header));
            foreach (var entry in batch.Entries)
            {
                records.Add(EntryRecord(entry));
                records.AddRange(entry.Addenda.Select(AddendaRecord));
            }

            records.Add(BatchControlRecord(batch));
        }

        var control = FileControl.Compute(file.Batches);
        records.Add(FileControlRecord(control));
        var filler = new string(RecordLayout.FillerChar, RecordLayout.RecordLength);
        var padded = control.BlockCount * RecordLayout.BlockingFactor;
        while (records.Count < padded)
        {
            records.Add(filler);
        }

        return records;
    }

    private static string FileHeaderRecord(FileHeader h) =>
        new RecordBuilder(RecordLayout.FileHeaderType)
            .Number(FileHeaderLayout.PriorityCode, h.PriorityCode)
            .AlphaRight(FileHeaderLayout.ImmediateDestination, h.ImmediateDestination)
            .AlphaRight(FileHeaderLayout.ImmediateOrigin, h.ImmediateOrigin)
            .Alpha(FileHeaderLayout.CreationDate, h.FileCreationDate)
            .Alpha(FileHeaderLayout.CreationTime, h.FileCreationTime)
            .Char(FileHeaderLayout.IdModifier, h.FileIdModifier)
            .Fixed(FileHeaderLayout.RecordSize, RecordLayout.FileRecordSize, h.RecordSize)
            .Fixed(FileHeaderLayout.BlockingFactor, RecordLayout.BlockingFactor, h.BlockingFactor)
            .Fixed(FileHeaderLayout.FormatCode, RecordLayout.FileFormatCode, h.FormatCode)
            .Alpha(FileHeaderLayout.DestinationName, h.ImmediateDestinationName)
            .Alpha(FileHeaderLayout.OriginName, h.ImmediateOriginName)
            .Alpha(FileHeaderLayout.ReferenceCode, h.ReferenceCode)
            .Build();

    private static string BatchHeaderRecord(BatchHeader h) =>
        new RecordBuilder(RecordLayout.BatchHeaderType)
            .Number(BatchHeaderLayout.ServiceClassCode, (int)h.ServiceClassCode)
            .Alpha(BatchHeaderLayout.CompanyName, h.CompanyName)
            .Alpha(BatchHeaderLayout.CompanyDiscretionaryData, h.CompanyDiscretionaryData)
            .Alpha(BatchHeaderLayout.CompanyIdentification, h.CompanyIdentification)
            .AlphaExact(BatchHeaderLayout.StandardEntryClass, h.StandardEntryClassCode)
            .Alpha(BatchHeaderLayout.CompanyEntryDescription, h.CompanyEntryDescription)
            .Alpha(BatchHeaderLayout.CompanyDescriptiveDate, h.CompanyDescriptiveDate)
            .Alpha(BatchHeaderLayout.EffectiveEntryDate, h.EffectiveEntryDate)
            .Alpha(BatchHeaderLayout.SettlementDate, h.SettlementDate)
            .Char(BatchHeaderLayout.OriginatorStatusCode, h.OriginatorStatusCode)
            .Digits(BatchHeaderLayout.OriginatingDfi, h.OriginatingDfiIdentification)
            .Number(BatchHeaderLayout.BatchNumber, h.BatchNumber)
            .Build();

    private static string EntryRecord(EntryDetail e) =>
        new RecordBuilder(RecordLayout.EntryDetailType)
            .Number(EntryLayout.TransactionCode, (int)e.TransactionCode)
            .Digits(EntryLayout.ReceivingDfi, e.ReceivingDfiIdentification)
            .Digits(EntryLayout.CheckDigit, e.CheckDigit.ToString())
            .Alpha(EntryLayout.DfiAccountNumber, e.DfiAccountNumber)
            .Number(EntryLayout.Amount, e.AmountCents)
            .Alpha(EntryLayout.IndividualIdentification, e.IndividualIdentificationNumber)
            .Alpha(EntryLayout.IndividualName, e.IndividualName)
            .Alpha(EntryLayout.DiscretionaryData, e.DiscretionaryData)
            .Char(EntryLayout.AddendaIndicator, e.Addenda.Count > 0 ? RecordLayout.AddendaIndicatorYes : RecordLayout.AddendaIndicatorNo)
            .Digits(EntryLayout.TraceNumber, e.TraceNumber)
            .Build();

    private static string AddendaRecord(Addenda addenda) => addenda switch
    {
        PaymentRelatedAddenda a => AddendaHeader(a)
            .Alpha(PaymentLayout.Information, a.PaymentRelatedInformation)
            .Number(PaymentLayout.SequenceNumber, a.AddendaSequenceNumber)
            .Number(PaymentLayout.EntryDetailSequence, a.EntryDetailSequenceNumber)
            .Build(),
        ChangeAddenda a => AddendaHeader(a)
            .Digits(ChangeLayout.OriginalTrace, a.OriginalEntryTraceNumber)
            .Digits(ChangeLayout.OriginalRdfi, a.OriginalReceivingDfiIdentification)
            .AlphaExact(ChangeLayout.ChangeCode, a.ChangeCode)
            .Alpha(ChangeLayout.CorrectedData, a.CorrectedData)
            .Digits(ChangeLayout.TraceNumber, a.TraceNumber)
            .Build(),
        ReturnAddenda a => AddendaHeader(a)
            .AlphaExact(ReturnLayout.ReasonCode, a.ReturnReasonCode)
            .Digits(ReturnLayout.OriginalTrace, a.OriginalEntryTraceNumber)
            .Alpha(ReturnLayout.DateOfDeath, a.DateOfDeath)
            .Digits(ReturnLayout.OriginalRdfi, a.OriginalReceivingDfiIdentification)
            .Alpha(ReturnLayout.AddendaInformation, a.AddendaInformation)
            .Digits(ReturnLayout.TraceNumber, a.TraceNumber)
            .Build(),
        RawAddenda a => AddendaHeader(a).Alpha(RecordLayout.Addenda.Body, a.Body).Build(),
        _ => throw new NachaWriteException($"Unsupported addenda type {addenda.GetType().Name}"),
    };

    private static RecordBuilder AddendaHeader(Addenda addenda) =>
        new RecordBuilder(RecordLayout.AddendaType).Number(RecordLayout.Addenda.TypeCode, (int)addenda.TypeCode);

    private static string BatchControlRecord(Batch batch)
    {
        var control = BatchControl.Compute(batch.Header, batch.Entries, batch.Control.MessageAuthenticationCode);
        return new RecordBuilder(RecordLayout.BatchControlType)
            .Number(BatchControlLayout.ServiceClassCode, (int)control.ServiceClassCode)
            .Number(BatchControlLayout.EntryAddendaCount, control.EntryAddendaCount)
            .Number(BatchControlLayout.EntryHash, control.EntryHash)
            .Number(BatchControlLayout.TotalDebit, control.TotalDebitCents)
            .Number(BatchControlLayout.TotalCredit, control.TotalCreditCents)
            .Alpha(BatchControlLayout.CompanyIdentification, control.CompanyIdentification)
            .Alpha(BatchControlLayout.MessageAuthenticationCode, control.MessageAuthenticationCode)
            .Digits(BatchControlLayout.OriginatingDfi, control.OriginatingDfiIdentification)
            .Number(BatchControlLayout.BatchNumber, control.BatchNumber)
            .Build();
    }

    private static string FileControlRecord(FileControl control) =>
        new RecordBuilder(RecordLayout.FileControlType)
            .Number(FileControlLayout.BatchCount, control.BatchCount)
            .Number(FileControlLayout.BlockCount, control.BlockCount)
            .Number(FileControlLayout.EntryAddendaCount, control.EntryAddendaCount)
            .Number(FileControlLayout.EntryHash, control.EntryHash)
            .Number(FileControlLayout.TotalDebit, control.TotalDebitCents)
            .Number(FileControlLayout.TotalCredit, control.TotalCreditCents)
            .Build();
}
