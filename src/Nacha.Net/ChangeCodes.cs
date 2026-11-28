namespace Nacha;

/// <summary>
/// Notification of change (COR) codes (addenda 98). Follows the change code table commonly published through the 2025 Nacha Operating Rules; verify against the current edition.
/// </summary>
public static class ChangeCodes
{
    private static readonly Dictionary<string, string> Descriptions = new(StringComparer.OrdinalIgnoreCase)
    {
        ["C01"] = "Incorrect DFI Account Number",
        ["C02"] = "Incorrect Routing Number",
        ["C03"] = "Incorrect Routing Number and Incorrect DFI Account Number",
        ["C04"] = "Incorrect Individual Name/Receiving Company Name",
        ["C05"] = "Incorrect Transaction Code",
        ["C06"] = "Incorrect DFI Account Number and Incorrect Transaction Code",
        ["C07"] = "Incorrect Routing Number, Incorrect DFI Account Number, and Incorrect Transaction Code",
        ["C08"] = "Incorrect Receiving DFI Identification (IAT Only)",
        ["C09"] = "Incorrect Individual Identification Number/Incorrect Receiver Identification Number",
        ["C10"] = "Incorrect Company Name",
        ["C11"] = "Incorrect Company Identification",
        ["C12"] = "Incorrect Company Name and Company Identification",
        ["C13"] = "Addenda Format Error",
        ["C14"] = "Incorrect SEC Code for Outbound International Payment",
        ["C61"] = "Misrouted Notification of Change",
        ["C62"] = "Incorrect Trace Number",
        ["C63"] = "Incorrect Company Identification Number",
        ["C64"] = "Incorrect Individual Identification Number",
        ["C65"] = "Incorrectly Formatted Corrected Data",
        ["C66"] = "Incorrect Discretionary Data",
        ["C67"] = "Routing Number Not from Original Entry Detail Record",
        ["C68"] = "DFI Account Number Not from Original Entry Detail Record",
        ["C69"] = "Incorrect Transaction Code",
    };

    /// <summary>All known change codes.</summary>
    public static IReadOnlyCollection<string> Codes => Descriptions.Keys;

    /// <summary>The number of known codes.</summary>
    public static int Count => Descriptions.Count;

    /// <summary>Looks up the description of a change code, case-insensitively.</summary>
    /// <param name="code">A code such as C01.</param>
    /// <param name="description">The description when found.</param>
    /// <returns>True when the code is known.</returns>
    public static bool TryGetDescription(string? code, out string description)
    {
        if (code is not null && Descriptions.TryGetValue(code, out var found))
        {
            description = found;
            return true;
        }

        description = string.Empty;
        return false;
    }
}
