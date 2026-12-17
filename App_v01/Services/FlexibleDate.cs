using System.Globalization;
using System.Text.RegularExpressions;

namespace UDP_App.Services;

public enum FlexibleDateKind { None, Date, Text }

/// <summary>
/// For fields that may be a date or a string (Section 9 Reportable Period Start/End). The user types free text;
/// if it can be read as a date it is written in FHIR date form (yyyy-MM-dd, or yyyy-MM / yyyy when only that is given),
/// otherwise it is kept as a string and the page warns that it cannot be converted to a date.
/// </summary>
public static class FlexibleDate
{
    static readonly Regex Partial = new(@"^\d{4}(-(0[1-9]|1[0-2]))?$", RegexOptions.Compiled);
    static readonly string[] Formats =
    {
        "yyyy-MM-dd", "yyyy-M-d", "yyyy/MM/dd", "yyyy/M/d", "yyyyMMdd",
        "dd/MM/yyyy", "d/M/yyyy", "dd-MM-yyyy", "d-M-yyyy", "dd.MM.yyyy", "d.M.yyyy",
        "d MMM yyyy", "dd MMM yyyy", "d MMMM yyyy", "dd MMMM yyyy",
        "MMM d, yyyy", "MMMM d, yyyy", "MMM d yyyy", "MMMM d yyyy"
    };

    /// <summary>Classify the entered text; <paramref name="value"/> is the FHIR date when Date, else the trimmed text.</summary>
    public static FlexibleDateKind Classify(string? raw, out string value)
    {
        value = (raw ?? string.Empty).Trim();
        if (value.Length == 0) return FlexibleDateKind.None;
        if (Partial.IsMatch(value)) return FlexibleDateKind.Date;                      // 2024 or 2024-07
        if (DateTime.TryParseExact(value, Formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
            && d.Year >= 1000)
        {
            value = d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            return FlexibleDateKind.Date;
        }
        return FlexibleDateKind.Text;
    }

    public static string? Warning(string? raw) =>
        Classify(raw, out _) == FlexibleDateKind.Text
            ? "String cannot be converted to date - it will be written as a string."
            : null;
}
