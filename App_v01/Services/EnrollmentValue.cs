using System.Globalization;

namespace UDP_App.Services;

public enum EnrollmentKind { None, Integer, Percent, Invalid }

/// <summary>
/// Parses the "Approx. Enrolled at Time of Sponsor Approval" value (C218478).
/// A whole number of 1 or more is written to FHIR as valueInteger ("234");
/// a percentage is written as valueQuantity in UCUM percent ("12.3 '%'").
/// </summary>
public static class EnrollmentValue
{
    public static EnrollmentKind Parse(string? raw, out string? literal)
    {
        literal = null;
        var value = (raw ?? string.Empty).Trim();
        if (value.Length == 0) return EnrollmentKind.None;

        if (value.EndsWith('%'))
        {
            var num = value.TrimEnd('%').Trim();
            if (decimal.TryParse(num, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var pct) && pct >= 0)
            {
                literal = pct.ToString(CultureInfo.InvariantCulture) + " '%'";
                return EnrollmentKind.Percent;
            }
            return EnrollmentKind.Invalid;
        }

        if (int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var n) && n > 0)
        {
            literal = n.ToString(CultureInfo.InvariantCulture);
            return EnrollmentKind.Integer;
        }
        return EnrollmentKind.Invalid;
    }

    /// <summary>Warning text for an unacceptable value, or null when the value is empty or acceptable.</summary>
    public static string? Warning(string? raw) =>
        Parse(raw, out _) == EnrollmentKind.Invalid
            ? $"\"{raw!.Trim()}\" is not a whole number (e.g. 234) or a percentage (e.g. 12.3%). It will be left out of the FHIR output."
            : null;
}
