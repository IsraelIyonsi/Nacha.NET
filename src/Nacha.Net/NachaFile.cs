namespace Nacha;

/// <summary>A whole NACHA file: header, batches and control.</summary>
public sealed class NachaFile
{
    /// <summary>Creates a file. When <paramref name="control"/> is null it is computed from the batches.</summary>
    /// <param name="header">The file header.</param>
    /// <param name="batches">The batches, in file order.</param>
    /// <param name="control">The control record as read from a file, or null to compute it.</param>
    /// <param name="fillerRecordCount">The number of all-nines filler records read from a file, or null when not applicable.</param>
    /// <exception cref="NachaWriteException">The control record must be computed and an entry cannot be totalled.</exception>
    public NachaFile(FileHeader header, IEnumerable<Batch> batches, FileControl? control = null, int? fillerRecordCount = null)
    {
        ArgumentNullException.ThrowIfNull(header);
        ArgumentNullException.ThrowIfNull(batches);
        Header = header;
        Batches = Array.AsReadOnly(batches.ToArray());
        Control = control ?? FileControl.Compute(Batches);
        FillerRecordCount = fillerRecordCount;
    }

    /// <summary>The file header.</summary>
    public FileHeader Header { get; }

    /// <summary>The batches, in file order.</summary>
    public IReadOnlyList<Batch> Batches { get; }

    /// <summary>The control record as read from the file, or computed at construction.</summary>
    public FileControl Control { get; }

    /// <summary>The number of all-nines filler records that followed the control record in the source, or null for a constructed file.</summary>
    public int? FillerRecordCount { get; }
}
