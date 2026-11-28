namespace Nacha;

/// <summary>Batch service class code. The numeric value is the raw three-digit code from the file; unknown codes are preserved as undefined values.</summary>
public enum ServiceClassCode
{
    /// <summary>200: mixed debits and credits.</summary>
    MixedDebitsAndCredits = 200,

    /// <summary>220: credits only.</summary>
    CreditsOnly = 220,

    /// <summary>225: debits only.</summary>
    DebitsOnly = 225,

    /// <summary>280: automated accounting advices.</summary>
    AutomatedAccountingAdvices = 280,
}
