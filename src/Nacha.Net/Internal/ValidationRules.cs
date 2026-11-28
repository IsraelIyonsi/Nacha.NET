using System.Globalization;

namespace Nacha.Internal;

internal interface IValidationRule
{
    IReadOnlyList<NachaErrorCode> Codes { get; }

    void Check(NachaFile file, List<ValidationFinding> findings);
}

internal static class ValidationRules
{
    public static readonly IReadOnlyList<IValidationRule> All = new IValidationRule[]
    {
        new EntryAddendaCountRule(),
        new EntryHashRule(),
        new TotalsRule(),
        new BatchCountRule(),
        new BlockCountRule(),
        new BlockPaddingRule(),
        new RoutingCheckDigitRule(),
        new AddendaIndicatorRule(),
        new TraceOdfiRule(),
        new BatchControlHeaderRule(),
        new ServiceClassRule(),
        new ZeroAmountRule(),
        new AmountRangeRule(),
        new TransactionCodeRule(),
        new AddendaSequenceRule(),
    };

    public static string Number(long value) => value.ToString(CultureInfo.InvariantCulture);

    public static string Number(Int128 value) => value.ToString(CultureInfo.InvariantCulture);
}

internal sealed class EntryAddendaCountRule : IValidationRule
{
    public IReadOnlyList<NachaErrorCode> Codes { get; } = new[] { NachaErrorCode.EntryAddendaCountMismatch };

    public void Check(NachaFile file, List<ValidationFinding> findings)
    {
        for (var b = 0; b < file.Batches.Count; b++)
        {
            var actual = ControlMath.Sum(file.Batches[b].Entries).RecordCount;
            if (file.Batches[b].Control.EntryAddendaCount != actual)
            {
                findings.Add(new ValidationFinding(
                    NachaErrorCode.EntryAddendaCountMismatch,
                    $"Batch entry/addenda count is {file.Batches[b].Control.EntryAddendaCount} but the batch contains {actual}",
                    b));
            }
        }

        var total = ControlMath.Sum(file.Batches.SelectMany(x => x.Entries)).RecordCount;
        if (file.Control.EntryAddendaCount != total)
        {
            findings.Add(new ValidationFinding(
                NachaErrorCode.EntryAddendaCountMismatch,
                $"File entry/addenda count is {file.Control.EntryAddendaCount} but the file contains {total}"));
        }
    }
}

internal sealed class EntryHashRule : IValidationRule
{
    public IReadOnlyList<NachaErrorCode> Codes { get; } = new[] { NachaErrorCode.EntryHashMismatch };

    public void Check(NachaFile file, List<ValidationFinding> findings)
    {
        for (var b = 0; b < file.Batches.Count; b++)
        {
            var actual = ControlMath.Sum(file.Batches[b].Entries).Hash;
            if (file.Batches[b].Control.EntryHash != actual)
            {
                findings.Add(new ValidationFinding(
                    NachaErrorCode.EntryHashMismatch,
                    $"Batch entry hash is {ValidationRules.Number(file.Batches[b].Control.EntryHash)} but the entries sum to {ValidationRules.Number(actual)}",
                    b));
            }
        }

        var total = ControlMath.Sum(file.Batches.SelectMany(x => x.Entries)).Hash;
        if (file.Control.EntryHash != total)
        {
            findings.Add(new ValidationFinding(
                NachaErrorCode.EntryHashMismatch,
                $"File entry hash is {ValidationRules.Number(file.Control.EntryHash)} but the entries sum to {ValidationRules.Number(total)}"));
        }
    }
}

internal sealed class TotalsRule : IValidationRule
{
    public IReadOnlyList<NachaErrorCode> Codes { get; } = new[] { NachaErrorCode.TotalDebitMismatch, NachaErrorCode.TotalCreditMismatch };

    public void Check(NachaFile file, List<ValidationFinding> findings)
    {
        for (var b = 0; b < file.Batches.Count; b++)
        {
            var control = file.Batches[b].Control;
            Compare(findings, "Batch", ControlMath.Sum(file.Batches[b].Entries), control.TotalDebitCents, control.TotalCreditCents, b);
        }

        Compare(
            findings,
            "File",
            ControlMath.Sum(file.Batches.SelectMany(x => x.Entries)),
            file.Control.TotalDebitCents,
            file.Control.TotalCreditCents,
            null);
    }

