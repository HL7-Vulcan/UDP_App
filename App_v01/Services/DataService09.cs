using UDP_App.Models;
using System.Text;
using System.Text.Json;
using System.Linq;

namespace UDP_App.Services;

public class DataService09
{
    private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true };
    private readonly IWebHostEnvironment _env;

    public DataService09(IWebHostEnvironment env)
    {
        _env = env;
    }

    public string ToJson(Section09Model model) =>
        JsonSerializer.Serialize(model, JsonOpts);

    public string ToCsv(Section09Model model)
    {
        var sb = new StringBuilder();
        sb.AppendLine("field_name,value");
        foreach (var prop in typeof(Section09Model).GetProperties())
        {
            var attr = prop.GetCustomAttributes(typeof(System.Text.Json.Serialization.JsonPropertyNameAttribute), false)
                           .Cast<System.Text.Json.Serialization.JsonPropertyNameAttribute>()
                           .FirstOrDefault();
            var key = attr?.Name ?? prop.Name;
            if (key == "RptRows" || key == "RptTableData") continue;
            var val = prop.GetValue(model) as string ?? string.Empty;
            sb.AppendLine($"{key},{CsvEscape(val)}");
        }
        // Table data
        foreach (var (k, v) in model.RptTableData)
            sb.AppendLine($"{k},{CsvEscape(v)}");
        return sb.ToString();
    }

    public string ToPlainText(Section09Model model)
    {
        var sb = new StringBuilder();
        void Line(string heading, string? val) { sb.AppendLine(heading); sb.AppendLine(val ?? string.Empty); sb.AppendLine(); }

        Line("9.1.1 Definitions of Adverse Events",               model.C218476);
        Line("9.1.2 Definitions of Serious Adverse Events",        model.C218781);
        Line("9.1.3 Definitions of Product Complaints",            model.C218782);
        Line("9.1.3.1 Medical Device Product Complaints",          model.C218783);
        Line("9.2.1 Timing",                                       model.C218791);
        Line("9.2.2 Identification",                               model.C218792);
        Line("9.2.2 Severity",                                     model.C25676);
        Line("9.2.2 Causality",                                    model.C82552);
        Line("9.2.2 Recording",                                    model.C218793);
        Line("9.2.2 Follow-up",                                    model.C218794);
        Line("9.2.3 Reporting",                                    model.C218795);
        Line("9.2.3.1 Regulatory Reporting Requirements",          model.C218796);
        Line("9.2.4 Adverse Events of Special Interest",           model.C217358);
        Line("9.2.5 Disease-related Events",                       model.C218797);
        Line("9.3.1 Participants Who Become Pregnant",             model.C218798);
        Line("9.3.2 Partners Who Become Pregnant",                 model.C218799);
        Line("9.4 Special Safety Situations",                      model.C218800);

        if (model.RptTableData.Any())
        {
            sb.AppendLine("9.2 Reporting Table");
            foreach (var (k, v) in model.RptTableData)
                sb.AppendLine($"  {k}: {v}");
        }
        return sb.ToString();
    }

    public string ToFsh(Section09Model model)
    {
        var mainTemplatePath  = Path.Combine(_env.ContentRootPath, "Templates", "Section_09_Template.fsh");
        var tableTemplatePath = Path.Combine(_env.ContentRootPath, "Templates", "Section_09_Table_Template.fsh");

        string mainTemplate, tableTemplate;
        try { mainTemplate  = TokenParser.ReadTemplate(mainTemplatePath);  }
        catch { return $"Error: could not read template file at {mainTemplatePath}"; }
        try { tableTemplate = TokenParser.ReadTemplate(tableTemplatePath); }
        catch { return $"Error: could not read template file at {tableTemplatePath}"; }

        // ── Fixed field substitutions ──────────────────────────────
        var fields = new Dictionary<string, string?>
        {
            { "C218476", model.C218476 },
            { "C218781", model.C218781 },
            { "C218782", model.C218782 },
            { "C218783", model.C218783 },
            { "C218791", model.C218791 },
            { "C218792", model.C218792 },
            { "C25676",  model.C25676  },
            { "C82552",  model.C82552  },
            { "C218793", model.C218793 },
            { "C218794", model.C218794 },
            { "C218795", model.C218795 },
            { "C218796", model.C218796 },
            { "C217358", model.C217358 },
            { "C218797", model.C218797 },
            { "C218798", model.C218798 },
            { "C218799", model.C218799 },
            { "C218800", model.C218800 },
        };

        foreach (var (key, value) in fields)
            mainTemplate = mainTemplate.Replace("{{" + key + "}}", TokenParser.FhirEscape(Unescape(value ?? string.Empty)));

        // ── Table row substitutions ────────────────────────────────
        // Build one table instance per row, collect entry references
        var rowCount     = Math.Max(1, model.RptRows);
        var sb           = new System.Text.StringBuilder();
        var rowCodes     = new[] { "C218784","C222263","C218785","C218786","C218787","C218788","C218789","C218790" };
        var keptRowIds   = new List<string>();

        for (int r = 1; r <= rowCount; r++)
        {
            // Rules for rows with no data: a row where every field is empty is not written to FSH and is not
            // referenced from the section; within a written row, any line whose only token is empty is dropped.
            var vals = new Dictionary<string, string?>();
            foreach (var code in rowCodes)
            {
                var raw = model.RptTableData.TryGetValue($"{code}_r{r}", out var v) ? v : string.Empty;
                vals[code] = string.IsNullOrWhiteSpace(raw) ? null : TokenParser.FhirEscape(Unescape(raw));
            }
            // C222263 (other event type) only applies when the event type is Other (NCIT C17649)
            if (!(model.RptTableData.TryGetValue($"C218784_r{r}", out var evt) && evt.Contains("C17649", StringComparison.Ordinal)))
                vals["C222263"] = null;
            if (vals.Values.All(v => v is null)) continue;

            var rowId = $"ReportingTable-Row{r}";
            keptRowIds.Add(rowId);
            vals["TABLE_ROW_X"] = rowId;

            // Reportable Period Start/End may be a date or a string: keep only the template row that fits
            // (.valueDate for something that converts to a date, .valueString otherwise).
            var rowTpl = tableTemplate;
            foreach (var dc in new[] { "C218786", "C218787" })
            {
                var kind = FlexibleDate.Classify(model.RptTableData.TryGetValue($"{dc}_r{r}", out var dv) ? dv : null, out var dval);
                vals[dc] = kind == FlexibleDateKind.None ? null
                         : kind == FlexibleDateKind.Date ? dval
                         : TokenParser.FhirEscape(Unescape(dval));
                rowTpl = KeepDateOrStringRow(rowTpl, dc, kind);
            }
            // Table template uses C28784 (typo in template) - it is the Event Type, C218784
            vals["C28784"] = vals["C218784"];
            Func<string, string?> get = k => vals.TryGetValue(k, out var x) ? x : "{{" + k + "}}";

            var rowBlock = TokenParser.Substitute(TokenParser.DropEmptyTokenLines(rowTpl, get), get);
            sb.AppendLine();
            sb.Append(rowBlock);
        }

        // Expand {{REPEAT...}} (one entry per written row) using bracket-matched parser
        var repeatResult09 = TokenParser.FindAndExpandRepeat(mainTemplate, keptRowIds);
        if (repeatResult09.HasValue)
        {
            var (expanded09, ms09, ml09) = repeatResult09.Value;
            mainTemplate = mainTemplate.Remove(ms09, ml09).Insert(ms09, expanded09);
        }

        // Append all row instances at the end
        return mainTemplate + sb.ToString();
    }

    public (Section09Model? Model, string? Error) LoadSample()
    {
        var path = Path.Combine(_env.ContentRootPath, "Data", "section_09_sample.json");
        if (!File.Exists(path))
            return (null, "Sample data file not found: Data/section_09_sample.json");
        try { return (FromJson(File.ReadAllText(path)), null); }
        catch (Exception ex) { return (null, $"Failed to load sample data: {ex.Message}"); }
    }

    public Section09Model? FromJson(string json)
    {
        try { return JsonSerializer.Deserialize<Section09Model>(json, JsonOpts); }
        catch { return null; }
    }

    private static string CsvEscape(string? value)
    {
        if (string.IsNullOrEmpty(value)) return "\"\"";
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }

    private static string Unescape(string v) =>
        v.Replace("&quot;", "\"").Replace("&amp;", "&").Replace("&lt;", "<").Replace("&gt;", ">");
    /// <summary>Remove the template row (.valueDate or .valueString) that does not fit the entered value for {{token}}.</summary>
    private static string KeepDateOrStringRow(string tpl, string token, FlexibleDateKind kind)
    {
        string? drop = kind == FlexibleDateKind.Date ? ".valueString" : kind == FlexibleDateKind.Text ? ".valueDate" : null;
        var lines = tpl.Split('\n').ToList();
        for (int i = lines.Count - 1; i >= 0; i--)
        {
            if (!lines[i].Contains("{{" + token + "}}", StringComparison.Ordinal)) continue;
            bool isDate = lines[i].Contains(".valueDate", StringComparison.Ordinal);
            bool isStr  = lines[i].Contains(".valueString", StringComparison.Ordinal);
            if ((drop == ".valueString" && isStr) || (drop == ".valueDate" && isDate)) lines.RemoveAt(i);
        }
        return string.Join("\n", lines);
    }
}
