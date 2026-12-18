# ============================================================================
# build.ps1 -- CMDocumentRepository build and packaging
#
# Produces two archives in script/:
#   app.zip                  published application (binary + wwwroot + appsettings)
#   cm-document-repository.zip  deployment bundle: app.zip + deploy/ (scripts, service)
#
# Both archives store paths with '/' separators (Linux-like) so they unpack
# correctly on Debian. Compress-Archive is NOT used: Windows PowerShell 5.1
# writes '\' into entry names, which creates broken file names on Linux.
#
# Usage:
#   .\build.ps1                     # linux-x64 build (default, for Debian)
#   .\build.ps1 -Clean              # full clean before build
#   .\build.ps1 -Runtime win-x64    # Windows executable instead
#   .\build.ps1 -FrameworkDependent # requires .NET runtime on the target
#   .\build.ps1 -ZipPath "C:\tmp"   # write archives to another folder
#   .\build.ps1 -IncludeConf        # include deploy.conf (contains DB password)
# ============================================================================
param(
    [switch]$Clean,
    [string]$ZipPath = "",
    [ValidateSet("linux-x64", "linux-arm64", "win-x64", "osx-x64", "osx-arm64")]
    [string]$Runtime = "linux-x64",
    [switch]$FrameworkDependent,
    [switch]$IncludeConf
)
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.IO.Compression | Out-Null
Add-Type -AssemblyName System.IO.Compression.FileSystem | Out-Null

# --- Settings ----------------------------------------------------------------
# Скрипт лежит в CMDocumentRepository/script, поэтому корень проекта -- на уровень выше.
$ProjectRoot   = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot ".."))
$StartupProj   = Join-Path $ProjectRoot "CMDocumentRepository.Presentation\CMDocumentRepository.Presentation.csproj"
$OutputDir     = Join-Path $PSScriptRoot "build"
$DeployDir     = Join-Path $ProjectRoot "deploy"
$AppZipName    = "app.zip"
$BundleZipName = "cm-document-repository.zip"

if ($ZipPath) {
    $ZipDir = $ZipPath
} else {
    $ZipDir = $PSScriptRoot
}
$ZipFile    = Join-Path $ZipDir $AppZipName
$BundleFile = Join-Path $ZipDir $BundleZipName

$runtimeLabel = if ($FrameworkDependent) { "$Runtime (framework-dependent)" } else { $Runtime }

Write-Host "============================================================" -ForegroundColor Cyan
Write-Host "  CMDocumentRepository Build Script" -ForegroundColor Cyan
Write-Host "============================================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "  Project : $ProjectRoot"
Write-Host "  Startup : $StartupProj"
Write-Host "  Output  : $OutputDir"
Write-Host "  Archive : $ZipFile"
Write-Host "  Bundle  : $BundleFile"
Write-Host "  Runtime : $runtimeLabel"
Write-Host ""

# --- Step 0: Remove previous archives ----------------------------------------
Write-Host "Removing previous archives..." -ForegroundColor Yellow
foreach ($old in @($ZipFile, $BundleFile)) {
    if (Test-Path -LiteralPath $old) {
        Remove-Item -LiteralPath $old -Force
        Write-Host "  deleted: $old" -ForegroundColor Green
    } else {
        Write-Host "  absent : $old"
    }
}
Write-Host ""

# --- Step 1: Clean -----------------------------------------------------------
if ($Clean -or (Test-Path $OutputDir)) {
    Write-Host "Cleaning previous build..." -ForegroundColor Yellow
    if (Test-Path $OutputDir) { Remove-Item $OutputDir -Recurse -Force }
    dotnet clean $StartupProj --configuration Release > $null
    Write-Host "  Done." -ForegroundColor Green
    Write-Host ""
}

# --- Step 2: Restore and publish ---------------------------------------------
# Restore is done explicitly with --ignore-failed-sources: publish would otherwise
# fail with NU1301 when nuget.org is unreachable, even though all packages are
# already in the local NuGet cache (floating versions like 10.0.* still make
# NuGet query the source, so the source failure must be tolerated).
Write-Host "Restoring packages..." -ForegroundColor Yellow
$restoreArgs = @(
    $StartupProj
    "--ignore-failed-sources"
    "-p:NuGetAudit=false"
)
if (-not $FrameworkDependent) {
    $restoreArgs += "-r"
    $restoreArgs += $Runtime
}
dotnet restore @restoreArgs
if ($LASTEXITCODE -ne 0) {
    Write-Host "  Restore FAILED!" -ForegroundColor Red
    exit 1
}
Write-Host "  Done." -ForegroundColor Green
Write-Host ""

Write-Host "Publishing ($Runtime)..." -ForegroundColor Yellow
$publishArgs = @(
    $StartupProj
    "-c", "Release"
    "-o", $OutputDir
    "--no-restore"
    "-p:PublishSingleFile=true"
    "-p:EnableCompressionInSingleFile=true"
    "-p:DebugType=none"
    "-p:IncludeNativeLibrariesForSelfExtract=true"
)
if ($FrameworkDependent) {
    $publishArgs += "--self-contained"
    $publishArgs += "false"
    Write-Host "  Mode: framework-dependent (runtime required on target)" -ForegroundColor Yellow
} else {
    $publishArgs += "--self-contained"
    $publishArgs += "true"
    $publishArgs += "-r"
    $publishArgs += $Runtime
    Write-Host "  Mode: self-contained single-file (no runtime needed)" -ForegroundColor Yellow
}
dotnet publish @publishArgs
if ($LASTEXITCODE -ne 0) {
    Write-Host "  Publish FAILED!" -ForegroundColor Red
    exit 1
}
Write-Host "  Done." -ForegroundColor Green
Write-Host ""

