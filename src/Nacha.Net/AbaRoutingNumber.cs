namespace Nacha;

/// <summary>ABA routing number check digit arithmetic (weights 3, 7, 1 repeating, modulo 10).</summary>
public static class AbaRoutingNumber
{
    private const int IdentificationLength = 8;
    private const int RoutingLength = 9;
    private const int Modulus = 10;
    private static readonly int[] Weights = { 3, 7, 1, 3, 7, 1, 3, 7 };

    /// <summary>Computes the ninth digit for the first eight digits of a routing number.</summary>
    /// <param name="identification">Exactly eight ASCII digits.</param>
    /// <param name="checkDigit">The check digit, 0 to 9, when the input is valid.</param>
    /// <returns>True when the input is eight digits.</returns>
    public static bool TryComputeCheckDigit(string? identification, out int checkDigit)
    {
        checkDigit = 0;
        if (identification is null || identification.Length != IdentificationLength)
        {
            return false;
        }

        var sum = 0;
        for (var i = 0; i < IdentificationLength; i++)
        {
            if (!char.IsAsciiDigit(identification[i]))
            {
                return false;
            }

            sum += (identification[i] - '0') * Weights[i];
        }

        checkDigit = (Modulus - (sum % Modulus)) % Modulus;
        return true;
    }

    /// <summary>Computes the ninth digit for the first eight digits of a routing number.</summary>
    /// <param name="identification">Exactly eight ASCII digits.</param>
    /// <returns>The check digit, 0 to 9.</returns>
    /// <exception cref="ArgumentException">The input is not eight digits.</exception>
    public static int ComputeCheckDigit(string identification) =>
        TryComputeCheckDigit(identification, out var digit)
            ? digit
            : throw new ArgumentException("Expected exactly eight ASCII digits.", nameof(identification));

    /// <summary>Checks a nine-digit routing number.</summary>
    /// <param name="routingNumber">Nine ASCII digits.</param>
    /// <returns>True when the ninth digit equals the check digit of the first eight.</returns>
    public static bool IsValid(string? routingNumber) =>
        routingNumber is not null
        && routingNumber.Length == RoutingLength
        && char.IsAsciiDigit(routingNumber[IdentificationLength])
        && TryComputeCheckDigit(routingNumber[..IdentificationLength], out var digit)
        && routingNumber[IdentificationLength] - '0' == digit;
}
