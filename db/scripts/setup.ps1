param(
    [switch]$Scenario
)

$ErrorActionPreference = "Continue"
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

Write-Host "Starting MySQL container..."
docker compose up -d
if ($LASTEXITCODE -ne 0) {
    throw "docker compose up failed"
}

$container = "stunder-db-mysql"
$deadline = (Get-Date).AddMinutes(2)
$status = ""
do {
    $status = (docker inspect --format "{{.State.Health.Status}}" $container 2>$null)
    if ($status -eq "healthy") { break }
    Start-Sleep -Seconds 2
} while ((Get-Date) -lt $deadline)

if ($status -ne "healthy") {
    throw "MySQL is not healthy. Status: $status"
}

Write-Host "Applying EF migrations..."
dotnet ef database update --project src\STunder.Data --startup-project src\STunder.Data
if ($LASTEXITCODE -ne 0) {
    throw "dotnet ef database update failed"
}

Write-Host "Seeding database..."
$runArgs = @("run", "--project", "src\STunder.Data\STunder.Data.csproj")
if ($Scenario) {
    $runArgs += "--"
    $runArgs += "scenario"
}

dotnet @runArgs
if ($LASTEXITCODE -ne 0) {
    throw "dotnet run failed"
}

Write-Host "Done."