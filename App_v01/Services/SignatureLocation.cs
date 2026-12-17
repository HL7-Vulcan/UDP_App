using System.Text.RegularExpressions;

namespace UDP_App.Services;

public enum SignatureLocationKind { None, Text, Url, InvalidUrl }

/// <summary>
/// Classifies the Signature Location (C218484), which may be free text ("In the filestore")
/// or a URL ("https://somelocation"). A URL is written to valueUrl, text to valueString.
/// Something that looks like a URL but is not valid is written as text and flagged with a warning.
/// </summary>
public static class SignatureLocation
{
    static readonly Regex LooksLikeUrl = new(@"^(?:[A-Za-z][A-Za-z0-9+.\-]*://|(?:https?|ftps?|file):|www\.)",
                                             RegexOptions.IgnoreCase | RegexOptions.Compiled);
    static readonly string[] Schemes = { "http", "https", "ftp", "ftps", "file" };

    public static SignatureLocationKind Classify(string? raw)
    {
        var v = (raw ?? string.Empty).Trim();
        if (v.Length == 0) return SignatureLocationKind.None;
        if (!LooksLikeUrl.IsMatch(v)) return SignatureLocationKind.Text;

        if (!v.Any(char.IsWhiteSpace) && !v.Contains('"') && !v.Contains('\\')
            && Uri.TryCreate(v, UriKind.Absolute, out var uri)
            && Schemes.Contains(uri.Scheme)
            && v.Contains("://")
            && (uri.Scheme == "file" || uri.Host.Length > 0))
            return SignatureLocationKind.Url;

        return SignatureLocationKind.InvalidUrl;
    }

    /// <summary>Warning text for a value that looks like a URL but is not valid, else null.</summary>
    public static string? Warning(string? raw) =>
        Classify(raw) == SignatureLocationKind.InvalidUrl
            ? "This looks like a web address but is not a valid URL (use e.g. https://example.org/path, with no spaces). It will be written as plain text."
            : null;
}
