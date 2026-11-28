namespace Nacha;

/// <summary>The findings collected by validation or a report-style parse.</summary>
public sealed class ValidationReport
{
    internal ValidationReport(IReadOnlyList<ValidationFinding> findings)
    {
        Findings = findings;
    }

    /// <summary>All findings, in the order they were raised.</summary>
    public IReadOnlyList<ValidationFinding> Findings { get; }

    /// <summary>True when there are no findings.</summary>
    public bool IsValid => Findings.Count == 0;

    /// <summary>True when at least one finding was raised.</summary>
    public bool HasFindings => Findings.Count > 0;

    /// <summary>True when any finding carries the given code.</summary>
    /// <param name="code">The code to look for.</param>
    public bool Contains(NachaErrorCode code) => Findings.Any(f => f.Code == code);
}
