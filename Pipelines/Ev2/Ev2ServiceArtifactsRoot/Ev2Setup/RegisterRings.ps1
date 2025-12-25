param(
    [Parameter(Mandatory=$false)]
    [ValidateSet("test", "prod")]
    [string]$RequestedRolloutInfra = "test",
    
    [Parameter(Mandatory=$false)]
    [bool]$RegisterServiceGroup = $false,
    
    [Parameter(Mandatory=$false)]
    [bool]$CreateStageMap = $false
)

$ServiceIdentifier = "34d1112d-5d33-4534-89fc-88a1bab58688" # [Replace: Service Tree ID]
$ServiceGroup = "Microsoft.ES.Build.Signing" # [Replace: Service Group Name]

# Test environment rings
$TestRings = @(
    @{
        SubscriptionKey = "Core-ES-Signing-Dev"
        SubscriptionId = "3f01c831-e426-4e17-99dd-de39d98c4ead"
        RolloutInfra = "test"
        RingName = "IngestMSFT"
        Location = 'westus', 'westus2', 'westus3', 'westeurope'
        ConfigPath = "$PSScriptRoot\..\RingConfigs\MSFT\nsp-ingest-msft.jsonc"
    },
    @{
        SubscriptionKey = "Core-ES-Signing-Dev"
        SubscriptionId = "3f01c831-e426-4e17-99dd-de39d98c4ead"
        RolloutInfra = "test"
        RingName = "DevCanary"
        Location = 'koreacentral', 'australiacentral', 'brazilsouth', 'southafricanorth'
        ConfigPath = "$PSScriptRoot\..\RingConfigs\MSFT\Dev\nsp-dev-canary.jsonc"
    },
    @{
        SubscriptionKey = "Core-ES-Signing-Dev"
        SubscriptionId = "3f01c831-e426-4e17-99dd-de39d98c4ead"
        RolloutInfra = "test"
        RingName = "DevPilot"
        Location = 'centralindia', 'germanywestcentral'
        ConfigPath = "$PSScriptRoot\..\RingConfigs\MSFT\Dev\nsp-dev-pilot.jsonc"
    },
    @{
        SubscriptionKey = "Core-ES-Signing-Dev"
        SubscriptionId = "3f01c831-e426-4e17-99dd-de39d98c4ead"
        RolloutInfra = "test"
        RingName = "DevHeavy"
        Location = 'westus3', 'centralus', 'eastus', 'westus'
        ConfigPath = "$PSScriptRoot\..\RingConfigs\MSFT\Dev\nsp-dev-heavy.jsonc"
    },
    @{
        SubscriptionKey = "Core-ES-Signing-Dev"
        SubscriptionId = "3f01c831-e426-4e17-99dd-de39d98c4ead"
        RolloutInfra = "test"
        RingName = "FastMSFT"
        Location = 'westeurope'
        ConfigPath = "$PSScriptRoot\..\RingConfigs\MSFT\Fast\nsp-fast-msft.jsonc"
    }
)

# Production environment rings
$ProdRings = @(
    @{
        SubscriptionKey = "Core-ES-Signing-PME"
        SubscriptionId = "bf17ef47-0dc1-4f92-8bc7-9cc48d598a4c"
        RolloutInfra = "PROD"
        RingName = "IngestPME"
        Location = 'centralus', 'westus', 'westus2', 'westus3'
        ConfigPath = "$PSScriptRoot\..\RingConfigs\PME\nsp-ingest-pme.jsonc"
    },
    @{
        SubscriptionKey = "Core-ES-Signing-PME"
        SubscriptionId = "bf17ef47-0dc1-4f92-8bc7-9cc48d598a4c"
        RolloutInfra = "PROD"
        RingName = "PrimeRing1PME"
        Location = 'westus', 'eastus'
        ConfigPath = "$PSScriptRoot\..\RingConfigs\PME\Prime\nsp-prime-ring1-pme.jsonc"
    },
    @{
        SubscriptionKey = "Core-ES-Signing-PME"
        SubscriptionId = "bf17ef47-0dc1-4f92-8bc7-9cc48d598a4c"
        RolloutInfra = "PROD"
        RingName = "PrimeRing2PME"
        Location = 'centralus', 'westus'
        ConfigPath = "$PSScriptRoot\..\RingConfigs\PME\Prime\nsp-prime-ring2-pme.jsonc"
    },
    @{
        SubscriptionKey = "Core-ES-Signing-PME"
        SubscriptionId = "bf17ef47-0dc1-4f92-8bc7-9cc48d598a4c"
        RolloutInfra = "PROD"
        RingName = "FastRing1PME"
        Location = 'eastus', 'westus2'
        ConfigPath = "$PSScriptRoot\..\RingConfigs\PME\Fast\nsp-fast-ring1-pme.jsonc"
    },
    @{
        SubscriptionKey = "Core-ES-Signing-PME"
        SubscriptionId = "bf17ef47-0dc1-4f92-8bc7-9cc48d598a4c"
        RolloutInfra = "PROD"
        RingName = "FastRing2PME"
        Location = 'centralus'
        ConfigPath = "$PSScriptRoot\..\RingConfigs\PME\Fast\nsp-fast-ring2-pme.jsonc"
    },
    @{
        SubscriptionKey = "Core-ES-Signing-PME"
        SubscriptionId = "bf17ef47-0dc1-4f92-8bc7-9cc48d598a4c"
        RolloutInfra = "PROD"
        RingName = "IMRing1PME"
        Location = 'eastus2', 'eastus', 'centralus'
        ConfigPath = "$PSScriptRoot\..\RingConfigs\PME\IM\nsp-im-ring1-pme.jsonc"
    },
    @{
        SubscriptionKey = "Core-ES-Signing-PME"
        SubscriptionId = "bf17ef47-0dc1-4f92-8bc7-9cc48d598a4c"
        RolloutInfra = "PROD"
        RingName = "IMRing2PME"
        Location = 'westus2'
        ConfigPath = "$PSScriptRoot\..\RingConfigs\PME\IM\nsp-im-ring2-pme.jsonc"
    },
    @{
        SubscriptionKey = "Core-ES-Signing-PME"
        SubscriptionId = "bf17ef47-0dc1-4f92-8bc7-9cc48d598a4c"
        RolloutInfra = "PROD"
        RingName = "RSRing1PME"
        Location = 'westus', 'eastus'
        ConfigPath = "$PSScriptRoot\..\RingConfigs\PME\RS\nsp-rs-ring1-pme.jsonc"
    },
    @{
        SubscriptionKey = "Core-ES-Signing-PME"
        SubscriptionId = "bf17ef47-0dc1-4f92-8bc7-9cc48d598a4c"
        RolloutInfra = "PROD"
        RingName = "RSRing2PME"
        Location = 'westus', 'centralus'
        ConfigPath = "$PSScriptRoot\..\RingConfigs\PME\RS\nsp-rs-ring2-pme.jsonc"
    },
    @{
        SubscriptionKey = "Core-ES-Build-Signing-Partners-PME"
        SubscriptionId = "72d58ce5-8aac-4a0f-95e4-773aaabddeae"
        RolloutInfra = "PROD"
        RingName = "SCaaSRing1PME"
        Location = 'centralus', 'westus2', 'westus3'
        ConfigPath = "$PSScriptRoot\..\RingConfigs\PME\SCaaS\nsp-scaas-ring1-pme.jsonc"
    },
    @{
        SubscriptionKey = "Core-ES-Build-Signing-Partners-PME"
        SubscriptionId = "72d58ce5-8aac-4a0f-95e4-773aaabddeae"
        RolloutInfra = "PROD"
        RingName = "SCaaSRing2PME"
        Location = 'westus', 'eastus'
        ConfigPath = "$PSScriptRoot\..\RingConfigs\PME\SCaaS\nsp-scaas-ring2-pme.jsonc"
    }
)

