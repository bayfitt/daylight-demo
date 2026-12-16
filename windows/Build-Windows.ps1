$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot 'Daylight.Windows.csproj'
$output = Join-Path $PSScriptRoot 'publish'
dotnet publish $project -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o $output
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
Write-Host "Built Windows app: $output\Daylight.exe"
