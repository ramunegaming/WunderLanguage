# collect_logs.ps1 - one-command WunderLanguage log collection.
# Flywheel release item (2026-12-02): gathers the app logs, CAT
# diagnostics, the OCR corpus, the most recent publish frames, settings
# and an env manifest into one folder + zip, ready to attach to a bug
# report. Copies only - source files are never modified. Secrets are
# never collected (.deeplkey is deliberately excluded). Safe to run
# while the app is live: log copies open with FileShare.ReadWrite, and
# a still-locked file is noted in the manifest instead of aborting.
# Usage: right-click -> Run with PowerShell, or from a terminal:
#   powershell -ExecutionPolicy Bypass -File collect_logs.ps1 [-OutDir path] [-DumpFiles N]
# Defaults: output next to this script, 75 most recent publish frames
# (full history is 717MB - too big to send; N overrides).
# Revert: delete this file.

param(
    [string]$OutDir = "",
    [int]$DumpFiles = 75
)

$ErrorActionPreference = 'SilentlyContinue'
$data = Join-Path $env:APPDATA 'WunderLanguage'
if (-not $OutDir) { $OutDir = if ($PSScriptRoot) { $PSScriptRoot } else { (Get-Location).Path } }
$stamp = Get-Date -Format 'yyyyMMdd_HHmmss'
$folder = Join-Path $OutDir "WunderLanguageLogs_$stamp"
New-Item -ItemType Directory -Path $folder -Force | Out-Null

$notes = New-Object System.Collections.Generic.List[string]
if (-not (Test-Path $data)) { $notes.Add("WARNING: data dir not found: $data") }

function Copy-LockSafe([string]$src, [string]$dst) {
    # The live app keeps logs append-open; FileShare.ReadWrite snapshots
    # them mid-session without ever touching the source file.
    try {
        $in = [System.IO.File]::Open($src, [System.IO.FileMode]::Open, [System.IO.FileAccess]::Read, [System.IO.FileShare]::ReadWrite)
        try {
            $out = [System.IO.File]::Create($dst)
            try { $in.CopyTo($out) } finally { $out.Dispose() }
        } finally { $in.Dispose() }
        return $true
    } catch { return $false }
}

# --- 1. Logs + diagnostics (lock-safe copies) ---
foreach ($f in 'app.log', 'app2.log', 'diag_cat_load.csv', 'cat_crash_full.log') {
    $src = Join-Path $data $f
    if (-not (Test-Path $src)) { continue }
    if (Copy-LockSafe $src (Join-Path $folder $f)) { $notes.Add("copied $f") }
    else { $notes.Add("FAILED $f (locked by another process?) - skipped") }
}

# --- 2. OCR corpus (full - small text, the ground truth for a report) ---
$corpus = Join-Path $data 'corpus'
if (Test-Path $corpus) {
    Copy-Item $corpus (Join-Path $folder 'corpus') -Recurse -Force
    $n = (Get-ChildItem (Join-Path $folder 'corpus') -Recurse -File -ErrorAction SilentlyContinue).Count
    $total = (Get-ChildItem $corpus -Recurse -File -ErrorAction SilentlyContinue).Count
    $notes.Add("copied corpus ($n of $total files)")
}

# --- 3. Publish frames (most recent $DumpFiles - full history too big) ---
$pub = Join-Path $data 'publish-dumps'
if (Test-Path $pub) {
    $all = Get-ChildItem $pub -File -ErrorAction SilentlyContinue
    $files = $all | Sort-Object LastWriteTime -Descending | Select-Object -First $DumpFiles
    $dst = Join-Path $folder 'publish-dumps'
    New-Item -ItemType Directory -Path $dst -Force | Out-Null
    foreach ($f in $files) { Copy-Item $f.FullName (Join-Path $dst $f.Name) -Force }
    $notes.Add("copied $($files.Count) most recent publish-dumps of $($all.Count) total")
}

# --- 4. Settings (no secrets: .deeplkey deliberately excluded) ---
$set = Join-Path $data 'settings.json'
if (Test-Path $set) {
    Copy-Item $set (Join-Path $folder 'settings.json') -Force
    $notes.Add('copied settings.json (.deeplkey excluded)')
}

# --- 5. Env manifest ---
$sys = @()
try { $os = Get-CimInstance Win32_OperatingSystem; $sys += "os=$($os.Caption) build=$($os.BuildNumber) ramMB=$([math]::Round($os.TotalVisibleMemorySize/1KB))" } catch {}
try { $sys += "cpus=$((Get-CimInstance Win32_ComputerSystem).NumberOfLogicalProcessors)" } catch {}
try { (Get-CimInstance Win32_VideoController) | ForEach-Object { $sys += "gpu=$($_.Name) driver=$($_.DriverVersion)" } } catch {}
$envline = ''
try { $envline = (Select-String -Path (Join-Path $data 'app.log') -Pattern '\[env\] ' | Select-Object -First 1).Line } catch {}
$procs = ''
try {
    $running = Get-Process -Name 'WunderLanguage.Host', 'python' -ErrorAction SilentlyContinue | ForEach-Object { "$($_.ProcessName):$($_.Id)" }
    $procs = ($running -join ', ')
    if (-not $procs) { $procs = '(none running)' }
} catch {}
$inv = @()
try {
    $inv = Get-ChildItem $data -File -ErrorAction SilentlyContinue | ForEach-Object { "{0}`t{1}`t{2}" -f $_.Name, $_.Length, $_.LastWriteTime.ToString('yyyy-MM-dd HH:mm:ss') }
} catch {}

$manifest = @()
$manifest += "WunderLanguage log collection - $stamp"
$manifest += "collected by collect_logs.ps1 (output: $folder)"
$manifest += ''
$manifest += '== system =='
$manifest += $sys
$manifest += "app env line: $envline"
$manifest += "processes: $procs"
$manifest += ''
$manifest += '== notes =='
$manifest += $notes
$manifest += ''
$manifest += '== data dir inventory (name / size / lastwrite) =='
$manifest += $inv
$manifest | Set-Content (Join-Path $folder 'manifest.txt') -Encoding UTF8

# --- 6. Zip it ---
$zip = "$folder.zip"
Remove-Item $zip -Force -ErrorAction SilentlyContinue
try {
    Compress-Archive -Path $folder -DestinationPath $zip -CompressionLevel Fastest -ErrorAction Stop
    $zipSize = [math]::Round((Get-Item $zip).Length / 1MB, 1)
    Write-Output "OK: $zip ($zipSize MB)"
    exit 0
} catch {
    Write-Output "ZIP FAILED: $($_.Exception.Message)"
    Write-Output "Folder kept (send it directly): $folder"
    exit 1
}
