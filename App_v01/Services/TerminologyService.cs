using System.Text.Json;
using UDP_App.Models;

namespace UDP_App.Services;

/// <summary>
/// Singleton service holding all picklist (value set) definitions.
/// Value sets are seeded from defaults and can be edited at runtime.
/// Persistence via browser localStorage is handled at the Blazor layer.
/// </summary>
public class TerminologyService
{
    private readonly Dictionary<string, ValueSet> _valueSets = new();

    public TerminologyService()
    {
        Seed();
    }

    // ── Public API ────────────────────────────────────────────────────────────

    /// <summary>All value sets, ordered by ID.</summary>
    public IReadOnlyList<ValueSet> AllValueSets =>
        _valueSets.Values.OrderBy(v => v.Id).ToList();

    /// <summary>Returns the value set for the given ID, or null if not found.</summary>
    public ValueSet? Get(string id) =>
        _valueSets.TryGetValue(id, out var vs) ? vs : null;

    /// <summary>Returns options for a value set, or empty if not found.</summary>
    public IReadOnlyList<PicklistOption> OptionsFor(string valueSetId)
    {
        var vs = Get(valueSetId);
        return vs is not null ? vs.Options : new List<PicklistOption>();
    }

    /// <summary>Adds or replaces a value set.</summary>
    public void Upsert(ValueSet vs)
    {
        _valueSets[vs.Id] = vs;
    }

    /// <summary>
    /// Value sets that users may add codes to. Pre-existing codes can never be removed;
    /// codes a user adds can be removed, and last only for the user's session
    /// (this service is registered as scoped, so each session has its own copy).
    /// </summary>
    private static readonly HashSet<string> EditableIds = new(StringComparer.Ordinal)
    {
        "udp-study-title-type-vs",
        "udp-party-role-type-vs",
        "udp-identifier-type-vs",
        "udp-section-codes-vs",
    };

    public bool IsEditable(string valueSetId) => EditableIds.Contains(valueSetId);

    /// <summary>Value set name for display everywhere; "(extensible)" is appended when users may add codes.</summary>
    public string DisplayName(ValueSet vs) => IsEditable(vs.Id) ? $"{vs.Name} (extensible)" : vs.Name;

    /// <summary>Name plus value set ID, as shown in the field information pop-ups: "UDP Section Codes (extensible)  udp-section-codes-vs".</summary>
    public string DisplayNameWithId(ValueSet vs) => $"{DisplayName(vs)}  {vs.Id}";

