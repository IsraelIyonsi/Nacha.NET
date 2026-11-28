using Nacha.Internal;

namespace Nacha;

/// <summary>Runs every validation rule over a <see cref="NachaFile"/> and collects typed findings.</summary>
public static class NachaValidator
{
    /// <summary>Checks counts, entry hash, totals, batch and block counts, padding, routing check digits, addenda consistency, trace prefixes and service class.</summary>
    /// <param name="file">The file to validate.</param>
    /// <returns>A report with one finding per violated rule instance; empty when the file is valid.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="file"/> is null.</exception>
    public static ValidationReport Validate(NachaFile file)
    {
        ArgumentNullException.ThrowIfNull(file);
        var findings = new List<ValidationFinding>();
        foreach (var rule in ValidationRules.All)
        {
            rule.Check(file, findings);
        }

        return new ValidationReport(findings);
    }
}
