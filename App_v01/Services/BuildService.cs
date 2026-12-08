using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using UDP_App.Models;

namespace UDP_App.Services;

public record FhirResourceBlock(
    string FileName,
    string ResourceType,
    string Id,
    string Json);

public class BuildService
{
    private readonly IWebHostEnvironment _env;
    private readonly IHttpClientFactory  _http;
    private readonly SettingsService     _settings;

    public BuildService(IWebHostEnvironment env, IHttpClientFactory http, SettingsService settings)
    {
        _env      = env;
        _http     = http;
        _settings = settings;
    }

    /// <summary>
    /// POSTs the generated bundle.json from the Examples folder to the FHIR server as a transaction Bundle.
    /// Returns the HTTP status code, reason phrase, and (on failure) the full response body so that
    /// FHIR OperationOutcome diagnostics can be displayed to the user.
    /// </summary>
    public async Task<(int StatusCode, string Reason, string? ResponseBody)> SendBundleToServerAsync(string examplesFolder)
    {
        if (!Path.IsPathRooted(examplesFolder))
            examplesFolder = Path.Combine(_env.ContentRootPath, examplesFolder);

        var bundlePath = Path.Combine(examplesFolder, "bundle.json");
        if (!File.Exists(bundlePath))
            throw new FileNotFoundException("bundle.json not found. Generate the bundle first.", bundlePath);

        var bundleJson = await File.ReadAllTextAsync(bundlePath);

        var s      = _settings.Settings;
        var client = _http.CreateClient();
        var token  = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{s.Username}:{s.Password}"));
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Basic", token);

        var url     = s.BaseUrl.TrimEnd('/') + "/Bundle";
        var content = new StringContent(bundleJson, Encoding.UTF8, "application/fhir+json");

        // Build a diagnostic summary of exactly what we are about to send
        var requestDump = new System.Text.StringBuilder();
        requestDump.AppendLine($"PUT {url}");
        requestDump.AppendLine($"Authorization: Basic {token[..Math.Min(8, token.Length)]}…  (truncated)");
        requestDump.AppendLine($"Content-Type: {content.Headers.ContentType}");
        requestDump.AppendLine($"Body length: {Encoding.UTF8.GetByteCount(bundleJson)} bytes");
        requestDump.AppendLine($"Body preview: {bundleJson[..Math.Min(200, bundleJson.Length)]}");

        var response   = await client.PostAsync(url, content);
        var statusCode = (int)response.StatusCode;
        var reason     = response.ReasonPhrase ?? string.Empty;

        string? body = null;
        try { body = await response.Content.ReadAsStringAsync(); }
        catch { }

        // Prepend the request dump to the body so it appears in the diagnostics panel
        var fullDiag = requestDump.ToString() + "\n--- RESPONSE BODY ---\n" + (body ?? "(empty)");

        return (statusCode, reason, fullDiag);
    }

    /// <summary>
    /// Extracts human-readable diagnostic lines from a FHIR OperationOutcome JSON body.
    /// Returns null if the body is not an OperationOutcome or contains no issues.
    /// </summary>
    public static IReadOnlyList<string>? ExtractOperationOutcomeDiagnostics(string? body)
    {
        if (string.IsNullOrWhiteSpace(body)) return null;

        // The body may be prefixed with a request-dump; extract just the JSON part for parsing
        const string marker = "\n--- RESPONSE BODY ---\n";
        var markerIdx = body.IndexOf(marker, StringComparison.Ordinal);
        var jsonPart  = markerIdx >= 0 ? body[(markerIdx + marker.Length)..] : body;

        // Always return the full dump as the first line so the UI shows request details too
        var lines = new List<string> { body };

        try
        {
            using var doc = JsonDocument.Parse(jsonPart);
            var root = doc.RootElement;
            if (!root.TryGetProperty("resourceType", out var rt) || rt.GetString() != "OperationOutcome")
                return lines;
            if (!root.TryGetProperty("issue", out var issues)) return lines;

            foreach (var issue in issues.EnumerateArray())
            {
                var severity    = issue.TryGetProperty("severity",    out var s)   ? s.GetString()   : null;
                var code        = issue.TryGetProperty("code",        out var c)   ? c.GetString()   : null;
                var diagnostics = issue.TryGetProperty("diagnostics", out var d)   ? d.GetString()   : null;
                var text        = issue.TryGetProperty("details",     out var det) &&
                                  det.TryGetProperty("text",          out var t)   ? t.GetString()   : null;

                var msg = diagnostics ?? text;
                if (string.IsNullOrWhiteSpace(msg)) continue;

                var prefix = (severity != null && code != null) ? $"[{severity}/{code}] " :
                             severity != null ? $"[{severity}] " : "";
                lines.Add(prefix + msg);
            }
        }
        catch { /* return what we have */ }

        return lines;
    }