# --- Helpers -----------------------------------------------------------------
function New-LinuxZip {
    # Creates a zip whose entry names always use '/' (Linux-like paths).
    param(
        [Parameter(Mandatory)][string]$Path,
        [Parameter(Mandatory)][System.Collections.Specialized.OrderedDictionary]$Entries
    )
    if (Test-Path -LiteralPath $Path) { Remove-Item -LiteralPath $Path -Force }
    $stream = [System.IO.File]::Open($Path, [System.IO.FileMode]::CreateNew, [System.IO.FileAccess]::Write)
    try {
        $archive = New-Object System.IO.Compression.ZipArchive($stream, [System.IO.Compression.ZipArchiveMode]::Create, $true)
        try {
            foreach ($name in $Entries.Keys) {
                $source = [string]$Entries[$name]
                $entryName = ([string]$name) -replace '\\', '/'
                $entry = $archive.CreateEntry($entryName, [System.IO.Compression.CompressionLevel]::Optimal)
                $stamp = (Get-Item -LiteralPath $source).LastWriteTime
                if ($stamp.Year -ge 1980) {
                    $entry.LastWriteTime = [System.DateTimeOffset]$stamp
                }
                $inStream = [System.IO.File]::OpenRead($source)
                try {
                    $outStream = $entry.Open()
                    try { $inStream.CopyTo($outStream) } finally { $outStream.Dispose() }
                } finally {
                    $inStream.Dispose()
                }
            }
        } finally {
            $archive.Dispose()
        }
    } finally {
        $stream.Dispose()
    }
}

function Get-RelativeEntryName {
    param([string]$BaseDir, [string]$FullName)
    return ($FullName.Substring($BaseDir.Length).TrimStart('\', '/')) -replace '\\', '/'
}

# --- Step 3: Create app.zip --------------------------------------------------
Write-Host "Creating archive: $ZipFile" -ForegroundColor Yellow
$appEntries = [ordered]@{}
Get-ChildItem -LiteralPath $OutputDir -Recurse -File | ForEach-Object {
    $appEntries[(Get-RelativeEntryName -BaseDir $OutputDir -FullName $_.FullName)] = $_.FullName
}
if ($appEntries.Count -eq 0) {
    Write-Host "  Publish output is empty: $OutputDir" -ForegroundColor Red
    exit 1
}
New-LinuxZip -Path $ZipFile -Entries $appEntries
Write-Host "  $($appEntries.Count) entries, paths use '/'" -ForegroundColor Green
Write-Host ""

# --- Step 4: Create cm-document-repository.zip (app.zip + deploy/) -----------
Write-Host "Creating bundle: $BundleFile" -ForegroundColor Yellow
if (-not (Test-Path $DeployDir)) {
    Write-Host "  deploy/ not found: $DeployDir" -ForegroundColor Red
    exit 1
}
$bundleEntries = [ordered]@{}
$bundleEntries[$AppZipName] = $ZipFile
$skipped = @()
Get-ChildItem -LiteralPath $DeployDir -Recurse -File | ForEach-Object {
    $rel = Get-RelativeEntryName -BaseDir $DeployDir -FullName $_.FullName
    # deploy.conf is a working copy with the real database password.
    if (-not $IncludeConf -and $rel -eq "deploy.conf") {
        $skipped += $rel
        return
    }
    $bundleEntries["deploy/$rel"] = $_.FullName
}
New-LinuxZip -Path $BundleFile -Entries $bundleEntries
if ($skipped.Count -gt 0) {
    Write-Host "  skipped (use -IncludeConf): $($skipped -join ', ')" -ForegroundColor Yellow
}
Write-Host "  $($bundleEntries.Count) entries, paths use '/'" -ForegroundColor Green
Write-Host ""

# --- Summary -----------------------------------------------------------------
$appSizeMB    = [math]::Round((Get-Item $ZipFile).Length / 1MB, 2)
$bundleSizeMB = [math]::Round((Get-Item $BundleFile).Length / 1MB, 2)
$appSha       = (Get-FileHash -LiteralPath $ZipFile -Algorithm SHA256).Hash
$bundleSha    = (Get-FileHash -LiteralPath $BundleFile -Algorithm SHA256).Hash
$exeName      = if ($Runtime -like "win-*") { "CMDocumentRepository.exe" } else { "CMDocumentRepository" }
$exePath      = Join-Path $OutputDir $exeName

Write-Host "============================================================" -ForegroundColor Cyan
Write-Host "  BUILD COMPLETE" -ForegroundColor Green
Write-Host "  Executable : $exeName ($(if (Test-Path $exePath) { "$([math]::Round((Get-Item $exePath).Length / 1MB, 1)) MB" } else { "not found" }))" -ForegroundColor Green
Write-Host "  Runtime    : $Runtime" -ForegroundColor Green
Write-Host ""
Write-Host "  app.zip                  $appSizeMB MB   sha256 $appSha"
Write-Host "  cm-document-repository.zip  $bundleSizeMB MB   sha256 $bundleSha"
Write-Host ""
Write-Host "  Bundle contents:" -ForegroundColor Green
Write-Host "    app.zip"
Write-Host "    deploy/ (install scripts, systemd service, deploy.conf.example)"
Write-Host ""
Write-Host "  Deploy: unzip cm-document-repository.zip on the server, then follow" -ForegroundColor Green
Write-Host "          deploy/INSTALL.md" -ForegroundColor Green
Write-Host "============================================================" -ForegroundColor Cyan
