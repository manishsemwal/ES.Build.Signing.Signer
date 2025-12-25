<#
.SYNOPSIS
Converts legacy signing scenarios to new format.

.PARAMETER CopsDir
Specifies the directory containing COPS JSON files. Default is relative to the script location.

.PARAMETER PolicyXmlPath
Specifies the path to the windows_signing_policy.xml file. Default is relative to the script location.

.PARAMETER ScenarioXmlPath
Specifies the path to the Scenarios.xml file. Default is relative to the script location.

.PARAMETER ScenarioOutputPath
Specifies the output path for the converted Scenarios.xml file. Default is relative to the script location.
#>
param(
    [Parameter(HelpMessage = "Specifies the directory containing COPS JSON files.")]
    [string]$CopsDir = "$PSScriptRoot\..\ES.Build.Signing.Data\ESRPConfig\cops",

    [Parameter(HelpMessage = "Specifies the path to the windows_signing_policy.xml file.")]
    [string]$PolicyXmlPath = "$PSScriptRoot\..\ES.Build.Signing.Data\Policy\windows_signing_policy.xml",

    [Parameter(HelpMessage = "Specifies the path to the Scenarios.xml file.")]
    [string]$ScenarioXmlPath = "$PSScriptRoot\..\ES.Build.Signing.Data\Scenarios\Scenarios.xml",

    [Parameter(HelpMessage = "Specifies the output path for the converted Scenarios.xml file.")]
    [string]$ScenarioOutputPath = "$PSScriptRoot\..\ES.Build.Signing.Data\Scenarios\ScenariosV2.xml"
)

[xml]$policyXml = Get-Content $PolicyXmlPath
[xml]$scenarioXml = Get-Content $ScenarioXmlPath

# Each "Scenario" element in the Scenarios.xml file map to one or more "SigningScenario" 
# elements a windows_signing_policy.xml file. This script will update the Scenarios.xml
# file to include the operations for each scenario.
$policies = $policyXml.GetElementsByTagName("SigningScenario")
$scenarios = $scenarioXml.GetElementsByTagName("Scenario")

for ($i = 0; $i -lt $scenarios.Count; $i++) {
    $scenario = $scenarios[$i]

    Write-Host "Scenario: $($scenario["Name"].InnerText)"

    $matchedScenarioPolicies = $policies.Where( {
        $_.GetAttribute("Eku") -eq $scenario["EkuType"].InnerText -and
        $_.GetAttribute("HashType") -eq $scenario["Hash"].InnerText -and
        $_.GetAttribute("Alg") -eq $scenario["Algorithm"].InnerText
    })

    Write-Host "Matched policies: $($matchedScenarioPolicies.Count)"

    $esrpPoliciesElement = $scenarioXml.CreateElement("SignPolicies")

    foreach ($matchedPolicy in $matchedScenarioPolicies) {
        $esrpPolicyElement = $scenarioXml.CreateElement("SignPolicy")
        $esrpPolicyElement.SetAttribute("Root", $matchedPolicy.GetAttribute("Root"))
        $esrpPolicyElement.SetAttribute("Arch", $matchedPolicy.GetAttribute("Arch"))


        $oldPolicyElement = $matchedPolicy["PRSID"]

        # For each environment, read the JSON file and add the operations to the XML
        foreach ($env in @("Production", "Preproduction", "Flight", "Test")) {
            $esrpPolicyElement.AppendChild($scenarioXml.CreateElement($env)) 

            $scenarioPolicy = $esrpPolicyElement[$env]
            $oldScenarioPolicy = $oldPolicyElement[$env]

            $copsFileName = $oldScenarioPolicy.InnerText # Get the COPS file name
            
            #$scenarioOperationsElt = $scenarioXml.CreateElement("Operations") # Create the Operations element
            #$scenarioOperationsElt.SetAttribute("COPS", $copsFileName) # Create the COPS element
            $scenarioPolicy.SetAttribute("COPS", $copsFileName) # Create the COPS element
            
            
            # Read the JSON file and add the operations to the XML
            $jsonPath = Join-Path $CopsDir "$copsFileName.json"
            if (Test-Path $jsonPath) {
                $json = Get-Content $jsonPath | ConvertFrom-Json
                foreach ($operation in $json) {
                    Write-Host "$($operation.OperationCode): $($operation.KeyCode)"

                    $scenarioOperation = $scenarioXml.CreateElement("Operation")

                    if ($operation.CertTemplateName) {
                        $scenarioOperation.SetAttribute("Template", $operation.CertTemplateName)
                    }

                    if ($operation.CertSubjectName) {
                        $scenarioOperation.SetAttribute("Subject", $operation.CertSubjectName)
                    }

                    $scenarioOperation.SetAttribute("OperationCode", $operation.OperationCode)
                    $scenarioOperation.SetAttribute("KeyCode", $operation.KeyCode)                    
                    
                    if ($operation.Parameters.P7EKU) {
                        $paramElement =  $scenarioXml.CreateElement("AdditionalParameter")
                        $paramElement.SetAttribute("Key", "P7EKU")
                        $paramElement.SetAttribute("Value", $operation.Parameters.P7EKU)
                        $scenarioOperation.AppendChild($paramElement)
                    }

                    $scenarioPolicy.AppendChild($scenarioOperation)
                }
            }
            #$scenarioPolicy.AppendChild($scenarioOperationsElt)
        }
        $esrpPoliciesElement.AppendChild($esrpPolicyElement)
    }
    $scenario.AppendChild($esrpPoliciesElement)
}

$scenarioXml.Save($ScenarioOutputPath)
Write-Host "Updated XMLs written to $PolicyOutputPath, and $ScenarioOutputPath"