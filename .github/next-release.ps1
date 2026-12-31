[CmdletBinding()]
param([Parameter(Mandatory)][string] $LatestTag)

$ErrorActionPreference = 'Stop'
# The project selects the release line. Each subsequent push to that line
# increments the last published patch, including after a failed build.
$project = [xml](Get-Content -LiteralPath (Join-Path $PSScriptRoot '../src/KittyApp.csproj') -Raw)
$base = [version] $project.Project.PropertyGroup.Version
if ($LatestTag -cnotmatch '^v(0\.(?:0|[1-9]\d*)(?:\.(?:0|[1-9]\d*))?)$') {
    throw "Unexpected KittyApp release tag: $LatestTag"
}
$last = [version] $Matches[1]
$line = [version] $base.ToString(2)
$publishedLine = [version] $last.ToString(2)
if ($line -lt $publishedLine) { throw "Cannot publish $line over $LatestTag" }
$patch = [Math]::Max(0, $base.Build)
if ($line -eq $publishedLine) {
    $patch = [Math]::Max($patch, [Math]::Max(0, $last.Build) + 1)
}

# Older clients fetch /download/{tag}/KittyApp.exe and require three parts.
[pscustomobject]@{
    Version = if ($patch -eq 0) { "$line" } else { "$line.$patch" }
    Tag = "v$line.$patch"
}
