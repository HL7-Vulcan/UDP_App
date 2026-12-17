using UDP_App.Models;
using System.Text;
using System.Text.Json;

namespace UDP_App.Services;

public class DataServiceTP
{
    private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true };
    private readonly IWebHostEnvironment _env;

    public DataServiceTP(IWebHostEnvironment env) => _env = env;

    public string ToJson(TitlePageModel model) => JsonSerializer.Serialize(model, JsonOpts);

    public string ToCsv(TitlePageModel model)
    {
        var sb = new StringBuilder();
        sb.AppendLine("field_name,value");
        foreach (var prop in typeof(TitlePageModel).GetProperties())
        {
            var attr = (System.Text.Json.Serialization.JsonPropertyNameAttribute?)
                Attribute.GetCustomAttribute(prop, typeof(System.Text.Json.Serialization.JsonPropertyNameAttribute));
            var key = attr?.Name ?? prop.Name;
            var val = prop.GetValue(model);
            if (val is string s) sb.AppendLine($"{key},{CsvEscape(s)}");
        }
        return sb.ToString();
    }

    public string ToPlainText(TitlePageModel model)
    {
        var sb = new StringBuilder();
        void L(string h, string? v) { sb.AppendLine(h); sb.AppendLine(v ?? string.Empty); sb.AppendLine(); }
        sb.AppendLine("TITLE PAGE"); sb.AppendLine(new string('-', 40));
        L("Confidentiality Statement",     model.C181236);
        L("Full Title",                    model.C132346);
        L("Trial Acronym",                 model.C94108);
        L("Sponsor Protocol Identifier",   model.C132351);
        L("Original Protocol",             model.C218672);
        L("Version Number",                model.C181232);
        L("Version Date",                  model.C93813);
        L("Amendment Identifier",          model.C218477);
        L("Amendment Scope",               model.C218673);
        L("Country",                       model.C20108);
        L("Region",                        model.C218674);
        L("Site Identifier",               model.C83081);
        L("Sponsor IP Code",               model.C218675);
        L("Nonproprietary Name",           model.C97054);
        L("Proprietary Name",              model.C71898);
        L("Trial Phase",                   model.C48281);
        L("Short Title",                   model.C94105);
        L("Sponsor Name",                  model.C222495);
        L("Sponsor Legal Address",         model.C218677);
        L("Co-Sponsor Name",               model.C218678);
        L("Co-Sponsor Legal Address",      model.C218679);
        L("Local Sponsor Name",            model.C218680);
        L("Local Sponsor Legal Address",   model.C218681);
        L("Device Manufacturer Name",      model.C218682);
        L("Device Manufacturer Address",   model.C218683);
        L("EU CT Number",                  model.C218684);
        L("FDA IND Number",                model.C218685);
        L("IDE Number",                    model.C218686);
        L("jRCT Number",                   model.C218687);
        L("NCT Number",                    model.C172240);
        L("NMPA IND Number",               model.C218688);
        L("WHO/UTN Number",                model.C218689);
        L("Other Regulatory Identifier",   model.C218690);
        L("Regulatory Agency",             model.C188863);
        L("Sponsor Approval Date",         model.C132352);
        L("Approval Location (" + SignatureLocationLabel(model.C218484) + ")", model.C218484);
        L("Sponsor Signatory",             model.C222014);
        L("Signatory Location (" + SignatureLocationLabel(model.C222064) + ")", model.C222064);
        L("Medical Expert Contact",        model.C218693);
        L("Medical Expert Location",       model.C222063);
        sb.AppendLine("AMENDMENT DETAILS"); sb.AppendLine(new string('-', 40));
        L("Amendment Status",              model.C218694);
        L("Approx Enrolled",               model.C218478);
        L("Scope Enrollment Definition",   model.C218695);
        L("Primary Reason",                model.C218696);
        L("Secondary Reason",              model.C218697);
        L("Other Reason Text",             model.C17649);
        L("Secondary Other Reason Text",   model.C17649_2);
        L("Amendment Summary",             model.C42581);
        L("Substantial Impact Safety",     model.C218698);
        L("Impact Safety Comment",         model.C218699);
        L("Substantial Impact Reliability",model.C218700);
        L("Impact Reliability Comment",    model.C218701);
        return sb.ToString();
    }

    /// <summary>
    /// True when the Title Page template mentions {{token}} only on commented-out lines (starting with //),
    /// meaning the field is not mapped to FHIR. The page uses this to grey out and lock the field.
    /// </summary>
    public bool IsFieldCommentedOut(string token)
    {
        try
        {
            var tplPath = Path.Combine(_env.ContentRootPath, "Templates", "Title_Page_Template.fsh");
            var hits = File.ReadAllLines(tplPath).Where(l => l.Contains("{{" + token + "}}", StringComparison.Ordinal)).ToList();
            return hits.Count > 0 && hits.All(l => l.TrimStart().StartsWith("//", StringComparison.Ordinal));
        }
        catch { return false; }
    }

    public string ToFsh(TitlePageModel model)
    {
        var tplPath = Path.Combine(_env.ContentRootPath, "Templates", "Title_Page_Template.fsh");
        string tpl;
        try { tpl = TokenParser.ReadTemplate(tplPath); } catch { return $"Error: could not read {tplPath}"; }

        // Signature/Approval locations may be text or a URL: keep only the template row that fits the value.
        tpl = KeepStringOrUrlRow(tpl, "C218484", model.C218484);
        tpl = KeepStringOrUrlRow(tpl, "C222064", model.C222064);

        // Build a lookup of all scalar tokens (including trimmed-key variants in the template)
        var fields = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
        {
            {"C181236",TokenParser.FhirEscape(model.C181236)}, {"C132346",TokenParser.FhirEscape(model.C132346)}, {"C94108", TokenParser.FhirEscape(model.C94108)},
            {"C132351",TokenParser.FhirEscape(model.C132351)}, {"C218672",TokenParser.FhirEscape(model.C218672)}, {"C181232",TokenParser.FhirEscape(model.C181232)},
            {"C93813", TokenParser.FhirEscape(model.C93813)},  {"C218477",TokenParser.FhirEscape(model.C218477)}, {"C218673",TokenParser.FhirEscape(model.C218673)},
            {"C20108", TokenParser.FhirEscape(model.C20108)},  {"C218674",TokenParser.FhirEscape(model.C218674)}, {"C83081", TokenParser.FhirEscape(model.C83081)},
            {"C218675",TokenParser.FhirEscape(model.C218675)}, {"C97054", TokenParser.FhirEscape(model.C97054)},  {"C71898", TokenParser.FhirEscape(model.C71898)},
            {"C48281", TokenParser.FhirEscape(model.C48281)},  {"C94105", TokenParser.FhirEscape(model.C94105)},  {"C222495",TokenParser.FhirEscape(model.C222495)},
            {"C218677",TokenParser.FhirEscape(model.C218677)}, {"C218678",TokenParser.FhirEscape(model.C218678)}, {"C218679",TokenParser.FhirEscape(model.C218679)},
            {"C218680",TokenParser.FhirEscape(model.C218680)}, {"C218681",TokenParser.FhirEscape(model.C218681)}, {"C218682",TokenParser.FhirEscape(model.C218682)},
            {"C218683",TokenParser.FhirEscape(model.C218683)}, {"C218684",TokenParser.FhirEscape(model.C218684)}, {"C218685",TokenParser.FhirEscape(model.C218685)},
            {"C218686",TokenParser.FhirEscape(model.C218686)}, {"C218687",TokenParser.FhirEscape(model.C218687)}, {"C172240",TokenParser.FhirEscape(model.C172240)},
            {"C218688",TokenParser.FhirEscape(model.C218688)}, {"C218689",TokenParser.FhirEscape(model.C218689)}, {"C218690",TokenParser.FhirEscape(model.C218690)},
            {"C188863",TokenParser.FhirEscape(model.C188863)},
            // Locations: the row for the wrong type has already been removed (KeepStringOrUrlRow);
            // a URL is written as typed, text is escaped like the other fields.
            {"C218484", LocationValue(model.C218484)}, {"C222064", LocationValue(model.C222064)},
            {"C132352",TokenParser.FhirEscape(model.C132352)}, {"C222014",model.C222014},
            {"C218693",TokenParser.FhirEscape(model.C218693)}, {"C222063",TokenParser.FhirEscape(model.C222063)},
            // Named references — return empty when defining field is blank
            // so DropEmptyTokenLines suppresses the Reference(...) line
            {"SponsorOrganization",      !string.IsNullOrWhiteSpace(model.C222495) ? "SponsorOrganization" : null},
            {"SponsorPractitioner",      !string.IsNullOrWhiteSpace(model.C222495) ? "SponsorPractitioner" : null},
            {"Sponsor-Expert-Practitioner", !string.IsNullOrWhiteSpace(model.C218693) ? "SponsorExpertPractitioner" : null},
            {"Protocol-Amendment",       "Amendment-001"},
            {"Regulator-Organization",   !string.IsNullOrWhiteSpace(model.C188863) ? "Regulator-Organization" : null},
            // REPEAT-block inner tokens that reference named resources or are empty
            {"InvestigationalMedicinalProduct", "InvestigationalMedicinalProduct"},
            {"CoSponsorOrganization",    "CoSponsorOrganization"},
            {"CoSponsorPractitioner",    "CoSponsorPractitioner"},
            {"LocalSponsorOrganization", "LocalSponsorOrganization"},
            {"LocalSponsorPractitioner", "LocalSponsorPractitioner"},
            {"DevicesOrganization",      "DevicesOrganization"},
        };

        // Convert C222014 to base64 before substitution
        var c222014Raw = model.C222014 ?? string.Empty;
        fields["C222014"] = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(c222014Raw));

        // getValue: trim key (template has "C218690 " with trailing space on line 64)
        string? getValue(string key)
        {
            var k = key.Trim();
            return fields.TryGetValue(k, out var v) ? v : null;
        }

        // Determine which REPEAT blocks to expand vs. suppress based on model data
        // Multi-line REPEAT blocks: expand if the relevant model fields are non-empty,
        // suppress (remove the block entirely) if empty.
        // Single-line REPEAT (line 87): always expand once — IMP reference is static.

        // Pass 1: expand only the single-line REPEAT for InvestigationalMedicinalProduct.
        // We do NOT use FindAndExpandRepeat here because it matches any REPEAT block
        // (including multi-line ones). Instead expand just the specific token inline.
        var result = tpl;
        result = ExpandOrSuppress(result, "InvestigationalMedicinalProduct",
            expand: true,
            rowIds: new[] { "InvestigationalMedicinalProduct" });

        // Pass 2: expand or suppress multi-line REPEAT blocks
        // CoSponsor block: expand if C218678 non-empty
        result = ExpandOrSuppress(result, "CoSponsorOrganization",
            !string.IsNullOrWhiteSpace(model.C218678),
            new[] { "CoSponsorOrganization", "CoSponsorPractitioner" });

        // LocalSponsor block: expand if C218680 non-empty
        result = ExpandOrSuppress(result, "LocalSponsorOrganization",
            !string.IsNullOrWhiteSpace(model.C218680),
            new[] { "LocalSponsorOrganization", "LocalSponsorPractitioner" });

        // Devices block: expand if C218682 non-empty
        result = ExpandOrSuppress(result, "DevicesOrganization",
            !string.IsNullOrWhiteSpace(model.C218682),
            new[] { "DevicesOrganization" });

        // Amendment block: expand if C218694 non-empty and not the "not amended" code
        result = ExpandOrSuppress(result, "Protocol-Amendment",
            !string.IsNullOrWhiteSpace(model.C218694) && !model.C218694.Contains("C218485"),
            new[] { "Amendment-001" });

        // Before substitution, tokenise the hardcoded Sponsor reference lines
        // so DropEmptyTokenLines can suppress them when the defining fields are blank.
        result = result
            .Replace("Reference(SponsorOrganization)", "Reference({{SponsorOrganization}})")
            .Replace("Reference(SponsorPractitioner)", "Reference({{SponsorPractitioner}})");

        // Pass 3: substitute all remaining scalar tokens
        result = TokenParser.Substitute(TokenParser.DropEmptyTokenLines(result, getValue), getValue);

        // Pass 4: drop [=] continuation lines whose [+] opener was suppressed
        result = DropOrphanedContinuationLines(result);

        // Append Amendment instance (if applicable)
        if (!string.IsNullOrWhiteSpace(model.C218694) && !model.C218694.Contains("C218485"))
            result += BuildAmendmentInstance(model);

        // Append Product instance
        result += BuildProductInstance(model);

        // Append Organisation and Practitioner instances
        result += BuildOrgAndPractitionerInstances(model);

        return result;
    }

    /// <summary>
    /// The template has two rows for C218478 (Approx. Enrolled): valueInteger and valueQuantity.
    /// Keep only the row that matches the entered value and set the token to the FSH literal for it:
    ///   "234"   -> valueInteger row,  token 234
    ///   "12.3%" -> valueQuantity row, token 12.3 '%'   (UCUM percent)
    /// Empty values drop both rows. A value that is neither is omitted and noted in an FSH comment,
    /// so it cannot produce invalid FSH.
    /// </summary>
    private static string SelectEnrollmentRow(string tpl, string? raw, Dictionary<string, string?> fields)
    {
        const string IntRow = "extension[number].valueInteger = {{C218478}}";
        const string QtyRow = "extension[number].valueQuantity = {{C218478}}";

        var value = (raw ?? string.Empty).Trim();
        var kind  = EnrollmentValue.Parse(raw, out var literal);
        string? keep = kind switch { EnrollmentKind.Integer => IntRow, EnrollmentKind.Percent => QtyRow, _ => null };

        string? note = null;
        if (kind == EnrollmentKind.Invalid)
            note = $"// C218478 value \"{value.Replace("\r", " ").Replace("\n", " ").Replace("{", "(").Replace("}", ")")}\" is not a whole number or a percentage and was omitted";

        var lines = tpl.Split('\n').ToList();
        for (int i = lines.Count - 1; i >= 0; i--)
        {
            var line = lines[i];
            bool isInt = line.Contains(IntRow, StringComparison.Ordinal);
            bool isQty = line.Contains(QtyRow, StringComparison.Ordinal);
            if (!isInt && !isQty) continue;
            bool keepThis = (isInt && keep == IntRow) || (isQty && keep == QtyRow);
            if (!keepThis)
            {
                if (note is not null && isInt) { lines[i] = note + (line.EndsWith('\r') ? "\r" : ""); note = null; }   // leave a visible note once
                else lines.RemoveAt(i);
            }
        }

        fields["C218478"] = literal;
        return string.Join("\n", lines);
    }

    /// <summary>
    /// FSH for a single amendment record, built from Amendment_Template.fsh (the same template the
    /// Title Page uses). Fields that live on the Title Page rather than in the amendment record
    /// (e.g. Sponsor Protocol Identifier C132351, Original Protocol C218672) come from
    /// <paramref name="titlePage"/> when supplied.
    /// </summary>
    public string AmendmentToFsh(AmendmentRecord rec, TitlePageModel? titlePage = null)
    {
        var m = titlePage is null
            ? new TitlePageModel()
            : JsonSerializer.Deserialize<TitlePageModel>(JsonSerializer.Serialize(titlePage)) ?? new TitlePageModel();

        m.C181232  = rec.C181232;  m.C93813   = rec.C93813;   m.C218477  = rec.C218477;
        m.C218673  = rec.C218673;  m.C20108   = rec.C20108;   m.C218674  = rec.C218674;
        m.C83081   = rec.C83081;   m.C218694  = rec.C218694;  m.C218478  = rec.C218478;
        m.C218695  = rec.C218695;  m.C218874  = rec.C218874;  m.C218696  = rec.C218696;
        m.C218697  = rec.C218697;  m.C17649   = rec.C17649;   m.C17649_2 = rec.C17649_2;
        m.C42581   = rec.C42581;   m.C218698  = rec.C218698;  m.C218699  = rec.C218699;
        m.C218700  = rec.C218700;  m.C218701  = rec.C218701;
        m.ChgData  = new Dictionary<string, string>(rec.ChgData);
        m.ChgRows  = rec.ChgRows;

        return BuildAmendmentInstance(m).TrimStart('\r', '\n');
    }

    private string BuildAmendmentInstance(TitlePageModel model)
    {
        var tplPath = Path.Combine(_env.ContentRootPath, "Templates", "Amendment_Template.fsh");
        string tpl;
        try { tpl = TokenParser.ReadTemplate(tplPath); } catch { return string.Empty; }

        var baseFields = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
        {
            {"Protocol-Amendment", "Amendment-001"},
            {"C132351", TokenParser.FhirEscape(model.C132351)}, {"C218477", TokenParser.FhirEscape(model.C218477)}, {"C218672", TokenParser.FhirEscape(model.C218672)},
            {"C181232", TokenParser.FhirEscape(model.C181232)}, {"C93813",  TokenParser.FhirEscape(model.C93813)},
            {"C218673", TokenParser.FhirEscape(model.C218673)}, {"C20108",  TokenParser.FhirEscape(model.C20108)},  {"C218674", TokenParser.FhirEscape(model.C218674)},
            {"C83081",  TokenParser.FhirEscape(model.C83081)},  {"C218694", TokenParser.FhirEscape(model.C218694)},
            {"C218695", TokenParser.FhirEscape(model.C218695)},
            {"C218478", TokenParser.FhirEscape(model.C218478)}, {"C218696", TokenParser.FhirEscape(model.C218696)},
            {"C218697", TokenParser.FhirEscape(model.C218697)}, {"C17649",  TokenParser.FhirEscape(model.C17649)}, {"C17649_2", TokenParser.FhirEscape(model.C17649_2)},
            {"C42581",  TokenParser.FhirEscape(model.C42581)},  {"C218698", TokenParser.FhirEscape(model.C218698)},
            {"C218699", TokenParser.FhirEscape(model.C218699)}, {"C218700", TokenParser.FhirEscape(model.C218700)},
            {"C218701", TokenParser.FhirEscape(model.C218701)},
        };

        // ── Approx. enrolled (C218478): a whole number -> valueInteger row, a percentage -> valueQuantity row
        tpl = SelectEnrollmentRow(tpl, model.C218478, baseFields);

        // ── REPEAT block 1: Secondary Reason (C218697 multi-select) ──────────────
        // C218697 holds semicolon-separated coded values, e.g. "$NCIT#C218494 \"...\";$NCIT#C17649 \"...\""
        // Expand one {{secondaryReason}} iteration per selected value.
        // The text field C17649_2 is output only on the C17649 ("Other") iteration and only
        // when C17649_2 is non-blank; on all other iterations the text line is dropped.
        tpl = ExpandRepeatByField(tpl, "C218697",
            expandFn: (innerTpl, selectedValue) =>
            {
                bool isOther = selectedValue.Contains("C17649", StringComparison.OrdinalIgnoreCase);
                string? otherText = (isOther && !string.IsNullOrWhiteSpace(model.C17649_2))
                                    ? TokenParser.FhirEscape(model.C17649_2)
                                    : null;   // null → DropEmptyTokenLines will remove the .text line
                var rf = new Dictionary<string, string?>(baseFields, StringComparer.OrdinalIgnoreCase)
                {
                    ["C218697"]  = TokenParser.FhirEscape(selectedValue),
                    ["C17649_2"] = otherText,
                };
                string? getR(string key) => rf.TryGetValue(key.Trim(), out var v) ? v : null;
                return TokenParser.Substitute(TokenParser.DropEmptyTokenLines(innerTpl, getR), getR);
            },
            values: (model.C218697 ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries)
                                          .Select(v => v.Trim()).Where(v => v.Length > 0)
                                          .ToList());

        // ── REPEAT block 2: Change-details rows (one per ChgRows) ────────────────
        // Build list of row-index strings so ExpandRepeatByField can iterate them;
        // the expandFn substitutes the per-row fields.
        var chgRowIndices = Enumerable.Range(1, Math.Max(1, model.ChgRows))
                                      .Select(r => r.ToString()).ToList();
        tpl = ExpandRepeatByField(tpl, "C218483",
            expandFn: (innerTpl, rowStr) =>
            {
                int r = int.Parse(rowStr);
                var rowFields = new Dictionary<string, string?>(baseFields, StringComparer.OrdinalIgnoreCase)
                {
                    ["C218483"] = TokenParser.FhirEscape(GetChg(model, $"C218483_r{r}")),
                    ["C181233"] = TokenParser.FhirEscape(GetChg(model, $"C181233_r{r}")),
                    ["C218479"] = TokenParser.FhirEscape(GetChg(model, $"C218479_r{r}")),
                };
                string? getRow(string key) =>
                    rowFields.TryGetValue(key.Trim(), out var v) ? v : null;
                return TokenParser.Substitute(TokenParser.DropEmptyTokenLines(innerTpl, getRow), getRow);
            },
            values: chgRowIndices);

        string? get(string key) =>
            baseFields.TryGetValue(key.Trim(), out var v) ? v : null;

        return "\r\n" + TokenParser.Substitute(TokenParser.DropEmptyTokenLines(tpl, get), get);
    }

    private string BuildProductInstance(TitlePageModel model)
    {
        var tplPath = Path.Combine(_env.ContentRootPath, "Templates", "Product_Template.fsh");
        string tpl;
        try { tpl = TokenParser.ReadTemplate(tplPath); } catch { return string.Empty; }

        var fields = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
        {
            {"MedicinalProductDefinition", "MedicinalProductDefinition"},
            {"C218675", TokenParser.FhirEscape(model.C218675)},
            {"C97054",  TokenParser.FhirEscape(model.C97054)},
            {"C71898",  TokenParser.FhirEscape(model.C71898)},
        };

        string? get(string key) =>
            fields.TryGetValue(key.Trim(), out var v) ? v : null;

        return "\r\n" + TokenParser.Substitute(TokenParser.DropEmptyTokenLines(tpl, get), get);
    }

    // Removes lines using [=] indexer (continuation) when the preceding [+] line was dropped
    private static string DropOrphanedContinuationLines(string text)
    {
        var lines = text.Split('\n');
        var result = new System.Text.StringBuilder();
        bool lastWasParty = false; // true if last non-empty line had [+].party

        foreach (var line in lines)
        {
            var trimmed = line.TrimEnd('\r').TrimEnd();

            // Check if this is a [=].role or [=].* continuation of an associatedParty
            bool isContinuation = trimmed.Contains("[=].") &&
                                  (trimmed.Contains("associatedParty") || trimmed.Contains(".role"));

            if (isContinuation && !lastWasParty)
            {
                // The [+] line was dropped — skip this [=] continuation too
                continue;
            }

            // Track whether this line was a [+].party line (not dropped)
            bool isPartyPlus = trimmed.Contains("[+].party") || trimmed.Contains("[+].role");
            if (!string.IsNullOrWhiteSpace(trimmed))
                lastWasParty = isPartyPlus || (isContinuation && lastWasParty);

            result.Append(line.TrimEnd('\r'));
            result.Append('\n');
        }
        return result.ToString().TrimEnd('\n');
    }

    private static string GetChg(TitlePageModel model, string key) =>
        model.ChgData.TryGetValue(key, out var v) ? v : string.Empty;

    private string BuildOrgAndPractitionerInstances(TitlePageModel model)
    {
        var orgPath  = Path.Combine(_env.ContentRootPath, "Templates", "Organization_Template.fsh");
        var pracPath = Path.Combine(_env.ContentRootPath, "Templates", "Practitioner_Template.fsh");
        string orgTpl, pracTpl;
        try { orgTpl  = TokenParser.ReadTemplate(orgPath);  } catch { return string.Empty; }
        try { pracTpl = TokenParser.ReadTemplate(pracPath); } catch { return string.Empty; }

        // Split each template on the instance boundary comment
        var orgInstances  = SplitInstances(orgTpl);
        var pracInstances = SplitInstances(pracTpl);

        var fields = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
        {
            {"C222495", model.C222495}, {"C218677", model.C218677},
            {"C218678", model.C218678}, {"C218679", model.C218679},
            {"C218680", model.C218680}, {"C218681", model.C218681},
            {"C218682", model.C218682}, {"C218683", model.C218683},
            {"C218693", model.C218693}, {"C222063", model.C222063},
            {"C188863", model.C188863},
        };

        string? get(string key) =>
            fields.TryGetValue(key.Trim(), out var v) ? v : null;

        var sb = new System.Text.StringBuilder();
        sb.AppendLine();
        sb.AppendLine("//---------------------------------------------------------------");
        sb.AppendLine("// Organisations");

        // Ordered candidates: (templateName, nameValue, addressValue, required)
        var orgCandidates = new (string tpl, string name, string addr, bool req)[]
        {
            ("SponsorOrganization",      model.C222495 ?? "", model.C218677 ?? "", true),
            ("CoSponsorOrganization",    model.C218678 ?? "", model.C218679 ?? "", !string.IsNullOrWhiteSpace(model.C218678)),
            ("LocalSponsorOrganization", model.C218680 ?? "", model.C218681 ?? "", !string.IsNullOrWhiteSpace(model.C218680)),
            ("DevicesOrganization",      model.C218682 ?? "", model.C218683 ?? "", !string.IsNullOrWhiteSpace(model.C218682)),
        };
        AppendDeduplicatedInstances(sb, orgInstances, orgCandidates, get);
        // Regulator organisation: only generated when a Regulatory Agency (C188863) has been entered
        AppendInstance(sb, orgInstances, "Regulator-Organization", get, always: !string.IsNullOrWhiteSpace(model.C188863));

        sb.AppendLine();
        sb.AppendLine("//---------------------------------------------------------------");
        sb.AppendLine("// Practitioners");

        var pracCandidates = new (string tpl, string name, string addr, bool req)[]
        {
            ("SponsorPractitioner",       model.C222495 ?? "", model.C218677 ?? "", true),
            ("CoSponsorPractitioner",     model.C218678 ?? "", model.C218679 ?? "", !string.IsNullOrWhiteSpace(model.C218678)),
            ("LocalSponsorPractitioner",  model.C218680 ?? "", model.C218681 ?? "", !string.IsNullOrWhiteSpace(model.C218680)),
            ("SponsorExpertPractitioner", model.C218693 ?? "", model.C222063 ?? "", true),
        };
        AppendDeduplicatedInstances(sb, pracInstances, pracCandidates, get);

        return sb.ToString();
    }

    // Appends instances, merging identical name+address into one block,
    // giving conflicts a numeric suffix (-2, -3 …).
    private static void AppendDeduplicatedInstances(
        System.Text.StringBuilder sb,
        Dictionary<string, string> templates,
        (string tpl, string name, string addr, bool req)[] candidates,
        Func<string, string?> get)
    {
        // key: "name|||addr" (case-insensitive) → instance name already written
        var emitted = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        var suffixCounter = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        foreach (var (tplName, nameVal, addrVal, req) in candidates)
        {
            if (!req) continue;

            var identityKey = $"{nameVal.Trim()}|||{addrVal.Trim()}";

            if (emitted.ContainsKey(identityKey))
                continue;  // identical identity already written — skip duplicate

            // Choose instance name, adding suffix if the template name is already used
            string instanceName = tplName;
            if (suffixCounter.TryGetValue(tplName, out int cnt))
            {
                suffixCounter[tplName] = cnt + 1;
                instanceName = $"{tplName}-{cnt + 1}";
            }
            else
            {
                suffixCounter[tplName] = 1;
            }

            emitted[identityKey] = instanceName;

            if (!templates.TryGetValue(tplName, out var block)) continue;

            // If the instance name differs from the template name, rewrite the Instance: line
            if (!string.Equals(instanceName, tplName, StringComparison.Ordinal))
                block = System.Text.RegularExpressions.Regex.Replace(
                    block, @"^Instance:\s*" + System.Text.RegularExpressions.Regex.Escape(tplName),
                    $"Instance: {instanceName}",
                    System.Text.RegularExpressions.RegexOptions.Multiline);

            sb.AppendLine();
            sb.AppendLine(TokenParser.Substitute(TokenParser.DropEmptyTokenLines(block, get), get));
        }
    }

    // Split a template file into named instance blocks keyed by instance name
    private static Dictionary<string, string> SplitInstances(string tpl)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        // Each block starts with "Instance: <name>" (possibly after comment lines)
        var lines  = tpl.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n');
        var current = new System.Text.StringBuilder();
        string? currentName = null;

        foreach (var line in lines)
        {
            var trimmed = line.TrimStart();
            if (trimmed.StartsWith("Instance:", StringComparison.OrdinalIgnoreCase))
            {
                // Save previous block
                if (currentName != null)
                    result[currentName] = current.ToString().TrimEnd();
                currentName = trimmed.Substring("Instance:".Length).Trim();
                current.Clear();
                current.AppendLine(line);
            }
            else
            {
                current.AppendLine(line);
            }
        }
        if (currentName != null)
            result[currentName] = current.ToString().TrimEnd();

        return result;
    }

    private static void AppendInstance(System.Text.StringBuilder sb,
        Dictionary<string, string> instances, string name,
        Func<string, string?> get, bool always)
    {
        if (!always) return;
        if (!instances.TryGetValue(name, out var block)) return;
        sb.AppendLine();
        sb.AppendLine(TokenParser.Substitute(TokenParser.DropEmptyTokenLines(block, get), get));
    }

    // Expand the first REPEAT block whose inner content contains `sentinel`.
    // If `values` is non-null and non-empty: expand one copy per value, calling expandFn
    //   with (innerTemplate, value) for each; separate copies with a blank line.
    // If `values` is null: the block is left intact (caller will handle it).
    // If `values` is non-null but empty: the block is removed entirely (suppress).
    private static string ExpandRepeatByField(string tpl, string sentinel,
        Func<string, string, string> expandFn, List<string>? values)
    {
        int idx = tpl.IndexOf("{{REPEAT", StringComparison.Ordinal);
        while (idx >= 0)
        {
            int braceClose = TokenParser.FindTokenEnd(tpl, idx);
            if (braceClose < 0) break;

            int innerStart = idx + "{{REPEAT".Length;
            string inner   = tpl.Substring(innerStart, braceClose - innerStart - 2);

            if (inner.Contains(sentinel, StringComparison.Ordinal))
            {
                int lineStart = idx;
                while (lineStart > 0 && tpl[lineStart - 1] != '\n' && tpl[lineStart - 1] != '\r')
                    lineStart--;
                int blockEnd = braceClose;
                while (blockEnd < tpl.Length && (tpl[blockEnd] == ' ' || tpl[blockEnd] == '\t'))
                    blockEnd++;
                if (blockEnd < tpl.Length && tpl[blockEnd] == '\r') blockEnd++;
                if (blockEnd < tpl.Length && tpl[blockEnd] == '\n') blockEnd++;

                if (values == null)
                    return tpl;   // leave block intact — caller will process it

                if (values.Count == 0)
                    return tpl.Substring(0, lineStart) + tpl.Substring(blockEnd);  // suppress

                var sb = new System.Text.StringBuilder();
                for (int i = 0; i < values.Count; i++)
                {
                    if (i > 0) sb.AppendLine();
                    sb.Append(expandFn(inner, values[i]));
                }
                return tpl.Substring(0, lineStart) + sb + tpl.Substring(blockEnd);
            }
            idx = tpl.IndexOf("{{REPEAT", idx + 1, StringComparison.Ordinal);
        }
        return tpl;
    }

    // Find the REPEAT block containing the sentinel and either expand it (one row per rowId)
    // or strip it entirely, depending on the expand flag.
    private static string ExpandOrSuppress(string tpl, string sentinel, bool expand,
        IEnumerable<string> rowIds)
    {
        int idx = tpl.IndexOf("{{REPEAT", StringComparison.Ordinal);
        while (idx >= 0)
        {
            int braceClose = TokenParser.FindTokenEnd(tpl, idx);
            if (braceClose < 0) break;
            int innerStart = idx + "{{REPEAT".Length;
            string inner   = tpl.Substring(innerStart, braceClose - innerStart - 2);

            if (inner.Contains(sentinel, StringComparison.Ordinal))
            {
                int lineStart = idx;
                while (lineStart > 0 && tpl[lineStart - 1] != '\n' && tpl[lineStart - 1] != '\r')
                    lineStart--;
                int blockEnd = braceClose;
                while (blockEnd < tpl.Length && (tpl[blockEnd] == ' ' || tpl[blockEnd] == '\t'))
                    blockEnd++;
                if (blockEnd < tpl.Length && tpl[blockEnd] == '\r') blockEnd++;
                if (blockEnd < tpl.Length && tpl[blockEnd] == '\n') blockEnd++;

                if (expand)
                {
                    var ids = rowIds.ToList();
                    var sb  = new System.Text.StringBuilder();
                    for (int ri = 0; ri < ids.Count; ri++)
                    {
                        if (ri > 0) sb.AppendLine();
                        var rowId = ids[ri];
                        // Substitute: TABLE_ROW_X → rowId, sentinel token → rowId,
                        // any other key containing sentinel in its name → rowId
                        sb.Append(TokenParser.Substitute(inner, key =>
                            key == "TABLE_ROW_X"                                        ? rowId :
                            key.Equals(sentinel, StringComparison.OrdinalIgnoreCase)    ? rowId :
                            key));
                    }
                    return tpl.Substring(0, lineStart) + sb + tpl.Substring(blockEnd);
                }
                else
                {
                    return tpl.Substring(0, lineStart) + tpl.Substring(blockEnd);
                }
            }
            idx = tpl.IndexOf("{{REPEAT", idx + 1, StringComparison.Ordinal);
        }
        return tpl;
    }

    public (TitlePageModel? Model, string? Error) LoadSample()
    {
        var path = Path.Combine(_env.ContentRootPath, "Data", "title_page_sample.json");
        if (!File.Exists(path))
            return (null, "Sample data file not found: Data/title_page_sample.json");
        try { return (FromJson(File.ReadAllText(path)), null); }
        catch (Exception ex) { return (null, $"Failed to load sample data: {ex.Message}"); }
    }

    public TitlePageModel? FromJson(string json)
    {
        try { return JsonSerializer.Deserialize<TitlePageModel>(json, JsonOpts); }
        catch { return null; }
    }

    private static string CsvEscape(string? v) =>
        string.IsNullOrEmpty(v) ? "\"\"" : "\"" + v.Replace("\"", "\"\"") + "\"";
    /// <summary>How a Signature/Approval Location value will be written to FHIR: "URL", "text" or "text - invalid URL".</summary>
    private static string SignatureLocationLabel(string? raw) => SignatureLocation.Classify(raw) switch
    {
        SignatureLocationKind.Url => "URL",
        SignatureLocationKind.InvalidUrl => "text - invalid URL",
        _ => "text"
    };
    /// <summary>
    /// The template has two rows for each of C218484 and C222064: ".valueString" and ".valueUrl", both using {{token}}.
    /// Keep only the row that fits the entered value (valid URL -> valueUrl, anything else -> valueString).
    /// An empty value drops both rows.
    /// </summary>
    private static string KeepStringOrUrlRow(string tpl, string token, string? raw)
    {
        var kind = SignatureLocation.Classify(raw);
        string? drop = kind switch
        {
            SignatureLocationKind.Url  => ".valueString",
            SignatureLocationKind.None => null,
            _                          => ".valueUrl"
        };
        var lines = tpl.Split('\n').ToList();
        for (int i = lines.Count - 1; i >= 0; i--)
        {
            var line = lines[i];
            if (!line.Contains("{{" + token + "}}", StringComparison.Ordinal)) continue;
            bool isStr = line.Contains(".valueString", StringComparison.Ordinal);
            bool isUrl = line.Contains(".valueUrl", StringComparison.Ordinal);
            if (!isStr && !isUrl) continue;
            if (kind == SignatureLocationKind.None ||
                (drop == ".valueString" && isStr) || (drop == ".valueUrl" && isUrl))
                lines.RemoveAt(i);
        }
        return string.Join("\n", lines);
    }

    private static string? LocationValue(string? raw) =>
        SignatureLocation.Classify(raw) == SignatureLocationKind.Url
            ? raw?.Trim()
            : TokenParser.FhirEscape(raw?.Trim());
}
