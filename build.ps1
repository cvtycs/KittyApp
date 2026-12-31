[CmdletBinding()]
param([ValidatePattern('^\d+\.\d+\.\d+$')][string] $Version = '0.5.1')

$ErrorActionPreference = 'Stop'
$project = Get-Item -LiteralPath $PSScriptRoot
if ($project.LinkType -eq 'Junction') { $project = Get-Item -LiteralPath $project.Target }
Push-Location -LiteralPath $project.FullName
try {
    dotnet build .\tests\Tests.csproj -c Release -p:NuGetAudit=false "-p:Version=$Version"
    if ($LASTEXITCODE -ne 0) { throw "Test project did not build." }

    # Also renders the app icon and gallery using the same vector sources as the executable.
    & .\tests\bin\Release\net48\Tests.exe --export
    if ($LASTEXITCODE -ne 0) { throw "Checks failed. The published executable has not been replaced." }

    dotnet build .\src\KittyApp.csproj -c Release --no-restore "-p:Version=$Version"
    if ($LASTEXITCODE -ne 0) { throw "KittyApp did not build." }

    Copy-Item -LiteralPath .\src\bin\Release\net48\KittyApp.exe -Destination .\KittyApp.exe
    New-Item -ItemType Directory -Force .\docs\screenshots | Out-Null
    Copy-Item -LiteralPath .\artifacts\KittyApp.png -Destination .\docs\screenshots\catalog.png
    Copy-Item -LiteralPath .\artifacts\Lilac.png -Destination .\docs\screenshots\colors.png
    Copy-Item -LiteralPath .\artifacts\Settings.png -Destination .\docs\screenshots\settings.png
    Copy-Item -LiteralPath .\artifacts\Cleanup.png -Destination .\docs\screenshots\cleanup.png
    Copy-Item -LiteralPath .\artifacts\Applied.png -Destination .\docs\screenshots\applied.png
    Copy-Item -LiteralPath .\artifacts\Themes.png -Destination .\docs\screenshots\themes.png
    Copy-Item -LiteralPath .\artifacts\IconGallery.png -Destination .\docs\screenshots\icons.png
    Copy-Item -LiteralPath .\artifacts\Customize.png -Destination .\docs\screenshots\customize.png
    Copy-Item -LiteralPath .\artifacts\Companion.png -Destination .\docs\screenshots\companion.png
    Get-Item .\KittyApp.exe,.\Hello-Kitty*.zip,.\docs\screenshots\*.png | Select-Object Name,Length
}
finally {
    Pop-Location
}
