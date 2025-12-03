# Direct MySQL Setup Script
# This script will find MySQL and execute the database setup

Write-Host "============================================" -ForegroundColor Cyan
Write-Host "ICT Inventory - MySQL Database Setup" -ForegroundColor Cyan
Write-Host "============================================" -ForegroundColor Cyan
Write-Host ""

# Find MySQL from running process
$mysqld = Get-Process -Name "mysqld" -ErrorAction SilentlyContinue | Select-Object -First 1

if ($mysqld) {
    Write-Host "✓ MySQL is running (PID: $($mysqld.Id))" -ForegroundColor Green
    $mysqlPath = Split-Path (Split-Path $mysqld.Path)
    $mysqlExe = Join-Path $mysqlPath "bin\mysql.exe"
    
    Write-Host "MySQL installation: $mysqlPath" -ForegroundColor Cyan
    
    if (Test-Path $mysqlExe) {
        Write-Host "✓ MySQL client found: $mysqlExe" -ForegroundColor Green
        Write-Host ""
        Write-Host "Executing database setup..." -ForegroundColor Yellow
        
        $sqlFile = Join-Path $PSScriptRoot "database_schema.sql"
        
        if (-not (Test-Path $sqlFile)) {
            Write-Host "✗ SQL file not found: $sqlFile" -ForegroundColor Red
            exit 1
        }
        
        Write-Host "SQL File: $sqlFile" -ForegroundColor Cyan
        Write-Host ""
        
        # Execute SQL script
        $sqlContent = Get-Content $sqlFile -Raw -Encoding UTF8
        $output = $sqlContent | & $mysqlExe -u root --default-character-set=utf8mb4 2>&1
        
        if ($LASTEXITCODE -eq 0 -or $output -match "already exists" -or $output.Count -eq 0) {
            Write-Host ""
            Write-Host "============================================" -ForegroundColor Green
            Write-Host "✓ DATABASE SETUP COMPLETED!" -ForegroundColor Green
            Write-Host "============================================" -ForegroundColor Green
            Write-Host ""
            
            # Verify database
            Write-Host "Verifying database..." -ForegroundColor Cyan
            $dbCheck = & $mysqlExe -u root -e "SHOW DATABASES LIKE 'ict_inventory_db';" 2>&1
            if ($dbCheck -match "ict_inventory_db") {
                Write-Host "✓ Database 'ict_inventory_db' exists" -ForegroundColor Green
            }
            
            # Verify tables
            Write-Host "Verifying tables..." -ForegroundColor Cyan
            $tables = & $mysqlExe -u root ict_inventory_db -e "SHOW TABLES;" 2>&1
            $tableCount = ($tables | Where-Object { $_ -match "^\|" -and $_ -notmatch "Tables_in" -and $_ -notmatch "^\+\-" }).Count
            
            if ($tableCount -gt 0) {
                Write-Host "✓ Found $tableCount tables in database" -ForegroundColor Green
                Write-Host ""
                Write-Host "Tables created:" -ForegroundColor Cyan
                $tables | Where-Object { $_ -match "^\|" -and $_ -notmatch "Tables_in" -and $_ -notmatch "^\+\-" } | ForEach-Object {
                    $tableName = ($_ -split '\|')[1].Trim()
                    if ($tableName) {
                        Write-Host "  - $tableName" -ForegroundColor White
                    }
                }
            }
            
            Write-Host ""
            Write-Host "============================================" -ForegroundColor Green
            Write-Host "Setup Complete!" -ForegroundColor Green
            Write-Host "============================================" -ForegroundColor Green
            Write-Host ""
            Write-Host "Database: ict_inventory_db" -ForegroundColor Cyan
            Write-Host "Host: localhost" -ForegroundColor Cyan
            Write-Host "Port: 3306" -ForegroundColor Cyan
            Write-Host "Username: root" -ForegroundColor Cyan
            Write-Host ""
        } else {
            Write-Host ""
            Write-Host "⚠ Setup completed with warnings:" -ForegroundColor Yellow
            Write-Host $output -ForegroundColor Yellow
            Write-Host ""
        }
    } else {
        Write-Host "✗ MySQL client not found at: $mysqlExe" -ForegroundColor Red
        Write-Host ""
        Write-Host "Please run the SQL script manually using phpMyAdmin:" -ForegroundColor Yellow
        Write-Host "  1. Open XAMPP Control Panel" -ForegroundColor White
        Write-Host "  2. Click 'Admin' button next to MySQL" -ForegroundColor White
        Write-Host "  3. Go to SQL tab" -ForegroundColor White
        Write-Host "  4. Copy-paste content of database_schema.sql" -ForegroundColor White
        Write-Host "  5. Click 'Go'" -ForegroundColor White
        exit 1
    }
} else {
    Write-Host "✗ MySQL is not running" -ForegroundColor Red
    Write-Host ""
    Write-Host "Please:" -ForegroundColor Yellow
    Write-Host "  1. Open XAMPP Control Panel" -ForegroundColor White
    Write-Host "  2. Start MySQL service" -ForegroundColor White
    Write-Host "  3. Run this script again" -ForegroundColor White
    exit 1
}


















