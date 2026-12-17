param([switch]$Check, [string]$Dotnet = 'dotnet')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$version = & $Dotnet --version
if ($LASTEXITCODE -ne 0 -or $version -ne '9.0.321') { throw "Analyzer builds require .NET SDK 9.0.321; selected '$version'." }
& $Dotnet build (Join-Path $root 'Generator~/RiseOn.Friend.Generator.csproj') --configuration Release --no-incremental --nologo /p:RestoreLockedMode=true
if ($LASTEXITCODE -ne 0) { throw 'Analyzer build failed.' }
$built = Join-Path $root 'Generator~/bin/Release/netstandard2.0/RiseOnFriendsGenerator.dll'
$output = Join-Path $root 'Analyzer/RiseOnFriendsGenerator.dll'
if ($Check) {
    if (!(Test-Path -LiteralPath $output) -or (Get-FileHash -LiteralPath $built).Hash -ne (Get-FileHash -LiteralPath $output).Hash) { throw 'Committed analyzer differs from source. Run tools/build-analyzer.ps1.' }
} else {
    Copy-Item -LiteralPath $built -Destination $output
}