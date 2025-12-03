# ============================================
# ICT Inventory System - MySQL Database Setup Script
# ============================================
# This script will help you set up the MySQL database in XAMPP

Write-Host "============================================" -ForegroundColor Cyan
Write-Host "ICT Inventory System - MySQL Setup" -ForegroundColor Cyan
Write-Host "============================================" -ForegroundColor Cyan
Write-Host ""

# Find XAMPP installation
$xamppPaths = @(
    "C:\xampp",
    "D:\xampp",
    "C:\Program Files\xampp",
    "D:\Program Files\xampp",
    "$env:ProgramFiles\xampp",
    "$env:ProgramFiles(x86)\xampp"
)

$xamppPath = $null
$mysqlExe = $null

# First, try to find mysql.exe in common XAMPP locations
foreach ($path in $xamppPaths) {
    if (Test-Path $path) {
        $mysqlPath = Join-Path $path "mysql\bin\mysql.exe"
        if (Test-Path $mysqlPath) {
            $xamppPath = $path
            $mysqlExe = $mysqlPath
            Write-Host "✓ Found XAMPP at: $xamppPath" -ForegroundColor Green
            break
        }
    }
}

# If not found, search recursively
if (-not $mysqlExe) {
    Write-Host "Searching for MySQL in XAMPP..." -ForegroundColor Yellow
    foreach ($path in $xamppPaths) {
        if (Test-Path $path) {
            $found = Get-ChildItem -Path $path -Recurse -Filter "mysql.exe" -ErrorAction SilentlyContinue | Select-Object -First 1
            if ($found) {
                $xamppPath = $found.Directory.Parent.Parent.FullName
                $mysqlExe = $found.FullName
                Write-Host "✓ Found MySQL at: $mysqlExe" -ForegroundColor Green
                break
            }
        }
    }
}

if (-not $xamppPath) {
    Write-Host "✗ XAMPP not found in common locations." -ForegroundColor Red
    Write-Host ""
    Write-Host "Please enter your XAMPP installation path:" -ForegroundColor Yellow
    $xamppPath = Read-Host "XAMPP Path (e.g., C:\xampp)"
    
    if (-not (Test-Path $xamppPath)) {
        Write-Host "✗ Invalid path. Exiting." -ForegroundColor Red
        exit 1
    }
    
    # Try to find mysql.exe in the provided path
    $found = Get-ChildItem -Path $xamppPath -Recurse -Filter "mysql.exe" -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($found) {
        $mysqlExe = $found.FullName
        Write-Host "✓ Found MySQL at: $mysqlExe" -ForegroundColor Green
    } else {
        $mysqlExe = Join-Path $xamppPath "mysql\bin\mysql.exe"
    }
}

if (-not $mysqlExe) {
    $mysqlExe = Join-Path $xamppPath "mysql\bin\mysql.exe"
}

if (-not (Test-Path $mysqlExe)) {
    Write-Host "✗ MySQL not found at: $mysqlExe" -ForegroundColor Red
    Write-Host "Please make sure XAMPP MySQL is installed and running." -ForegroundColor Yellow
    Write-Host ""
    Write-Host "Alternative: You can manually run the SQL script using phpMyAdmin:" -ForegroundColor Cyan
    Write-Host "  1. Open XAMPP Control Panel" -ForegroundColor White
    Write-Host "  2. Start Apache and MySQL" -ForegroundColor White
    Write-Host "  3. Click 'Admin' button next to MySQL" -ForegroundColor White
    Write-Host "  4. Go to SQL tab and paste the content of database_schema.sql" -ForegroundColor White
    Write-Host ""
    exit 1
}

Write-Host ""
Write-Host "MySQL Configuration:" -ForegroundColor Cyan
Write-Host "===================" -ForegroundColor Cyan

# Get MySQL credentials
$mysqlUser = Read-Host "MySQL Username (default: root)" 
if ([string]::IsNullOrWhiteSpace($mysqlUser)) {
    $mysqlUser = "root"
}

