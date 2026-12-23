[CmdletBinding()]
param(
    [ValidateSet('all', 'unit', 'db', 'api')]
    [string]$Suite = 'all',

    [switch]$List,

    [ValidateSet('quiet', 'minimal', 'normal')]
    [string]$Verbosity = 'minimal'
)

$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

$project = Join-Path $PSScriptRoot 'STunder.Tests.csproj'

$filter = switch ($Suite) {
    'all'  { $null }
    'unit' { 'FullyQualifiedName~STunder.Tests.Unit' }
    'db'   { 'FullyQualifiedName~STunder.Tests.Integration&FullyQualifiedName!~STunder.Tests.Integration.Api' }
    'api'  { 'FullyQualifiedName~STunder.Tests.Integration.Api' }
}

$arguments = @('test', $project, '--nologo', '--verbosity', $Verbosity)
if ($filter) {
    $arguments += @('--filter', $filter)
}
if ($List) {
    $arguments += '--list-tests'
}

& dotnet @arguments
exit $LASTEXITCODE