# Determine which rings to process based on parameter
$Tenant = ""
$StageMapPath = ""
$RingsToProcess = @()
if ($RequestedRolloutInfra -eq "test") {
    $RingsToProcess = $TestRings
    $Tenant = "72f988bf-86f1-41af-91ab-2d7cd011db47"
    $StageMapPath = "$PSScriptRoot\StageMap.NonProd.json"
    Write-Host "Processing Test rings only" -ForegroundColor Green
} elseif ($RequestedRolloutInfra -eq "prod") {
    $RingsToProcess = $ProdRings
    $Tenant = "975f013f-7f24-47e8-a7d3-abc4752bf346"
    $StageMapPath = "$PSScriptRoot\StageMap.Prod.json"
    Write-Host "Processing Production rings only" -ForegroundColor Green
}

if ($RegisterServiceGroup) {
    New-AzureServiceRolloutServiceGroupRegistration `
      -ServiceIdentifier $ServiceIdentifier `
      -ServiceGroupSpecificationPath "$PSScriptRoot\..\ServiceGroupSpecification.json" `
      -RolloutInfra $RequestedRolloutInfra `
      -GuestAccountTenantId $Tenant
}

if ($CreateStageMap) {
    New-AzureServiceStageMap `
      -ServiceIdentifier $ServiceIdentifier `
      -ServiceGroup $ServiceGroup `
      -StageMapFilePath $StageMapPath `
      -RolloutInfra $RequestedRolloutInfra `
      -GuestAccountTenantId $Tenant
}

foreach ($ring in $RingsToProcess) {
    $SubscriptionKey = $ring.SubscriptionKey
    $SubscriptionId = $ring.SubscriptionId
    $RolloutInfra = $ring.RolloutInfra
    $RingName = $ring.RingName
    $Locations = $ring.Location
    $RingConfig = $ring.ConfigPath

    New-AzureServiceRing `
      -ServiceIdentifier $ServiceIdentifier `
      -Ring $RingName `
      -ServiceGroup $ServiceGroup `
      -RolloutInfra $RolloutInfra `
      -GuestAccountTenantId $Tenant


    Register-AzureServiceSubscription `
      -ServiceIdentifier $ServiceIdentifier `
      -ServiceGroup $ServiceGroup `
      -SubscriptionKey  $SubscriptionKey `
      -SubscriptionId $SubscriptionId `
      -RolloutInfra $RolloutInfra `
      -Ring $RingName `
      -GuestAccountTenantId $Tenant

    Register-AzureServicePresence `
      -ServiceIdentifier $ServiceIdentifier `
      -ServiceGroup $ServiceGroup `
      -Locations $Locations `
      -RolloutInfra $RolloutInfra `
      -Ring $RingName `
      -GuestAccountTenantId $Tenant

    Set-AzureServiceRolloutConfiguration `
      -ServiceIdentifier $ServiceIdentifier `
      -ServiceGroup $ServiceGroup `
      -ConfigurationSpecificationFilePath $RingConfig `
      -RolloutInfra $RolloutInfra `
      -Ring $RingName `
      -GuestAccountTenantId $Tenant
}