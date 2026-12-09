<#
 PHP (MySQL) -> SQL Server data migration: runs every step in order and prints the check report.

 Before the first run the target database must exist with the .NET schema (start the API once against it,
 or run `dotnet ef database update`), and Node 22+, sqlcmd and bcp must be on PATH.

 Example (local test DB, Windows auth):
   .\run-all.ps1 -Server localhost -Database HKParts_Migration `
       -Dump "D:\Vaibhav\HK Parts Ecommerce  Data\Database\hk_parts_2026-12-07.sql" `
       -Storage "D:\Vaibhav\HK Parts Ecommerce  Data\Storage-Live\storage" `
       -ApiRoot "D:\HK Parts Ecommerce GitProject\API\src\API"

 -SkipLoad   re-run the module scripts and file copy on the already-loaded php_archive (no dump reload).
 -SkipFiles  do not copy files (the manifest is still built: the scripts need it).
 Every step is safe to re-run: rows are matched on ids derived from the PHP ids, nothing is duplicated.
#>
param(
    [Parameter(Mandatory)] [string] $Server,
    [Parameter(Mandatory)] [string] $Database,
    [string] $Dump,
    [Parameter(Mandatory)] [string] $Storage,
    [string] $ApiRoot,
    [string] $User,
    [string] $Password,
    [switch] $SkipLoad,
    [switch] $SkipFiles
)
$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$nodeAuth = @(); $sqlAuth = @('-E')
if ($User) { $nodeAuth = @('--user', $User, '--password', $Password); $sqlAuth = @('-U', $User, '-P', $Password) }

function Invoke-Step([string] $name, [scriptblock] $action) {
    Write-Host "`n=== $name ===" -ForegroundColor Cyan
    $sw = [Diagnostics.Stopwatch]::StartNew()
    & $action
    if ($LASTEXITCODE -ne 0) { throw "$name failed (exit $LASTEXITCODE)" }
    Write-Host ("    done in {0:n0}s" -f $sw.Elapsed.TotalSeconds)
}

function Invoke-SqlFile([string] $file) {
    & sqlcmd -S $Server @sqlAuth -d $Database -b -I -f 65001 -W -s '|' -i (Join-Path $here $file)
}

if (-not $SkipLoad) {
    if (-not $Dump) { throw '-Dump is required unless -SkipLoad is given.' }
    Invoke-Step 'Load MySQL dump into php_archive' { & node (Join-Path $here 'load-dump.js') --dump $Dump --server $Server --database $Database @nodeAuth }
}

Invoke-Step 'File manifest' { & node (Join-Path $here 'files.js') manifest --storage $Storage --server $Server --database $Database @nodeAuth }
Invoke-Step '00_Prepare' { Invoke-SqlFile '00_Prepare.sql' }
& sqlcmd -S $Server @sqlAuth -d $Database -b -Q 'SET NOCOUNT ON; DELETE FROM php_archive._check;' | Out-Null

foreach ($m in 'M01_Setup', 'M02_Staff', 'M03_Catalog', 'M05_Customers', 'M06_Engagement', 'M07_Promotions', 'M08_Orders', 'M09_Cms', 'M10_Other') {
    Invoke-Step $m { Invoke-SqlFile "$m.sql" }
}

if (-not $SkipFiles) {
    if (-not $ApiRoot) { throw '-ApiRoot (the API project folder, holding wwwroot) is required unless -SkipFiles is given.' }
    Invoke-Step 'Copy files' {
        & node (Join-Path $here 'files.js') copy --storage $Storage --server $Server --database $Database @nodeAuth `
            --uploads (Join-Path $ApiRoot 'wwwroot\uploads') --private (Join-Path $ApiRoot 'App_Data\private')
    }
}

Write-Host "`n=== Check report (php_count vs net_count; MISMATCH rows need a note) ===" -ForegroundColor Cyan
& sqlcmd -S $Server @sqlAuth -d $Database -W -s '|' -Q @"
SET NOCOUNT ON;
SELECT module, item, php_count, net_count,
       CASE WHEN ISNULL(php_count, -1) = ISNULL(net_count, -1) THEN 'ok' ELSE 'MISMATCH' END AS result, note
FROM php_archive._check ORDER BY module, item;
"@
