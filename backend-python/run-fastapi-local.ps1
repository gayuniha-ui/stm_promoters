$root = Resolve-Path (Join-Path $PSScriptRoot '..')
$python = Join-Path $root '.python312\python.exe'
$envFile = Join-Path $root '.env'

if (-not (Test-Path $python)) {
    throw "Local Python runtime not found at $python"
}

if (Test-Path $envFile) {
    Get-Content $envFile | ForEach-Object {
        $line = $_.Trim()
        if ($line.Length -eq 0 -or $line.StartsWith('#') -or -not $line.Contains('=')) {
            return
        }

        $parts = $line.Split('=', 2)
        [Environment]::SetEnvironmentVariable($parts[0].Trim(), $parts[1].Trim(), 'Process')
    }
}

Set-Location $PSScriptRoot
& $python -m uvicorn main:app --host 127.0.0.1 --port 8000
