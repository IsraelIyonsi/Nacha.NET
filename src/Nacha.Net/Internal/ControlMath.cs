namespace Nacha.Internal;

internal readonly record struct EntryTotals(
    int RecordCount,
    long Hash,
    Int128 DebitCents,
    Int128 CreditCents,
    int UnclassifiedCount,
    int MalformedRoutingCount)
{
    public void EnsureComputable()
    {
        if (UnclassifiedCount > 0)
        {
            throw new NachaWriteException($"{UnclassifiedCount} entry(ies) have a transaction code that is not a known credit or debit code.");
        }

        if (MalformedRoutingCount > 0)
        {
            throw new NachaWriteException($"{MalformedRoutingCount} entry(ies) have a receiving DFI identification that is not eight digits.");
        }
    }

    public long DebitCentsAsLong() => ToLong(DebitCents, "debit");

    public long CreditCentsAsLong() => ToLong(CreditCents, "credit");

    private static long ToLong(Int128 value, string label)
    {
        if (value < long.MinValue || value > long.MaxValue)
        {
            throw new NachaWriteException($"The total {label} amount is out of range.");
        }

        return (long)value;
    }
}

internal static class ControlMath
{
    public static readonly long EntryHashModulus = RecordLayout.BatchControl.EntryHash.MaxValue + 1;

    public static EntryTotals Sum(IEnumerable<EntryDetail> entries)
    {
        var records = 0;
        long hashSum = 0;
        Int128 debit = 0;
        Int128 credit = 0;
        var unclassified = 0;
        var malformed = 0;
        foreach (var entry in entries)
        {
            records += 1 + entry.Addenda.Count;
            if (TryRoutingValue(entry.ReceivingDfiIdentification, out var routing))
            {
                hashSum += routing;
            }
            else
            {
                malformed++;
            }

            if (!TransactionCodes.TryGetDirection(entry.TransactionCode, out var direction))
            {
                unclassified++;
            }
            else if (direction == EntryDirection.Credit)
            {
                credit += entry.AmountCents;
            }
            else
            {
                debit += entry.AmountCents;
            }
        }

        return new EntryTotals(records, hashSum % EntryHashModulus, debit, credit, unclassified, malformed);
    }

    public static bool TryRoutingValue(string identification, out long value)
    {
        value = 0;
        if (identification.Length != RecordLayout.EntryDetail.ReceivingDfi.Length)
        {
            return false;
        }

        foreach (var c in identification)
        {
            if (!char.IsAsciiDigit(c))
            {
                return false;
            }

            value = (value * RecordLayout.DecimalBase) + (c - RecordLayout.ZeroChar);
        }

        return true;
    }

    public static int TotalRecords(IReadOnlyList<Batch> batches)
    {
        const int FileLevelRecords = 2;
        const int BatchLevelRecords = 2;
        var total = FileLevelRecords;
        foreach (var batch in batches)
        {
            total += BatchLevelRecords;
            foreach (var entry in batch.Entries)
            {
                total += 1 + entry.Addenda.Count;
            }
        }

        return total;
    }

    public static int BlockCount(int totalRecords) =>
        (totalRecords + RecordLayout.BlockingFactor - 1) / RecordLayout.BlockingFactor;
}
