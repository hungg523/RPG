param(
    [ValidateSet('status','health','start','stop','restart','backup-db')][string]$Action = 'status',
    [string]$BaseUrl = 'http://localhost:5080',
    [string]$DbPath = 'src/Rpg.Api/rpg_server.db',
    [string]$BackupDir = 'backups/db'
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$db = Join-Path $root $DbPath
$project = Join-Path $root 'src/Rpg.Api'

function Get-ApiProcesses {
    Get-CimInstance Win32_Process -Filter "Name = 'dotnet.exe'" | Where-Object { $_.CommandLine -like '*Rpg.Api*' -or $_.CommandLine -like '*src/Rpg.Api*' }
}
switch ($Action) {
    'status' {
        $procs = @(Get-ApiProcesses)
        if (!$procs.Count) { 'Rpg.Api: stopped' } else { foreach ($p in $procs) { $proc = Get-Process -Id $p.ProcessId -ErrorAction SilentlyContinue; [pscustomobject]@{ PID=$p.ProcessId; RAM_MB=[math]::Round($proc.WorkingSet64/1MB,1); Started=$proc.StartTime } } }
        foreach ($file in @($db, "$db-wal")) { if (Test-Path $file) { $i=Get-Item $file; "{0}: {1} bytes" -f $i.FullName,$i.Length } else { "{0}: missing" -f $file } }
    }
    'health' { $response = Invoke-RestMethod "$BaseUrl/health"; $response | ConvertTo-Json -Depth 20 }
    'backup-db' {
        if (!(Test-Path $db)) { throw "Database not found: $db" }
        $destDir=Join-Path $root $BackupDir; New-Item -ItemType Directory -Force -Path $destDir | Out-Null
        $dest=Join-Path $destDir ("rpg_server_{0}.db" -f (Get-Date -Format 'yyyyMMdd_HHmmss'))
        Copy-Item -LiteralPath $db -Destination $dest
        Get-ChildItem -LiteralPath $destDir -Filter 'rpg_server_*.db' -File | Sort-Object LastWriteTime -Descending | Select-Object -Skip 10 | Remove-Item -Force
        "Backup created: $dest"
    }
    'start' {
        if (@(Get-ApiProcesses).Count) { 'Rpg.Api is already running.'; break }
        Start-Process dotnet -ArgumentList @('run','--project',$project) -WorkingDirectory $root -WindowStyle Hidden
        'Rpg.Api started.'
    }
    'stop' {
        foreach ($p in @(Get-ApiProcesses)) { Stop-Process -Id $p.ProcessId -ErrorAction SilentlyContinue }
        'Rpg.Api stopped.'
    }
    'restart' {
        foreach ($p in @(Get-ApiProcesses)) { Stop-Process -Id $p.ProcessId -ErrorAction SilentlyContinue }
        Start-Sleep -Seconds 2
        Start-Process dotnet -ArgumentList @('run','--project',$project) -WorkingDirectory $root -WindowStyle Hidden
        'Rpg.Api restarted.'
    }
}
