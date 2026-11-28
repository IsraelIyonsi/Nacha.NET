namespace Nacha;

/// <summary>Thrown when a model cannot be written as a valid NACHA file, for example a value too wide for its field.</summary>
public sealed class NachaWriteException : InvalidOperationException
{
    /// <summary>Creates an exception describing the unwritable value.</summary>
    /// <param name="message">The error description.</param>
    public NachaWriteException(string message)
        : base(message)
    {
    }
}
