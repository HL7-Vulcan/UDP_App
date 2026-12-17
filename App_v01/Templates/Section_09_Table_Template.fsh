//-------------------------------------------------------------------------------------
//
Instance: {{TABLE_ROW_X}}
InstanceOf: m11-reporting-table
Usage: #example

Description: "Table defining the trial reporting of adverse events etc"
* id = "{{TABLE_ROW_X}}" // This is specified ONLY to allow documentatation of examples - it is not normally specified
* status = #final
* type = $NCIT#C207508 // Narrative
* date = "2025-06-30T12:46:00Z"
* author = Reference(Narrative-Organization) // Reference to Organization: Marketing 
* title = "Example Narrative with Section per Section - (this is the Composition Title}"

// * code = http://terminology.hl7.org/CodeSystem/basic-resource-type#adminact


* extension[reporting].extension[eventType][+].valueCodeableConcept = {{C28784}}
* extension[reporting].extension[otherEventType][+].valueString = "{{C222263}}"
* extension[reporting].extension[situationalScope].valueString = "{{C218785}}"
* extension[reporting].extension[reportablePeriodStart].valueDate = "{{C218786}}"
* extension[reporting].extension[reportablePeriodStart].valueString = "{{C218786}}"
* extension[reporting].extension[reportablePeriodEnd].valueDate = "{{C218787}}"
* extension[reporting].extension[reportablePeriodEnd].valueString = "{{C218787}}"
* extension[reporting].extension[reportingTiming].valueString = "{{C218788}}"
* extension[reporting].extension[reportingMethod].valueString = "{{C218789}}" 
* extension[reporting].extension[backupReportingMethod].valueString = "{{C218790}}"