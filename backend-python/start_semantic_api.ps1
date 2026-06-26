$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot

foreach ($envFile in @((Join-Path $repoRoot ".env"), (Join-Path $PSScriptRoot ".env"))) {
    if (Test-Path $envFile) {
        Get-Content $envFile | ForEach-Object {
            $line = $_.Trim()
            if (-not $line -or $line.StartsWith("#") -or -not $line.Contains("=")) {
                return
            }
            $name, $value = $line.Split("=", 2)
            $name = $name.Trim()
            $value = $value.Trim().Trim('"').Trim("'")
            if ($name -and [string]::IsNullOrWhiteSpace([Environment]::GetEnvironmentVariable($name))) {
                [Environment]::SetEnvironmentVariable($name, $value, "Process")
            }
        }
    }
}

$python = if ([string]::IsNullOrWhiteSpace($env:SEMANTIC_PYTHON_EXE)) {
    Join-Path $repoRoot ".venv-semantic\Scripts\python.exe"
} else {
    $env:SEMANTIC_PYTHON_EXE
}
$hostName = if ([string]::IsNullOrWhiteSpace($env:SEMANTIC_HOST)) { "127.0.0.1" } else { $env:SEMANTIC_HOST }
$port = if ([string]::IsNullOrWhiteSpace($env:SEMANTIC_PORT)) { "8000" } else { $env:SEMANTIC_PORT }
$logLevel = if ([string]::IsNullOrWhiteSpace($env:SEMANTIC_LOG_LEVEL)) { "info" } else { $env:SEMANTIC_LOG_LEVEL }

if (-not (Test-Path $python)) {
    throw "Semantic search Python executable not found at '$python'. Set SEMANTIC_PYTHON_EXE or create the virtual environment."
}

if ([string]::IsNullOrWhiteSpace($env:DATABASE_URL)) {
    throw "DATABASE_URL is required. Example: postgresql://USER:PASSWORD@HOST:5432/DATABASE"
}

Set-Location $PSScriptRoot
& $python -m uvicorn main:app --host $hostName --port $port --log-level $logLevel
