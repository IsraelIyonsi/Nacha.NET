using Nacha.Internal;

namespace Nacha;

/// <summary>An entry detail record (type 6) with its addenda records.</summary>
public sealed record EntryDetail
{
    /// <summary>Transaction code; unknown codes are preserved.</summary>
    public TransactionCode TransactionCode { get; init; } = TransactionCode.CheckingCredit;

    /// <summary>The first eight digits of the receiving DFI routing number.</summary>
    public string ReceivingDfiIdentification { get; init; } = string.Empty;

    /// <summary>The ninth digit of the routing number.</summary>
    public char CheckDigit { get; init; } = RecordLayout.ZeroChar;

    /// <summary>Receiver account number, up to 17 characters.</summary>
    public string DfiAccountNumber { get; init; } = string.Empty;

    /// <summary>The amount in integer cents (10 digits maximum).</summary>
    public long AmountCents { get; init; }

    /// <summary>Individual identification number, up to 15 characters.</summary>
    public string IndividualIdentificationNumber { get; init; } = string.Empty;

    /// <summary>Receiver name, up to 22 characters.</summary>
    public string IndividualName { get; init; } = string.Empty;

    /// <summary>Discretionary data, up to 2 characters.</summary>
    public string DiscretionaryData { get; init; } = string.Empty;

    /// <summary>The addenda record indicator as read from the file. Null means derive it from <see cref="Addenda"/> when writing.</summary>
    public bool? AddendaRecordIndicator { get; init; }

    /// <summary>The 15-digit trace number: 8-digit ODFI prefix plus 7-digit sequence.</summary>
    public string TraceNumber { get; init; } = string.Empty;

    /// <summary>The addenda records that follow this entry.</summary>
    public IReadOnlyList<Addenda> Addenda { get; init; } = Array.Empty<Addenda>();

    /// <summary>The amount in currency units, exactly <see cref="AmountCents"/> / 100.</summary>
    public decimal Amount => AmountCents / (decimal)RecordLayout.CentsPerUnit;

    /// <summary>The nine-digit routing number: identification plus check digit.</summary>
    public string ReceivingDfiRoutingNumber => ReceivingDfiIdentification + CheckDigit;

    /// <summary>The eight-digit ODFI prefix of the trace number, or empty when the trace is shorter.</summary>
    public string TraceOdfiIdentification =>
        TraceNumber.Length >= RecordLayout.BatchHeader.OriginatingDfi.Length
            ? TraceNumber[..RecordLayout.BatchHeader.OriginatingDfi.Length]
            : string.Empty;

    /// <summary>The seven-digit sequence part of the trace number, or empty when the trace is shorter.</summary>
    public string TraceSequence =>
        TraceNumber.Length >= RecordLayout.EntryDetail.TraceNumber.Length
            ? TraceNumber[RecordLayout.BatchHeader.OriginatingDfi.Length..]
            : string.Empty;

    /// <summary>The credit or debit direction, or null when the transaction code is not a known credit or debit code.</summary>
    public EntryDirection? Direction =>
        TransactionCodes.TryGetDirection(TransactionCode, out var direction) ? direction : null;
}
