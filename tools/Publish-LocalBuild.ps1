param(
  [Parameter(Mandatory=$true)][ValidatePattern('^v\d+\.\d+\.\d+$')][string]$Version,
  [Parameter(Mandatory=$true)][string]$Archive,
  [Parameter(Mandatory=$true)][ValidatePattern('^[0-9a-f]{40}$')][string]$Source,
  [switch]$DryRun
)
$ErrorActionPreference = 'Stop'
$archivePath = (Resolve-Path -LiteralPath $Archive).Path
if ((Get-Item -LiteralPath $archivePath).Length -ge 95MB) { throw 'Archive must be smaller than 95 MiB.' }
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = [IO.Compression.ZipFile]::OpenRead($archivePath)
try {
  if (-not ($zip.Entries | Where-Object { $_.FullName -match '(^|/)SlackPark\.exe$' })) { throw 'Archive has no SlackPark.exe.' }
} finally { $zip.Dispose() }
$temp = Join-Path $env:TEMP ('SlackPark-publish-' + [guid]::NewGuid().ToString())
$entered = $false
try {
  git clone https://github.com/sam-moshenko/SlackPark.git $temp
  if ($LASTEXITCODE -ne 0) { throw 'Clone failed.' }
  Push-Location $temp
  $entered = $true
  $head = git rev-parse origin/main
  if ($LASTEXITCODE -ne 0 -or $head -ne $Source) { throw 'main changed or Source is not the current main commit.' }
  if (-not (Test-Path .github/workflows/publish.yml)) { throw 'Release workflow is missing from main.' }
  $existing = git ls-remote --heads origin "refs/heads/publish/$Version"
  if ($LASTEXITCODE -ne 0 -or $existing) { throw 'Cannot check branch or branch already exists.' }
  $existing = git ls-remote --tags origin "refs/tags/$Version"
  if ($LASTEXITCODE -ne 0 -or $existing) { throw 'Cannot check tag or tag already exists.' }
  git switch -c "publish/$Version" origin/main
  if ($LASTEXITCODE -ne 0) { throw 'Branch creation failed.' }
  New-Item -ItemType Directory -Force release | Out-Nulll
  $dest = "release/SlackPark-$Version-Windows.zip"
  Copy-Item -LiteralPath $archivePath -Destination $dest
  git add -f $dest
  if ($LASTEXITCODE -ne 0) { throw 'Staging failed.' }
  git -c user.name=sam-moshenko -c user.email=sam-moshenko@users.noreply.github.com commit -m "Stage $Version Windows build"
  if ($LASTEXITCODE -ne 0) { throw 'Commit failed.' }
  Write-Host "Source: $head"
  Write-Host "Archive SHA256: $((Get-FileHash -LiteralPath $archivePath -Algorithm SHA256).Hash)"
  if ($DryRun) { Write-Host 'Dry run: no branch pushed.' }
  else {
    git push origin "HEAD:refs/heads/publish/$Version"
    if ($LASTEXITCODE -ne 0) { throw 'Push failed.' }
    Write-Host "Triggered Actions for $Version. Check the run before considering the release complete."
  }
} finally {
  if ($entered) { Pop-Location }
  if (Test-Path -LiteralPath $temp) { Remove-Item -LiteralPath $temp -Recurse -Force }
}