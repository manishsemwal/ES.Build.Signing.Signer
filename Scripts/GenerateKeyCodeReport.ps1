[CmdletBinding()]
param(
    [Parameter(Mandatory=$True)]
    [string]$SourceDirectory,
    [Parameter(Mandatory=$True)]
    [string]$SigningLevel,
    [Parameter(Mandatory=$False)]
    [Switch]$IsSigningRepo = $False,
    [Parameter(Mandatory=$False)]
    [string]$OutFile = ""
)

# Validate Input
if($SigningLevel -ne "Flight" -and $SigningLevel -ne "Preproduction" -and $SigningLevel -ne "Production")
{
    throw "SigningLevel must be 'Flight', 'Preproduction', 'Production'"
}

# Create Paths
$pathToPolicyDir = $null
$pathToScenarioFile = $null
$pathToCOPSDir = $null
$flightPolicyFileName = "esrpclient_digest_policy.xml"
$prodPolicyFileName = "windows_signing_policy.xml"

if($IsSigningRepo)
{
    $pathToPolicyDir = [System.IO.Path]::Combine($SourceDirectory, "ES.Build.Signing.Data", "Policy")
    $pathToScenarioFile = [System.IO.Path]::Combine($SourceDirectory, "ES.Build.Signing.Data", "Scenarios", "Scenarios.xml")
    $pathToCOPSDir = [System.IO.Path]::Combine($SourceDirectory, "ES.Build.Signing.Data", "ESRPConfig", "cops")
}
else
{
    $pathToPolicyDir = [System.IO.Path]::Combine($SourceDirectory, "tools", "builddata", "policy")
    $pathToScenarioFile = [System.IO.Path]::Combine($SourceDirectory, "tools", "builddata", "certificates", "Scenarios.xml")
    $pathToCOPSDir = [System.IO.Path]::Combine($SourceDirectory, "build", "Config", "signing", "esrp")
}

$pathToPolicyFile = $null
if($SigningLevel -eq "Flight")
{
    $pathToPolicyFile = [System.IO.Path]::Combine($pathToPolicyDir, $flightPolicyFileName)
}
else
{
    $pathToPolicyFile = [System.IO.Path]::Combine($pathToPolicyDir, $prodPolicyFileName)
}

# Load Scenarios
$scenarios = New-Object System.Collections.Generic.List[PSCustomObject]
$scenariosXml = New-Object System.Xml.XmlDocument
$scenariosXml.Load($pathToScenarioFile)
$scenariosPartsXml = $null
if ($IsSigningRepo -eq $False)
{
    $scenarioNsmg = New-Object System.Xml.XmlNamespaceManager($scenariosXml.NameTable)
    $scenarioNsmg.AddNamespace("r", "http://schemas.datacontract.org/2004/07/Microsoft.Build.Signing")
    $scenarioNsmg.AddNamespace("i", "http://www.w3.org/2001/XMLSchema-instance")
    $scenarioNsmg.AddNamespace("a", "http://schemas.microsoft.com/2003/10/Serialization/Arrays")

    $scenariosPartsXml = $scenariosXml.SelectNodes("/r:ArrayOfScenario/r:Scenario", $scenarioNsmg)
}
else
{
    $scenariosPartsXml = $scenariosXml.SelectNodes("/ArrayOfScenario/Scenario")
}

foreach($scenarioFragment in $scenariosPartsXml)
{
    $scenarioItem = $null
    if ($IsSigningRepo -eq $false)
    {
        $scenarioItem = @{
            Name = $scenarioFragment.SelectSingleNode("r:Name", $scenarioNsmg).InnerText
            Eku = $scenarioFragment.SelectSingleNode("r:EkuType", $scenarioNsmg).InnerText
            Hash = $scenarioFragment.SelectSingleNode("r:Hash", $scenarioNsmg).InnerText
            Algorithm = $scenarioFragment.SelectSingleNode("r:Algorithm", $scenarioNsmg).InnerText
        }
    }
    else
    {
        $scenarioItem = @{
            Name = $scenarioFragment.SelectSingleNode("Name").InnerText
            Eku = $scenarioFragment.SelectSingleNode("EkuType").InnerText
            Hash = $scenarioFragment.SelectSingleNode("Hash").InnerText
            Algorithm = $scenarioFragment.SelectSingleNode("Algorithm").InnerText
        }
    }

    Write-Verbose "Found Scenario: $($scenarioItem.Name) $($scenarioItem.Eku) $($scenarioItem.Hash) $($scenarioItem.Algorithm)"

    $scenarios.Add($scenarioItem)
}