$mysqlPassword = Read-Host "MySQL Password (default: empty)" -AsSecureString
$mysqlPasswordPlain = [Runtime.InteropServices.Marshal]::PtrToStringAuto(
    [Runtime.InteropServices.Marshal]::SecureStringToBSTR($mysqlPassword)
)

# Check if MySQL service is running
Write-Host ""
Write-Host "Checking MySQL service..." -ForegroundColor Yellow
$mysqlService = Get-Service -Name "MySQL*" -ErrorAction SilentlyContinue
if ($mysqlService) {
    if ($mysqlService.Status -eq "Running") {
        Write-Host "✓ MySQL service is running" -ForegroundColor Green
    } else {
        Write-Host "⚠ MySQL service is not running. Attempting to start..." -ForegroundColor Yellow
        try {
            Start-Service -Name $mysqlService.Name -ErrorAction Stop
            Write-Host "✓ MySQL service started" -ForegroundColor Green
            Start-Sleep -Seconds 2
        } catch {
            Write-Host "✗ Failed to start MySQL service. Please start it manually from XAMPP Control Panel." -ForegroundColor Red
            exit 1
        }
    }
} else {
    Write-Host "⚠ MySQL service not found. Make sure XAMPP MySQL is running." -ForegroundColor Yellow
    Write-Host "  You can start it from XAMPP Control Panel." -ForegroundColor Yellow
}

# Get SQL script path
$scriptPath = Join-Path $PSScriptRoot "database_schema.sql"
if (-not (Test-Path $scriptPath)) {
    Write-Host "✗ SQL script not found at: $scriptPath" -ForegroundColor Red
    exit 1
}

Write-Host ""
Write-Host "Creating database and tables..." -ForegroundColor Yellow
Write-Host ""

# Build MySQL command
$mysqlArgs = @()
if (-not [string]::IsNullOrWhiteSpace($mysqlPasswordPlain)) {
    $mysqlArgs += "-p$mysqlPasswordPlain"
}
$mysqlArgs += "-u$mysqlUser"

# Execute SQL script
try {
    $sqlContent = Get-Content $scriptPath -Raw -Encoding UTF8
    $sqlContent | & $mysqlExe $mysqlArgs 2>&1
    
    if ($LASTEXITCODE -eq 0) {
        Write-Host ""
        Write-Host "============================================" -ForegroundColor Green
        Write-Host "✓ Database setup completed successfully!" -ForegroundColor Green
        Write-Host "============================================" -ForegroundColor Green
        Write-Host ""
        Write-Host "Database Name: ict_inventory_db" -ForegroundColor Cyan
        Write-Host "Tables Created:" -ForegroundColor Cyan
        Write-Host "  - users" -ForegroundColor White
        Write-Host "  - products" -ForegroundColor White
        Write-Host "  - borrowRequests" -ForegroundColor White
        Write-Host "  - loginHistory" -ForegroundColor White
        Write-Host "  - adminMessages" -ForegroundColor White
        Write-Host "  - auditLogs" -ForegroundColor White
        Write-Host "  - otpChallenges" -ForegroundColor White
        Write-Host ""
        Write-Host "You can now connect to the database using:" -ForegroundColor Yellow
        Write-Host "  Host: localhost" -ForegroundColor White
        Write-Host "  Database: ict_inventory_db" -ForegroundColor White
        Write-Host "  Username: $mysqlUser" -ForegroundColor White
        Write-Host ""
    } else {
        Write-Host ""
        Write-Host "✗ Database setup failed. Please check the error messages above." -ForegroundColor Red
        Write-Host ""
        Write-Host "Common issues:" -ForegroundColor Yellow
        Write-Host "  1. MySQL service is not running" -ForegroundColor White
        Write-Host "  2. Incorrect username or password" -ForegroundColor White
        Write-Host "  3. Database already exists (this is OK, tables will be created)" -ForegroundColor White
        Write-Host ""
        exit 1
    }
} catch {
    Write-Host ""
    Write-Host "✗ Error executing SQL script: $_" -ForegroundColor Red
    Write-Host ""
    exit 1
}

Write-Host "Setup complete!" -ForegroundColor Green

