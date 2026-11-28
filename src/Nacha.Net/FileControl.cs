using Nacha.Internal;

namespace Nacha;

/// <summary>The file control record (type 9).</summary>
public sealed record FileControl
{
    /// <summary>Number of batches.</summary>
    public int BatchCount { get; init; }

    /// <summary>Number of 10-record blocks including filler.</summary>
    public int BlockCount { get; init; }

    /// <summary>Number of entry detail plus addenda records in the file.</summary>
    public int EntryAddendaCount { get; init; }

    /// <summary>Sum of all entry receiving DFI identifications modulo 10^10.</summary>
    public long EntryHash { get; init; }

    /// <summary>Total debit amount in cents.</summary>
    public long TotalDebitCents { get; init; }

    /// <summary>Total credit amount in cents.</summary>
    public long TotalCreditCents { get; init; }

    /// <summary>Total debit in currency units.</summary>
    public decimal TotalDebit => TotalDebitCents / (decimal)RecordLayout.CentsPerUnit;

    /// <summary>Total credit in currency units.</summary>
    public decimal TotalCredit => TotalCreditCents / (decimal)RecordLayout.CentsPerUnit;

    /// <summary>Computes the file control record from the batches' entries.</summary>
    /// <param name="batches">The batches to total.</param>
    /// <returns>The control record with batch count, block count, entry count, hash and totals recomputed.</returns>
    /// <exception cref="NachaWriteException">An entry has an unknown transaction code, a malformed routing number, or a total is too large.</exception>
    public static FileControl Compute(IReadOnlyList<Batch> batches)
    {
        ArgumentNullException.ThrowIfNull(batches);
        var totals = ControlMath.Sum(batches.SelectMany(b => b.Entries));
        totals.EnsureComputable();
        return new FileControl
        {
            BatchCount = batches.Count,
            BlockCount = ControlMath.BlockCount(ControlMath.TotalRecords(batches)),
            EntryAddendaCount = totals.RecordCount,
            EntryHash = totals.Hash,
            TotalDebitCents = totals.DebitCentsAsLong(),
            TotalCreditCents = totals.CreditCentsAsLong(),
        };
    }
}
