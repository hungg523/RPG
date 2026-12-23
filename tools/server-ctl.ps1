param(
    [ValidateSet('status','health','start','stop','restart','backup-db')][string]$Action = 'status',
    [string]$BaseUrl = 'http://localhost:5080',
    [string]$DbPath = 'src/Rpg.Api/rpg_server.db',
    [string]$BackupDir = 'backups/db',
    [ValidateSet('Production','Development')][string]$Environment = 'Development',
    [string]$AdminToken = '',
    [switch]$WaitReady
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$db = Join-Path $root $DbPath
$project = Join-Path $root 'src/Rpg.Api'

function Get-ApiProcesses {
    Get-CimInstance Win32_Process -Filter "Name = 'dotnet.exe' OR Name = 'Rpg.Api.exe'" | Where-Object {
        ($_.Name -eq 'Rpg.Api.exe') -or
        ($_.CommandLine -match 'run\s+--project\s+.*Rpg\.Api' -or $_.CommandLine -match 'Rpg\.Api\.dll')
    }
}

function Stop-ApiGracefully {
    param([int]$TimeoutSeconds = 10)
    $procs = @(Get-ApiProcesses)
    foreach ($p in $procs) {
        $proc = Get-Process -Id $p.ProcessId -ErrorAction SilentlyContinue
        if (!$proc) { continue }
        $closed = $false
        try { $closed = $proc.CloseMainWindow() } catch { $closed = $false }
        if ($closed -and $proc.WaitForExit($TimeoutSeconds * 1000)) { continue }
        try { Stop-Process -Id $p.ProcessId -ErrorAction SilentlyContinue } catch { }
    }
}

function Start-ApiProcess {
    if ($Environment -eq 'Development') {
        Write-Warning 'Starting Rpg.Api in Development mode (dev JWT key & promote-self enabled). Pass -Environment Production for hardened launches.'
    }
    $env:ASPNETCORE_ENVIRONMENT = $Environment
    $env:ASPNETCORE_URLS = $BaseUrl
    $runArgs = @('run','--no-launch-profile','--project',"`"$project`"",'-c','Release','--','--urls',$BaseUrl)
    Start-Process dotnet -ArgumentList $runArgs -WorkingDirectory $project -WindowStyle Hidden
    if ($WaitReady) {
        $deadline = (Get-Date).AddSeconds(30)
        while ((Get-Date) -lt $deadline) {
            try {
                $null = Invoke-RestMethod "$BaseUrl/health" -TimeoutSec 2
                Write-Output "Rpg.Api ready at $BaseUrl"
                return
            }
            catch {
                Start-Sleep -Seconds 1
            }
        }
        Write-Warning "Rpg.Api started ($Environment), but /health did not respond within 30s at $BaseUrl."
    }
}

switch ($Action) {
    'status' {
        $procs = @(Get-ApiProcesses)
        if (!$procs.Count) { 'Rpg.Api: stopped' } else {
            foreach ($p in $procs) {
                $proc = Get-Process -Id $p.ProcessId -ErrorAction SilentlyContinue
                [pscustomobject]@{ PID=$p.ProcessId; Name=$p.Name; RAM_MB=[math]::Round($proc.WorkingSet64/1MB,1); Started=$proc.StartTime }
            }
        }
        foreach ($file in @($db, "$db-wal")) { if (Test-Path $file) { $i=Get-Item $file; "{0}: {1} bytes" -f $i.FullName,$i.Length } else { "{0}: missing" -f $file } }
    }
    'health' { $response = Invoke-RestMethod "$BaseUrl/health"; $response | ConvertTo-Json -Depth 20 }
    'backup-db' {
        if (!(Test-Path $db)) { throw "Database not found: $db" }
        $destDir = Join-Path $root $BackupDir
        New-Item -ItemType Directory -Force -Path $destDir | Out-Null
        $dest = Join-Path $destDir ("rpg_server_{0}.db" -f (Get-Date -Format 'yyyyMMdd_HHmmss'))
        $sqliteCli = Get-Command sqlite3 -ErrorAction SilentlyContinue
        if ($sqliteCli) {
            $escaped = $dest.Replace("'", "''")
            & $sqliteCli.Source $db "VACUUM INTO '$escaped';"
            if ($LASTEXITCODE -ne 0) { throw "sqlite3 VACUUM INTO failed with exit code $LASTEXITCODE" }
        }
        elseif (@(Get-ApiProcesses).Count -gt 0) {
            if ([string]::IsNullOrWhiteSpace($AdminToken)) {
                throw "Refusing raw Copy-Item while Rpg.Api is running in WAL mode. Install sqlite3 CLI or pass -AdminToken after checkpointing/stopping."
            }
            Invoke-RestMethod -Method Post -Uri "$BaseUrl/api/v1/admin/db/checkpoint" -Headers @{ Authorization = "Bearer $AdminToken" } | Out-Null
            Copy-Item -LiteralPath $db -Destination $dest
            if (Test-Path "$db-wal") { Copy-Item -LiteralPath "$db-wal" -Destination "$dest-wal" }
        }
        else {
            # Server stopped: copy db plus any existing wal/shm companion files atomically.
            Copy-Item -LiteralPath $db -Destination $dest
            foreach ($suffix in @('-wal', '-shm')) {
                if (Test-Path "$db$suffix") { Copy-Item -LiteralPath "$db$suffix" -Destination "$dest$suffix" }
            }
        }
        Get-ChildItem -LiteralPath $destDir -Filter 'rpg_server_*.db' -File | Sort-Object LastWriteTime -Descending | Select-Object -Skip 10 | ForEach-Object {
            Remove-Item -Force $_.FullName -ErrorAction SilentlyContinue
            foreach ($suffix in @('-wal', '-shm')) { Remove-Item -Force "$($_.FullName)$suffix" -ErrorAction SilentlyContinue }
        }
        "Backup created safely: $dest"
    }
    'start' {
        if (@(Get-ApiProcesses).Count) { 'Rpg.Api is already running.'; break }
        Start-ApiProcess
        "Rpg.Api started ($Environment) at $BaseUrl."
    }
    'stop' {
        Stop-ApiGracefully
        'Rpg.Api stopped.'
    }
    'restart' {
        Stop-ApiGracefully
        Start-Sleep -Seconds 2
        Start-ApiProcess
        "Rpg.Api restarted ($Environment) at $BaseUrl."
    }
}
