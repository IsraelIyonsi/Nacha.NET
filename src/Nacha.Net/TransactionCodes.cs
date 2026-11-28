namespace Nacha;

/// <summary>Classification helpers for <see cref="TransactionCode"/> values, including undefined raw codes.</summary>
public static class TransactionCodes
{
    private static readonly HashSet<int> Credits = new() { 21, 22, 23, 24, 31, 32, 33, 34, 41, 42, 43, 44, 51, 52, 53, 54 };
    private static readonly HashSet<int> Debits = new() { 26, 27, 28, 29, 36, 37, 38, 39, 46, 47, 48, 49, 55, 56 };
    private static readonly HashSet<int> Prenotes = new() { 23, 28, 33, 38, 43, 48, 53 };
    private static readonly HashSet<int> ZeroDollars = new() { 24, 29, 34, 39, 44, 49, 54 };

    /// <summary>Classifies a transaction code as credit or debit.</summary>
    /// <param name="code">The transaction code, defined or raw.</param>
    /// <param name="direction">The direction when the code is known.</param>
    /// <returns>True when the code is a known credit or debit code.</returns>
    public static bool TryGetDirection(TransactionCode code, out EntryDirection direction)
    {
        var value = (int)code;
        if (Credits.Contains(value))
        {
            direction = EntryDirection.Credit;
            return true;
        }

        direction = EntryDirection.Debit;
        return Debits.Contains(value);
    }

    /// <summary>True when the code is a prenotification (amount must be zero).</summary>
    /// <param name="code">The transaction code.</param>
    public static bool IsPrenote(TransactionCode code) => Prenotes.Contains((int)code);

    /// <summary>True when the code is a zero-dollar remittance code (amount must be zero).</summary>
    /// <param name="code">The transaction code.</param>
    public static bool IsZeroDollar(TransactionCode code) => ZeroDollars.Contains((int)code);
}
