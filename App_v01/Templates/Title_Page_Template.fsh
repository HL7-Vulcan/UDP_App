Instance: Title_Page
InstanceOf: m11-research-study-profile
Title: "START HERE: Exemplar Research Study with narrative"
Usage: #example
Description: """
"""
* id = "title-page-001"  // This is specified ONLY to allow documentatation of examples - it is not normally specified
* status = #active

//---------------------------------------------------------------
// Title Page
* extension[confidentialityStatement].valueString =  "{{C181236}}" //"All data is confidential"

* identifier[+].type.coding[+] = $NCIT#C132351 "Sponsor Protocol Identifier"
* identifier[=].system = $SpID
* identifier[=].value = "{{C132351}}" // "ABC-Exemplar"

* identifier[+].type.coding[+] = $NCIT#C218684 "EU CT Number"
* identifier[=].system = $EMA_CTREG
* identifier[=].value = "{{C218684}}" //"EU-1234"

* identifier[+].type.coding[+] = $NCIT#C218685 "FDA IND Number"
* identifier[=].system = $FDA_REG
* identifier[=].value = "{{C218685}}"  //"FDA-1234"

* identifier[+].type.coding[+] = $NCIT#C218686 "IDE Number"
* identifier[=].system = $IDE_REG
* identifier[=].value = "{{C218686}}" //"IDE-1234"

* identifier[+].type.coding[+] = $NCIT#C218687 "jRCT Number"
* identifier[=].system = $jRCT_REG
* identifier[=].value = "{{C218687}}" //"jRCT-1234"

* identifier[+].type.coding[+] = $NCIT#C172240 "NCT Number"
* identifier[=].system = $NCT_REG
* identifier[=].value = "{{C172240}}"  //"NCT-1234"

* identifier[+].type.coding[+] = $NCIT#C218688 "NMPA IND Number"
* identifier[=].system = $NPMA_REG
* identifier[=].value = "{{C218688}}" //"NMPA-1234"

* identifier[+].type.coding[+] = $NCIT#C218689 "WHO/UTN Number"
* identifier[=].system = $WHO_REG
* identifier[=].value = "{{C218689}}" //"WHO-1234"

* identifier[+].type.coding[+] = $NCIT#C218690 "Other Regulatory or Clinical Trial Identifier"
* identifier[=].system = $ERA_REG
* identifier[=].value = "{{C218690}}" //"ERA1234"
* identifier[=].assigner = Reference({{Regulator-Organization}})
 
* identifier[+].type.coding[+] = $NCIT#C218477 "Amendment Identifier"
* identifier[=].system = $AmdID
* identifier[=].value = "{{C218477}}" //"ABC-Exemplar(a)"
// for rendition if there is an amendment at this level need to go and find the amendment with this ID and display the scope

* version = "{{C181232}}" //"(a)"
* extension[m11-research-study].extension[versionDate].valueDate = {{C93813}} //2017-10-01
* extension[m11-research-study].extension[originalProtocol].valueCodeableConcept = {{C218672}}  //$NCIT#C21848 "Protocol Previously Amended See Summary of Changes Before the Table of Contents"

* title = "{{C132346}}" //"A Phase 3 Study of Inhaled Exoticillin compared to Intramuscular Exoticillin for Treatment of Bronchtis Japanese Patients with Iatrogenic Diabetes Mellitus"
* label[+].type = $NCIT#C207646 "Study Acronym"
* label[=].value = "{{C94108}}" //"Inhaled vs IM Exoticillin"
* label[+].type = $NCIT#C94105 "Brief Study Title"
* label[=].value = "{{C94105}}" //"A Phase 3 Study of Inhaled versus Intramuscular Exoticillin for Bronchtis in Diabetic Japanese Patients"


* phase = {{C48281}} //$NCIT#C15602  "Phase III Trial"
{{REPEAT* focus[+] = Reference({{InvestigationalMedicinalProduct}})}}

* associatedParty[+].party = Reference(SponsorOrganization)
* associatedParty[=].role = $NCIT#C70793 "Clinical Study Sponsor"
* associatedParty[+].party = Reference(SponsorPractitioner)
* associatedParty[=].role = $NCIT#C70793 "Clinical Study Sponsor"

{{REPEAT
* associatedParty[+].party = Reference({{CoSponsorOrganization}})
* associatedParty[=].role = $NCIT#C215669 "Study Co-Sponsor"
* associatedParty[+].party = Reference({{CoSponsorPractitioner}})
* associatedParty[=].role = $NCIT#C215669 "Study Co-Sponsor"
}}

{{REPEAT
* associatedParty[+].party = Reference({{LocalSponsorOrganization}})
* associatedParty[=].role = $NCIT#C215670	"Local Legal Sponsor"
* associatedParty[+].party = Reference({{LocalSponsorPractitioner}})
* associatedParty[=].role = $NCIT#C215670	"Local Legal Sponsor"
}}

{{REPEAT
* associatedParty[+].party = Reference({{DevicesOrganization}})
* associatedParty[=].role = $NCIT#C156625  "Device Manufacturer"
}}

* associatedParty[+].party = Reference({{Sponsor-Expert-Practitioner}})
* associatedParty[=].role = $NCIT#C51876  "Sponsor Medical Expert"

* extension[approval].extension[approvalDate].valueDate = {{C132352}}  //2017-10-05
* extension[approval].extension[approvalLocation].valueString = "{{C218484}}" //"In the filestore" 
* extension[approval].extension[approvalLocation].valueUrl = "{{C218484}}" //"https://somelocation"  

//* extension[approval].extension[signature].valueSignature = "{{C222014}}"
* extension[approval].extension[signatureLocation].valueString = "{{C222064}}" //"In the filestore" 
* extension[approval].extension[signatureLocation].valueUrl = "{{C222064}}" //"https://somelocation" 

//---------------------------------------------------------------
// Amendment
{{REPEAT
* relatesTo[+].type = http://terminology.hl7.org/CodeSystem/artifact-relationship-type#justification
* relatesTo[=].targetReference = Reference({{Protocol-Amendment}})
}}

//---------------------------------------------------------------
// Narrative
