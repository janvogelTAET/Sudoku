# Veroeffentlicht die Blazor-WebAssembly-App als statische Dateien nach docs/.
# GitHub Pages liefert docs/ aus: https://janvogeltaet.github.io/Sudoku/
# Danach: git add docs && git commit -m "update" && git push
#
# Aufruf:  ./publish.ps1                 (GitHub Pages unter /Sudoku/)
#          ./publish.ps1 -BasePath /      (anderer Hoster, App im Root)

param([string]$BasePath = "/Sudoku/")

$ErrorActionPreference = "Stop"
$repoPath = $BasePath
$root     = $PSScriptRoot
$docs     = Join-Path $root "docs"
$publish  = Join-Path $root "SudokuWeb/bin/Release/net9.0/publish/wwwroot"

Write-Host "1/4  Release-Build wird erstellt..." -ForegroundColor Cyan
dotnet publish (Join-Path $root "SudokuWeb") -c Release | Out-Null

Write-Host "2/4  docs/ wird neu befuellt..." -ForegroundColor Cyan
if (Test-Path $docs) { Remove-Item $docs -Recurse -Force }
New-Item -ItemType Directory -Path $docs | Out-Null
Copy-Item (Join-Path $publish "*") $docs -Recurse -Force

Write-Host "3/4  base href wird auf $repoPath gesetzt..." -ForegroundColor Cyan
$indexPath = Join-Path $docs "index.html"
# Ausdruecklich UTF-8: PowerShell 5.1 liest Dateien ohne BOM sonst als ANSI und zerstoert Sonderzeichen.
$html = [IO.File]::ReadAllText($indexPath, [Text.Encoding]::UTF8)
$html = $html -replace '<base href="/" />', "<base href=`"$repoPath`" />"
[IO.File]::WriteAllText($indexPath, $html, (New-Object Text.UTF8Encoding $false))

Write-Host "4/4  .nojekyll + 404.html werden erstellt..." -ForegroundColor Cyan
# .nojekyll: falls doch mal GitHub Pages genutzt wird (sonst ignoriert es _framework)
New-Item -ItemType File -Path (Join-Path $docs ".nojekyll") -Force | Out-Null
# 404.html: Fallback, damit Direktlinks / Reload funktionieren
Copy-Item $indexPath (Join-Path $docs "404.html") -Force

Write-Host "Fertig! docs/ ist bereit zum Pushen." -ForegroundColor Green
