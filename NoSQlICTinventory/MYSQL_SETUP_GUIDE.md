# MySQL Database Setup Guide para sa ICT Inventory System

## Overview
Gumawa kami ng MySQL database schema para sa buong system. Ang script na ito ay gagawa ng lahat ng kailangan na tables at data structure.

## Prerequisites
1. **XAMPP** - Dapat naka-install at running
2. **MySQL Service** - Dapat running sa XAMPP Control Panel

## Quick Setup (Automated)

### Option 1: Gamit ang PowerShell Script (Recommended)

1. **I-open ang PowerShell** bilang Administrator
2. **Pumunta sa project directory:**
   ```powershell
   cd C:\Users\LEE\source\repos\NoSQlICTinventory\NoSQlICTinventory
   ```

3. **I-run ang setup script:**
   ```powershell
   .\setup_mysql_database.ps1
   ```

4. **Sundin ang prompts:**
   - Ilagay ang XAMPP path (kung hindi auto-detect)
   - Ilagay ang MySQL username (default: `root`)
   - Ilagay ang MySQL password (kung may password)

5. **Tapos na!** Ang database at lahat ng tables ay magiging ready na.

### Option 2: Manual Setup (gamit ang phpMyAdmin)

1. **I-open ang XAMPP Control Panel**
2. **I-start ang Apache at MySQL**
3. **I-click ang "Admin" button** sa MySQL row (magbubukas ng phpMyAdmin)
4. **I-click ang "SQL" tab**
5. **I-copy at i-paste ang buong content** ng `database_schema.sql`
6. **I-click ang "Go" button**

### Option 3: Gamit ang MySQL Command Line

1. **I-open ang Command Prompt o PowerShell**
2. **Pumunta sa XAMPP MySQL bin directory:**
   ```cmd
   cd C:\xampp\mysql\bin
   ```

3. **I-login sa MySQL:**
   ```cmd
   mysql.exe -u root -p
   ```
   (Kung walang password, tanggalin ang `-p`)

4. **I-run ang SQL script:**
   ```sql
   source C:\Users\LEE\source\repos\NoSQlICTinventory\NoSQlICTinventory\database_schema.sql
   ```

   O kaya:
   ```cmd
   mysql.exe -u root -p < "C:\Users\LEE\source\repos\NoSQlICTinventory\NoSQlICTinventory\database_schema.sql"
   ```

## Database Structure

### Tables Created:

1. **`users`** - User accounts
   - Id, Email, PasswordHash, Role, Status, CreatedAt, ApprovedAt, LastLoginAt, Nickname, ProfilePictureUrl

2. **`products`** - Inventory products
   - Id, Name, Description, Category, Quantity, ImageUrl, QrUrl, QrData, Status, LastUpdatedBy, LastUpdatedAt

3. **`borrowRequests`** - Borrowing requests
   - Id, ProductId, ProductName, UserId, UserEmail, Status, Reason, RequestedAt, ProcessedAt, ProcessedBy, RejectionReason

4. **`loginHistory`** - Login tracking
   - Id, UserId, Email, Timestamp, IpAddress

5. **`adminMessages`** - Messages from users to admin
   - Id, UserId, UserEmail, UserName, Subject, Message, Status, CreatedAt, ReadAt

6. **`auditLogs`** - System audit trail
   - Id, ActorId, ActionType, TargetCollection, TargetId, Diff (JSON), Timestamp

7. **`otpChallenges`** - OTP codes for login
   - Email (Primary Key), CodeHash, ExpiresAt, RememberFor30Days, CreatedAt

### Views Created:

1. **`vw_active_users`** - List of approved users
2. **`vw_pending_borrow_requests`** - Pending borrow requests with user and product details
3. **`vw_unread_admin_messages`** - Unread messages from users

## Connection Details

Pagkatapos ng setup, maaari mong gamitin ang database sa:

- **Host:** `localhost` o `127.0.0.1`
- **Port:** `3306` (default MySQL port)
- **Database:** `ict_inventory_db`
- **Username:** `root` (o kung ano ang username mo)
- **Password:** (kung may password ka)

## Verification

Para i-verify na successful ang setup:

1. **I-open ang phpMyAdmin** (http://localhost/phpmyadmin)
2. **I-check ang database** `ict_inventory_db` sa left sidebar
3. **Dapat makita mo ang 7 tables:**
   - users
   - products
   - borrowRequests
   - loginHistory
   - adminMessages
   - auditLogs
   - otpChallenges

## Troubleshooting

### Error: "Access denied for user 'root'@'localhost'"
- **Solution:** I-check ang MySQL password. Kung walang password, tanggalin ang `-p` sa command.

### Error: "MySQL service is not running"
- **Solution:** 
  1. I-open ang XAMPP Control Panel
  2. I-click ang "Start" button sa MySQL row
  3. Hintayin na maging green ang status

### Error: "Database already exists"
- **Solution:** OK lang ito. Ang script ay gumagamit ng `CREATE DATABASE IF NOT EXISTS`, kaya hindi mag-error.

### Error: "Table already exists"
- **Solution:** OK lang ito. Ang script ay gumagamit ng `CREATE TABLE IF NOT EXISTS`, kaya hindi mag-error.

### XAMPP not found
- **Solution:** 
  1. I-manual input ang XAMPP path sa PowerShell script
  2. O i-edit ang script at ilagay ang tamang path

## Next Steps

Pagkatapos ng database setup:

1. **I-configure ang application** para gamitin ang MySQL (kung gusto mong i-migrate mula sa Firebase)
2. **I-update ang connection string** sa `appsettings.json`
3. **I-test ang connection** sa application

## Notes

- Ang database schema ay compatible sa MySQL 5.7+ at MariaDB 10.2+
- Lahat ng tables ay gumagamit ng UTF8MB4 encoding para sa full Unicode support
- Foreign keys ay naka-set up para sa data integrity
- Indexes ay naka-set up para sa better performance


















