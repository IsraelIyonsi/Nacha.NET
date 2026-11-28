using Nacha.Internal;

namespace Nacha;

/// <summary>Exact conversions between decimal currency units and NACHA integer cents. Nothing is ever rounded.</summary>
public static class NachaAmount
{
    /// <summary>The largest amount an entry can carry, in cents (ten nines).</summary>
    public static readonly long MaxEntryCents = RecordLayout.EntryDetail.Amount.MaxValue;

    private const decimal MaxDecimalAmount = 99999999.99m;

    /// <summary>Converts cents to currency units.</summary>
    /// <param name="cents">Integer cents.</param>
    /// <returns>Exactly <paramref name="cents"/> / 100.</returns>
    public static decimal ToDecimal(long cents) => cents / (decimal)RecordLayout.CentsPerUnit;

    /// <summary>Converts currency units to cents, rejecting anything that is not exactly representable.</summary>
    /// <param name="amount">A non-negative amount with at most two decimal places and at most ten digits of cents.</param>
    /// <returns>Integer cents.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The amount is negative, has sub-cent precision, or exceeds ten digits of cents.</exception>
    public static long FromDecimal(decimal amount)
    {
        if (amount < 0m || amount > MaxDecimalAmount)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), amount, "Amount is outside 0 to 99999999.99.");
        }

        var cents = amount * RecordLayout.CentsPerUnit;
        if (cents != decimal.Truncate(cents))
        {
            throw new ArgumentOutOfRangeException(nameof(amount), amount, "Amount has sub-cent precision.");
        }

        return (long)cents;
    }
}
