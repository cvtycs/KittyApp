[CmdletBinding()]
param([ValidatePattern('^\d+\.\d+(?:\.\d+)?$')][string] $Version)

$ErrorActionPreference = 'Stop'
$project = Get-Item -LiteralPath $PSScriptRoot
if ($project.LinkType -eq 'Junction') { $project = Get-Item -LiteralPath $project.Target }
Push-Location -LiteralPath $project.FullName
try {
    if (!$Version) { $Version = ([xml](Get-Content -LiteralPath .\src\KittyApp.csproj -Raw)).Project.PropertyGroup.Version }
    dotnet build .\tests\Tests.csproj -c Release -p:NuGetAudit=false "-p:Version=$Version"
    if ($LASTEXITCODE -ne 0) { throw "Test project did not build." }

    # Check the embedded app icon and render the theme gallery.
    & .\tests\bin\Release\net48\Tests.exe --export
    if ($LASTEXITCODE -ne 0) { throw "Checks failed. The published executable has not been replaced." }

    dotnet build .\src\KittyApp.csproj -c Release --no-restore "-p:Version=$Version"
    if ($LASTEXITCODE -ne 0) { throw "KittyApp did not build." }

    Copy-Item -LiteralPath .\src\bin\Release\net48\KittyApp.exe -Destination .\KittyApp.exe
    New-Item -ItemType Directory -Force .\docs\screenshots | Out-Null
    New-Item -ItemType Directory -Force .\docs\screenshots\en | Out-Null
    foreach ($screen in @('catalog', 'settings', 'taskbar', 'cleanup', 'appearance', 'background', 'effects', 'colors', 'icons', 'customize', 'surfaces', 'companion')) {
        Copy-Item -LiteralPath ".\artifacts\English-$screen.png" -Destination ".\docs\screenshots\en\$screen.png"
    }
    Copy-Item -LiteralPath .\artifacts\KittyApp.png -Destination .\docs\screenshots\catalog.png
    Copy-Item -LiteralPath .\artifacts\Appearance.png -Destination .\docs\screenshots\appearance.png
    Copy-Item -LiteralPath .\artifacts\Background.png -Destination .\docs\screenshots\background.png
    Copy-Item -LiteralPath .\artifacts\Effects.png -Destination .\docs\screenshots\effects.png
    Copy-Item -LiteralPath .\artifacts\Lilac.png -Destination .\docs\screenshots\colors.png
    Copy-Item -LiteralPath .\artifacts\Settings.png -Destination .\docs\screenshots\settings.png
    Copy-Item -LiteralPath .\artifacts\Taskbar.png -Destination .\docs\screenshots\taskbar.png
    Copy-Item -LiteralPath .\artifacts\Cleanup.png -Destination .\docs\screenshots\cleanup.png
    Copy-Item -LiteralPath .\artifacts\Surfaces.png -Destination .\docs\screenshots\surfaces.png
    Copy-Item -LiteralPath .\artifacts\IconArt.png -Destination .\docs\previews\icons.png
    Copy-Item -LiteralPath .\artifacts\CatalogPreview.png -Destination .\docs\previews\collections-ru.png
    Copy-Item -LiteralPath .\artifacts\CatalogPreview-en.png -Destination .\docs\previews\collections.png
    foreach ($key in Get-Content -LiteralPath .\artifacts\collections.txt) {
        $name = $key.Split('-')[0]
        Copy-Item -LiteralPath ".\artifacts\$key.png" -Destination ".\docs\previews\$name.png"
    }
    Copy-Item -LiteralPath .\artifacts\TaskbarTrim.png -Destination .\docs\previews\taskbar.png
    Copy-Item -LiteralPath .\artifacts\Applied.png -Destination .\docs\screenshots\applied.png
    Copy-Item -LiteralPath .\artifacts\Themes.png -Destination .\docs\screenshots\themes.png
    Copy-Item -LiteralPath .\artifacts\IconGallery.png -Destination .\docs\screenshots\icons.png
    Copy-Item -LiteralPath .\artifacts\Customize.png -Destination .\docs\screenshots\customize.png
    Copy-Item -LiteralPath .\artifacts\Companion.png -Destination .\docs\screenshots\companion.png
    Get-Item .\KittyApp.exe,.\KittyApp-*.zip,.\Hello-Kitty*.zip,.\docs\screenshots\*.png | Select-Object Name,Length
}
finally {
    Pop-Location
}
