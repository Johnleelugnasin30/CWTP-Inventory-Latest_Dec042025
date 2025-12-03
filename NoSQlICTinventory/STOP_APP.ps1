# Script to stop all NoSQlICTinventory processes
# Run this if you get file lock errors during build

Write-Host "Stopping NoSQlICTinventory processes..." -ForegroundColor Cyan

# Stop by process name
Get-Process | Where-Object {$_.ProcessName -like "*NoSQlICTinventory*"} | ForEach-Object {
    Write-Host "Stopping: $($_.ProcessName) (PID: $($_.Id))" -ForegroundColor Yellow
    Stop-Process -Id $_.Id -Force -ErrorAction SilentlyContinue
}

# Stop processes using port 5062
$pids = Get-NetTCPConnection -LocalPort 5062 -ErrorAction SilentlyContinue | Select-Object -ExpandProperty OwningProcess -Unique
if ($pids) {
    foreach ($pid in $pids) {
        $proc = Get-Process -Id $pid -ErrorAction SilentlyContinue
        if ($proc) {
            Write-Host "Stopping process on port 5062: $($proc.ProcessName) (PID: $pid)" -ForegroundColor Yellow
            Stop-Process -Id $pid -Force -ErrorAction SilentlyContinue
        }
    }
}

# Force kill using taskkill
Get-Process | Where-Object {$_.ProcessName -eq "NoSQlICTinventory"} | ForEach-Object {
    taskkill /F /PID $_.Id /T 2>&1 | Out-Null
}

Start-Sleep -Seconds 2

# Verify
$remaining = Get-Process | Where-Object {$_.ProcessName -eq "NoSQlICTinventory"}
if ($remaining) {
    Write-Host "⚠️ Warning: Some processes may still be running" -ForegroundColor Yellow
    $remaining | ForEach-Object { Write-Host "  - $($_.ProcessName) (PID: $($_.Id))" -ForegroundColor Yellow }
} else {
    Write-Host "✅ All processes stopped successfully!" -ForegroundColor Green
    Write-Host "You can now build the project." -ForegroundColor Green
}

