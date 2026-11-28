using Nacha.Internal;

namespace Nacha;

/// <summary>The batch control record (type 8).</summary>
public sealed record BatchControl
{
    /// <summary>Service class code, matching the batch header.</summary>
    public ServiceClassCode ServiceClassCode { get; init; }

    /// <summary>Number of entry detail plus addenda records in the batch.</summary>
    public int EntryAddendaCount { get; init; }

    /// <summary>Sum of the entry receiving DFI identifications modulo 10^10.</summary>
    public long EntryHash { get; init; }

    /// <summary>Total debit amount in cents.</summary>
    public long TotalDebitCents { get; init; }

    /// <summary>Total credit amount in cents.</summary>
    public long TotalCreditCents { get; init; }

    /// <summary>Company identification, matching the batch header.</summary>
    public string CompanyIdentification { get; init; } = string.Empty;

    /// <summary>Message authentication code, usually blank.</summary>
    public string MessageAuthenticationCode { get; init; } = string.Empty;

    /// <summary>Originating DFI identification, matching the batch header.</summary>
    public string OriginatingDfiIdentification { get; init; } = string.Empty;

    /// <summary>Batch number, matching the batch header.</summary>
    public int BatchNumber { get; init; }

    /// <summary>Total debit in currency units.</summary>
    public decimal TotalDebit => TotalDebitCents / (decimal)RecordLayout.CentsPerUnit;

    /// <summary>Total credit in currency units.</summary>
    public decimal TotalCredit => TotalCreditCents / (decimal)RecordLayout.CentsPerUnit;

    /// <summary>Computes the control record for a batch from its header and entries.</summary>
    /// <param name="header">The batch header supplying identity fields.</param>
    /// <param name="entries">The entries to total.</param>
    /// <param name="messageAuthenticationCode">The message authentication code to carry, usually blank.</param>
    /// <returns>The control record with count, hash and totals recomputed.</returns>
    /// <exception cref="NachaWriteException">An entry has an unknown transaction code, a malformed routing number, or a total is too large.</exception>
    public static BatchControl Compute(BatchHeader header, IReadOnlyList<EntryDetail> entries, string messageAuthenticationCode = "")
    {
        ArgumentNullException.ThrowIfNull(header);
        ArgumentNullException.ThrowIfNull(entries);
        var totals = ControlMath.Sum(entries);
        totals.EnsureComputable();
        return new BatchControl
        {
            ServiceClassCode = header.ServiceClassCode,
            EntryAddendaCount = totals.RecordCount,
            EntryHash = totals.Hash,
            TotalDebitCents = totals.DebitCentsAsLong(),
            TotalCreditCents = totals.CreditCentsAsLong(),
            CompanyIdentification = header.CompanyIdentification,
            MessageAuthenticationCode = messageAuthenticationCode,
            OriginatingDfiIdentification = header.OriginatingDfiIdentification,
            BatchNumber = header.BatchNumber,
        };
    }
}
