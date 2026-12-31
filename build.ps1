[CmdletBinding()]
param([ValidatePattern('^\d+\.\d+\.\d+$')][string] $Version = '1.0.0')

$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    dotnet build .\tests\Tests.csproj -c Release -p:NuGetAudit=false "-p:Version=$Version"
    if ($LASTEXITCODE -ne 0) { throw "Test project did not build." }

    # Also renders the app icon and gallery using the same vector sources as the executable.
    & .\tests\bin\Release\net48\Tests.exe --export
    if ($LASTEXITCODE -ne 0) { throw "Checks failed. The published executable has not been replaced." }

    dotnet build .\src\BowCursor.csproj -c Release --no-restore "-p:Version=$Version"
    if ($LASTEXITCODE -ne 0) { throw "BowCursor did not build." }

    Copy-Item -LiteralPath .\src\bin\Release\net48\BowCursor.exe -Destination .\BowCursor.exe
    Copy-Item -LiteralPath .\artifacts\BowCursor.png -Destination .\Preview.png
    Copy-Item -LiteralPath .\artifacts\Gallery.png -Destination .\Gallery.png
    Get-Item -LiteralPath .\BowCursor.exe,.\Hello-Kitty.zip,.\Preview.png | Select-Object Name,Length
}
finally {
    Pop-Location
}
