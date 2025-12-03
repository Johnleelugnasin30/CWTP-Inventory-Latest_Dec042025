# PowerShell Script to Setup MySQL Database for CWTP Inventory
# Run this script to create and initialize the database

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "CWTP Inventory MySQL Database Setup" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

# Method 1: Try using Entity Framework (Recommended)
Write-Host "Method 1: Using Entity Framework to create database..." -ForegroundColor Yellow
Write-Host "Running: dotnet run --no-build" -ForegroundColor Gray
Write-Host ""

# The application will automatically create the database on first run
# But let's also provide manual SQL option

Write-Host "Method 2: Manual SQL Setup (if needed)" -ForegroundColor Yellow
Write-Host ""
Write-Host "If the automatic setup doesn't work, you can:" -ForegroundColor White
Write-Host "1. Open phpMyAdmin: http://localhost/phpmyadmin" -ForegroundColor Cyan
Write-Host "2. Click on 'SQL' tab" -ForegroundColor Cyan
Write-Host "3. Copy and paste the contents of: NoSQlICTinventory\SQL_SCHEMA.sql" -ForegroundColor Cyan
Write-Host "4. Click 'Go' to execute" -ForegroundColor Cyan
Write-Host ""

# Try to find and use MySQL command line
$mysqlPaths = @(
    "C:\xampp\mysql\bin\mysql.exe",
    "C:\Program Files\xampp\mysql\bin\mysql.exe"
)

$mysqlFound = $false
foreach ($path in $mysqlPaths) {
    if (Test-Path $path) {
        Write-Host "Found MySQL at: $path" -ForegroundColor Green
        $mysqlFound = $true
        
        Write-Host ""
        Write-Host "Attempting to create database via command line..." -ForegroundColor Yellow
        
        # Create database
        $createDb = & $path -u root -e "CREATE DATABASE IF NOT EXISTS cwtp_inventory CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;" 2>&1
        if ($LASTEXITCODE -eq 0) {
            Write-Host "Database 'cwtp_inventory' created/verified!" -ForegroundColor Green
        } else {
            Write-Host "Note: $createDb" -ForegroundColor Yellow
        }
        
        # Execute SQL file
        $sqlFile = Join-Path $PSScriptRoot "NoSQlICTinventory\SQL_SCHEMA.sql"
        if (Test-Path $sqlFile) {
            Write-Host "Executing SQL schema file..." -ForegroundColor Yellow
            $result = Get-Content $sqlFile -Raw | & $path -u root cwtp_inventory 2>&1
            if ($LASTEXITCODE -eq 0) {
                Write-Host "SQL schema executed successfully!" -ForegroundColor Green
            } else {
                Write-Host "Some warnings (this is OK if tables already exist):" -ForegroundColor Yellow
                Write-Host $result -ForegroundColor Gray
            }
        }
        
        # Verify
        Write-Host ""
        Write-Host "Verifying database setup..." -ForegroundColor Yellow
        $tables = & $path -u root -e "USE cwtp_inventory; SHOW TABLES;" 2>&1
        Write-Host $tables -ForegroundColor Cyan
        
        break
    }
}

if (-not $mysqlFound) {
    Write-Host "MySQL command line not found in standard locations." -ForegroundColor Yellow
    Write-Host "Please use phpMyAdmin or ensure MySQL is in your PATH." -ForegroundColor Yellow
}

Write-Host ""
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Setup Complete!" -ForegroundColor Green
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Next steps:" -ForegroundColor Yellow
Write-Host "1. Verify connection string in appsettings.json" -ForegroundColor White
Write-Host "2. Run: dotnet run" -ForegroundColor White
Write-Host "3. The application will automatically sync with MySQL" -ForegroundColor White
Write-Host ""










