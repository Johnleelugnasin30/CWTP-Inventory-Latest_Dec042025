# Quick MySQL Database Fix Guide
## Fix cwtp_inventory Database Recognition Issue

## Problem
Your data is not being recognized by the MySQL database `cwtp_inventory`.

## Solution Options

### ✅ Option 1: Use phpMyAdmin (Easiest - Recommended)

1. **Start XAMPP MySQL**
   - Open XAMPP Control Panel
   - Click **Start** next to MySQL
   - Wait until it shows **Running** (green)

2. **Open phpMyAdmin**
   - Go to: http://localhost/phpmyadmin
   - Or click **Admin** button next to MySQL in XAMPP

3. **Create Database**
   - Click on **SQL** tab at the top
   - Copy the ENTIRE contents of `NoSQlICTinventory\SQL_SCHEMA.sql`
   - Paste into the SQL text area
   - Click **Go** button
   - You should see: "6 rows affected" or similar success messages

4. **Verify Database**
   - Click on `cwtp_inventory` database in the left sidebar
   - You should see 6 tables:
     - Users
     - Products
     - BorrowRequests
     - LoginHistory
     - Categories
     - AuditLogs

### ✅ Option 2: Run the Application (Automatic)

The application will automatically create the database when you run it:

```bash
dotnet run
```

Look for this message in the console:
```
[MySQL] Database connection established and tables created.
```

### ✅ Option 3: Use Command Prompt (If MySQL is in PATH)

1. Open **Command Prompt** (not PowerShell)
2. Navigate to your project:
   ```cmd
   cd C:\Users\LEE\source\repos\NoSQlICTinventory
   ```
3. Run MySQL:
   ```cmd
   mysql -u root -p
   ```
   (Press Enter if no password)
4. Execute SQL:
   ```sql
   source NoSQlICTinventory\SQL_SCHEMA.sql
   ```
   Or copy-paste the SQL content directly

---

## Verify Database is Working

### Check Tables Exist:
```sql
USE cwtp_inventory;
SHOW TABLES;
```

Should show:
- Users
- Products
- BorrowRequests
- LoginHistory
- Categories
- AuditLogs

### Check Default Data:
```sql
SELECT * FROM Users;
SELECT * FROM Categories;
```

Should show:
- Admin user (email: admin)
- Useradmin user (email: useradmin)
- 4 default categories (Laptop, Desktop, Camera, Other)

---

## If Database Still Not Recognized

### Check Connection String

Open `appsettings.json` and verify:

```json
{
  "ConnectionStrings": {
    "MySqlConnection": "Server=localhost;Port=3306;Database=cwtp_inventory;User=root;Password=;CharSet=utf8mb4;"
  },
  "Database": {
    "UseMySql": true,
    "UseFirestore": true
  }
}
```

**Important**: 
- If MySQL has a password, add it: `Password=yourpassword;`
- Port should be `3306` (default)
- Database name must be exactly: `cwtp_inventory`

### Check MySQL Service

1. Open XAMPP Control Panel
2. MySQL should show **Running** (green)
3. If not running, click **Start**

### Test Connection Manually

In phpMyAdmin, try:
```sql
SELECT DATABASE();
```

Should return: `cwtp_inventory`

---

## Common Issues

### Issue: "Unknown database 'cwtp_inventory'"
**Solution**: Run `SQL_SCHEMA.sql` in phpMyAdmin to create the database

### Issue: "Table already exists"
**Solution**: This is OK! The script uses `CREATE TABLE IF NOT EXISTS`, so existing tables won't be affected

### Issue: "Access denied for user 'root'@'localhost'"
**Solution**: 
- Check if MySQL has a password
- Update connection string in `appsettings.json` with password
- Or reset MySQL password in XAMPP

### Issue: "Can't connect to MySQL server"
**Solution**:
- Ensure XAMPP MySQL is running
- Check if port 3306 is available
- Try restarting XAMPP MySQL service

---

## After Database is Created

1. **Run the application**:
   ```bash
   dotnet run
   ```

2. **Check console output**:
   - Should see: `[MySQL] Database connection established and tables created.`
   - No errors about database connection

3. **Test the application**:
   - Login with: `admin` / `admin123`
   - Or: `useradmin` / `admin123`
   - Products should now load from MySQL

---

## Data Migration (Future)

Currently, your data is in Firestore. To migrate to MySQL:

1. **Option A**: Keep both databases (current setup)
   - Firestore for real-time features
   - MySQL for structured queries

2. **Option B**: Migrate all data to MySQL
   - Export from Firestore
   - Import to MySQL
   - Update services to use MySQL only

---

**Quick Fix**: Use **Option 1 (phpMyAdmin)** - it's the easiest and most reliable method!