    /// <summary>
    /// Resolves a folder path (absolute or relative to the app content root),
    /// scans all .json files, extracts every top-level object that has a
    /// "resourceType" field, and returns them as FhirResourceBlock records.
    /// </summary>
    public IReadOnlyList<FhirResourceBlock> ScanFolder(string folderPath)
    {
        var results = new List<FhirResourceBlock>();

        if (string.IsNullOrWhiteSpace(folderPath)) return results;

        // Resolve relative paths against the app content root
        if (!Path.IsPathRooted(folderPath))
            folderPath = Path.Combine(_env.ContentRootPath, folderPath);

        if (!Directory.Exists(folderPath)) return results;

        foreach (var file in Directory.EnumerateFiles(folderPath, "*.json", SearchOption.TopDirectoryOnly)
                                      .OrderBy(f => f))
        {
            try
            {
                var raw  = File.ReadAllText(file);
                var name = Path.GetFileName(file);
                ExtractBlocks(raw, name, results);
            }
            catch { /* skip unreadable files */ }
        }

        return results;
    }

    private static void ExtractBlocks(string raw, string fileName, List<FhirResourceBlock> results)
    {
        using var doc = JsonDocument.Parse(raw, new JsonDocumentOptions { AllowTrailingCommas = true });
        var root = doc.RootElement;

        switch (root.ValueKind)
        {
            case JsonValueKind.Object:
                TryAddBlock(root, fileName, results);
                break;

            case JsonValueKind.Array:
                foreach (var item in root.EnumerateArray())
                    if (item.ValueKind == JsonValueKind.Object)
                        TryAddBlock(item, fileName, results);
                break;
        }
    }

    /// <summary>
    /// Reads all FHIR resource blocks from the Examples folder, applies the
    /// Bundle_Template.json template, and writes bundle.json to the Examples folder.
    /// Returns the path of the written file.
    /// </summary>
    public string GenerateBundle(string examplesFolder, string templatesFolder)
    {
        // Resolve relative paths
        if (!Path.IsPathRooted(examplesFolder))
            examplesFolder = Path.Combine(_env.ContentRootPath, examplesFolder);
        if (!Path.IsPathRooted(templatesFolder))
            templatesFolder = Path.Combine(_env.ContentRootPath, templatesFolder);

        var templatePath = Path.Combine(templatesFolder, "Bundle_Template.json");
        if (!File.Exists(templatePath))
            throw new FileNotFoundException($"Template not found: {templatePath}");

        var templateRaw = File.ReadAllText(templatePath);

        // The REPEAT block starts after <<<REPEAT (plus the newline) and ends just before
        // the closing >>> that sits on its own line (i.e. "\n>>>").
        // We search for "\n>>>" so we don't confuse it with <<<JSON_BLOCK>>> inside the template.
        const string repeatStartMarker = "<<<REPEAT";
        const string repeatEndMarker   = "\n>>>";

        var startIdx = templateRaw.IndexOf(repeatStartMarker, StringComparison.Ordinal);
        if (startIdx < 0)
            throw new InvalidOperationException("Template missing <<<REPEAT marker.");

        // Skip past "<<<REPEAT" and the newline that follows it
        var entryStart = startIdx + repeatStartMarker.Length;
        if (entryStart < templateRaw.Length && templateRaw[entryStart] == '\r') entryStart++;
        if (entryStart < templateRaw.Length && templateRaw[entryStart] == '\n') entryStart++;

        var endIdx = templateRaw.IndexOf(repeatEndMarker, entryStart, StringComparison.Ordinal);
        if (endIdx < 0)
            throw new InvalidOperationException("Template missing closing \\n>>> for REPEAT block.");

        // Entry template: everything between the post-<<<REPEAT newline and the \n>>>
        var entryTemplate = templateRaw.Substring(entryStart, endIdx - entryStart);

        // Scan all resources (excluding bundle.json itself to avoid self-reference)
        var blocks = ScanFolder(examplesFolder)
            .Where(b => !string.Equals(b.FileName, "bundle.json", StringComparison.OrdinalIgnoreCase))
            .ToList();

        // Build one entry per resource, replacing the two tokens
        var entries = blocks.Select(b =>
        {
            var blockId = $"{b.ResourceType}/{b.Id}";
            return entryTemplate
                .Replace("<<<JSON_BLOCK>>>", b.Json)
                .Replace("<<<BLOCK_ID>>>",   blockId);
        });

        var joinedEntries = string.Join(",\n", entries);

        // Replace the entire <<<REPEAT...>>> region (including its own newline prefix) with the joined entries
        var fullRepeat = templateRaw.Substring(startIdx, endIdx - startIdx + repeatEndMarker.Length);
        var outputJson = templateRaw.Replace(fullRepeat, joinedEntries);

        var outputPath = Path.Combine(examplesFolder, "bundle.json");
        File.WriteAllText(outputPath, outputJson);
        return outputPath;
    }

