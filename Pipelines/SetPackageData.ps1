$gitHash = $env:BUILD_SOURCEVERSION
$gitBranch = $env:BUILD_SOURCEBRANCH
$start = [DateTime]((Get-Item env:SYSTEM_PIPELINESTARTTIME).Value)
$branch = (Get-Item env:BUILD_SOURCEBRANCH).Value
$rev = [int](Get-Item env:RevNum).Value
$buildVersion = "5.$([int]($rev / 1000))"
$dateVer = "{0}{1:d2}" -f ($start.Year % 100), $start.Month
$timeVer = "{0:d2}{1:d3}"-f $start.Day, ($rev % 1000)
$binVersion = "{0}.{1}.{2}" -f $buildVersion, $dateVer, $timeVer
$buildReason = (Get-Item env:BUILD_REASON).Value
$vpkVersion = "{0}.{1}{2}-{3}" -f $buildVersion, $dateVer, $timeVer, $buildReason
$ngtVersion = "{0}.{1}{2}" -f $buildVersion, $dateVer, $timeVer
$vpackName = "ES.Build.TheWays"

# The Substring(11) is because the git branch always starts with refs/heads/
$gitBranch = $gitBranch.SubString(11) -replace '[_\\./-]'
if ($gitBranch -ne "main") 
{
    $vpackName = "{0}-{1}" -f $vpackName, $gitBranch
    $ngtVersion = "{0}-{1}" -f $ngtVersion, $gitBranch
    $sciVpkName = "{0}-{1}" -f $sciVpkName, $gitBranch
    $bscVpkName = "{0}-{1}" -f $bscVpkName, $gitBranch
}
echo "##vso[task.setvariable variable=VPACK_NAME]$vpackName"
echo "##vso[task.setvariable variable=GIT_COMMIT]$gitHash"
echo "##vso[task.setvariable variable=VersionBin]$binVersion"
echo "##vso[task.setvariable variable=VersionNgt]$ngtVersion"
echo "##vso[task.setvariable variable=VersionVpk]$vpkVersion"