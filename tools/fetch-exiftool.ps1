<#
.SYNOPSIS
Downloads the Windows build of ExifTool that tools/exiftool.json pins into .tools/exiftool/windows.

.PARAMETER Update
Pins the latest ExifTool release first: reads its version from exiftool.org, downloads both builds
from SourceForge, and rewrites tools/exiftool.json with their SHA-256 hashes.
#>
param([switch]$Update)

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$repo = Split-Path -Parent $PSScriptRoot
$pinFile = Join-Path $PSScriptRoot 'exiftool.json'

function Get-Sha256([string]$path) { (Get-FileHash $path -Algorithm SHA256).Hash.ToLowerInvariant() }

if ($Update) {
    $version = (Invoke-WebRequest 'https://exiftool.org/ver.txt' -UseBasicParsing).Content.Trim()
    $hashes = @{}
    $urls = @{}
    foreach ($os in 'windows', 'linux') {
        $file = if ($os -eq 'windows') { "exiftool-${version}_64.zip" } else { "Image-ExifTool-$version.tar.gz" }
        $urls[$os] = "https://sourceforge.net/projects/exiftool/files/$file/download"
        $tmp = Join-Path ([IO.Path]::GetTempPath()) $file
        Invoke-WebRequest $urls[$os] -OutFile $tmp -UseBasicParsing -UserAgent 'curl'
        $hashes[$os] = Get-Sha256 $tmp
        Remove-Item $tmp
    }
    $json = @"
{
  "version": "$version",
  "windows": {
    "url": "$($urls.windows)",
    "sha256": "$($hashes.windows)"
  },
  "linux": {
    "url": "$($urls.linux)",
    "sha256": "$($hashes.linux)"
  }
}

"@
    [IO.File]::WriteAllText($pinFile, ($json -replace "`r`n", "`n"), (New-Object Text.UTF8Encoding $false))
    Write-Host "Pinned ExifTool $version in tools/exiftool.json"
}

$pin = Get-Content $pinFile -Raw | ConvertFrom-Json
$target = Join-Path $repo '.tools/exiftool/windows'
$versionFile = Join-Path $target 'VERSION'
if ((Test-Path $versionFile) -and ((Get-Content $versionFile -Raw).Trim() -eq $pin.version)) {
    Write-Host "ExifTool $($pin.version) is already in .tools/exiftool/windows"
    exit 0
}

$zip = Join-Path ([IO.Path]::GetTempPath()) "exiftool-$($pin.version)_64.zip"
Invoke-WebRequest $pin.windows.url -OutFile $zip -UseBasicParsing -UserAgent 'curl'
$actual = Get-Sha256 $zip
if ($actual -ne $pin.windows.sha256) {
    Remove-Item $zip
    throw "SHA-256 mismatch for $($pin.windows.url): expected $($pin.windows.sha256), got $actual"
}

if (Test-Path $target) { Remove-Item $target -Recurse -Force }
$extract = Join-Path ([IO.Path]::GetTempPath()) "exiftool-extract-$([Guid]::NewGuid().ToString('N'))"
Expand-Archive $zip -DestinationPath $extract
Remove-Item $zip
$root = Get-ChildItem $extract -Directory | Select-Object -First 1
New-Item -ItemType Directory -Force -Path $target | Out-Null
Move-Item (Join-Path $root.FullName 'exiftool(-k).exe') (Join-Path $target 'exiftool.exe')
Move-Item (Join-Path $root.FullName 'exiftool_files') (Join-Path $target 'exiftool_files')
Remove-Item $extract -Recurse -Force
Set-Content $versionFile $pin.version -NoNewline
Write-Host "Installed ExifTool $($pin.version) into .tools/exiftool/windows"
