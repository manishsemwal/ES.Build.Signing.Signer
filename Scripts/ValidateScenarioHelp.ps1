#!/usr/bin/env pwsh
<#
.SYNOPSIS
    Validates that all scenarios in Scenarios.xml have proper Help tags with Overview and Details sections.

.DESCRIPTION
    This script examines the ES.Build.Signing.Data/Scenarios/Scenarios.xml file to ensure every scenario 
    has a properly structured Help tag containing both Overview and Details sections.

.PARAMETER ScenariosXmlPath
    Path to the Scenarios.xml file. Defaults to the standard location relative to the script.

.EXAMPLE
    .\ValidateScenarioHelp.ps1
    Validates the scenarios file with default path.

.EXAMPLE
    .\ValidateScenarioHelp.ps1 -ScenariosXmlPath "path\to\Scenarios.xml"
    Validates the scenarios file at the specified path.
#>

param(
    [Parameter(Mandatory=$false)]
    [string]$ScenariosXmlPath = "$PSScriptRoot\..\ES.Build.Signing.Data\Scenarios\Scenarios.xml"
)

function Write-ValidationError {
    param([string]$Message)
    Write-Host "ERROR: $Message" -ForegroundColor Red
}

function Write-ValidationWarning {
    param([string]$Message)
    Write-Host "WARNING: $Message" -ForegroundColor Yellow
}

function Write-ValidationInfo {
    param([string]$Message)
    Write-Host "INFO: $Message" -ForegroundColor Green
}

function Test-ScenarioHelp {
    param(
        [System.Xml.XmlElement]$Scenario,
        [System.Xml.XmlNamespaceManager]$ns
    )
    
    $scenarioName = $Scenario.SelectSingleNode("ns:Name", $ns).InnerText
    # Placeholders we warn about when present (case-insensitive): TODO, UNKNOWN, N/A
    $placeholderPattern = '(?i)(\bTODO\b|\bUNKNOWN\b|\bN/A\b)'
    $validationErrors = @()
    $validationWarnings = @()
    
    # Check if Help tag exists
    $helpTag = $Scenario.SelectSingleNode("ns:Help", $ns)
    if (-not $helpTag) {
        $validationErrors += "Scenario '$scenarioName' is missing the Help tag"
        return @{
            HasErrors = $true
            Errors = $validationErrors
            Warnings = $validationWarnings
        }
    }
    
    # Check for deprecated Help structure (old format)
    $descriptionTag = $helpTag.SelectSingleNode("ns:Description", $ns)
    if ($descriptionTag -and $descriptionTag.GetAttribute("Deprecated") -eq "") {
        $validationWarnings += "Scenario '$scenarioName' uses deprecated Help structure with Description attribute"
        return @{
            HasErrors = $false
            Errors = $validationErrors
            Warnings = $validationWarnings
        }
    }
    
    # Check if Overview section exists
    $overviewTag = $helpTag.SelectSingleNode("ns:Overview", $ns)
    if (-not $overviewTag) {
        $validationErrors += "Scenario '$scenarioName' is missing the Overview section in Help tag"
    } else {
        # Overview Description
        $overviewDescriptionTag = $overviewTag.SelectSingleNode("ns:Description", $ns)
        if (-not $overviewDescriptionTag) {
            $validationErrors += "Scenario '$scenarioName' Overview Description is missing"
        } elseif ([string]::IsNullOrWhiteSpace($overviewDescriptionTag.InnerText)) {
            $validationErrors += "Scenario '$scenarioName' Overview Description is empty"
        } elseif ($overviewDescriptionTag.InnerText -match $placeholderPattern) {
            $validationWarnings += "Scenario '$scenarioName' Overview Description contains placeholder '$($matches[0])'"
        }

        # Overview Status
        $overviewStatusTag = $overviewTag.SelectSingleNode("ns:Status", $ns)
        if (-not $overviewStatusTag) {
            $validationErrors += "Scenario '$scenarioName' Overview Status is missing"
        } elseif ([string]::IsNullOrWhiteSpace($overviewStatusTag.InnerText)) {
            $validationErrors += "Scenario '$scenarioName' Overview Status is empty"
        } elseif ($overviewStatusTag.InnerText -match $placeholderPattern) {
            $validationWarnings += "Scenario '$scenarioName' Overview Status contains placeholder '$($matches[0])'"
        }
    }
    
    # Check if Details section exists
    $detailsTag = $helpTag.SelectSingleNode("ns:Details", $ns)
    if (-not $detailsTag) {
        $validationErrors += "Scenario '$scenarioName' is missing the Details section in Help tag"
    } else {
        # Check required Details fields
        $requiredFields = @('FirstRelease', 'LastRelease', 'SamplePath', 'CommonExtensions')
        foreach ($field in $requiredFields) {
            $fieldElement = $detailsTag.SelectSingleNode("ns:$field", $ns)
            if (-not $fieldElement) {
                $validationErrors += "Scenario '$scenarioName' Details $field is missing"
            } elseif ([string]::IsNullOrWhiteSpace($fieldElement.InnerText)) {
                $validationErrors += "Scenario '$scenarioName' Details $field is empty"
            } elseif ($fieldElement.InnerText -match $placeholderPattern) {
                $validationWarnings += "Scenario '$scenarioName' Details $field contains placeholder '$($matches[0])'"
            }
        }
    }
    
    return @{
        HasErrors = $validationErrors.Count -gt 0
        Errors = $validationErrors
        Warnings = $validationWarnings
    }
}

