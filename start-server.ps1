param(
    [ValidateSet('start','stop','restart','status','health','backup-db')][string]$Action = 'start',
    [switch]$ApiOnly,
    [ValidateSet('Development','Production')][string]$Environment = 'Development',
    [string]$BaseUrl = 'http://localhost:5080',
    [string]$AdminToken = ''
)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$serverCtl = Join-Path $root 'tools\server-ctl.ps1'
$webDir = Join-Path $root 'web-client'
$webUrl = 'http://localhost:5174'

function Get-WebProcesses {
    Get-CimInstance Win32_Process -Filter "Name = 'node.exe'" | Where-Object {
        $_.CommandLine -match 'vite' -and (
            $_.CommandLine -like "*$webDir*" -or
            $_.CommandLine -like '*RPG*web-client*'
        )
    }
}

function Test-PortOpen {
    param([int]$Port)
    try {
        $client = New-Object System.Net.Sockets.TcpClient
        $async = $client.BeginConnect('127.0.0.1', $Port, $null, $null)
        $connected = $async.AsyncWaitHandle.WaitOne(300, $false) -and $client.Connected
        $client.Close()
        return $connected
    }
    catch {
        return $false
    }
}

function Start-WebClient {
    if (@(Get-WebProcesses).Count -gt 0 -or (Test-PortOpen -Port 5174)) {
        Write-Output "Web client is already running at $webUrl."
        return
    }
    $npmEntry = Get-Command npm.cmd -ErrorAction SilentlyContinue
    $npmCmd = if ($npmEntry) { $npmEntry.Source } else { 'npm' }
    Start-Process -FilePath $npmCmd -ArgumentList @('run','dev') -WorkingDirectory $webDir -WindowStyle Hidden
    Write-Output "Web client started at $webUrl."
}

function Stop-WebClient {
    $procs = @(Get-WebProcesses)
    foreach ($p in $procs) {
        try { Stop-Process -Id $p.ProcessId -Force -ErrorAction SilentlyContinue } catch { }
    }
    if ($procs.Count -gt 0) {
        Write-Output "Web client stopped ($($procs.Count) process(es))."
    }
}

$ctlParams = @{
    Action      = $Action
    BaseUrl     = $BaseUrl
    Environment = $Environment
}
if (-not [string]::IsNullOrWhiteSpace($AdminToken)) {
    $ctlParams.AdminToken = $AdminToken
}
if ($Action -in @('start','restart')) {
    $ctlParams.WaitReady = $true
}

& $serverCtl @ctlParams

switch ($Action) {
    'start' {
        if (-not $ApiOnly) { Start-WebClient }
        Write-Output "API:   $BaseUrl"
        if (-not $ApiOnly) {
            Write-Output "Web:   $webUrl"
            Write-Output "Admin: $webUrl/admin"
        }
    }
    'restart' {
        if (-not $ApiOnly) {
            Stop-WebClient
            Start-Sleep -Seconds 1
            Start-WebClient
        }
        Write-Output "API:   $BaseUrl"
        if (-not $ApiOnly) {
            Write-Output "Web:   $webUrl"
            Write-Output "Admin: $webUrl/admin"
        }
    }
    'stop' {
        if (-not $ApiOnly) { Stop-WebClient }
    }
    'status' {
        $webProcs = @(Get-WebProcesses)
        if ($webProcs.Count -gt 0 -or (Test-PortOpen -Port 5174)) {
            Write-Output "Web client: running ($webUrl)"
        }
        else {
            Write-Output 'Web client: stopped'
        }
    }
}