    /// <summary>Finds an existing option in a value set with the same system and code (case-insensitive), or null.</summary>
    public PicklistOption? FindOption(string valueSetId, string system, string code) =>
        Get(valueSetId)?.Options.FirstOrDefault(o =>
            string.Equals(o.System?.Trim(), system?.Trim(), StringComparison.OrdinalIgnoreCase) &&
            string.Equals(o.Code?.Trim(),   code?.Trim(),   StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Adds a user option to an editable value set. Returns false if the value set is not editable
    /// or the system/code combination already exists.
    /// </summary>
    public bool AddOption(string valueSetId, PicklistOption option)
    {
        if (!IsEditable(valueSetId)) return false;
        if (!_valueSets.TryGetValue(valueSetId, out var vs)) return false;
        if (FindOption(valueSetId, option.System, option.Code) is not null) return false;
        option.UserAdded = true;
        vs.Options.Add(option);
        return true;
    }

    /// <summary>Removes a user-added option by code. Pre-existing options are never removed.</summary>
    public bool RemoveOption(string valueSetId, string code)
    {
        if (!_valueSets.TryGetValue(valueSetId, out var vs)) return false;
        return vs.Options.RemoveAll(o => o.Code == code && o.UserAdded) > 0;
    }

    /// <summary>Moves an option up or down within a value set.</summary>
    public void MoveOption(string valueSetId, string code, int delta)
    {
        if (!_valueSets.TryGetValue(valueSetId, out var vs)) return;
        var idx = vs.Options.FindIndex(o => o.Code == code);
        if (idx < 0) return;
        var newIdx = Math.Clamp(idx + delta, 0, vs.Options.Count - 1);
        if (newIdx == idx) return;
        var item = vs.Options[idx];
        vs.Options.RemoveAt(idx);
        vs.Options.Insert(newIdx, item);
    }

    /// <summary>Serialises all value sets to JSON for persistence.</summary>
    public string ToJson() =>
        JsonSerializer.Serialize(_valueSets.Values.ToList(),
            new JsonSerializerOptions { WriteIndented = true });

    /// <summary>Restores value sets from JSON (replaces defaults with saved data).</summary>
    public void FromJson(string json)
    {
        try
        {
            var list = JsonSerializer.Deserialize<List<ValueSet>>(json);
            if (list == null) return;
            _valueSets.Clear();
            foreach (var vs in list) _valueSets[vs.Id] = vs;
        }
        catch { /* leave existing data intact on parse error */ }
    }

    // ── Seed data ─────────────────────────────────────────────────────────────

    private void Seed()
    {
        Add(new ValueSet
        {
            Id = "m11-yes-no-vs",
            CCode = "C217046",
            Name = "Yes/No Indicator",
            Description = "General-purpose Yes / No indicator used for boolean trial design fields.",
            Options = new List<PicklistOption>
            {
                new() { System = "$NCIT", Code = "C49488", Display = "Yes" },
                new() { System = "$NCIT", Code = "C49487", Display = "No"  },
            }
        });

        Add(new ValueSet
        {
            Id = "udp-target-Maximum-vs",
            CCode = "See value set notes",
            Name = "Target / Maximum",
            Description = "Indicates whether a participant count is a target or a maximum.",
            Options = new List<PicklistOption>
            {
                new() { System = "$UDP_Target", Code = "1", Display = "Target"  },
                new() { System = "$UDP_Target", Code = "2", Display = "Maximum" },
            }
        });

        Add(new ValueSet
        {
            Id = "m11-blinded-roles-vs",
            CCode = "C217281",
            Name = "Blinded Roles",
            Description = "Roles that will not be made aware of the treatment group assignment.",
            Options = new List<PicklistOption>
            {
                new() { System = "$NCIT", Code = "C142710", Display = "Participant"        },
                new() { System = "$NCIT", Code = "C17445",  Display = "Care Provider"      },
                new() { System = "$NCIT", Code = "C25936",  Display = "Investigator"       },
                new() { System = "$NCIT", Code = "C207599", Display = "Outcomes Assessor"  },
                new() { System = "$NCIT", Code = "C70793",  Display = "Sponsor"            },
                new() { System = "$NCIT", Code = "C48660",  Display = "Not Applicable"     },
            }
        });

        Add(new ValueSet
        {
            Id = "m11-independent-committees-vs",
            CCode = "C217282",
            Name = "Independent Committees",
            Description = "Independent oversight committees involved in the trial.",
            Options = new List<PicklistOption>
            {
                new() { System = "$NCIT", Code = "C142578", Display = "Independent Data Monitoring Committee" },
                new() { System = "$NCIT", Code = "C215671", Display = "Dose Escalation Committee"            },
                new() { System = "$NCIT", Code = "C78726",  Display = "Endpoint Adjudication Committee"      },
                new() { System = "$NCIT", Code = "C17649",  Display = "Other"                                },
                new() { System = "$NCIT", Code = "C41132",  Display = "None"                                 },
            }
        });

        Add(new ValueSet
        {
            Id = "m11-time-unit-vs",
            CCode = "C217048",
            Name = "Time Unit",
            Description = "Units of time used for age and duration quantities.",
            Options = new List<PicklistOption>
            {
                new() { System = "$NCIT", Code = "C25529", Display = "Hours"  },
                new() { System = "$NCIT", Code = "C25301", Display = "Days"   },
                new() { System = "$NCIT", Code = "C29844", Display = "Weeks"  },
                new() { System = "$NCIT", Code = "C29846", Display = "Months" },
                new() { System = "$NCIT", Code = "C29848", Display = "Years"  },
            }
        });

        Add(new ValueSet
        {
            Id = "m11-population-type-vs",
            CCode = "C217278",
            Name = "Population Type",
            Description = "Characterises the study population by disease status.",
            Options = new List<PicklistOption>
            {
                new() { System = "$NCIT", Code = "C218503", Display = "With Disease"    },
                new() { System = "$NCIT", Code = "C218504", Display = "Without Disease" },
            }
        });

        Add(new ValueSet
        {
            Id = "m11-phase-vs",
            CCode = "C217045",
            Name = "Trial Phase",
            Description = "ICH/NCIT coded phases of clinical investigation.",
            Options = new List<PicklistOption>
            {
                new() { System = "$NCIT", Code = "C54721",  Display = "Early Phase 1"           },
                new() { System = "$NCIT", Code = "C15600",  Display = "Phase 1"                 },
                new() { System = "$NCIT", Code = "C15693",  Display = "Phase 1/Phase 2"         },
                new() { System = "$NCIT", Code = "C198366", Display = "Phase 1/Phase 2/Phase 3" },
                new() { System = "$NCIT", Code = "C198367", Display = "Phase 1/Phase 3"         },
                new() { System = "$NCIT", Code = "C15601",  Display = "Phase 2"                 },
                new() { System = "$NCIT", Code = "C15694",  Display = "Phase 2/Phase 3"         },
                new() { System = "$NCIT", Code = "C217024", Display = "Phase 2/Phase 3/Phase 4" },
                new() { System = "$NCIT", Code = "C15602",  Display = "Phase 3"                 },
                new() { System = "$NCIT", Code = "C217025", Display = "Phase 3/Phase 4"         },
                new() { System = "$NCIT", Code = "C15603",  Display = "Phase 4"                 },
            }
        });

        Add(new ValueSet
        {
            Id = "m11-intervention-model-vs",
            CCode = "C217277",
            Name = "Trial Design",
            Description = "Overall allocation schema describing how participants are assigned to trial arms.",
            Options = new List<PicklistOption>
            {
                new() { System = "$NCIT", Code = "C82640",  Display = "Single Group"   },
                new() { System = "$NCIT", Code = "C82639",  Display = "Parallel Group" },
                new() { System = "$NCIT", Code = "C82637",  Display = "Cross-over"     },
                new() { System = "$NCIT", Code = "C82638",  Display = "Factorial"      },
                new() { System = "$NCIT", Code = "C142568", Display = "Sequential"     },
                new() { System = "$NCIT", Code = "C17649",  Display = "Other"          },
            }
        });

        Add(new ValueSet
        {
            Id = "m11-control-type-vs",
            CCode = "C217279",
            Name = "Control Type",
            Description = "Type of control used for the comparator arm.",
            Options = new List<PicklistOption>
            {
                new() { System = "$NCIT", Code = "C49648",  Display = "Placebo"                    },
                new() { System = "$NCIT", Code = "C49649",  Display = "Active Comparator"          },
                new() { System = "$NCIT", Code = "C120841", Display = "Dose Response"              },
                new() { System = "$NCIT", Code = "C218505", Display = "Different Dose or Regimen"  },
                new() { System = "$NCIT", Code = "C218506", Display = "External"                   },
                new() { System = "$NCIT", Code = "C184727", Display = "Sham Procedure"             },
                new() { System = "$NCIT", Code = "C28280",  Display = "No Control"                 },
            }
        });

        Add(new ValueSet
        {
            Id = "m11-trial-blind-schema-vs",
            CCode = "C217051",
            Name = "Trial Blind Schema",
            Description = "Extent of blinding applied to the trial.",
            Options = new List<PicklistOption>
            {
                new() { System = "$NCIT", Code = "C15228",  Display = "Double Blind"    },
                new() { System = "$NCIT", Code = "C187674", Display = "Observer Blind"  },
                new() { System = "$NCIT", Code = "C49659",  Display = "Open Label"      },
                new() { System = "$NCIT", Code = "C28233",  Display = "Single Blind"    },
            }
        });

        Add(new ValueSet
        {
            Id = "m11-intervention-assignment-method-vs",
            CCode = "C217280",
            Name = "Intervention Assignment Method",
            Description = "Method by which participants are assigned to trial interventions.",
            Options = new List<PicklistOption>
            {
                new() { System = "$NCIT", Code = "C25196",  Display = "Randomisation"                       },
                new() { System = "$NCIT", Code = "C222801", Display = "No Intervention Assignment Method"    },
                new() { System = "$NCIT", Code = "C17649",  Display = "Other"                               },
            }
        });

        Add(new ValueSet
        {
            Id = "m11-site-distribution-vs",
            CCode = "C217049",
            Name = "Site Distribution",
            Description = "Whether the trial is conducted at a single centre or multiple centres.",
            Options = new List<PicklistOption>
            {
                new() { System = "$NCIT", Code = "C217004", Display = "Single-Centre" },
                new() { System = "$NCIT", Code = "C217005", Display = "Multicentre"   },
            }
        });

        Add(new ValueSet
        {
            Id = "m11-site-geographic-scope-vs",
            CCode = "C217050",
            Name = "Country Scope",
            Description = "Whether the trial takes place in a single country or multiple countries.",
            Options = new List<PicklistOption>
            {
                new() { System = "$NCIT", Code = "C217006", Display = "Single Country"     },
                new() { System = "$NCIT", Code = "C217007", Display = "Multiple Countries" },
            }
        });

        Add(new ValueSet
        {
            Id = "m11-amendment-status-vs",
            CCode = "C217274",
            Name = "Amendment Status",
            Description = "Indicates whether this protocol is original, a first amendment, or a subsequent amendment.",
            Options = new List<PicklistOption>
            {
                new() { System = "$NCIT", Code = "C218485", Display = "This protocol has not been amended."                                                                                                                             },
                new() { System = "$NCIT", Code = "C218486", Display = "This is the first protocol amendment."                                                                                                                          },
                new() { System = "$NCIT", Code = "C218487", Display = "This protocol has been amended previously. Details of prior amendments are presented in Section 12.3 Prior Protocol Amendment(s)." },
            }
        });

        Add(new ValueSet
        {
            Id = "m11-study-amendment-scope-vs",
            CCode = "C217047",
            Name = "Amendment Scope",
            Description = "Whether the amendment scope applies globally or is limited to a specific country. C48660 \"Not Applicable\" has been added because the instruction to \"leave blank\" must be replaced by an explicit value in FHIR.",
            Options = new List<PicklistOption>
            {
                new() { System = "$NCIT", Code = "C68846",  Display = "Global"         },
                new() { System = "$NCIT", Code = "C217026", Display = "Not Global"      },
                new() { System = "$NCIT", Code = "C48660",  Display = "Not Applicable"  },
            }
        });

        Add(new ValueSet
        {
            Id = "m11-amendment-scope-enrollment-vs",
            CCode = "C217275",
            Name = "Enrollment Scope",
            Description = "Geographic scope of the enrollment impact of the amendment.",
            Options = new List<PicklistOption>
            {
                new() { System = "$NCIT", Code = "C68846",  Display = "Globally"   },
                new() { System = "$NCIT", Code = "C41065",  Display = "Locally"    },
                new() { System = "$NCIT", Code = "C218489", Display = "By Cohort"  },
            }
        });

        Add(new ValueSet
        {
            Id = "m11-protocol-section-vs",
            CCode = "C217272",
            Name = "Protocol Section",
            Description = "ICH M11 protocol sections referenced in the amendment change log.",
            Options = new List<PicklistOption>
            {
                new() { System = "$NCIT", Code = "C217342", Display = "Section 1"                  },
                new() { System = "$NCIT", Code = "C217343", Display = "Section 2"                  },
                new() { System = "$NCIT", Code = "C217344", Display = "Section 3"                  },
                new() { System = "$NCIT", Code = "C217345", Display = "Section 4"                  },
                new() { System = "$NCIT", Code = "C217346", Display = "Section 5"                  },
                new() { System = "$NCIT", Code = "C217347", Display = "Section 6"                  },
                new() { System = "$NCIT", Code = "C217348", Display = "Section 7"                  },
                new() { System = "$NCIT", Code = "C217349", Display = "Section 8"                  },
                new() { System = "$NCIT", Code = "C217350", Display = "Section 9"                  },
                new() { System = "$NCIT", Code = "C217351", Display = "Section 10"                 },
                new() { System = "$NCIT", Code = "C217352", Display = "Section 11"                 },
                new() { System = "$NCIT", Code = "C217353", Display = "Section 12"                 },
                new() { System = "$NCIT", Code = "C217354", Display = "Section 13"                 },
                new() { System = "$NCIT", Code = "C217355", Display = "Section 14"                 },
                new() { System = "$NCIT", Code = "C217356", Display = "Section Title Page"         },
                new() { System = "$NCIT", Code = "C217357", Display = "Section Amendment Details"  },
            }
        });

        Add(new ValueSet
        {
            Id = "udp-country-vs",
            CCode = "See value set notes",
            Name = "Country",
            Description = "ISO 3166 country codes for sponsor country of record (placeholder list — extend as needed).",
            Options = new List<PicklistOption>
            {
                new() { System = "$iso3166", Code = "AU", Display = "Australia" },
                new() { System = "$iso3166", Code = "FR", Display = "France"    },
                new() { System = "$iso3166", Code = "DE", Display = "Germany"   },
                new() { System = "$iso3166", Code = "IN", Display = "India"     },
                new() { System = "$iso3166", Code = "GB", Display = "UK"        },
            }
        });

        Add(new ValueSet
        {
            Id = "udp-region-vs",
            CCode = "See value set notes",
            Name = "Region",
            Description = "ISO 3166-2 region/subdivision codes (placeholder list — extend as needed).",
            Options = new List<PicklistOption>
            {
                new() { System = "$iso3166-2", Code = "AU-NSW", Display = "New South Wales" },
                new() { System = "$iso3166-2", Code = "DE-BY",  Display = "Bavaria"         },
                new() { System = "$iso3166-2", Code = "FR-NOR", Display = "Normandy"        },
                new() { System = "$iso3166-2", Code = "IN-UP",  Display = "Uttar Pradesh"   },
                new() { System = "$iso3166-2", Code = "GB-WLS", Display = "Wales"           },
            }
        });

        Add(new ValueSet
        {
            Id = "m11-study-amendment-reason-vs",
            CCode = "C217276",
            Name = "Amendment Reason",
            Description = "Reasons for protocol amendment (ICH M11 C218696 / C218697).",
            Options = new List<PicklistOption>
            {
                new() { System = "$NCIT", Code = "C218490", Display = "Regulatory Agency Request To Amend" },
                new() { System = "$NCIT", Code = "C218491", Display = "New Regulatory Guidance" },
                new() { System = "$NCIT", Code = "C218492", Display = "IRB/IEC Feedback" },
                new() { System = "$NCIT", Code = "C218493", Display = "New Safety Information Available" },
                new() { System = "$NCIT", Code = "C218494", Display = "Manufacturing Change" },
                new() { System = "$NCIT", Code = "C218495", Display = "IMP Addition" },
                new() { System = "$NCIT", Code = "C218496", Display = "Change In Strategy" },
                new() { System = "$NCIT", Code = "C218497", Display = "Change In Standard Of Care" },
                new() { System = "$NCIT", Code = "C218498", Display = "New Data Available (Other Than Safety Data)" },
                new() { System = "$NCIT", Code = "C218499", Display = "Investigator/Site Feedback" },
                new() { System = "$NCIT", Code = "C218500", Display = "Recruitment Difficulty" },
                new() { System = "$NCIT", Code = "C218501", Display = "Inconsistency And/Or Error In The Protocol" },
                new() { System = "$NCIT", Code = "C218502", Display = "Protocol Design Error" },
                new() { System = "$NCIT", Code = "C17649",  Display = "Other" },
                new() { System = "$NCIT", Code = "C48660",  Display = "Not Applicable" },
            }
        });

        // ── Section 06 — Trial Intervention table column value sets ──────────

        Add(new ValueSet
        {
            Id = "m11-arm-type-vs",
            CCode = "C217283",
            Name = "Arm Type",
            Description = "Type of trial arm (ICH M11 C172457).",
            Options = new List<PicklistOption>
            {
                new() { System = "$NCIT", Code = "C174267", Display = "Active Comparator Arm" },
                new() { System = "$NCIT", Code = "C174226", Display = "Control Arm" },
                new() { System = "$NCIT", Code = "C174266", Display = "Experimental Arm" },
                new() { System = "$NCIT", Code = "C174270", Display = "No Intervention Arm" },
                new() { System = "$NCIT", Code = "C174268", Display = "Placebo Comparator Arm" },
                new() { System = "$NCIT", Code = "C174269", Display = "Sham Comparator Arm" },
            }
        });

        Add(new ValueSet
        {
            Id = "m11-intervention-type-vs",
            CCode = "C217284",
            Name = "Intervention Type",
            Description = "Type of trial intervention (ICH M11 C98747).",
            Options = new List<PicklistOption>
            {
                new() { System = "$NCIT", Code = "C1909",   Display = "Drug" },
                new() { System = "$NCIT", Code = "C16830",  Display = "Medical Device" },
                new() { System = "$NCIT", Code = "C307",    Display = "Biologic" },
                new() { System = "$NCIT", Code = "C923",    Display = "Vaccine" },
                new() { System = "$NCIT", Code = "C218507", Display = "Non Surgical Procedure" },
                new() { System = "$NCIT", Code = "C15329",  Display = "Surgery" },
                new() { System = "$NCIT", Code = "C15313",  Display = "Radiation" },
                new() { System = "$NCIT", Code = "C15184",  Display = "Behavioral" },
                new() { System = "$NCIT", Code = "C15238",  Display = "Genetic" },
                new() { System = "$NCIT", Code = "C1505",   Display = "Dietary Supplement" },
                new() { System = "$NCIT", Code = "C54696",  Display = "Combination Product" },
                new() { System = "$NCIT", Code = "C18020",  Display = "Diagnostic" },
            }
        });

        Add(new ValueSet
        {
            Id = "m11-use-code-vs",
            CCode = "C217285",
            Name = "Intervention Role",
            Description = "Role of the intervention within the trial (ICH M11 C218748).",
            Options = new List<PicklistOption>
            {
                new() { System = "$NCIT", Code = "C41161",  Display = "Experimental Intervention" },
                new() { System = "$NCIT", Code = "C753",    Display = "Placebo" },
                new() { System = "$NCIT", Code = "C165835", Display = "Rescue Medicine" },
                new() { System = "$NCIT", Code = "C165822", Display = "Background Treatment" },
                new() { System = "$NCIT", Code = "C158128", Display = "Challenge Agent" },
                new() { System = "$NCIT", Code = "C18020",  Display = "Diagnostic" },
                new() { System = "$NCIT", Code = "C207614", Display = "Additional Required Treatment" },
            }
        });

        Add(new ValueSet
        {
            Id = "m11-imp-nimp-type-vs",
            CCode = "C217286",
            Name = "IMP/NIMP Classification",
            Description = "Investigational Medicinal Product vs Non-Investigational Medicinal Product (ICH M11 C218749).",
            Options = new List<PicklistOption>
            {
                new() { System = "$NCIT", Code = "C202579", Display = "IMP" },
                new() { System = "$NCIT", Code = "C156473", Display = "NIMP" },
            }
        });

        Add(new ValueSet
        {
            Id = "m11-source-code-vs",
            CCode = "C217052",
            Name = "Sourcing",
            Description = "How the intervention product is sourced (ICH M11 C218750).",
            Options = new List<PicklistOption>
            {
                new() { System = "$NCIT", Code = "C215659", Display = "Centrally Sourced" },
                new() { System = "$NCIT", Code = "C215660", Display = "Locally Sourced" },
            }
        });

        // ── Section 09 — Safety reporting event type ──────────────────────────

        Add(new ValueSet
        {
            Id = "m11-event-type-vs",
            CCode = "C217287",
            Name = "Safety Event Type",
            Description = "Type of reportable safety event (ICH M11 C218784).",
            Options = new List<PicklistOption>
            {
                new() { System = "$NCIT", Code = "C41331",  Display = "Adverse Event" },
                new() { System = "$NCIT", Code = "C41335",  Display = "Serious Adverse Event" },
                new() { System = "$NCIT", Code = "C218508", Display = "Trial Intervention Complaint" },
                new() { System = "$NCIT", Code = "C222331", Display = "Drug/Device Combination Product Complaint" },
                new() { System = "$NCIT", Code = "C25742",  Display = "Pregnancy Event" },
                new() { System = "$NCIT", Code = "C218510", Display = "Lactation Event" },
                new() { System = "$NCIT", Code = "C218511", Display = "Post-Partum Event" },
                new() { System = "$NCIT", Code = "C218512", Display = "Reportable Adverse Event of Special Interest" },
                new() { System = "$NCIT", Code = "C218513", Display = "Not Reportable Adverse Event of Special Interest" },
                new() { System = "$NCIT", Code = "C17649",  Display = "Other" },
            }
        });

        // ── Section 06 — Dose form and route (IDMP/EDQM placeholder value sets) ─

        Add(new ValueSet
        {
            Id = "m11-dose-form-vs",
            CCode = "See value set notes",
            Name = "Pharmaceutical Dose Form",
            Description = "Pharmaceutical dose form of the investigational product (EDQM/IDMP C42636).",
            Options = new List<PicklistOption>
            {
                new() { System = "$IDMP_DUMMY", Code = "f1", Display = "tablet" },
                new() { System = "$IDMP_DUMMY", Code = "f2", Display = "capsule" },
                new() { System = "$IDMP_DUMMY", Code = "f3", Display = "solution for injection" },
            }
        });

        Add(new ValueSet
        {
            Id = "m11-route-vs",
            CCode = "See value set notes",
            Name = "Route of Administration",
            Description = "Route of administration of the investigational product (EDQM/IDMP C38114).",
            Options = new List<PicklistOption>
            {
                new() { System = "$IDMP_DUMMY", Code = "R1", Display = "oral" },
                new() { System = "$IDMP_DUMMY", Code = "R2", Display = "subcutaneous injection" },
                new() { System = "$IDMP_DUMMY", Code = "R3", Display = "topical" },
            }
        });

        // ── udp-condition-vs ─────────────────────────────────────────────────────
        Add(new ValueSet
        {
            Id = "udp-condition-vs",
            CCode = "C112038",
            Name = "Population Diagnosis or Condition",
            Description = "SNOMED CT and MedDRA Preferred Term codes for the population diagnosis or condition. Starter set — extend with codes appropriate to the specific trial.",
            Options = new List<PicklistOption>
            {
                // --- SNOMED CT ---
                // Oncology
                new() { System = "$SCT", Code = "363346000", Display = "Malignant neoplastic disease (SCT)" },
                new() { System = "$SCT", Code = "254837009", Display = "Malignant neoplasm of breast (SCT)" },
                new() { System = "$SCT", Code = "93880001",  Display = "Primary malignant neoplasm of lung (SCT)" },
                new() { System = "$SCT", Code = "363418001", Display = "Malignant tumour of pancreas (SCT)" },
                new() { System = "$SCT", Code = "363449006", Display = "Malignant tumour of prostate (SCT)" },
                new() { System = "$SCT", Code = "94381002",  Display = "Non-Hodgkin lymphoma (SCT)" },
                // Cardiovascular
                new() { System = "$SCT", Code = "53741008",  Display = "Coronary arteriosclerosis (SCT)" },
                new() { System = "$SCT", Code = "44054006",  Display = "Diabetes mellitus type 2 (SCT)" },
                new() { System = "$SCT", Code = "38341003",  Display = "Hypertensive disorder (SCT)" },
                new() { System = "$SCT", Code = "84114007",  Display = "Heart failure (SCT)" },
                new() { System = "$SCT", Code = "49436004",  Display = "Atrial fibrillation (SCT)" },
                // Respiratory
                new() { System = "$SCT", Code = "195967001", Display = "Asthma (SCT)" },
                new() { System = "$SCT", Code = "13645005",  Display = "Chronic obstructive lung disease (SCT)" },
                // Neurological / Psychiatric
                new() { System = "$SCT", Code = "49049000",  Display = "Parkinson disease (SCT)" },
                new() { System = "$SCT", Code = "26929004",  Display = "Alzheimer disease (SCT)" },
                new() { System = "$SCT", Code = "35489007",  Display = "Depressive disorder (SCT)" },
                new() { System = "$SCT", Code = "69322001",  Display = "Psychotic disorder (SCT)" },
                // Inflammatory / Autoimmune
                new() { System = "$SCT", Code = "9014002",   Display = "Psoriasis (SCT)" },
                new() { System = "$SCT", Code = "56246009",  Display = "Plaque psoriasis (SCT)" },
                new() { System = "$SCT", Code = "69896004",  Display = "Rheumatoid arthritis (SCT)" },
                new() { System = "$SCT", Code = "24526004",  Display = "Inflammatory bowel disease (SCT)" },
                new() { System = "$SCT", Code = "34000006",  Display = "Crohn disease (SCT)" },
                new() { System = "$SCT", Code = "64766004",  Display = "Ulcerative colitis (SCT)" },
                // Infectious Disease
                new() { System = "$SCT", Code = "86406008",  Display = "Human immunodeficiency virus infection (SCT)" },
                new() { System = "$SCT", Code = "40122008",  Display = "Pneumonia (SCT)" },

                // --- MedDRA ---
                // Oncology
                new() { System = "$MedDRA", Code = "10028997", Display = "Neoplasm malignant (MedDRA)" },
                new() { System = "$MedDRA", Code = "10006187", Display = "Breast cancer (MedDRA)" },
                new() { System = "$MedDRA", Code = "10025040", Display = "Lung neoplasm malignant (MedDRA)" },
                new() { System = "$MedDRA", Code = "10033605", Display = "Pancreatic carcinoma (MedDRA)" },
                new() { System = "$MedDRA", Code = "10060862", Display = "Prostate cancer (MedDRA)" },
                new() { System = "$MedDRA", Code = "10029547", Display = "Non-Hodgkin's lymphoma (MedDRA)" },
                // Cardiovascular
                new() { System = "$MedDRA", Code = "10011078", Display = "Coronary artery disease (MedDRA)" },
                new() { System = "$MedDRA", Code = "10012601", Display = "Diabetes mellitus type 2 (MedDRA)" },
                new() { System = "$MedDRA", Code = "10020772", Display = "Hypertension (MedDRA)" },
                new() { System = "$MedDRA", Code = "10019280", Display = "Heart failure (MedDRA)" },
                new() { System = "$MedDRA", Code = "10003658", Display = "Atrial fibrillation (MedDRA)" },
                // Respiratory
                new() { System = "$MedDRA", Code = "10003553", Display = "Asthma (MedDRA)" },
                new() { System = "$MedDRA", Code = "10009033", Display = "Chronic obstructive pulmonary disease (MedDRA)" },
                // Neurological / Psychiatric
                new() { System = "$MedDRA", Code = "10061536", Display = "Parkinson's disease (MedDRA)" },
                new() { System = "$MedDRA", Code = "10001896", Display = "Alzheimer's disease (MedDRA)" },
                new() { System = "$MedDRA", Code = "10012378", Display = "Depression (MedDRA)" },
                new() { System = "$MedDRA", Code = "10037175", Display = "Psychotic disorder (MedDRA)" },
                // Inflammatory / Autoimmune
                new() { System = "$MedDRA", Code = "10037153", Display = "Psoriasis (MedDRA)" },
                new() { System = "$MedDRA", Code = "10034461", Display = "Plaque psoriasis (MedDRA)" },
                new() { System = "$MedDRA", Code = "10039073", Display = "Rheumatoid arthritis (MedDRA)" },
                new() { System = "$MedDRA", Code = "10021972", Display = "Inflammatory bowel disease (MedDRA)" },
                new() { System = "$MedDRA", Code = "10011401", Display = "Crohn's disease (MedDRA)" },
                new() { System = "$MedDRA", Code = "10045365", Display = "Ulcerative colitis (MedDRA)" },
                // Infectious Disease
                new() { System = "$MedDRA", Code = "10020161", Display = "HIV infection (MedDRA)" },
                new() { System = "$MedDRA", Code = "10035664", Display = "Pneumonia (MedDRA)" },
            }
        });

        // ── Section 12 — Country/Region for country-specific differences ─────────
        Add(new ValueSet
        {
            Id = "m11-country-region-vs",
            CCode = "C218832",
            Name = "Country / Region",
            Description = "ISO 3166-1 alpha-2 country codes used in Section 12.2 country/region-specific differences (M11CountryRegionVS).",
            Options = new List<PicklistOption>
            {
                new() { System = "$iso3166", Code = "AR", Display = "Argentina"       },
                new() { System = "$iso3166", Code = "AU", Display = "Australia"       },
                new() { System = "$iso3166", Code = "AT", Display = "Austria"         },
                new() { System = "$iso3166", Code = "BE", Display = "Belgium"         },
                new() { System = "$iso3166", Code = "BR", Display = "Brazil"          },
                new() { System = "$iso3166", Code = "CA", Display = "Canada"          },
                new() { System = "$iso3166", Code = "CN", Display = "China"           },
                new() { System = "$iso3166", Code = "CZ", Display = "Czech Republic"  },
                new() { System = "$iso3166", Code = "DK", Display = "Denmark"         },
                new() { System = "$iso3166", Code = "FI", Display = "Finland"         },
                new() { System = "$iso3166", Code = "FR", Display = "France"          },
                new() { System = "$iso3166", Code = "DE", Display = "Germany"         },
                new() { System = "$iso3166", Code = "HU", Display = "Hungary"         },
                new() { System = "$iso3166", Code = "IN", Display = "India"           },
                new() { System = "$iso3166", Code = "IE", Display = "Ireland"         },
                new() { System = "$iso3166", Code = "IL", Display = "Israel"          },
                new() { System = "$iso3166", Code = "IT", Display = "Italy"           },
                new() { System = "$iso3166", Code = "JP", Display = "Japan"           },
                new() { System = "$iso3166", Code = "KR", Display = "Korea, Republic" },
                new() { System = "$iso3166", Code = "MX", Display = "Mexico"          },
                new() { System = "$iso3166", Code = "NL", Display = "Netherlands"     },
                new() { System = "$iso3166", Code = "NZ", Display = "New Zealand"     },
                new() { System = "$iso3166", Code = "NO", Display = "Norway"          },
                new() { System = "$iso3166", Code = "PL", Display = "Poland"          },
                new() { System = "$iso3166", Code = "PT", Display = "Portugal"        },
                new() { System = "$iso3166", Code = "RU", Display = "Russia"          },
                new() { System = "$iso3166", Code = "ZA", Display = "South Africa"    },
                new() { System = "$iso3166", Code = "ES", Display = "Spain"           },
                new() { System = "$iso3166", Code = "SE", Display = "Sweden"          },
                new() { System = "$iso3166", Code = "CH", Display = "Switzerland"     },
                new() { System = "$iso3166", Code = "TW", Display = "Taiwan"          },
                new() { System = "$iso3166", Code = "TR", Display = "Turkey"          },
                new() { System = "$iso3166", Code = "UA", Display = "Ukraine"         },
                new() { System = "$iso3166", Code = "GB", Display = "United Kingdom"  },
                new() { System = "$iso3166", Code = "US", Display = "United States"   },
            }
        });

        Add(new ValueSet
        {
            Id = "udp-party-role-type-vs",
            CCode = "",
            Name = "UDP Party Role Type",
            Description = "These codes represent the types of role ResearchStudy.AssociatedParty can play. This is required for the mechanism used by FHIR for associating one entity with another. This is a UDP specific value set and uses NCIT codes to create an appropriate FHIR value set.",
            Options = new List<PicklistOption>
            {
                new() { System = "$NCIT", Code = "C70793", Display = "Clinical Study Sponsor" },
                new() { System = "$NCIT", Code = "C215670", Display = "Local Legal Sponsor" },
                new() { System = "$NCIT", Code = "C71136", Display = "Regulatory Application Sponsor" },
                new() { System = "$NCIT", Code = "C142679", Display = "Secondary Sponsor" },
                new() { System = "$NCIT", Code = "C215669", Display = "Study Co-Sponsor" },
                new() { System = "$NCIT", Code = "C93478", Display = "Study Legal Sponsor" },
                new() { System = "$NCIT", Code = "C156625", Display = "Device Manufacturer" },
                new() { System = "$NCIT", Code = "C51876", Display = "Sponsor Medical Expert" },
            }
        });

        Add(new ValueSet
        {
            Id = "udp-identifier-type-vs",
            CCode = "",
            Name = "UDP Identifier Type",
            Description = "These codes represent the types of identifier used ina study. This is a UDP specific value set. These are codes used in M11 but in the M11 Specification each code is associated with a distinct M11 attribute rather than being a classifier for a more general attribute. FHIR structures are designed to work with a repeating identifier attribute classified by an approriate terminology. This value set enables that by using NCIT codes to create a FHIR value set.",
            Options = new List<PicklistOption>
            {
                new() { System = "$NCIT", Code = "C132351", Display = "Sponsor Protocol Identifier" },
                new() { System = "$NCIT", Code = "C218672", Display = "Original Protocol Indicator" },
                new() { System = "$NCIT", Code = "C218477", Display = "Amendment Identifier" },
                new() { System = "$NCIT", Code = "C218684", Display = "EU Clinical Trial Register Number" },
                new() { System = "$NCIT", Code = "C218685", Display = "US FDA Investigational New Drug Application Number" },
                new() { System = "$NCIT", Code = "C218686", Display = "US FDA Investigational Device Exemption Application Number" },
                new() { System = "$NCIT", Code = "C218687", Display = "Japan Registry for Clinical Trials Number" },
                new() { System = "$NCIT", Code = "C172240", Display = "Clinicaltrials.gov Identifier" },
                new() { System = "$NCIT", Code = "C218688", Display = "NMPA IND Number" },
                new() { System = "$NCIT", Code = "C218689", Display = "WHO/UTN Number" },
                new() { System = "$NCIT", Code = "C218690", Display = "Other Regulatory or Clinical Trial Identifier" },
            }
        });

        Add(new ValueSet
        {
            Id = "udp-section-codes-vs",
            CCode = "",
            Name = "UDP Section Codes",
            Description = "Codes representing sections of M11. This value set is not identified in the M11 specification but is in the NCI Thesaurus and was originally specified for M11. It is NCI Value Set C217272 drawn from the NCI Thesaurus and represented here in FHIR format. These codes are present in UDP to allow granularity in narrative compositions.",
            Options = new List<PicklistOption>
            {
                new() { System = "$NCIT", Code = "C222769", Display = "ICH M11 Protocol Section Title Page" },
                new() { System = "$NCIT", Code = "C218514", Display = "ICH M11 Protocol Section 1 PROTOCOL SUMMARY" },
                new() { System = "$NCIT", Code = "C218515", Display = "ICH M11 Protocol Section 1.1 Protocol Synopsis" },
                new() { System = "$NCIT", Code = "C218516", Display = "ICH M11 Protocol Section 1.1.1 Primary and Secondary Objectives and Estimands" },
                new() { System = "$NCIT", Code = "C218517", Display = "ICH M11 Protocol Section 1.1.2 Overall Design" },
                new() { System = "$NCIT", Code = "C218518", Display = "ICH M11 Protocol Section 1.2 Trial Schema" },
                new() { System = "$NCIT", Code = "C218519", Display = "ICH M11 Protocol Section 1.3 Schedule of Activities" },
                new() { System = "$NCIT", Code = "C218520", Display = "ICH M11 Protocol Section 2 INTRODUCTION" },
                new() { System = "$NCIT", Code = "C218521", Display = "ICH M11 Protocol Section 2.1 Purpose of Trial" },
                new() { System = "$NCIT", Code = "C218522", Display = "ICH M11 Protocol Section 2.2 Assessment of Risks and Benefits" },
                new() { System = "$NCIT", Code = "C218523", Display = "ICH M11 Protocol Section 2.2.1 Risk Summary and Mitigation Strategy" },
                new() { System = "$NCIT", Code = "C218524", Display = "ICH M11 Protocol Section 2.2.2 Benefit Summary" },
                new() { System = "$NCIT", Code = "C218525", Display = "ICH M11 Protocol Section 2.2.3 Overall Risk-Benefit Assessment" },
                new() { System = "$NCIT", Code = "C218526", Display = "ICH M11 Protocol Section 3 TRIAL OBJECTIVES AND ASSOCIATED ESTIMANDS" },
                new() { System = "$NCIT", Code = "C218527", Display = "ICH M11 Protocol Section 3.1 Primary Objective(s) and Associated Estimand(s)" },
                new() { System = "$NCIT", Code = "C218528", Display = "ICH M11 Protocol Section 3.1.1 Primary Objective" },
                new() { System = "$NCIT", Code = "C218529", Display = "ICH M11 Protocol Section 3.2 Secondary Objective(s) and Associated Estimand(s)" },
                new() { System = "$NCIT", Code = "C218530", Display = "ICH M11 Protocol Section 3.2.1 Secondary Objective" },
                new() { System = "$NCIT", Code = "C218531", Display = "ICH M11 Protocol Section 3.3 Exploratory Objective(s)" },
                new() { System = "$NCIT", Code = "C218532", Display = "ICH M11 Protocol Section 3.3.1 Exploratory Objective" },
                new() { System = "$NCIT", Code = "C218533", Display = "ICH M11 Protocol Section 4 TRIAL DESIGN" },
                new() { System = "$NCIT", Code = "C218534", Display = "ICH M11 Protocol Section 4.1 Description of Trial Design" },
                new() { System = "$NCIT", Code = "C218535", Display = "ICH M11 Protocol Section 4.1.1 Stakeholder Input into Design" },
                new() { System = "$NCIT", Code = "C218536", Display = "ICH M11 Protocol Section 4.2 Rationale for Trial Design" },
                new() { System = "$NCIT", Code = "C218537", Display = "ICH M11 Protocol Section 4.2.1 Rationale for Estimand(s)" },
                new() { System = "$NCIT", Code = "C218538", Display = "ICH M11 Protocol Section 4.2.2 Rationale for Intervention Model" },
                new() { System = "$NCIT", Code = "C218539", Display = "ICH M11 Protocol Section 4.2.3 Rationale for Control Type" },
                new() { System = "$NCIT", Code = "C218540", Display = "ICH M11 Protocol Section 4.2.4 Rationale for Trial Duration" },
                new() { System = "$NCIT", Code = "C218541", Display = "ICH M11 Protocol Section 4.2.5 Rationale for Adaptive or Novel Trial Design" },
                new() { System = "$NCIT", Code = "C218542", Display = "ICH M11 Protocol Section 4.2.6 Rationale for Interim Analysis" },
                new() { System = "$NCIT", Code = "C218543", Display = "ICH M11 Protocol Section 4.2.7 Rationale for Other Trial Design Aspects" },
                new() { System = "$NCIT", Code = "C218544", Display = "ICH M11 Protocol Section 4.3 Trial Stopping Rules" },
                new() { System = "$NCIT", Code = "C218545", Display = "ICH M11 Protocol Section 4.4 Start of Trial and End of Trial" },
                new() { System = "$NCIT", Code = "C218546", Display = "ICH M11 Protocol Section 4.5 Access to Trial Intervention After End of Trial" },
                new() { System = "$NCIT", Code = "C218547", Display = "ICH M11 Protocol Section 5 TRIAL POPULATION" },
                new() { System = "$NCIT", Code = "C218548", Display = "ICH M11 Protocol Section 5.1 Description of Trial Population and Rationale" },
                new() { System = "$NCIT", Code = "C218549", Display = "ICH M11 Protocol Section 5.2 Inclusion Criteria" },
                new() { System = "$NCIT", Code = "C218550", Display = "ICH M11 Protocol Section 5.3 Exclusion Criteria" },
                new() { System = "$NCIT", Code = "C218551", Display = "ICH M11 Protocol Section 5.4 Contraception" },
                new() { System = "$NCIT", Code = "C218552", Display = "ICH M11 Protocol Section 5.4.1 Definitions Related to Childbearing Potential" },
                new() { System = "$NCIT", Code = "C218553", Display = "ICH M11 Protocol Section 5.4.2 Contraception Requirements" },
                new() { System = "$NCIT", Code = "C218554", Display = "ICH M11 Protocol Section 5.5 Lifestyle Restrictions" },
                new() { System = "$NCIT", Code = "C218555", Display = "ICH M11 Protocol Section 5.5.1 Meals and Dietary Restrictions" },
                new() { System = "$NCIT", Code = "C218556", Display = "ICH M11 Protocol Section 5.5.2 Caffeine, Alcohol, Tobacco, and Other Restrictions" },
                new() { System = "$NCIT", Code = "C218557", Display = "ICH M11 Protocol Section 5.5.3 Physical Activity Restrictions" },
                new() { System = "$NCIT", Code = "C218558", Display = "ICH M11 Protocol Section 5.5.4 Other Activity Restrictions" },
                new() { System = "$NCIT", Code = "C218559", Display = "ICH M11 Protocol Section 5.6 Screen Failure and Rescreening" },
                new() { System = "$NCIT", Code = "C218560", Display = "ICH M11 Protocol Section 6 TRIAL INTERVENTION AND CONCOMITANT THERAPY" },
                new() { System = "$NCIT", Code = "C218561", Display = "ICH M11 Protocol Section 6.1 Description of Investigational Trial Intervention" },
                new() { System = "$NCIT", Code = "C218562", Display = "ICH M11 Protocol Section 6.2 Rationale for Investigational Trial Intervention Dose and Regimen" },
                new() { System = "$NCIT", Code = "C218563", Display = "ICH M11 Protocol Section 6.3 Investigational Trial Intervention Administration" },
                new() { System = "$NCIT", Code = "C218564", Display = "ICH M11 Protocol Section 6.4 Investigational Trial Intervention Dose Modification" },
                new() { System = "$NCIT", Code = "C218565", Display = "ICH M11 Protocol Section 6.5 Management of Investigational Trial Intervention Overdose" },
                new() { System = "$NCIT", Code = "C218566", Display = "ICH M11 Protocol Section 6.6 Preparation, Storage, Handling and Accountability of Investigational Trial Intervention" },
                new() { System = "$NCIT", Code = "C218567", Display = "ICH M11 Protocol Section 6.6.1 Preparation of Investigational Trial Intervention" },
                new() { System = "$NCIT", Code = "C218568", Display = "ICH M11 Protocol Section 6.6.2 Storage and Handling of Investigational Trial Intervention" },
                new() { System = "$NCIT", Code = "C218569", Display = "ICH M11 Protocol Section 6.6.3 Accountability of Investigational Trial Intervention" },
                new() { System = "$NCIT", Code = "C218570", Display = "ICH M11 Protocol Section 6.7 Investigational Trial Intervention Assignment, Randomisation and Blinding" },
                new() { System = "$NCIT", Code = "C218571", Display = "ICH M11 Protocol Section 6.7.1 Participant Assignment to Investigational Trial Intervention" },
                new() { System = "$NCIT", Code = "C218572", Display = "ICH M11 Protocol Section 6.7.2 Randomisation" },
                new() { System = "$NCIT", Code = "C218573", Display = "ICH M11 Protocol Section 6.7.3 Measures to Maintain Blinding" },
                new() { System = "$NCIT", Code = "C218574", Display = "ICH M11 Protocol Section 6.7.4 Emergency Unblinding at the Site" },
                new() { System = "$NCIT", Code = "C218575", Display = "ICH M11 Protocol Section 6.8 Investigational Trial Intervention Adherence" },
                new() { System = "$NCIT", Code = "C218576", Display = "ICH M11 Protocol Section 6.9 Description of Noninvestigational Trial Intervention" },
                new() { System = "$NCIT", Code = "C218577", Display = "ICH M11 Protocol Section 6.9.1 Background Trial Intervention" },
                new() { System = "$NCIT", Code = "C218578", Display = "ICH M11 Protocol Section 6.9.2 Rescue Therapy" },
                new() { System = "$NCIT", Code = "C218579", Display = "ICH M11 Protocol Section 6.9.3 Other Noninvestigational Trial Intervention" },
                new() { System = "$NCIT", Code = "C218580", Display = "ICH M11 Protocol Section 6.10 Concomitant Therapy" },
                new() { System = "$NCIT", Code = "C218581", Display = "ICH M11 Protocol Section 6.10.1 Prohibited Concomitant Therapy" },
                new() { System = "$NCIT", Code = "C218582", Display = "ICH M11 Protocol Section 6.10.2 Permitted Concomitant Therapy" },
                new() { System = "$NCIT", Code = "C218583", Display = "ICH M11 Protocol Section 7 PARTICIPANT DISCONTINUATION OF TRIAL INTERVENTION AND DISCONTINUATION OR WITHDRAWAL FROM TRIAL" },
                new() { System = "$NCIT", Code = "C218584", Display = "ICH M11 Protocol Section 7.1 Discontinuation of Trial Intervention for Individual Participants" },
                new() { System = "$NCIT", Code = "C218585", Display = "ICH M11 Protocol Section 7.1.1 Permanent Discontinuation of Trial Intervention" },
                new() { System = "$NCIT", Code = "C218586", Display = "ICH M11 Protocol Section 7.1.2 Temporary Discontinuation of Trial Intervention" },
                new() { System = "$NCIT", Code = "C218587", Display = "ICH M11 Protocol Section 7.1.3 Rechallenge" },
                new() { System = "$NCIT", Code = "C218588", Display = "ICH M11 Protocol Section 7.2 Participant Discontinuation or Withdrawal from the Trial" },
                new() { System = "$NCIT", Code = "C218589", Display = "ICH M11 Protocol Section 7.3 Management of Loss to Follow-Up" },
                new() { System = "$NCIT", Code = "C218590", Display = "ICH M11 Protocol Section 8 TRIAL ASSESSMENTS AND PROCEDURES" },
                new() { System = "$NCIT", Code = "C218591", Display = "ICH M11 Protocol Section 8.1 Trial Assessments and Procedures Considerations" },
                new() { System = "$NCIT", Code = "C218592", Display = "ICH M11 Protocol Section 8.2 Screening/Baseline Assessments and Procedures" },
                new() { System = "$NCIT", Code = "C218593", Display = "ICH M11 Protocol Section 8.3 Efficacy Assessments and Procedures" },
                new() { System = "$NCIT", Code = "C218594", Display = "ICH M11 Protocol Section 8.4 Safety Assessments and Procedures" },
                new() { System = "$NCIT", Code = "C218595", Display = "ICH M11 Protocol Section 8.4.1 Physical Examination" },
                new() { System = "$NCIT", Code = "C218596", Display = "ICH M11 Protocol Section 8.4.2 Vital Signs" },
                new() { System = "$NCIT", Code = "C218597", Display = "ICH M11 Protocol Section 8.4.3 Electrocardiograms" },
                new() { System = "$NCIT", Code = "C218598", Display = "ICH M11 Protocol Section 8.4.4 Clinical Laboratory Assessments" },
                new() { System = "$NCIT", Code = "C218599", Display = "ICH M11 Protocol Section 8.4.5 Pregnancy Testing" },
                new() { System = "$NCIT", Code = "C218600", Display = "ICH M11 Protocol Section 8.4.6 Suicidal Ideation and Behaviour Risk Monitoring" },
                new() { System = "$NCIT", Code = "C218601", Display = "ICH M11 Protocol Section 8.5 Pharmacokinetics" },
                new() { System = "$NCIT", Code = "C218602", Display = "ICH M11 Protocol Section 8.6 Biomarkers" },
                new() { System = "$NCIT", Code = "C218603", Display = "ICH M11 Protocol Section 8.6.1 Genetics, Genomics, Pharmacogenetics and Pharmacogenomics" },
                new() { System = "$NCIT", Code = "C218604", Display = "ICH M11 Protocol Section 8.6.2 Pharmacodynamic Biomarkers" },
                new() { System = "$NCIT", Code = "C218605", Display = "ICH M11 Protocol Section 8.6.3 Other Biomarkers" },
                new() { System = "$NCIT", Code = "C218606", Display = "ICH M11 Protocol Section 8.7 Immunogenicity Assessments" },
                new() { System = "$NCIT", Code = "C218607", Display = "ICH M11 Protocol Section 8.8 Medical Resource Utilisation and Health Economics" },
                new() { System = "$NCIT", Code = "C218608", Display = "ICH M11 Protocol Section 9 ADVERSE EVENTS, SERIOUS ADVERSE EVENTS, PRODUCT COMPLAINTS, PREGNANCY AND POSTPARTUM INFORMATION, AND SPECIAL SAFETY SITUATIONS" },
                new() { System = "$NCIT", Code = "C218609", Display = "ICH M11 Protocol Section 9.1 Definitions" },
                new() { System = "$NCIT", Code = "C218610", Display = "ICH M11 Protocol Section 9.1.1 Definitions of Adverse Events" },
                new() { System = "$NCIT", Code = "C218611", Display = "ICH M11 Protocol Section 9.1.2 Definitions of Serious Adverse Events" },
                new() { System = "$NCIT", Code = "C218612", Display = "ICH M11 Protocol Section 9.1.3 Definitions of Product Complaints" },
                new() { System = "$NCIT", Code = "C218613", Display = "ICH M11 Protocol Section 9.1.3.1 Definitions of Medical Device Product Complaints" },
                new() { System = "$NCIT", Code = "C218614", Display = "ICH M11 Protocol Section 9.2 Timing and Procedures for Collection and Reporting" },
                new() { System = "$NCIT", Code = "C218615", Display = "ICH M11 Protocol Section 9.2.1 Timing" },
                new() { System = "$NCIT", Code = "C218616", Display = "ICH M11 Protocol Section 9.2.2 Collection Procedures" },
                new() { System = "$NCIT", Code = "C218617", Display = "ICH M11 Protocol Section 9.2.3 Reporting" },
                new() { System = "$NCIT", Code = "C218618", Display = "ICH M11 Protocol Section 9.2.3.1 Regulatory Reporting Requirements" },
                new() { System = "$NCIT", Code = "C218619", Display = "ICH M11 Protocol Section 9.2.4 Adverse Events of Special Interest" },
                new() { System = "$NCIT", Code = "C218620", Display = "ICH M11 Protocol Section 9.2.5 Disease-related Events or Outcomes Not Qualifying as AEs or SAEs" },
                new() { System = "$NCIT", Code = "C218621", Display = "ICH M11 Protocol Section 9.3 Pregnancy and Postpartum Information" },
                new() { System = "$NCIT", Code = "C218622", Display = "ICH M11 Protocol Section 9.3.1 Participants Who Become Pregnant During the Trial" },
                new() { System = "$NCIT", Code = "C218623", Display = "ICH M11 Protocol Section 9.3.2 Participants Whose Partners Become Pregnant During the Trial" },
                new() { System = "$NCIT", Code = "C218624", Display = "ICH M11 Protocol Section 9.4 Special Safety Situations" },
                new() { System = "$NCIT", Code = "C218625", Display = "ICH M11 Protocol Section 10 STATISTICAL CONSIDERATIONS" },
                new() { System = "$NCIT", Code = "C218626", Display = "ICH M11 Protocol Section 10.1 General Considerations" },
                new() { System = "$NCIT", Code = "C218627", Display = "ICH M11 Protocol Section 10.2 Analysis Sets" },
                new() { System = "$NCIT", Code = "C218628", Display = "ICH M11 Protocol Section 10.3 Analyses of Demographics and Other Baseline Variables" },
                new() { System = "$NCIT", Code = "C218629", Display = "ICH M11 Protocol Section 10.4 Analyses Associated with the Primary Objective(s)" },
                new() { System = "$NCIT", Code = "C218630", Display = "ICH M11 Protocol Section 10.4.1 Primary Objective" },
                new() { System = "$NCIT", Code = "C218631", Display = "ICH M11 Protocol Section 10.4.1.1 Statistical Analysis Method" },
                new() { System = "$NCIT", Code = "C218632", Display = "ICH M11 Protocol Section 10.4.1.2 Handling of Data in Relation to Primary Estimand(s)" },
                new() { System = "$NCIT", Code = "C218633", Display = "ICH M11 Protocol Section 10.4.1.3 Handling of Missing Data in Relation to Primary Estimand(s)" },
                new() { System = "$NCIT", Code = "C218634", Display = "ICH M11 Protocol Section 10.4.1.4 Sensitivity Analysis" },
                new() { System = "$NCIT", Code = "C218635", Display = "ICH M11 Protocol Section 10.4.1.5 Supplementary Analysis" },
                new() { System = "$NCIT", Code = "C218636", Display = "ICH M11 Protocol Section 10.5 Analyses Associated with the Secondary Objective(s)" },
                new() { System = "$NCIT", Code = "C218637", Display = "ICH M11 Protocol Section 10.5.1 Secondary Objective" },
                new() { System = "$NCIT", Code = "C218638", Display = "ICH M11 Protocol Section 10.5.1.1 Statistical Analysis Method" },
                new() { System = "$NCIT", Code = "C218639", Display = "ICH M11 Protocol Section 10.5.1.2 Handling of Data in Relation to Secondary Estimand(s)" },
                new() { System = "$NCIT", Code = "C218640", Display = "ICH M11 Protocol Section 10.5.1.3 Handling of Missing Data in Relation to Secondary Estimand(s)" },
                new() { System = "$NCIT", Code = "C218641", Display = "ICH M11 Protocol Section 10.5.1.4 Sensitivity Analysis" },
                new() { System = "$NCIT", Code = "C218642", Display = "ICH M11 Protocol Section 10.5.1.5 Supplementary Analysis" },
                new() { System = "$NCIT", Code = "C218643", Display = "ICH M11 Protocol Section 10.6 Analyses Associated with the Exploratory Objective(s)" },
                new() { System = "$NCIT", Code = "C218644", Display = "ICH M11 Protocol Section 10.7 Safety Analyses" },
                new() { System = "$NCIT", Code = "C218645", Display = "ICH M11 Protocol Section 10.8 Other Analyses" },
                new() { System = "$NCIT", Code = "C218646", Display = "ICH M11 Protocol Section 10.9 Interim Analyses" },
                new() { System = "$NCIT", Code = "C218647", Display = "ICH M11 Protocol Section 10.10 Multiplicity Adjustments" },
                new() { System = "$NCIT", Code = "C218648", Display = "ICH M11 Protocol Section 10.11 Sample Size Determination" },
                new() { System = "$NCIT", Code = "C218649", Display = "ICH M11 Protocol Section 11 TRIAL OVERSIGHT AND OTHER GENERAL CONSIDERATIONS" },
                new() { System = "$NCIT", Code = "C218650", Display = "ICH M11 Protocol Section 11.1 Regulatory and Ethical Considerations" },
                new() { System = "$NCIT", Code = "C218651", Display = "ICH M11 Protocol Section 11.2 Trial Oversight" },
                new() { System = "$NCIT", Code = "C218652", Display = "ICH M11 Protocol Section 11.2.1 Investigator Responsibilities" },
                new() { System = "$NCIT", Code = "C218653", Display = "ICH M11 Protocol Section 11.2.2 Sponsor Responsibilities" },
                new() { System = "$NCIT", Code = "C218654", Display = "ICH M11 Protocol Section 11.3 Informed Consent Process" },
                new() { System = "$NCIT", Code = "C218655", Display = "ICH M11 Protocol Section 11.3.1 Informed Consent for Rescreening" },
                new() { System = "$NCIT", Code = "C218656", Display = "ICH M11 Protocol Section 11.3.2 Informed Consent for Use of Remaining Samples in Exploratory Research" },
                new() { System = "$NCIT", Code = "C218657", Display = "ICH M11 Protocol Section 11.4 Committees" },
                new() { System = "$NCIT", Code = "C218658", Display = "ICH M11 Protocol Section 11.5 Insurance and Indemnity" },
                new() { System = "$NCIT", Code = "C218659", Display = "ICH M11 Protocol Section 11.6 Risk-Based Quality Management" },
                new() { System = "$NCIT", Code = "C218660", Display = "ICH M11 Protocol Section 11.7 Data Governance" },
                new() { System = "$NCIT", Code = "C218661", Display = "ICH M11 Protocol Section 11.8 Data Protection" },
                new() { System = "$NCIT", Code = "C218662", Display = "ICH M11 Protocol Section 11.9 Source Records" },
                new() { System = "$NCIT", Code = "C218663", Display = "ICH M11 Protocol Section 11.10 Protocol Deviations" },
                new() { System = "$NCIT", Code = "C218664", Display = "ICH M11 Protocol Section 11.11 Early Site Closure" },
                new() { System = "$NCIT", Code = "C218665", Display = "ICH M11 Protocol Section 11.12 Data Dissemination" },
                new() { System = "$NCIT", Code = "C218666", Display = "ICH M11 Protocol Section 12 APPENDIX: SUPPORTING DETAILS" },
                new() { System = "$NCIT", Code = "C218667", Display = "ICH M11 Protocol Section 12.1 Clinical Laboratory Tests" },
                new() { System = "$NCIT", Code = "C218668", Display = "ICH M11 Protocol Section 12.2 Country/Region-Specific Differences" },
                new() { System = "$NCIT", Code = "C218669", Display = "ICH M11 Protocol Section 12.3 Prior Protocol Amendment(s)" },
                new() { System = "$NCIT", Code = "C218670", Display = "ICH M11 Protocol Section 13 APPENDIX: GLOSSARY OF TERMS AND ABBREVIATIONS" },
                new() { System = "$NCIT", Code = "C218671", Display = "ICH M11 Protocol Section 14 APPENDIX: REFERENCES" },
                new() { System = "$UDP_Term", Code = "018", Display = "ICH M11 Protocol Section 1.2.1 Trial Schema Description" },
                new() { System = "$UDP_Term", Code = "019", Display = "ICH M11 Protocol Section 1.2.2 Trial Schema Notes" },
                new() { System = "$UDP_Term", Code = "001", Display = "ICH M11 Protocol Section 2.2.1.1 Risk Summary and Mitigation Strategy - Trial Intervention" },
                new() { System = "$UDP_Term", Code = "002", Display = "ICH M11 Protocol Section 2.2.1.2 Risk Summary and Mitigation Strategy - Trial Procedures" },
                new() { System = "$UDP_Term", Code = "003", Display = "ICH M11 Protocol Section 2.2.1.3 Risk Summary and Mitigation Strategy - Other" },
                new() { System = "$UDP_Term", Code = "004", Display = "ICH M11 Protocol Section 4.1.0.1 Overall Description of Trial Design and Description of Intervention Model" },
                new() { System = "$UDP_Term", Code = "005", Display = "ICH M11 Protocol Section 4.1.0.2 Description of Trial Duration" },
                new() { System = "$UDP_Term", Code = "006", Display = "ICH M11 Protocol Section 4.1.0.3 Description of Method of Assignment to Trial Intervention" },
                new() { System = "$UDP_Term", Code = "007", Display = "ICH M11 Protocol Section 4.1.0.4 Description of Level and Method of Blinding" },
                new() { System = "$UDP_Term", Code = "008", Display = "ICH M11 Protocol Section 4.1.0.5 Additional Description of Trial Design" },
                new() { System = "$UDP_Term", Code = "020", Display = "ICH M11 Protocol Section 4.4.1 Start of Trial" },
                new() { System = "$UDP_Term", Code = "021", Display = "ICH M11 Protocol Section 4.4.2 End of Trial" },
                new() { System = "$UDP_Term", Code = "009", Display = "ICH M11 Protocol Section 5.6.1 Screen Failure" },
                new() { System = "$UDP_Term", Code = "010", Display = "ICH M11 Protocol Section 5.6.2 Rescreening" },
                new() { System = "$UDP_Term", Code = "011", Display = "ICH M11 Protocol Section 8.2.1 Screening Assessments and Procedures" },
                new() { System = "$UDP_Term", Code = "012", Display = "ICH M11 Protocol Section 8.2.2 Baseline Assessments and Procedures" },
                new() { System = "$UDP_Term", Code = "013", Display = "ICH M11 Protocol Section 9.2.2.1 Collection Procedures: Identification" },
                new() { System = "$UDP_Term", Code = "014", Display = "ICH M11 Protocol Section 9.2.2.2 Collection Procedures: Severity" },
                new() { System = "$UDP_Term", Code = "015", Display = "ICH M11 Protocol Section 9.2.2.3 Collection Procedures: Causality" },
                new() { System = "$UDP_Term", Code = "016", Display = "ICH M11 Protocol Section 9.2.2.4 Collection Procedures: Recording" },
                new() { System = "$UDP_Term", Code = "017", Display = "ICH M11 Protocol Section 9.2.2.5 Collection Procedures: Follow-up" },
            }
        });

        Add(new ValueSet
        {
            Id = "udp-product-name-type-vs",
            CCode = "",
            Name = "UDP Product Name Type",
            Description = "These codes represent the types of name that a MedicinalProductDefinition can have (MedicinalProductDefinition.name.type). The two types are those used by M11 for the nonproprietary and proprietary names of an investigational or comparator product. This is a UDP specific value set and uses NCIT codes to create an appropriate FHIR value set.",
            Options = new List<PicklistOption>
            {
                new() { System = "$NCIT", Code = "C97054", Display = "Nonproprietary Name(s)" },
                new() { System = "$NCIT", Code = "C71898", Display = "Proprietary Name(s)" },
            }
        });

        Add(new ValueSet
        {
            Id = "udp-study-title-type-vs",
            CCode = "",
            Name = "UDP Study Title Type",
            Description = "These codes represent the types of title or name a study can have This is a UDP specific value set using NCIT codes to extend an HL7 value set. These are codes used in M11 but in the M11 Specification each code is associated with a distinct M11 attribute rather than being a classifier for a more general attribute. FHIR structures are designed to work with a repeating attribute classified by an approriate terminology. This value set enables that. Note that the NCI Thesaurus holds separate codes for protocol name (C132300) that are separate from study title (C49802) This value set also includes all codes from the HL7 title-type value set (http://terminology.hl7.org/ValueSet/title-type), which are not listed here.",
            Options = new List<PicklistOption>
            {
                new() { System = "$NCIT", Code = "C207615", Display = "Brief Study Title" },
                new() { System = "$NCIT", Code = "C207646", Display = "Study Acronym" },
            }
        });

        // ── Additional value sets will be added here as the app grows ─────────
    }

    private void Add(ValueSet vs) => _valueSets[vs.Id] = vs;
}
