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

if (-not (Get-Command node -ErrorAction SilentlyContinue)) {
    throw "Node.js 24.15 or newer is required to run the Angular frontend."
}

if (-not (Get-Command npm -ErrorAction SilentlyContinue)) {
    throw "npm is required to install and run the Angular frontend."
}

$nodeVersionOutput = & node --version
if ($LASTEXITCODE -ne 0) {
    throw "Could not determine the installed Node.js version."
}

try {
    $nodeVersion = [version](($nodeVersionOutput -replace '^v', '').Split('-')[0])
}
catch {
    throw "Could not parse the installed Node.js version '$nodeVersionOutput'."
}

if ($nodeVersion -lt [version]'24.15.0') {
    throw "Node.js 24.15 or newer is required for Angular 22. Found $nodeVersionOutput."
}

$appHost = Join-Path $PSScriptRoot 'src\ClaimsPlatform.AppHost\ClaimsPlatform.AppHost.csproj'
dotnet run --project $appHost
exit $LASTEXITCODE
