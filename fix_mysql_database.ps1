# Fix MySQL Database Script for CWTP Inventory System
# This script will check and fix the cwtp_inventory database

Write-Host "=== CWTP Inventory MySQL Database Fix Script ===" -ForegroundColor Cyan
Write-Host ""

# Try to find XAMPP MySQL
$mysqlPaths = @(
    "C:\xampp\mysql\bin\mysql.exe",
    "C:\Program Files\xampp\mysql\bin\mysql.exe",
    "C:\xampp\mysql\bin\mysql.exe"
)

$mysqlPath = $null
foreach ($path in $mysqlPaths) {
    if (Test-Path $path) {
        $mysqlPath = $path
        Write-Host "Found MySQL at: $path" -ForegroundColor Green
        break
    }
}

if (-not $mysqlPath) {
    Write-Host "ERROR: MySQL not found in common XAMPP locations." -ForegroundColor Red
    Write-Host "Please ensure XAMPP MySQL is installed and running." -ForegroundColor Yellow
    Write-Host ""
    Write-Host "Trying to use 'mysql' command from PATH..." -ForegroundColor Yellow
    
    # Try to use mysql from PATH
    $mysqlCheck = Get-Command mysql -ErrorAction SilentlyContinue
    if ($mysqlCheck) {
        $mysqlPath = "mysql"
        Write-Host "Found MySQL in PATH: $($mysqlCheck.Source)" -ForegroundColor Green
    } else {
        Write-Host "ERROR: MySQL command not found in PATH." -ForegroundColor Red
        Write-Host "Please add XAMPP MySQL bin directory to your PATH or run this script from XAMPP directory." -ForegroundColor Yellow
        exit 1
    }
}

Write-Host ""
Write-Host "Checking MySQL connection..." -ForegroundColor Cyan

# Test MySQL connection
$testConnection = & $mysqlPath -u root -e "SELECT 1;" 2>&1
if ($LASTEXITCODE -ne 0) {
    Write-Host "ERROR: Cannot connect to MySQL." -ForegroundColor Red
    Write-Host "Error: $testConnection" -ForegroundColor Red
    Write-Host ""
    Write-Host "Please ensure:" -ForegroundColor Yellow
    Write-Host "1. XAMPP MySQL service is running" -ForegroundColor Yellow
    Write-Host "2. MySQL has no password (or update script with password)" -ForegroundColor Yellow
    exit 1
}

Write-Host "MySQL connection successful!" -ForegroundColor Green
Write-Host ""

# Read SQL schema file
$sqlFile = Join-Path $PSScriptRoot "NoSQlICTinventory\SQL_SCHEMA.sql"
if (-not (Test-Path $sqlFile)) {
    $sqlFile = Join-Path $PSScriptRoot "SQL_SCHEMA.sql"
}

if (-not (Test-Path $sqlFile)) {
    Write-Host "ERROR: SQL_SCHEMA.sql not found!" -ForegroundColor Red
    Write-Host "Looking for: $sqlFile" -ForegroundColor Yellow
    exit 1
}

Write-Host "Found SQL schema file: $sqlFile" -ForegroundColor Green
Write-Host ""

# Check if database exists
Write-Host "Checking if database 'cwtp_inventory' exists..." -ForegroundColor Cyan
$dbCheck = & $mysqlPath -u root -e "SHOW DATABASES LIKE 'cwtp_inventory';" 2>&1

if ($dbCheck -match "cwtp_inventory") {
    Write-Host "Database 'cwtp_inventory' exists." -ForegroundColor Green
} else {
    Write-Host "Database 'cwtp_inventory' does not exist. Creating..." -ForegroundColor Yellow
    & $mysqlPath -u root -e "CREATE DATABASE IF NOT EXISTS cwtp_inventory CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;" 2>&1
    if ($LASTEXITCODE -eq 0) {
        Write-Host "Database created successfully!" -ForegroundColor Green
    } else {
        Write-Host "ERROR: Failed to create database." -ForegroundColor Red
        exit 1
    }
}

Write-Host ""

