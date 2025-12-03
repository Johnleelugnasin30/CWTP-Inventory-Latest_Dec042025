# Quick MySQL Setup Guide

## ✅ Files Created

1. **`database_schema.sql`** - Complete database schema with all tables
2. **`setup_mysql_database.ps1`** - Automated setup script
3. **`MYSQL_SETUP_GUIDE.md`** - Detailed setup instructions

## 🚀 Quick Start (3 Options)

### Option 1: Automated PowerShell Script (Easiest)

```powershell
# Run this in PowerShell (as Administrator if needed)
.\setup_mysql_database.ps1
```

Sundin lang ang prompts!

### Option 2: phpMyAdmin (Visual - Recommended for beginners)

1. **I-open ang XAMPP Control Panel**
2. **I-start ang Apache at MySQL** (i-click ang "Start" buttons)
3. **I-click ang "Admin" button** sa MySQL row
   - Magbubukas ang phpMyAdmin sa browser (http://localhost/phpmyadmin)
4. **I-click ang "SQL" tab** sa top menu
5. **I-open ang file:** `database_schema.sql`
6. **I-copy ang buong content** (Ctrl+A, Ctrl+C)
7. **I-paste sa SQL textbox** (Ctrl+V)
8. **I-click ang "Go" button**
9. **Done!** ✓

### Option 3: MySQL Command Line

```cmd
# Open Command Prompt
cd C:\xampp\mysql\bin

# Run SQL script (no password)
mysql.exe -u root < "C:\Users\LEE\source\repos\NoSQlICTinventory\NoSQlICTinventory\database_schema.sql"

# OR with password
mysql.exe -u root -p < "C:\Users\LEE\source\repos\NoSQlICTinventory\NoSQlICTinventory\database_schema.sql"
```

## 📊 Database Structure

**Database Name:** `ict_inventory_db`

**Tables Created:**
- ✅ `users` - User accounts (admin, editor, user)
- ✅ `products` - Inventory items
- ✅ `borrowRequests` - Borrowing requests
- ✅ `loginHistory` - Login tracking
- ✅ `adminMessages` - User messages to admin
- ✅ `auditLogs` - System audit trail
- ✅ `otpChallenges` - OTP codes for login

**Views Created:**
- ✅ `vw_active_users` - Approved users
- ✅ `vw_pending_borrow_requests` - Pending requests
- ✅ `vw_unread_admin_messages` - Unread messages

## 🔍 Verify Setup

1. **I-open ang phpMyAdmin** (http://localhost/phpmyadmin)
2. **I-click ang `ict_inventory_db`** sa left sidebar
3. **Dapat makita mo ang 7 tables** sa list

## ⚙️ Connection Details

```
Host: localhost
Port: 3306
Database: ict_inventory_db
Username: root
Password: (empty by default, or your XAMPP MySQL password)
```

## ❓ Troubleshooting

### "MySQL service is not running"
→ I-start ang MySQL sa XAMPP Control Panel

### "Access denied"
→ I-check ang username/password. Default: `root` with no password

### "Database already exists"
→ OK lang! Ang script ay safe to run multiple times

### "XAMPP not found"
→ I-manual input ang path sa PowerShell script, o gamitin ang phpMyAdmin method

## 📝 Next Steps

Pagkatapos ng database setup, maaari mong:
1. I-connect ang application sa MySQL (kung gusto mong i-migrate mula sa Firebase)
2. I-test ang database connection
3. I-import ang existing data (kung mayroon)

---

**Note:** Ang current system ay gumagamit ng Firebase. Ang MySQL setup na ito ay para sa backup, migration, o dual-database setup.


















