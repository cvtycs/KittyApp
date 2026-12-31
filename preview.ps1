[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$out = Join-Path $PSScriptRoot 'artifacts\preview'
$obj = Join-Path $out 'obj'

# The explicit entry point is compiled only with KITTY_PREVIEW. If the symbol
# is missing the build fails instead of producing an installer.
dotnet build (Join-Path $PSScriptRoot 'src\KittyApp.csproj') -c Release -o $out `
    -p:NuGetAudit=false -p:AssemblyName=KittyAppPreview -p:StartupObject=BowCursor.Preview `
    -p:DefineConstants=KITTY_PREVIEW "-p:IntermediateOutputPath=$obj/" "-p:MSBuildProjectExtensionsPath=$obj/"
if ($LASTEXITCODE -ne 0) { throw 'Preview build failed.' }
Get-Item -LiteralPath (Join-Path $out 'KittyAppPreview.exe')
