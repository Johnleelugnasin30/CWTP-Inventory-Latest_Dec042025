@echo off
echo ========================================
echo CWTP Inventory MySQL Database Fix
echo ========================================
echo.

REM Check if XAMPP MySQL exists
set MYSQL_PATH=C:\xampp\mysql\bin\mysql.exe

if not exist "%MYSQL_PATH%" (
    echo ERROR: MySQL not found at %MYSQL_PATH%
    echo Please ensure XAMPP is installed and MySQL is running.
    pause
    exit /b 1
)

echo Found MySQL at: %MYSQL_PATH%
echo.

REM Test connection
echo Testing MySQL connection...
"%MYSQL_PATH%" -u root -e "SELECT 1;" >nul 2>&1
if errorlevel 1 (
    echo ERROR: Cannot connect to MySQL.
    echo Please ensure:
    echo 1. XAMPP MySQL service is running
    echo 2. MySQL has no password (or update script)
    pause
    exit /b 1
)

echo MySQL connection successful!
echo.

REM Create database
echo Creating database 'cwtp_inventory'...
"%MYSQL_PATH%" -u root -e "CREATE DATABASE IF NOT EXISTS cwtp_inventory CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;"
if errorlevel 1 (
    echo ERROR: Failed to create database.
    pause
    exit /b 1
)
echo Database created/verified!
echo.

REM Execute SQL schema
echo Executing SQL schema to create tables...
"%MYSQL_PATH%" -u root cwtp_inventory < "NoSQlICTinventory\SQL_SCHEMA.sql"
if errorlevel 1 (
    echo WARNING: Some SQL statements may have failed (this is OK if tables already exist).
) else (
    echo SQL schema executed successfully!
)

echo.

REM Verify tables
echo Verifying tables...
"%MYSQL_PATH%" -u root -e "USE cwtp_inventory; SHOW TABLES;"
echo.

REM Check record counts
echo Checking record counts...
"%MYSQL_PATH%" -u root -e "USE cwtp_inventory; SELECT 'Users' as TableName, COUNT(*) as Count FROM Users UNION ALL SELECT 'Products', COUNT(*) FROM Products UNION ALL SELECT 'BorrowRequests', COUNT(*) FROM BorrowRequests UNION ALL SELECT 'LoginHistory', COUNT(*) FROM LoginHistory UNION ALL SELECT 'Categories', COUNT(*) FROM Categories;"
echo.

echo ========================================
echo Database Fix Complete!
echo ========================================
echo.
echo Next steps:
echo 1. Verify appsettings.json has correct connection string
echo 2. Run your application: dotnet run
echo.
pause










