namespace Nacha;

/// <summary>Broad grouping of a return reason.</summary>
public enum ReturnReasonCategory
{
    /// <summary>Account, routing, or file problems (the default group).</summary>
    Administrative,

    /// <summary>The account lacked funds (R01, R09).</summary>
    InsufficientFunds,

    /// <summary>The receiver disputes authorization (R05, R07, R10, R11, R29, R51).</summary>
    Unauthorized,

    /// <summary>Problems with a return itself (R61, R62, R67, R68, R69).</summary>
    ReturnProcessing,

    /// <summary>A dishonored or contested return (R70 to R77).</summary>
    DishonoredReturn,

    /// <summary>International ACH transaction returns (R80 to R85).</summary>
    International,
}

/// <summary>
/// Return reason codes (addenda 99). Follows the return reason code table commonly published through the 2025 Nacha Operating Rules; verify against the current edition.
/// </summary>
public static class ReturnReasonCodes
{
    private static readonly Dictionary<string, string> Descriptions = new(StringComparer.OrdinalIgnoreCase)
    {
        ["R01"] = "Insufficient Funds",
        ["R02"] = "Account Closed",
        ["R03"] = "No Account/Unable to Locate Account",
        ["R04"] = "Invalid Account Number Structure",
        ["R05"] = "Unauthorized Debit to Consumer Account Using Corporate SEC Code",
        ["R06"] = "Returned per ODFI's Request",
        ["R07"] = "Authorization Revoked by Customer",
        ["R08"] = "Payment Stopped",
        ["R09"] = "Uncollected Funds",
        ["R10"] = "Customer Advises Originator Is Not Known to Receiver and/or Is Not Authorized by Receiver to Debit Receiver's Account",
        ["R11"] = "Customer Advises Entry Not in Accordance with the Terms of the Authorization",
        ["R12"] = "Account Sold to Another DFI",
        ["R13"] = "Invalid ACH Routing Number",
        ["R14"] = "Representative Payee Deceased or Unable to Continue in That Capacity",
        ["R15"] = "Beneficiary or Account Holder Deceased",
        ["R16"] = "Account Frozen/Entry Returned per OFAC Instruction",
        ["R17"] = "File Record Edit Criteria (Specify)",
        ["R18"] = "Improper Effective Entry Date",
        ["R19"] = "Amount Field Error",
        ["R20"] = "Non-Transaction Account",
        ["R21"] = "Invalid Company Identification",
        ["R22"] = "Invalid Individual ID Number",
        ["R23"] = "Credit Entry Refused by Receiver",
        ["R24"] = "Duplicate Entry",
        ["R25"] = "Addenda Error",
        ["R26"] = "Mandatory Field Error",
        ["R27"] = "Trace Number Error",
        ["R28"] = "Routing Number Check Digit Error",
        ["R29"] = "Corporate Customer Advises Not Authorized",
        ["R30"] = "RDFI Not Participant in Check Truncation Program",
        ["R31"] = "Permissible Return Entry (CCD and CTX only)",
        ["R32"] = "RDFI Non-Settlement",
        ["R33"] = "Return of XCK Entry",
        ["R34"] = "Limited Participation DFI",
        ["R35"] = "Return of Improper Debit Entry",
        ["R36"] = "Return of Improper Credit Entry",
        ["R37"] = "Source Document Presented for Payment",
        ["R38"] = "Stop Payment on Source Document",
        ["R39"] = "Improper Source Document/Source Document Presented for Payment",
        ["R40"] = "Return of ENR Entry by Federal Government Agency",
        ["R41"] = "Invalid Transaction Code",
        ["R42"] = "Routing Number/Check Digit Error",
        ["R43"] = "Invalid DFI Account Number",
        ["R44"] = "Invalid Individual ID Number/Identification Number",
        ["R45"] = "Invalid Individual Name/Company Name",
        ["R46"] = "Invalid Representative Payee Indicator",
        ["R47"] = "Duplicate Enrollment",
        ["R50"] = "State Law Affecting RCK Acceptance",
        ["R51"] = "Item Related to RCK Entry Is Ineligible or RCK Entry Is Improper",
        ["R52"] = "Stop Payment on Item (RCK)",
        ["R53"] = "Item and RCK Entry Presented for Payment",
        ["R61"] = "Misrouted Return",
        ["R62"] = "Return of Erroneous or Reversing Debit",
        ["R67"] = "Duplicate Return",
        ["R68"] = "Untimely Return",
        ["R69"] = "Field Error(s)",
        ["R70"] = "Permissible Return Entry Not Accepted/Return Not Requested by ODFI",
        ["R71"] = "Misrouted Dishonored Return",
        ["R72"] = "Untimely Dishonored Return",
        ["R73"] = "Timely Original Return",
        ["R74"] = "Corrected Return",
        ["R75"] = "Return Not a Duplicate",
        ["R76"] = "No Errors Found",
        ["R77"] = "Non-Acceptance of R62 Dishonored Return",
        ["R80"] = "IAT Entry Coding Error",
        ["R81"] = "Non-Participant in IAT Program",
        ["R82"] = "Invalid Foreign Receiving DFI Identification",
        ["R83"] = "Foreign Receiving DFI Unable to Settle",
        ["R84"] = "Entry Not Processed by Gateway",
        ["R85"] = "Incorrectly Coded Outbound International Payment",
    };

    private static readonly HashSet<string> Unauthorized = new(StringComparer.OrdinalIgnoreCase)
    {
        "R05", "R07", "R10", "R11", "R29", "R51",
    };

    private static readonly HashSet<string> InsufficientFunds = new(StringComparer.OrdinalIgnoreCase)
    {
        "R01", "R09",
    };

    private static readonly HashSet<string> ReturnProcessing = new(StringComparer.OrdinalIgnoreCase)
    {
        "R61", "R62", "R67", "R68", "R69",
    };

    /// <summary>All known return reason codes.</summary>
    public static IReadOnlyCollection<string> Codes => Descriptions.Keys;

    /// <summary>The number of known codes.</summary>
    public static int Count => Descriptions.Count;

    /// <summary>Looks up the description of a return reason code, case-insensitively.</summary>
    /// <param name="code">A code such as R01.</param>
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

    /// <summary>Looks up the broad category of a return reason code.</summary>
    /// <param name="code">A code such as R01.</param>
    /// <param name="category">The category when the code is known.</param>
    /// <returns>True when the code is known.</returns>
    public static bool TryGetCategory(string? code, out ReturnReasonCategory category)
    {
        category = ReturnReasonCategory.Administrative;
        if (code is null || !Descriptions.ContainsKey(code))
        {
            return false;
        }

        category = Classify(code);
        return true;
    }

    private static ReturnReasonCategory Classify(string code)
    {
        if (Unauthorized.Contains(code))
        {
            return ReturnReasonCategory.Unauthorized;
        }

        if (InsufficientFunds.Contains(code))
        {
            return ReturnReasonCategory.InsufficientFunds;
        }

        if (ReturnProcessing.Contains(code))
        {
            return ReturnReasonCategory.ReturnProcessing;
        }

        var number = int.Parse(code.AsSpan(1), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture);
        return number switch
        {
            >= 70 and <= 77 => ReturnReasonCategory.DishonoredReturn,
            >= 80 and <= 85 => ReturnReasonCategory.International,
            _ => ReturnReasonCategory.Administrative,
        };
    }
}
