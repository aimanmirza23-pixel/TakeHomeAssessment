$ErrorActionPreference = 'Stop'

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw ".NET SDK is required. Install the .NET 10 SDK and try again."
}

$sdkVersion = ((& dotnet --version) -split '-')[0]
if ($LASTEXITCODE -ne 0 -or [version]$sdkVersion -lt [version]'10.0') {
    throw ".NET 10 SDK or newer is required for the Aspire AppHost."
}

if (-not (Get-Command docker -ErrorAction SilentlyContinue)) {
    throw "Docker Desktop is required to run PostgreSQL and Kafka."
}

$dockerVersion = $null
try {
    $dockerVersion = & docker info --format '{{.ServerVersion}}' 2>$null
}
catch {
    throw "Docker Engine is not running. Start Docker Desktop, wait until it is ready, then rerun .\run-dev.ps1."
}

if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($dockerVersion)) {
    throw "Docker Engine is not running. Start Docker Desktop, wait until it is ready, then rerun .\run-dev.ps1."
}

$appHost = Join-Path $PSScriptRoot 'src\ClaimsPlatform.AppHost\ClaimsPlatform.AppHost.csproj'
dotnet run --project $appHost
exit $LASTEXITCODE
