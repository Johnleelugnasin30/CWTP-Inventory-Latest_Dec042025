# MySQL Database Setup Guide
## XAMPP MySQL Configuration for CWTP Asset Inventory System

## Overview
This system now supports **dual database architecture**:
- **MySQL (XAMPP)**: Primary database for structured data (Users, Products, Borrow Requests, Login History)
- **Firebase Firestore**: Secondary database for real-time features and backup

---

## Prerequisites

1. **XAMPP installed** on your system
2. **MySQL service running** in XAMPP Control Panel
3. **phpMyAdmin access** (optional, for manual database management)

---

## Step 1: Start XAMPP MySQL

1. Open **XAMPP Control Panel**
2. Click **Start** button next to **MySQL**
3. Wait until MySQL status shows **Running** (green)

---

## Step 2: Create Database

### Option A: Using SQL Script (Recommended)

1. Open **phpMyAdmin** (http://localhost/phpmyadmin)
2. Click on **SQL** tab
3. Copy and paste the contents of `SQL_SCHEMA.sql`
4. Click **Go** to execute
5. Database `cwtp_inventory` will be created with all tables

### Option B: Using Command Line

1. Open **Command Prompt** or **Terminal**
2. Navigate to XAMPP MySQL bin directory:
   ```bash
   cd C:\xampp\mysql\bin
   ```
3. Login to MySQL:
   ```bash
   mysql -u root -p
   ```
   (Press Enter if no password is set)
4. Run the SQL script:
   ```sql
   source C:\Users\LEE\source\repos\NoSQlICTinventory\NoSQlICTinventory\SQL_SCHEMA.sql
   ```
   Or manually:
   ```sql
   CREATE DATABASE cwtp_inventory;
   USE cwtp_inventory;
   -- Then copy-paste SQL_SCHEMA.sql content
   ```

---

## Step 3: Configure Connection String

### Update appsettings.json

Open `appsettings.json` and verify the connection string:

```json
{
  "ConnectionStrings": {
    "MySqlConnection": "Server=localhost;Port=3306;Database=cwtp_inventory;User=root;Password=;CharSet=utf8mb4;"
  },
  "Database": {
    "UseMySql": true,
    "UseFirestore": true,
    "MySqlPrimary": false
  }
}
```

### Connection String Parameters:

- **Server**: `localhost` (or `127.0.0.1`)
- **Port**: `3306` (default MySQL port)
- **Database**: `cwtp_inventory`
- **User**: `root` (default XAMPP user)
- **Password**: Leave empty if no password is set, or use your MySQL password
- **CharSet**: `utf8mb4` (supports emojis and special characters)

### If MySQL has a password:

```json
"MySqlConnection": "Server=localhost;Port=3306;Database=cwtp_inventory;User=root;Password=yourpassword;CharSet=utf8mb4;"
```

---

## Step 4: Verify Database Configuration

### Check appsettings.json Settings:

```json
"Database": {
  "UseMySql": true,        // Enable MySQL
  "UseFirestore": true,     // Keep Firestore enabled
  "MySqlPrimary": false     // Use Firestore as primary (can be changed)
}
```

### Database Usage Strategy:

- **UseMySql: true** - Enables MySQL database
- **UseFirestore: true** - Keeps Firestore for real-time features
- **MySqlPrimary: false** - Firestore is primary, MySQL is secondary (for now)

---

## Step 5: Test the Connection

1. **Build the project**:
   ```bash
   dotnet build
   ```

2. **Run the application**:
   ```bash
   dotnet run
   ```

3. **Check console output**:
   - You should see: `[MySQL] Database connection established and tables created.`
   - If there's an error, check the connection string and MySQL service status

---

## Step 6: Verify Tables Created

### Using phpMyAdmin:

1. Go to http://localhost/phpmyadmin
2. Select `cwtp_inventory` database
3. You should see these tables:
   - `Users`
   - `Products`
   - `BorrowRequests`
   - `LoginHistory`
   - `Categories`
   - `AuditLogs`

### Using Command Line:

```sql
USE cwtp_inventory;
SHOW TABLES;
```

---

## Database Tables Overview

### 1. Users
- Stores user accounts (regular users, admins, editors)
- Default admin user: `admin` / `admin123`
- Default useradmin: `useradmin` / `admin123`

### 2. Products
- Stores inventory products
- Includes QR codes, categories, quantities

### 3. BorrowRequests
- Stores all borrowing transactions
- Links to Users and Products via foreign keys

### 4. LoginHistory
- Tracks user login/logout for security
- Records IP addresses and timestamps

### 5. Categories
- Stores product categories
- Default categories: Laptop, Desktop, Camera, Other

### 6. AuditLogs
- Tracks all system actions
- For security and compliance

---

## Troubleshooting

### Error: "Cannot connect to MySQL server"

**Solution:**
1. Check if XAMPP MySQL is running
2. Verify port 3306 is not blocked
3. Check connection string in appsettings.json

### Error: "Access denied for user 'root'@'localhost'"

**Solution:**
1. Check if MySQL has a password
2. Update connection string with correct password
3. Or reset MySQL password in XAMPP

### Error: "Unknown database 'cwtp_inventory'"

**Solution:**
1. Run `SQL_SCHEMA.sql` to create database
2. Or manually create database:
   ```sql
   CREATE DATABASE cwtp_inventory;
   ```

### Error: "Table already exists"

**Solution:**
- This is normal if database was already created
- The script uses `CREATE TABLE IF NOT EXISTS` to prevent errors

---

## Dual Database Architecture

### Current Implementation:

- **MySQL**: Stores structured relational data
- **Firestore**: Stores real-time data and serves as backup

### Data Synchronization:

Currently, the system can use both databases:
- Services can read from MySQL for structured queries
- Services can write to Firestore for real-time features
- Future: Implement data sync between both databases

### Migration Strategy:

1. **Phase 1** (Current): Both databases active, Firestore primary
2. **Phase 2** (Future): MySQL becomes primary, Firestore for real-time
3. **Phase 3** (Future): Full data synchronization

---

## Configuration Options

### Use MySQL Only:

```json
"Database": {
  "UseMySql": true,
  "UseFirestore": false,
  "MySqlPrimary": true
}
```

### Use Firestore Only:

```json
"Database": {
  "UseMySql": false,
  "UseFirestore": true,
  "MySqlPrimary": false
}
```

### Use Both (Current):

```json
"Database": {
  "UseMySql": true,
  "UseFirestore": true,
  "MySqlPrimary": false
}
```

---

## Backup and Restore

### Backup MySQL Database:

```bash
mysqldump -u root -p cwtp_inventory > backup.sql
```

### Restore MySQL Database:

```bash
mysql -u root -p cwtp_inventory < backup.sql
```

---

## Security Recommendations

1. **Change default MySQL root password**
2. **Create dedicated database user** (not root)
3. **Limit database user permissions**
4. **Use connection string encryption** in production
5. **Enable MySQL SSL** for remote connections

---

## Next Steps

1. ✅ Database created and configured
2. ✅ Connection string updated
3. ✅ Application tested
4. ⏭️ Update services to use MySQL (if needed)
5. ⏭️ Implement data synchronization (optional)

---

**Document Version**: 1.0  
**Last Updated**: 2024  
**System**: CWTP Asset Inventory Management System  
**Database**: MySQL 8.0+ (XAMPP)










