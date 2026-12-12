[CmdletBinding()]
param([switch]$Identity, [switch]$Storage, [switch]$InitOnly)

$ErrorActionPreference = 'Stop'
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    if (!(Test-Path -LiteralPath .env)) {
        $lines = foreach ($line in Get-Content -LiteralPath .env.example) {
            if ($line -match '^([A-Z_]+_PASSWORD)=') {
                $bytes = [byte[]]::new(24)
                $rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
                try { $rng.GetBytes($bytes) } finally { $rng.Dispose() }
                $Matches[1] + '=' + [BitConverter]::ToString($bytes).Replace('-', '')
            } else { $line }
        }
        New-Item -Path .env -ItemType File -Value (($lines -join "`n") + "`n") | Out-Null
    }
    if ($InitOnly) { return }
    $compose = @('compose', '-f', 'docker-compose.yml')
    if ($Identity) { $compose += @('-f', 'docker/optional/keycloak.compose.yaml') }
    if ($Storage) { $compose += @('-f', 'docker/optional/storage.compose.yaml') }
    docker @compose config --quiet
    if ($LASTEXITCODE) { throw 'Compose configuration failed. Check .env against .env.example.' }
    docker @compose up --build -d
    if ($LASTEXITCODE) { throw 'Compose startup failed.' }
    for ($attempt = 0; $attempt -lt 60; $attempt++) {
        try {
            Invoke-RestMethod http://localhost:8080/health/ready -TimeoutSec 3 | Out-Null
            Invoke-RestMethod http://localhost:4200/api/auth/config -TimeoutSec 3 | Out-Null
            Write-Host 'Angular http://localhost:4200  API http://localhost:8080/scalar/v1  Grafana http://localhost:3000'
            return
        } catch { Start-Sleep -Seconds 2 }
    }
    docker @compose ps -a
    throw 'Startup timeout. Inspect docker compose logs api worker postgres frontend.'
} finally {
    Pop-Location
}
