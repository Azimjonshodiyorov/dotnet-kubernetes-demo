# Run from a Git checkout with PowerShell 7.
$ErrorActionPreference = 'Stop'
Push-Location "$PSScriptRoot/.."
try {
    $files = git -c core.quotePath=false ls-files -- '*.md'
    if ($LASTEXITCODE -ne 0 -or !$files) { throw 'No tracked Markdown files found.' }

    $index = Get-Content -LiteralPath docs/guide/README.md -Raw
    $links = 0
    $problems = foreach ($file in $files) {
        if ($file -match '^docs/guide/(.+/.+\.md)$' -and !$index.Contains("($($Matches[1]))")) {
            "Missing from docs/guide/README.md: $file"
        }

        $folder = Split-Path -Parent (Resolve-Path -LiteralPath $file).Path
        $body = Get-Content -LiteralPath $file -Raw
        foreach ($link in [regex]::Matches($body, '\]\(([^)\s#?]+)')) {
            $path = $link.Groups[1].Value
            if ($path -match '^(?:[a-z][a-z0-9+.-]*:|//)') { continue }
            $links++
            $target = [IO.Path]::GetFullPath([uri]::UnescapeDataString($path), $folder)
            if (!(Test-Path -LiteralPath $target)) { "Broken link in $file -> $path" }
        }
    }
    if ($problems) { throw ($problems -join [Environment]::NewLine) }
    Write-Output "Checked $($files.Count) Markdown files and $links local links."
} finally {
    Pop-Location
}
