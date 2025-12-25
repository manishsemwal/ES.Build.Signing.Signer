param(
    [string]$CollectionUri = "https://microsoft.visualstudio.com/DefaultCollection",
    [string]$Project = "OSGTools",
    [string]$RepoName = "ES.Build.Rings.Configuration",
    [string]$PrTitle = "Advancing signingTools: ES.Build.TheWays [0]",
    [int]$KeepCount = 3
)

$ErrorActionPreference = "Stop"

if (-not $env:SYSTEM_ACCESSTOKEN) {
    Write-Warning "SYSTEM_ACCESSTOKEN is not set. Skipping PR cleanup."
    exit 0
}

$headers = @{
    Authorization = "Bearer $env:SYSTEM_ACCESSTOKEN"
}

Write-Host "Getting repository ID for $RepoName in $Project..."
$repoUrl = "$CollectionUri/$Project/_apis/git/repositories/$RepoName`?api-version=6.0"
try {
    $repoResponse = Invoke-RestMethod -Uri $repoUrl -Headers $headers -Method Get
    $repoId = $repoResponse.id
    Write-Host "Repo ID: $repoId"
} catch {
    Write-Warning "Failed to get repo ID. Check permissions or repo name. Error: $_"
    exit 0 # Don't fail the build for cleanup
}

Write-Host "Getting active PRs with title starts as '$PrTitle'..."
$prsUrl = "$CollectionUri/$Project/_apis/git/repositories/$repoId/pullrequests?searchCriteria.status=active&api-version=6.0"

try {
    $prsResponse = Invoke-RestMethod -Uri $prsUrl -Headers $headers -Method Get
    $prs = $prsResponse.value | Where-Object { $_.title.StartsWith($PrTitle) }
    Write-Host "Found $($prs.Count) active PRs matching title."
} catch {
    Write-Warning "Failed to get PRs: $_"
    exit 0
}

# Sort by creation date descending (newest first)
$sortedPrs = $prs | Sort-Object creationDate -Descending

if ($sortedPrs -and $sortedPrs.Count -gt $KeepCount) {
    $prsToAbandon = $sortedPrs | Select-Object -Skip $KeepCount
    foreach ($pr in $prsToAbandon) {
        Write-Host "Abandoning PR $($pr.pullRequestId): '$($pr.title)' created at $($pr.creationDate) by $($pr.createdBy.displayName)"
        
        $abandonUrl = "$CollectionUri/$Project/_apis/git/repositories/$repoId/pullrequests/$($pr.pullRequestId)?api-version=6.0"
        $body = @{
            status = "abandoned"
        } | ConvertTo-Json

        try {
            Invoke-RestMethod -Uri $abandonUrl -Headers $headers -Method Patch -Body $body -ContentType "application/json"
            Write-Host "Successfully abandoned PR $($pr.pullRequestId)"
        } catch {
            Write-Warning "Failed to abandon PR $($pr.pullRequestId): $_"
        }
    }
} else {
    Write-Host "Active PR count ($($sortedPrs.Count)) is within limit ($KeepCount). No action needed."
}
