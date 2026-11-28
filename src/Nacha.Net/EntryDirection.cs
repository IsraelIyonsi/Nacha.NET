namespace Nacha;

/// <summary>Whether an entry moves money to the receiver or from the receiver.</summary>
public enum EntryDirection
{
    /// <summary>The entry credits the receiver account.</summary>
    Credit,

    /// <summary>The entry debits the receiver account.</summary>
    Debit,
}
