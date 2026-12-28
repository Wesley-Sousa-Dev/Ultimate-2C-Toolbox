# Runs the tests and builds both programs into artifacts/ (git-ignored):
#   artifacts/app/Ultimate2CBattery.exe           light app, needs the .NET 10 Desktop Runtime
#   artifacts/setup/Ultimate2CBattery-Setup.exe   installer: wizard, app, .NET and patch tool in one file
# Needs only the .NET 10 SDK. Works in Windows PowerShell 5.1 and in PowerShell 7.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$project = Join-Path $root 'src/Ultimate2CBattery/Ultimate2CBattery.csproj'
$tests = Join-Path $root 'tests/Ultimate2CBattery.Tests/Ultimate2CBattery.Tests.csproj'
$artifacts = Join-Path $root 'artifacts'
$app = Join-Path $artifacts 'app'
$setup = Join-Path $artifacts 'setup'

function Invoke-Dotnet {
    & dotnet @args
    if ($LASTEXITCODE -ne 0) { throw "dotnet $($args[0]) failed (exit code $LASTEXITCODE)" }
}

foreach ($folder in $app, $setup) { if (Test-Path $folder) { Remove-Item $folder -Recurse -Force } }

Write-Host '== Tests'
Invoke-Dotnet run --project $tests -c Release

Write-Host '== App'
Invoke-Dotnet publish $project -c Release -o $app --nologo -v quiet
Copy-Item (Join-Path $PSScriptRoot 'uninstall.cmd') $app

Write-Host '== Installer'
Invoke-Dotnet publish $project -c Release -p:Setup=true -o $setup --nologo -v quiet
$installer = Join-Path $setup 'Ultimate2CBattery-Setup.exe'
Move-Item (Join-Path $setup 'Ultimate2CBattery.exe') $installer

Write-Host '== SHA-256'
foreach ($file in (Join-Path $app 'Ultimate2CBattery.exe'), $installer) {
    '{0}  {1}  ({2:N1} MB)' -f (Get-FileHash $file -Algorithm SHA256).Hash.ToLower(), (Split-Path $file -Leaf), ((Get-Item $file).Length / 1MB)
}
