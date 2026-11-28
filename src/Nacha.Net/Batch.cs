namespace Nacha;

/// <summary>A batch: header, entries and control.</summary>
public sealed class Batch
{
    /// <summary>Creates a batch. When <paramref name="control"/> is null it is computed from the entries.</summary>
    /// <param name="header">The batch header.</param>
    /// <param name="entries">The entries, in file order.</param>
    /// <param name="control">The control record as read from a file, or null to compute it.</param>
    /// <exception cref="NachaWriteException">The control record must be computed and an entry cannot be totalled.</exception>
    public Batch(BatchHeader header, IEnumerable<EntryDetail> entries, BatchControl? control = null)
    {
        ArgumentNullException.ThrowIfNull(header);
        ArgumentNullException.ThrowIfNull(entries);
        Header = header;
        Entries = Array.AsReadOnly(entries.ToArray());
        Control = control ?? BatchControl.Compute(header, Entries);
    }

    /// <summary>The batch header.</summary>
    public BatchHeader Header { get; }

    /// <summary>The entries, in file order.</summary>
    public IReadOnlyList<EntryDetail> Entries { get; }

    /// <summary>The control record as read from the file, or computed at construction.</summary>
    public BatchControl Control { get; }
}