# Main validation logic
try {
    Write-ValidationInfo "Starting validation of scenario Help tags..."
    Write-ValidationInfo "Scenarios file path: $ScenariosXmlPath"
    
    # Check if file exists
    if (-not (Test-Path $ScenariosXmlPath)) {
        Write-ValidationError "Scenarios.xml file not found at path: $ScenariosXmlPath"
        exit 1
    }
    
    # Load XML document
    [xml]$xmlDoc = Get-Content $ScenariosXmlPath
    
    # Set up namespace manager for XML parsing
    $ns = New-Object System.Xml.XmlNamespaceManager($xmlDoc.NameTable)
    $ns.AddNamespace("ns", $xmlDoc.DocumentElement.NamespaceURI)
    
    # Get all scenarios using the namespace
    $scenarios = $xmlDoc.SelectNodes("//ns:Scenario", $ns)
    if (-not $scenarios) {
        Write-ValidationError "No scenarios found in the XML file"
        exit 1
    }
    
    Write-ValidationInfo "Found $($scenarios.Count) scenarios to validate"
    
    $totalErrors = 0
    $totalWarnings = 0
    $scenariosWithErrors = @()
    $scenariosWithWarnings = @()
    
    # Validate each scenario
    foreach ($scenario in $scenarios) {
        $result = Test-ScenarioHelp -Scenario $scenario -ns $ns
        
        if ($result.HasErrors) {
            $scenariosWithErrors += $scenario.SelectSingleNode("ns:Name", $ns).InnerText
            foreach ($err in $result.Errors) {
                Write-ValidationError $err
                $totalErrors++
            }
        }
        
        if ($result.Warnings.Count -gt 0) {
            $scenariosWithWarnings += $scenario.SelectSingleNode("ns:Name", $ns).InnerText
            foreach ($warning in $result.Warnings) {
                Write-ValidationWarning $warning
                $totalWarnings++
            }
        }
    }

    # Summary
    Write-Host "`n=== VALIDATION SUMMARY ===" -ForegroundColor Cyan
    Write-Host "Total scenarios: $($scenarios.Count)" -ForegroundColor White
    Write-Host "Scenarios with errors: $($scenariosWithErrors.Count)" -ForegroundColor $(if ($scenariosWithErrors.Count -gt 0) { "Red" } else { "Green" })
    Write-Host "Scenarios with warnings: $($scenariosWithWarnings.Count)" -ForegroundColor $(if ($scenariosWithWarnings.Count -gt 0) { "Yellow" } else { "Green" })
    Write-Host "Total errors: $totalErrors" -ForegroundColor $(if ($totalErrors -gt 0) { "Red" } else { "Green" })
    Write-Host "Total warnings: $totalWarnings" -ForegroundColor $(if ($totalWarnings -gt 0) { "Yellow" } else { "Green" })
    
    if ($scenariosWithErrors.Count -gt 0) {
        Write-Host "`nScenarios with errors:" -ForegroundColor Red
        foreach ($scenarioName in $scenariosWithErrors) {
            Write-Host "  - $scenarioName" -ForegroundColor Red
        }
    }
    
    if ($scenariosWithWarnings.Count -gt 0) {
        Write-Host "`nScenarios with warnings:" -ForegroundColor Yellow
        foreach ($scenarioName in $scenariosWithWarnings) {
            Write-Host "  - $scenarioName" -ForegroundColor Yellow
        }
    }
    
    # Exit with error code if there are validation errors
    if ($totalErrors -gt 0) {
        Write-ValidationError "Validation failed with $totalErrors errors. Please fix the Help tag structure for the scenarios listed above."
        exit 1
    } else {
        Write-ValidationInfo "Validation completed successfully!"
        if ($totalWarnings -gt 0) {
            Write-ValidationWarning "Validation completed with $totalWarnings warnings. Consider addressing the warnings for better documentation quality."
        }
        exit 0
    }
    
} catch {
    Write-ValidationError "An error occurred during validation: $($_.Exception.Message)"
    Write-ValidationError "Stack trace: $($_.ScriptStackTrace)"
    exit 1
}