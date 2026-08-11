[CmdletBinding(SupportsShouldProcess)]
param(
    [switch]$Force
)

$ErrorActionPreference = "Stop"
$projectRoot = Split-Path -Parent $PSScriptRoot
$projectVersionFile = Join-Path $projectRoot "ProjectSettings/ProjectVersion.txt"

if (-not (Test-Path $projectVersionFile)) {
    throw "This script must be run from a checkout of the Afterlight Unity project."
}

$unityProcesses = Get-Process -Name "Unity", "UnityShaderCompiler", "bee_backend" -ErrorAction SilentlyContinue
if ($unityProcesses -and -not $Force) {
    $names = ($unityProcesses.ProcessName | Sort-Object -Unique) -join ", "
    throw "Close Unity and its build processes before resetting the cache (running: $names). Use -Force only after confirming they are no longer writing project files."
}

$cacheDirectories = @("Library", "Temp", "obj", "Logs")
foreach ($directory in $cacheDirectories) {
    $path = Join-Path $projectRoot $directory
    if (Test-Path $path) {
        if ($PSCmdlet.ShouldProcess($path, "Remove generated Unity cache")) {
            Remove-Item -LiteralPath $path -Recurse -Force
            Write-Host "Removed $path"
        }
    } else {
        Write-Verbose "$path does not exist; skipping."
    }
}

$versionLine = Get-Content -LiteralPath $projectVersionFile | Select-Object -First 1
$editorVersion = $versionLine -replace '^m_EditorVersion:\s*', ''
Write-Host "Cache reset complete. Reopen the project with Unity $editorVersion and wait for the full import to finish."