    private static void TryAddBlock(JsonElement obj, string fileName, List<FhirResourceBlock> results)
    {
        // Must have resourceType
        if (!obj.TryGetProperty("resourceType", out var rtProp) ||
            rtProp.ValueKind != JsonValueKind.String)
            return;

        var resourceType = rtProp.GetString() ?? string.Empty;
        if (string.IsNullOrEmpty(resourceType)) return;

        var id = obj.TryGetProperty("id", out var idProp) && idProp.ValueKind == JsonValueKind.String
                 ? idProp.GetString() ?? "(no id)"
                 : "(no id)";

        var pretty = JsonSerializer.Serialize(obj, new JsonSerializerOptions { WriteIndented = true });

        results.Add(new FhirResourceBlock(fileName, resourceType, id, pretty));
    }

    /// <summary>
    /// Generates a FHIR transaction Bundle from the new Bundle_Template_All.json.
    ///
    /// Template substitutions:
    ///   <<GUID>>                        → a fresh GUID
    ///   <<<SomeFileName.json>>>         → contents of that file; whole entry block omitted if absent
    ///   <<<BLOCK_ID>>> (named entries)  → resourceType/id from that file
    ///   <<<REPEAT … >>>                 → one entry per remaining (not-yet-consumed) JSON file
    ///   <<<FILE OTHER>>>                → that file's contents
    ///   <<<BLOCK_ID>>> (repeat entries) → resourceType/id from that file
    ///
    /// Returns (outputPath, warnings) where warnings lists any named files that were absent.
    /// </summary>
    public (string OutputPath, IReadOnlyList<string> Warnings) GenerateBundleAll(
        string buildOutputFolder,
        string templatesFolder)
    {
        // ── Resolve paths ────────────────────────────────────────────────
        if (!Path.IsPathRooted(buildOutputFolder))
            buildOutputFolder = Path.Combine(_env.ContentRootPath, buildOutputFolder);
        if (!Path.IsPathRooted(templatesFolder))
            templatesFolder = Path.Combine(_env.ContentRootPath, templatesFolder);

        var templatePath = Path.Combine(templatesFolder, "Bundle_Template_All.json");
        if (!File.Exists(templatePath))
            throw new FileNotFoundException($"Template not found: {templatePath}");

        var template = File.ReadAllText(templatePath);
        var warnings = new List<string>();

        // ── Index all generated JSON files ───────────────────────────────
        // key = filename (lower-invariant), value = raw JSON content
        var allFiles = Directory.Exists(buildOutputFolder)
            ? Directory.GetFiles(buildOutputFolder, "*.json", SearchOption.TopDirectoryOnly)
                       .ToDictionary(
                           f => Path.GetFileName(f).ToLowerInvariant(),
                           f => File.ReadAllText(f))
            : new Dictionary<string, string>();

        // Track which files are consumed by explicit <<<name.json>>> tokens
        var consumed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // ── Step 1: replace <<GUID>> ─────────────────────────────────────
        template = template.Replace("<<GUID>>", Guid.NewGuid().ToString().ToUpperInvariant());

        // ── Step 2: replace explicit <<<filename.json>>> tokens ──────────
        // Pattern: <<<SomeName.json>>>  (anywhere in the template, including inside an entry block)
        // We need to find the enclosing entry block when the file is absent and remove the whole block.
        //
        // Strategy: scan for <<<*.json>>> tokens; for each one either substitute or remove its entry.
        // An "entry block" for a named file is delimited by the comma that opens it and the closing }.
        // The template structure for a named entry is:
        //
        //   ,\n    {\n      "resource": <<<FILE.json>>>\n      ,\n ...\n    }
        //
        // For the first entry (no leading comma) it is just:
        //   {\n      "resource": <<<FILE.json>>>\n      ...
        //
        // Easiest approach: find each <<<*.json>>> and decide substitute-or-excise.

        var namedTokenRegex = new System.Text.RegularExpressions.Regex(
            @"<<<FILE (?<name>[^<>]+\.json)>>>",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        // We'll do multiple passes until no more named tokens remain (handles order-independence)
        for (int pass = 0; pass < 50; pass++)
        {
            var m = namedTokenRegex.Match(template);
            if (!m.Success) break;

            var token    = m.Value;           // e.g. <<<ResearchStudy-title-page-001.json>>>
            var fileName = m.Groups["name"].Value;
            var key      = fileName.ToLowerInvariant();

            if (allFiles.TryGetValue(key, out var content))
            {
                // Substitute: replace token with file content
                consumed.Add(key);
                var blockId = ExtractBlockId(content);
                template = template.Replace(token, content);

                // Replace <<<BLOCK_ID>>> only if it appears within this entry's closing brace.
                // Find the entry's opening '{' (the one that contained the token, now replaced with content).
                // The token's position has shifted; re-find the entry by locating the <<<BLOCK_ID>>> that
                // belongs to this entry. We know the entry ends at the next top-level '}'.
                // Strategy: find <<<BLOCK_ID>>>, then check if it comes before <<<REPEAT or another <<<FILE.
                var bidIdx      = template.IndexOf("<<<BLOCK_ID>>>",        StringComparison.Ordinal);
                var nextFileIdx = template.IndexOf("<<<FILE ",              StringComparison.Ordinal);
                var repeatIdx   = template.IndexOf("<<<REPEAT",             StringComparison.Ordinal);

                // Only replace if <<<BLOCK_ID>>> exists and comes before the next named-file token and REPEAT
                bool beforeNextFile   = nextFileIdx < 0 || bidIdx < nextFileIdx;
                bool beforeRepeat     = repeatIdx   < 0 || bidIdx < repeatIdx;
                if (bidIdx >= 0 && beforeNextFile && beforeRepeat)
                    template = template.Remove(bidIdx, "<<<BLOCK_ID>>>".Length).Insert(bidIdx, blockId);
            }
            else
            {
                // Absent: remove the entire surrounding entry block.
                warnings.Add($"Named file not found, entry omitted: {fileName}");
                template = RemoveNamedEntryBlock(template, m.Index, token.Length);
            }
        }

        // ── Step 3: build REPEAT block from remaining files ──────────────
        const string repeatStart = "<<<REPEAT";
        const string repeatEnd   = "\n>>>";

        var rStart = template.IndexOf(repeatStart, StringComparison.Ordinal);
        if (rStart >= 0)
        {
            var entryBodyStart = rStart + repeatStart.Length;
            if (entryBodyStart < template.Length && template[entryBodyStart] == '\r') entryBodyStart++;
            if (entryBodyStart < template.Length && template[entryBodyStart] == '\n') entryBodyStart++;

            var rEnd = template.IndexOf(repeatEnd, entryBodyStart, StringComparison.Ordinal);
            if (rEnd < 0) throw new InvalidOperationException("Template missing closing \\n>>> for REPEAT block.");

            var entryTemplate = template.Substring(entryBodyStart, rEnd - entryBodyStart);

            var remaining = allFiles
                .Where(kv => !consumed.Contains(kv.Key) &&
                             !string.Equals(kv.Key, "bundle.json", StringComparison.OrdinalIgnoreCase))
                .OrderBy(kv => kv.Key)
                .ToList();

            var entries = remaining.Select(kv =>
            {
                var blockId = ExtractBlockId(kv.Value);
                return entryTemplate
                    .Replace("<<<FILE OTHER>>>", kv.Value)
                    .Replace("<<<BLOCK_ID>>>",   blockId);
            });

            var joined    = string.Join("", entries);   // each entry already starts with ,\n
            var fullBlock = template.Substring(rStart, rEnd - rStart + repeatEnd.Length);
            template      = template.Replace(fullBlock, joined);
        }

        // ── Step 4: write bundle.json ────────────────────────────────────
        Directory.CreateDirectory(buildOutputFolder);
        var outputPath = Path.Combine(buildOutputFolder, "bundle.json");
        File.WriteAllText(outputPath, template);

        return (outputPath, warnings);
    }

    /// <summary>Extracts "resourceType/id" from a JSON string, or "(unknown)" if not parseable.</summary>
    private static string ExtractBlockId(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json, new JsonDocumentOptions { AllowTrailingCommas = true });
            var root = doc.RootElement;
            var rt   = root.TryGetProperty("resourceType", out var rtp) ? rtp.GetString() ?? "" : "";
            var id   = root.TryGetProperty("id",           out var idp) ? idp.GetString() ?? "" : "";
            return string.IsNullOrEmpty(rt) ? "(unknown)" : $"{rt}/{id}";
        }
        catch { return "(unknown)"; }
    }

    /// <summary>
    /// Removes the entry block that contains the <<<FILE.json>>> token at <paramref name="tokenIndex"/>.
    /// An entry block is either:
    ///   - A leading-comma block: starts with an optional whitespace+comma before the {
    ///   - Or the first (no-comma) block: just { … }
    /// We walk back from tokenIndex to find the opening { of the entry, then further to capture
    /// any leading comma, then forward from tokenIndex to find the closing }.
    /// </summary>
    private static string RemoveNamedEntryBlock(string template, int tokenIndex, int tokenLength)
    {
        // Walk back to find the '{' that opens this entry
        int braceOpen = template.LastIndexOf('{', tokenIndex);
        if (braceOpen < 0) return template.Remove(tokenIndex, tokenLength); // fallback

        // Walk back further past whitespace to capture a leading comma
        int removeFrom = braceOpen;
        int scan = braceOpen - 1;
        while (scan >= 0 && (template[scan] == ' ' || template[scan] == '\t' || template[scan] == '\r' || template[scan] == '\n'))
            scan--;
        if (scan >= 0 && template[scan] == ',')
            removeFrom = scan;  // include the comma

        // Walk forward to find the matching closing '}'
        int depth = 0;
        int removeTo = braceOpen;
        for (int i = braceOpen; i < template.Length; i++)
        {
            if      (template[i] == '{') depth++;
            else if (template[i] == '}') { depth--; if (depth == 0) { removeTo = i; break; } }
        }

        // Consume trailing newline after the closing brace
        int endPos = removeTo + 1;
        if (endPos < template.Length && template[endPos] == '\r') endPos++;
        if (endPos < template.Length && template[endPos] == '\n') endPos++;

        return template.Remove(removeFrom, endPos - removeFrom);
    }

    /// <summary>
    /// Deletes all .json files from the Examples folder.
    /// Returns the number of files deleted.
    /// </summary>
    public int ClearExamplesFolder(string folderPath)
    {
        if (string.IsNullOrWhiteSpace(folderPath)) return 0;
        if (!Path.IsPathRooted(folderPath))
            folderPath = Path.Combine(_env.ContentRootPath, folderPath);
        if (!Directory.Exists(folderPath)) return 0;

        int count = 0;
        foreach (var file in Directory.GetFiles(folderPath, "*.json", SearchOption.TopDirectoryOnly))
        {
            File.Delete(file);
            count++;
        }
        return count;
    }

    /// <summary>
    /// Reads a single .json file from the examples folder and returns its bytes.
    /// Returns null if the file does not exist or the path is unsafe.
    /// </summary>
    public byte[]? ReadExampleFile(string folderPath, string fileName)
    {
        if (string.IsNullOrWhiteSpace(folderPath)) return null;
        var safe = Path.GetFileName(fileName);
        if (string.IsNullOrEmpty(safe) || safe.Contains("..")) return null;
        if (!Path.IsPathRooted(folderPath))
            folderPath = Path.Combine(_env.ContentRootPath, folderPath);
        var path = Path.Combine(folderPath, safe);
        return File.Exists(path) ? File.ReadAllBytes(path) : null;
    }

    /// <summary>
    /// Zips all .json files in the examples folder and returns the zip as bytes.
    /// </summary>
    public byte[]? ReadFolderAsZip(string folderPath)
    {
        if (string.IsNullOrWhiteSpace(folderPath)) return null;
        if (!Path.IsPathRooted(folderPath))
            folderPath = Path.Combine(_env.ContentRootPath, folderPath);
        if (!Directory.Exists(folderPath)) return null;

        var files = Directory.GetFiles(folderPath, "*.json", SearchOption.TopDirectoryOnly)
                             .OrderBy(f => f).ToList();
        if (files.Count == 0) return null;

        using var ms  = new System.IO.MemoryStream();
        using var zip = new System.IO.Compression.ZipArchive(ms, System.IO.Compression.ZipArchiveMode.Create, leaveOpen: true);
        foreach (var file in files)
        {
            var entry = zip.CreateEntry(Path.GetFileName(file), System.IO.Compression.CompressionLevel.Optimal);
            using var es = entry.Open();
            using var fs = File.OpenRead(file);
            fs.CopyTo(es);
        }
        zip.Dispose();
        return ms.ToArray();
    }
}