# Load Policies
$policies = New-Object System.Collections.Generic.List[PSCustomObject]
$policiesXml = New-Object System.Xml.XmlDocument
$policiesXml.Load($pathToPolicyFile)
$policyPartsXml = $policiesXml.SelectNodes("/SigningPolicy/SigningScenario")

foreach($policyFragment in $policyPartsXml)
{
    $policyItem = @{
        Eku = $policyFragment.Attributes["Eku"].Value
        Hash = $policyFragment.Attributes["HashType"].Value
        Algorithm = $policyFragment.Attributes["Alg"].Value
        Root = $policyFragment.Attributes["Root"].Value
        Arch = $policyFragment.Attributes["Arch"].Value
        PrsID = $policyFragment.SelectSingleNode("PRSID/$SigningLevel").InnerText
    }
    
    Write-Verbose "Found Policy: $($policyItem.Eku) $($policyItem.Hash) $($policyItem.Algorithm) $($policyItem.Root) $($policyItem.Arch) $($policyItem.PrsID)"

    $policies.Add($policyItem)
}

# Load Cops Files
$COPS = New-Object System.Collections.Generic.List[PSCustomObject]
$COPSFilePaths = Get-ChildItem -Path $pathToCOPSDir -File -Filter "*.json" | Select-Object -Property FullName
foreach($COPSFilePath in $COPSFilePaths)
{
    # only process files in the dir that start with a number, as the os repo is polluted
    $COPSID = [System.IO.Path]::GetFileNameWithoutExtension($COPSFilePath.FullName)
    if([System.Char]::IsNumber($COPSID[0]))
    {
        try
        {
            $COPSjson = (Get-Content -Path $COPSFilePath.FullName -Encoding ascii).TrimStart("?") | ConvertFrom-Json

            $COPSItem = @{
                ID = $COPSID
                Operations = New-Object System.Collections.Generic.List[PSCustomObject]
            }

            # can be many
            foreach($operation in $COPSjson)
            {
                $operationItem = @{
                    KeyCode = $operation.KeyCode
                    OperationCode = $operation.OperationCode
                }

                Write-Verbose "Found Operation $($operationItem.KeyCode) $($operationItem.OperationCode)"

                $COPSItem.Operations.Add($operationItem)
            }

            Write-Verbose "Found COPS $($COPSItem.Id) with $($COPSItem.Operations.Count) KeyCodes"

            $COPS.Add($COPSItem)
        }
        catch
        {
            Write-Warning "Unable to parse $COPSID.json"
            Write-Warning $_
        }
    }
}


$report = New-Object System.Collections.Generic.List[PSCustomObject]
foreach($scenario in $scenarios)
{
    foreach($policy in $policies)
    {
        if(
            $scenario.Eku -eq $policy.Eku -and
            $scenario.Hash -eq $policy.Hash -and
            $scenario.Algorithm -eq $policy.Algorithm
        ) 
        {
            foreach($COP in $COPS)
            {
                if($COP.ID -eq $policy.PrsID)
                {
                    foreach($operation in $COP.Operations)
                    {
                        $reportItem = @{
                            ScenarioName = $scenario.Name
                            SigningLevel = $SigningLevel
                            Eku = $scenario.Eku
                            Hash = $scenario.Hash
                            Algorithm = $scenario.Algorithm
                            Root = $policy.Root
                            Arch = $policy.Arch
                            PrsID = $policy.PrsID
                            KeyCode = $operation.KeyCode
                            OperationCode = $operation.OperationCode
                        }

                        Write-Verbose "Report $($reportItem.ScenarioName) $($reportItem.Eku) $($reportItem.Hash) $($reportItem.Algorithm) $($reportItem.Root) $($reportItem.Arch) $($reportItem.PrsID) $($reportItem.KeyCode) $($reportItem.OperationCode)"
                        
                        $report.Add($reportItem)
                    }
                }
            }
        }
    }
}

if($OutFile -ne "")
{
    $report `
        | Select-Object -Property ScenarioName, SigningLevel, Eku, Hash, Algorithm, Root, Arch, PrsId, KeyCode, OperationCode `
        | Export-Csv -Path $OutFile
}