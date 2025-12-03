# Fix Build Script - Run this AFTER stopping the application in Visual Studio (Shift+F5)
# Or close Visual Studio completely

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "  NoSQlICTinventory Build Fix Script" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

# Step 1: Kill all related processes
Write-Host "[1/4] Stopping all NoSQlICTinventory processes..." -ForegroundColor Yellow
Get-Process | Where-Object {
    $_.ProcessName -like "*NoSQlICTinventory*" -or
    ($_.ProcessName -eq "dotnet" -and $_.Path -like "*NoSQlICTinventory*")
} | ForEach-Object {
    Write-Host "  Killing: $($_.ProcessName) (PID: $($_.Id))" -ForegroundColor Gray
    Stop-Process -Id $_.Id -Force -ErrorAction SilentlyContinue
}
Start-Sleep -Seconds 2

# Step 2: Clean build artifacts
Write-Host "[2/4] Cleaning build artifacts..." -ForegroundColor Yellow
Set-Location "$PSScriptRoot"
if (Test-Path "bin") {
    Remove-Item -Path "bin" -Recurse -Force -ErrorAction SilentlyContinue
    Write-Host "  ✓ Removed bin folder" -ForegroundColor Green
}
if (Test-Path "obj") {
    Remove-Item -Path "obj" -Recurse -Force -ErrorAction SilentlyContinue
    Write-Host "  ✓ Removed obj folder" -ForegroundColor Green
}

# Step 3: Clean project
Write-Host "[3/4] Running dotnet clean..." -ForegroundColor Yellow
dotnet clean | Out-Null
Write-Host "  ✓ Clean complete" -ForegroundColor Green

# Step 4: Build project
Write-Host "[4/4] Building project..." -ForegroundColor Yellow
$buildOutput = dotnet build 2>&1
$exitCode = $LASTEXITCODE

if ($exitCode -eq 0) {
    Write-Host ""
    Write-Host "========================================" -ForegroundColor Green
    Write-Host "  ✅ BUILD SUCCESSFUL!" -ForegroundColor Green
    Write-Host "========================================" -ForegroundColor Green
    Write-Host ""
    Write-Host "You can now run the application with: dotnet run" -ForegroundColor Cyan
} else {
    Write-Host ""
    Write-Host "========================================" -ForegroundColor Red
    Write-Host "  ❌ BUILD FAILED" -ForegroundColor Red
    Write-Host "========================================" -ForegroundColor Red
    Write-Host ""
    
    $codeErrors = $buildOutput | Select-String -Pattern "error CS[0-9]" | Select-Object -First 5
    $fileLockErrors = $buildOutput | Select-String -Pattern "MSB302[0-9]|file.*locked"
    
    if ($fileLockErrors) {
        Write-Host "⚠️  File lock error detected!" -ForegroundColor Yellow
        Write-Host "   The application is still running." -ForegroundColor Yellow
        Write-Host "   Please:" -ForegroundColor Yellow
        Write-Host "   1. Stop the app in Visual Studio (Shift+F5)" -ForegroundColor Yellow
        Write-Host "   2. Or close Visual Studio completely" -ForegroundColor Yellow
        Write-Host "   3. Or kill the process in Task Manager" -ForegroundColor Yellow
        Write-Host "   4. Then run this script again" -ForegroundColor Yellow
    }
    
    if ($codeErrors) {
        Write-Host ""
        Write-Host "Code errors found:" -ForegroundColor Red
        $codeErrors | ForEach-Object { Write-Host "  $_" -ForegroundColor Red }
    }
}

Write-Host ""

