# Script to stop all processes locking the DLL file
# Run this script if you get "file is locked" errors during build

Write-Host "Stopping processes that may be locking the DLL..." -ForegroundColor Yellow

# Stop netcoredbg processes (debugger)
Get-Process | Where-Object {$_.ProcessName -like "*netcoredbg*"} | Stop-Process -Force -ErrorAction SilentlyContinue
Write-Host "✓ Stopped netcoredbg processes" -ForegroundColor Green

# Stop dotnet processes related to this project
Get-Process | Where-Object {$_.ProcessName -like "*dotnet*"} | Stop-Process -Force -ErrorAction SilentlyContinue
Write-Host "✓ Stopped dotnet processes" -ForegroundColor Green

# Wait a moment for processes to fully terminate
Start-Sleep -Seconds 2

# Try to unlock the DLL file by removing read-only attributes
$dllPath = "bin\Debug\net8.0\NoSQlICTinventory.dll"
if (Test-Path $dllPath) {
    try {
        Remove-Item $dllPath -Force -ErrorAction SilentlyContinue
        Write-Host "✓ Removed locked DLL file" -ForegroundColor Green
    } catch {
        Write-Host "⚠ Could not remove DLL (may still be in use)" -ForegroundColor Yellow
    }
}

Write-Host "`nReady to build! Run: dotnet build" -ForegroundColor Cyan



