    private static void Compare(List<ValidationFinding> findings, string scope, EntryTotals totals, long debit, long credit, int? batch)
    {
        if (totals.DebitCents != debit)
        {
            findings.Add(new ValidationFinding(
                NachaErrorCode.TotalDebitMismatch,
                $"{scope} total debit is {ValidationRules.Number(debit)} cents but the entries sum to {ValidationRules.Number(totals.DebitCents)} cents",
                batch));
        }

        if (totals.CreditCents != credit)
        {
            findings.Add(new ValidationFinding(
                NachaErrorCode.TotalCreditMismatch,
                $"{scope} total credit is {ValidationRules.Number(credit)} cents but the entries sum to {ValidationRules.Number(totals.CreditCents)} cents",
                batch));
        }
    }
}

internal sealed class BatchCountRule : IValidationRule
{
    public IReadOnlyList<NachaErrorCode> Codes { get; } = new[] { NachaErrorCode.BatchCountMismatch };

    public void Check(NachaFile file, List<ValidationFinding> findings)
    {
        if (file.Control.BatchCount != file.Batches.Count)
        {
            findings.Add(new ValidationFinding(
                NachaErrorCode.BatchCountMismatch,
                $"File batch count is {file.Control.BatchCount} but the file contains {file.Batches.Count}"));
        }
    }
}

internal sealed class BlockCountRule : IValidationRule
{
    public IReadOnlyList<NachaErrorCode> Codes { get; } = new[] { NachaErrorCode.BlockCountMismatch };

    public void Check(NachaFile file, List<ValidationFinding> findings)
    {
        var records = ControlMath.TotalRecords(file.Batches);
        var blocks = ControlMath.BlockCount(records);
        if (file.Control.BlockCount != blocks)
        {
            findings.Add(new ValidationFinding(
                NachaErrorCode.BlockCountMismatch,
                $"File block count is {file.Control.BlockCount} but {records} record(s) require {blocks}"));
        }
    }
}

internal sealed class BlockPaddingRule : IValidationRule
{
    public IReadOnlyList<NachaErrorCode> Codes { get; } = new[] { NachaErrorCode.BlockPaddingMismatch };

    public void Check(NachaFile file, List<ValidationFinding> findings)
    {
        if (file.FillerRecordCount is not { } found)
        {
            return;
        }

        var records = ControlMath.TotalRecords(file.Batches);
        var expected = (ControlMath.BlockCount(records) * RecordLayout.BlockingFactor) - records;
        if (found != expected)
        {
            findings.Add(new ValidationFinding(
                NachaErrorCode.BlockPaddingMismatch,
                $"Expected {expected} filler record(s) but found {found}"));
        }
    }
}

internal sealed class RoutingCheckDigitRule : IValidationRule
{
    public IReadOnlyList<NachaErrorCode> Codes { get; } = new[] { NachaErrorCode.RoutingCheckDigitInvalid, NachaErrorCode.RoutingNumberMalformed };

    public void Check(NachaFile file, List<ValidationFinding> findings)
    {
        for (var b = 0; b < file.Batches.Count; b++)
        {
            var entries = file.Batches[b].Entries;
            for (var e = 0; e < entries.Count; e++)
            {
                var entry = entries[e];
                if (!AbaRoutingNumber.TryComputeCheckDigit(entry.ReceivingDfiIdentification, out var expected))
                {
                    findings.Add(new ValidationFinding(
                        NachaErrorCode.RoutingNumberMalformed,
                        $"Receiving DFI identification '{entry.ReceivingDfiIdentification}' is not eight digits",
                        b,
                        e));
                }
                else if (entry.CheckDigit - RecordLayout.ZeroChar != expected)
                {
                    findings.Add(new ValidationFinding(
                        NachaErrorCode.RoutingCheckDigitInvalid,
                        $"Receiving DFI check digit is {entry.CheckDigit} but the routing number {entry.ReceivingDfiRoutingNumber} requires {expected}",
                        b,
                        e));
                }
            }
        }
    }
}

internal sealed class AddendaIndicatorRule : IValidationRule
{
    public IReadOnlyList<NachaErrorCode> Codes { get; } = new[] { NachaErrorCode.AddendaIndicatorMismatch };

