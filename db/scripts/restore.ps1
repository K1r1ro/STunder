param(
    [Parameter(Mandatory = $true)]
    [string]$File
)

$ErrorActionPreference = "Stop"
if (-not (Test-Path $File)) {
    throw "Backup file not found: $File"
}

$fullPath = (Resolve-Path $File).Path
$answer = Read-Host "Restore database stunder from '$fullPath'? Type yes to continue"
if ($answer -ne "yes") {
    Write-Host "Cancelled."
    exit 0
}

$command = "docker exec -i stunder-db-mysql mysql --default-character-set=utf8mb4 -ustunder -pstunder stunder < `"$fullPath`""
cmd /c $command
if ($LASTEXITCODE -ne 0) {
    throw "Restore failed with exit code $LASTEXITCODE"
}

Write-Host "Restore completed."