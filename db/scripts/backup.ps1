$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$backupDir = Join-Path $root "backups"
New-Item -ItemType Directory -Force -Path $backupDir | Out-Null

$stamp = Get-Date -Format "yyyyMMdd_HHmmss"
$file = Join-Path $backupDir "stunder_$stamp.sql"

$dockerArgs = @(
    "exec", "stunder-db-mysql", "mysqldump",
    "--default-character-set=utf8mb4",
    "-ustunder", "-pstunder",
    "--single-transaction",
    "--no-tablespaces",
    "--routines",
    "--triggers",
    "--databases", "stunder"
)

$process = Start-Process -FilePath "docker" -ArgumentList $dockerArgs -NoNewWindow -Wait -PassThru -RedirectStandardOutput $file
if ($process.ExitCode -ne 0) {
    throw "mysqldump failed with exit code $($process.ExitCode)"
}

Write-Host "Backup saved: $file"