    public void Check(NachaFile file, List<ValidationFinding> findings)
    {
        for (var b = 0; b < file.Batches.Count; b++)
        {
            var entries = file.Batches[b].Entries;
            for (var e = 0; e < entries.Count; e++)
            {
                var entry = entries[e];
                if (entry.AddendaRecordIndicator is { } indicator && indicator != (entry.Addenda.Count > 0))
                {
                    findings.Add(new ValidationFinding(
                        NachaErrorCode.AddendaIndicatorMismatch,
                        $"Addenda record indicator is {(indicator ? 1 : 0)} but the entry has {entry.Addenda.Count} addenda record(s)",
                        b,
                        e));
                }
            }
        }
    }
}

internal sealed class TraceOdfiRule : IValidationRule
{
    public IReadOnlyList<NachaErrorCode> Codes { get; } = new[] { NachaErrorCode.TraceOdfiMismatch };

    public void Check(NachaFile file, List<ValidationFinding> findings)
    {
        for (var b = 0; b < file.Batches.Count; b++)
        {
            var batch = file.Batches[b];
            for (var e = 0; e < batch.Entries.Count; e++)
            {
                var entry = batch.Entries[e];
                if (entry.TraceOdfiIdentification != batch.Header.OriginatingDfiIdentification)
                {
                    findings.Add(new ValidationFinding(
                        NachaErrorCode.TraceOdfiMismatch,
                        $"Trace number {entry.TraceNumber} does not start with the batch ODFI {batch.Header.OriginatingDfiIdentification}",
                        b,
                        e));
                }
            }
        }
    }
}

internal sealed class BatchControlHeaderRule : IValidationRule
{
    public IReadOnlyList<NachaErrorCode> Codes { get; } = new[] { NachaErrorCode.BatchControlHeaderMismatch };

    public void Check(NachaFile file, List<ValidationFinding> findings)
    {
        for (var b = 0; b < file.Batches.Count; b++)
        {
            var header = file.Batches[b].Header;
            var control = file.Batches[b].Control;
            Compare(findings, b, "service class code", ((int)control.ServiceClassCode).ToString(CultureInfo.InvariantCulture), ((int)header.ServiceClassCode).ToString(CultureInfo.InvariantCulture));
            Compare(findings, b, "company identification", control.CompanyIdentification, header.CompanyIdentification);
            Compare(findings, b, "originating DFI identification", control.OriginatingDfiIdentification, header.OriginatingDfiIdentification);
            Compare(findings, b, "batch number", ValidationRules.Number(control.BatchNumber), ValidationRules.Number(header.BatchNumber));
        }
    }

    private static void Compare(List<ValidationFinding> findings, int batch, string field, string control, string header)
    {
        if (!string.Equals(control, header, StringComparison.Ordinal))
        {
            findings.Add(new ValidationFinding(
                NachaErrorCode.BatchControlHeaderMismatch,
                $"Batch control {field} '{control}' does not match the batch header '{header}'",
                batch));
        }
    }
}

internal sealed class ServiceClassRule : IValidationRule
{
    public IReadOnlyList<NachaErrorCode> Codes { get; } = new[] { NachaErrorCode.ServiceClassMismatch };

    public void Check(NachaFile file, List<ValidationFinding> findings)
    {
        for (var b = 0; b < file.Batches.Count; b++)
        {
            var batch = file.Batches[b];
            var service = batch.Header.ServiceClassCode;
            switch (service)
            {
                case ServiceClassCode.MixedDebitsAndCredits:
                case ServiceClassCode.AutomatedAccountingAdvices:
                    break;
                case ServiceClassCode.CreditsOnly:
                    Require(findings, b, batch, EntryDirection.Debit, "credits only (220)");
                    break;
                case ServiceClassCode.DebitsOnly:
                    Require(findings, b, batch, EntryDirection.Credit, "debits only (225)");
                    break;
                default:
                    findings.Add(new ValidationFinding(
                        NachaErrorCode.ServiceClassMismatch,
                        $"Service class code {(int)service} is not a known code",
                        b));
                    break;
            }
        }
    }

    private static void Require(List<ValidationFinding> findings, int index, Batch batch, EntryDirection forbidden, string label)
    {
        if (batch.Entries.Any(e => e.Direction == forbidden))
        {
            findings.Add(new ValidationFinding(
                NachaErrorCode.ServiceClassMismatch,
                $"Service class is {label} but the batch contains {forbidden.ToString().ToUpperInvariant()} entries",
                index));
        }
    }
}