# Check tables
Write-Host "Checking tables in database..." -ForegroundColor Cyan
$tables = & $mysqlPath -u root -e "USE cwtp_inventory; SHOW TABLES;" 2>&1

$expectedTables = @("Users", "Products", "BorrowRequests", "LoginHistory", "Categories", "AuditLogs")
$existingTables = $tables | Where-Object { $_ -match "^\|" -and $_ -notmatch "Tables_in" } | ForEach-Object { ($_ -split '\|')[1].Trim() }

Write-Host "Existing tables: $($existingTables -join ', ')" -ForegroundColor Cyan

# Check which tables are missing
$missingTables = $expectedTables | Where-Object { $existingTables -notcontains $_ }

if ($missingTables.Count -gt 0) {
    Write-Host "Missing tables: $($missingTables -join ', ')" -ForegroundColor Yellow
    Write-Host "Creating missing tables..." -ForegroundColor Cyan
} else {
    Write-Host "All required tables exist!" -ForegroundColor Green
}

Write-Host ""

# Execute SQL schema
Write-Host "Executing SQL schema to create/update tables..." -ForegroundColor Cyan
$sqlContent = Get-Content $sqlFile -Raw

# Split by semicolons and execute each statement
$statements = $sqlContent -split ';' | Where-Object { $_.Trim() -ne '' -and $_ -notmatch '^--' }

$successCount = 0
$errorCount = 0

foreach ($statement in $statements) {
    $stmt = $statement.Trim()
    if ($stmt -eq '' -or $stmt.StartsWith('--')) {
        continue
    }
    
    # Skip comments and empty lines
    if ($stmt.Length -lt 10) {
        continue
    }
    
    try {
        $result = & $mysqlPath -u root cwtp_inventory -e $stmt 2>&1
        if ($LASTEXITCODE -eq 0) {
            $successCount++
        } else {
            # Some errors are expected (like "table already exists")
            if ($result -match "already exists" -or $result -match "Duplicate") {
                # This is OK, table already exists
                $successCount++
            } else {
                Write-Host "Warning: $($result -join ' ')" -ForegroundColor Yellow
                $errorCount++
            }
        }
    } catch {
        Write-Host "Error executing statement: $_" -ForegroundColor Red
        $errorCount++
    }
}

Write-Host ""
Write-Host "=== Summary ===" -ForegroundColor Cyan
Write-Host "Successful operations: $successCount" -ForegroundColor Green
if ($errorCount -gt 0) {
    Write-Host "Warnings/Errors: $errorCount" -ForegroundColor Yellow
}

# Verify tables again
Write-Host ""
Write-Host "Verifying tables..." -ForegroundColor Cyan
$finalTables = & $mysqlPath -u root -e "USE cwtp_inventory; SHOW TABLES;" 2>&1
$finalTableList = $finalTables | Where-Object { $_ -match "^\|" -and $_ -notmatch "Tables_in" } | ForEach-Object { ($_ -split '\|')[1].Trim() }

Write-Host "Tables in database: $($finalTableList -join ', ')" -ForegroundColor Green

# Check record counts
Write-Host ""
Write-Host "Checking record counts..." -ForegroundColor Cyan
foreach ($table in $finalTableList) {
    $count = & $mysqlPath -u root -e "USE cwtp_inventory; SELECT COUNT(*) FROM $table;" 2>&1
    $countValue = ($count | Where-Object { $_ -match "^\|" -and $_ -notmatch "COUNT" } | Select-Object -First 1) -split '\|' | Where-Object { $_ -match '\d+' } | ForEach-Object { $_.Trim() }
    Write-Host "  $table : $countValue records" -ForegroundColor Cyan
}

Write-Host ""
Write-Host "=== Database Fix Complete ===" -ForegroundColor Green
Write-Host ""
Write-Host "Next steps:" -ForegroundColor Yellow
Write-Host "1. Verify your appsettings.json has correct connection string" -ForegroundColor White
Write-Host "2. Run your application: dotnet run" -ForegroundColor White
Write-Host "3. The application will now use MySQL database" -ForegroundColor White
Write-Host ""










