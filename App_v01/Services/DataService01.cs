using UDP_App.Models;
using System.Text;
using System.Text.Json;

namespace UDP_App.Services;

public class DataService01
{
    private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true };
    private readonly IWebHostEnvironment _env;
    private readonly FhirQuantityService _qty;

    public DataService01(IWebHostEnvironment env, FhirQuantityService qty)
    {
        _env = env;
        _qty = qty;
    }

    public string ToJson(Section01Model model) => JsonSerializer.Serialize(model, JsonOpts);

    public string ToCsv(Section01Model model)
    {
        var sb = new StringBuilder();
        sb.AppendLine("field_name,value");
        foreach (var prop in typeof(Section01Model).GetProperties())
        {
            var attr = (System.Text.Json.Serialization.JsonPropertyNameAttribute?)
                Attribute.GetCustomAttribute(prop, typeof(System.Text.Json.Serialization.JsonPropertyNameAttribute));
            var key = attr?.Name ?? prop.Name;
            var raw = prop.GetValue(model);
            string? cell = raw is List<string> list
                ? string.Join("; ", list)
                : raw as string;
            sb.AppendLine($"{key},{CsvEscape(cell)}");
        }
        return sb.ToString();
    }

    public string ToPlainText(Section01Model model)
    {
        var sb = new StringBuilder();
        void L(string h, string? v) { sb.AppendLine(h); sb.AppendLine(v ?? string.Empty); sb.AppendLine(); }
        L("1.1.1 Primary and Secondary Objectives and Estimands", model.C218839);
        L("1.1.2 Overall Design – Table ID",                      model.TABLE_X);
        L("1.2 Trial Schema",                                      model.C218720);
        L("1.3 Schedule of Activities",                            model.C132349);
        sb.AppendLine("── Design Table ──");
        L("Intervention Model",                   model.C98746);
        L("Population Type",                      model.C218703);
        L("Control Type",                         model.C49647);
        L("Condition",                            model.C112038);
        L("Minimum Age",                          model.C49693);
        L("Maximum Age",                          model.C49694);
        L("Intervention Assignment Method",       model.C218475);
        L("Randomisation Type",                   model.C223137);
        L("Other Assignment Method",              model.C223138);
        L("Stratification Indicator",             model.C223136);
        L("Site Distribution",                    model.C218704);
        L("Site Geographic Scope",                model.C218705);
        L("Master Protocol Indicator",            model.C218707);
        L("Drug/Device Combination Indicator",    model.C218708);
        L("Adaptive Trial Design Indicator",      model.C218706);
        L("Number of Arms",                       model.C98771);
        L("Trial Blind Schema",                   model.C49658);
        L("Blinded Roles",                        string.Join("; ", model.C218709));
        L("Target-Maximum",                       model.C218710);
        L("Number of Participants",               model.C49692);
        L("Number of Participants (text)",        model.C218711);
        L("Total Planned Duration (Intervention)",model.C218712);
        L("Duration Intervention Unit",           model.C218713);
        L("Alt. Duration Description",            model.C218714);
        L("Total Planned Duration (Participation)",model.C218715);
        L("Duration Participation Unit",          model.C218716);
        L("Independent Committees",               string.Join("; ", model.C218718));
        L("Other Committees",                     model.C218719);
        sb.AppendLine("── Comparator Product ──");
        L("Comparator Product ID",   model.COMPARATOR_PRODUCT);
        L("Sponsor IP Code",         model.C218675);
        L("Nonproprietary Name",     model.C97054);
        return sb.ToString();
    }

    public string ToFsh(Section01Model model)
    {
        var mainPath  = Path.Combine(_env.ContentRootPath, "Templates", "Section_01_Template.fsh");
        var tablePath = Path.Combine(_env.ContentRootPath, "Templates", "Section_01_Table_Template.fsh");
        var compPath  = Path.Combine(_env.ContentRootPath, "Templates", "Section_01_Comparator_Product.fsh");
        string main, tbl, comp;
        try { main = TokenParser.ReadTemplate(mainPath);  } catch { return $"Error: could not read {mainPath}"; }
        try { tbl  = TokenParser.ReadTemplate(tablePath); } catch { return $"Error: could not read {tablePath}"; }
        try { comp = TokenParser.ReadTemplate(compPath);  } catch { return $"Error: could not read {compPath}"; }

        var tableId      = string.IsNullOrWhiteSpace(model.TABLE_X)             ? "DesignTable-01"       : model.TABLE_X!;
        var comparatorId = string.IsNullOrWhiteSpace(model.COMPARATOR_PRODUCT)  ? "ComparatorProduct-01" : model.COMPARATOR_PRODUCT!;

        // Main composition template
        foreach (var (k, v) in new Dictionary<string, string?>
        {
            {"C218839", model.C218839}, {"TABLE_X", tableId},
            {"C218720", model.C218720}, {"C132349", model.C132349},
        })
            main = main.Replace("{{" + k + "}}", TokenParser.FhirEscape(v));

        // Design table template — expand multi-value list fields first, then scalar substitution
        tbl = ExpandListRepeat(tbl, "C218709", model.C218709);
        tbl = ExpandListRepeat(tbl, "C218718", model.C218718);

        // C218712+C218713 → totalPlannedDurationOfTrialIntervention Quantity
        var durationIntervention = _qty.Build(model.C218712, model.C218713);
        // C218715+C218716 → totalPlannedDurationOfTrialParticipation Quantity
        var durationParticipation = _qty.Build(model.C218715, model.C218716);

        foreach (var (k, v) in new Dictionary<string, string?>
        {
            {"TABLE_X",    tableId},       {"COMPARATOR_PRODUCT", comparatorId},
            {"C98746",     model.C98746},  {"C218703",  model.C218703},
            {"C49647",     model.C49647},  {"C112038",  model.C112038},
            {"C49693",     model.C49693},  {"C49694",   model.C49694},
            {"C218475",    model.C218475}, {"C223137",  model.C223137},
            {"C223138",    model.C223138},{"C223136",  model.C223136},
            {"C218704",    model.C218704}, {"C218705",  model.C218705},
            {"C218707",    model.C218707}, {"C218706",  model.C218706},
            {"C218708",    model.C218708},
            {"C98771",     model.C98771},  {"C49658",   model.C49658},
            {"C218710",    model.C218710},
            {"C49692",     model.C49692},  {"C218711",  model.C218711},
            {"C218712_C218713", durationIntervention},
            {"C218714",    model.C218714},
            {"C218715_C218716", durationParticipation},
            {"C218719",    model.C218719},
        })
            tbl = tbl.Replace("{{" + k + "}}", TokenParser.FhirEscape(v));

        // Comparator product template
        foreach (var (k, v) in new Dictionary<string, string?>
        {
            {"COMPARATOR_PRODUCT", comparatorId},
            {"C218675", model.C218675},
            {"C97054",  model.C97054},
        })
            comp = comp.Replace("{{" + k + "}}", TokenParser.FhirEscape(v));

        main = _qty.StripEmptyLines(main);
        tbl  = _qty.StripEmptyLines(tbl);
        comp = _qty.StripEmptyLines(comp);

        return main + "\r\n" + tbl + "\r\n" + comp;
    }

    /// <summary>
    /// Finds a {{REPEAT ... {{fieldToken}} ...}} block in <paramref name="template"/> and
    /// expands it once per item in <paramref name="values"/>, substituting {{fieldToken}}
    /// with each value in turn.  If the list is empty the entire REPEAT block is removed.
    /// </summary>
    private static string ExpandListRepeat(string template, string fieldToken, List<string> values)
    {
        const string repeatOpen  = "{{REPEAT";
        const string repeatClose = "}}";

        // Search for the REPEAT block that contains our specific fieldToken
        int searchFrom = 0;
        int start, end;
        string rowPattern;
        while (true)
        {
            start = template.IndexOf(repeatOpen, searchFrom, StringComparison.Ordinal);
            if (start < 0) return template;

            // Find the closing }} that is on its own line (not a token inside the block).
            // We do this by scanning line by line after {{REPEAT for a line that is just "}}".
            int lineStart = start + repeatOpen.Length;
            // skip to end of the {{REPEAT line
            int eol = template.IndexOf('\n', lineStart);
            if (eol < 0) return template;
            int scanPos = eol + 1;
            end = -1;
            while (scanPos < template.Length)
            {
                int nextEol = template.IndexOf('\n', scanPos);
                int lineEnd = nextEol < 0 ? template.Length : nextEol;
                string line = template.Substring(scanPos, lineEnd - scanPos).Trim('\r', '\n', ' ', '\t');
                if (line == "}}")
                {
                    // closing }} found at scanPos
                    end = scanPos;
                    break;
                }
                if (nextEol < 0) break;
                scanPos = nextEol + 1;
            }
            if (end < 0) return template;

            int patternStart = start + repeatOpen.Length;
            rowPattern = template.Substring(patternStart, end - patternStart);

            // Only process this REPEAT block if it contains our fieldToken
            if (rowPattern.Contains("{{" + fieldToken + "}}"))
                break;

            // Otherwise advance past this block and keep searching
            searchFrom = end + repeatClose.Length;
        }

        // Consume the entire closing }} line (including its newline)
        int blockEnd = end;
        while (blockEnd < template.Length && template[blockEnd] != '\n') blockEnd++;
        if (blockEnd < template.Length) blockEnd++; // consume the \n

        // Also strip the leading newline/whitespace before {{REPEAT so we don't leave a blank line
        int blockStart = start;
        while (blockStart > 0 && template[blockStart - 1] is ' ' or '\t') blockStart--;
        if (blockStart > 0 && template[blockStart - 1] == '\n') blockStart--;
        if (blockStart > 0 && template[blockStart - 1] == '\r') blockStart--;

        var sb = new StringBuilder();
        sb.Append(template, 0, blockStart);

        if (values.Count > 0)
        {
            sb.AppendLine(); // restore the newline we stripped above
            bool first = true;
            foreach (var value in values)
            {
                if (!first) sb.AppendLine();
                first = false;
                sb.Append(rowPattern.Replace("{{" + fieldToken + "}}", value));
            }
        }

        sb.Append(template, blockEnd, template.Length - blockEnd);
        return sb.ToString();
    }

    public (Section01Model? Model, string? Error) LoadSample()
    {
        var path = Path.Combine(_env.ContentRootPath, "Data", "section_01_sample.json");
        if (!File.Exists(path))
            return (null, "Sample data file not found: Data/section_01_sample.json");
        try { return (FromJson(File.ReadAllText(path)), null); }
        catch (Exception ex) { return (null, $"Failed to load sample data: {ex.Message}"); }
    }

    public Section01Model? FromJson(string json)
    {
        try { return JsonSerializer.Deserialize<Section01Model>(json, JsonOpts); }
        catch { return null; }
    }

    private static string CsvEscape(string? v) =>
        string.IsNullOrEmpty(v) ? "\"\"" : "\"" + v.Replace("\"", "\"\"") + "\"";
}