internal sealed class ZeroAmountRule : IValidationRule
{
    public IReadOnlyList<NachaErrorCode> Codes { get; } = new[] { NachaErrorCode.NonZeroAmountOnZeroEntry };

    public void Check(NachaFile file, List<ValidationFinding> findings)
    {
        for (var b = 0; b < file.Batches.Count; b++)
        {
            var entries = file.Batches[b].Entries;
            for (var e = 0; e < entries.Count; e++)
            {
                var entry = entries[e];
                if (entry.AmountCents != 0 && (TransactionCodes.IsPrenote(entry.TransactionCode) || TransactionCodes.IsZeroDollar(entry.TransactionCode)))
                {
                    findings.Add(new ValidationFinding(
                        NachaErrorCode.NonZeroAmountOnZeroEntry,
                        $"Transaction code {(int)entry.TransactionCode} requires a zero amount but the entry carries {ValidationRules.Number(entry.AmountCents)} cents",
                        b,
                        e));
                }
            }
        }
    }
}

internal sealed class AmountRangeRule : IValidationRule
{
    public IReadOnlyList<NachaErrorCode> Codes { get; } = new[] { NachaErrorCode.AmountOutOfRange };

    public void Check(NachaFile file, List<ValidationFinding> findings)
    {
        for (var b = 0; b < file.Batches.Count; b++)
        {
            var entries = file.Batches[b].Entries;
            for (var e = 0; e < entries.Count; e++)
            {
                if (entries[e].AmountCents < 0 || entries[e].AmountCents > NachaAmount.MaxEntryCents)
                {
                    findings.Add(new ValidationFinding(
                        NachaErrorCode.AmountOutOfRange,
                        $"Amount {ValidationRules.Number(entries[e].AmountCents)} cents is outside 0 to {ValidationRules.Number(NachaAmount.MaxEntryCents)}",
                        b,
                        e));
                }
            }
        }
    }
}

internal sealed class TransactionCodeRule : IValidationRule
{
    public IReadOnlyList<NachaErrorCode> Codes { get; } = new[] { NachaErrorCode.UnknownTransactionCode };

    public void Check(NachaFile file, List<ValidationFinding> findings)
    {
        for (var b = 0; b < file.Batches.Count; b++)
        {
            var entries = file.Batches[b].Entries;
            for (var e = 0; e < entries.Count; e++)
            {
                if (!TransactionCodes.TryGetDirection(entries[e].TransactionCode, out _))
                {
                    findings.Add(new ValidationFinding(
                        NachaErrorCode.UnknownTransactionCode,
                        $"Transaction code {(int)entries[e].TransactionCode} is not a known credit or debit code",
                        b,
                        e));
                }
            }
        }
    }
}

internal sealed class AddendaSequenceRule : IValidationRule
{
    public IReadOnlyList<NachaErrorCode> Codes { get; } = new[] { NachaErrorCode.AddendaSequenceMismatch };

    public void Check(NachaFile file, List<ValidationFinding> findings)
    {
        for (var b = 0; b < file.Batches.Count; b++)
        {
            var entries = file.Batches[b].Entries;
            for (var e = 0; e < entries.Count; e++)
            {
                CheckEntry(findings, b, e, entries[e]);
            }
        }
    }

    private static void CheckEntry(List<ValidationFinding> findings, int batch, int index, EntryDetail entry)
    {
        var hasSequence = int.TryParse(entry.TraceSequence, NumberStyles.None, CultureInfo.InvariantCulture, out var entrySequence);
        var expectedOrdinal = 0;
        foreach (var addenda in entry.Addenda)
        {
            if (addenda is not PaymentRelatedAddenda payment)
            {
                continue;
            }

            expectedOrdinal++;
            if (payment.AddendaSequenceNumber != expectedOrdinal)
            {
                findings.Add(new ValidationFinding(
                    NachaErrorCode.AddendaSequenceMismatch,
                    $"Addenda sequence number is {payment.AddendaSequenceNumber} but should be {expectedOrdinal}",
                    batch,
                    index));
            }

            if (hasSequence && payment.EntryDetailSequenceNumber != entrySequence)
            {
                findings.Add(new ValidationFinding(
                    NachaErrorCode.AddendaSequenceMismatch,
                    $"Addenda entry detail sequence number is {payment.EntryDetailSequenceNumber} but the trace number ends in {entrySequence}",
                    batch,
                    index));
            }
        }
    }
}
