# Admin Account Setup Guide (Tagalog)

## 📋 Overview
Ang admin account ay **automatic na nililikha** kapag nag-start ang application. Hindi mo na kailangan mag-manual setup!

## 🔑 Admin Login Credentials

### Default Admin Account:
- **Email/Username:** `admin` (walang @ symbol)
- **Password:** `admin123`
- **Admin Key:** `admin123` (mula sa appsettings.json)

## 🚀 Paano Mag-Login Bilang Admin

### Step 1: I-open ang Login Page
1. Pumunta sa `/Account/Login`
2. Makikita mo ang login form na may logo sa taas

### Step 2: I-enter ang Admin Credentials
1. **Email/Username field:** Type `admin` (walang @)
2. **Password field:** Type `admin123`
3. Click **"Login"** button

### Step 3: Admin Key Modal
1. Kapag tama ang email at password, lalabas ang **Admin Key Modal**
2. I-enter ang admin key: `admin123`
3. Click **"Verify"**

### Step 4: Redirect sa Admin Dashboard
- Matapos ma-verify ang admin key, automatic na mapupunta ka sa `/Admin/Dashboard`

## 🔧 Automatic Admin Account Creation

### Paano Gumagana:
1. **On Application Startup:**
   - Ang `AdminInitializationService` ay automatic na tumatakbo
   - Sinusuri kung may existing admin account
   - Kung wala, automatic na nililikha ang admin account
   - Kung may existing na, sinisiguro na tama ang role at status

2. **Admin Account Details:**
   - Email: `admin` (lowercase)
   - Password: `admin123` (hashed using BCrypt)
   - Role: `admin`
   - Status: `approved`

### Code Location:
- **Service:** `Services/AdminInitializationService.cs`
- **Initialization:** `Program.cs` (line ~122-127)

## 📝 Admin Key Configuration

### Current Admin Key:
Ang admin key ay naka-configure sa `appsettings.json`:
```json
"Admin": {
  "KeyHash": "$2a$11$2vdRUD9ChM2d.3gn.9qMuO3yom0rPhDMp6lQRwgDhkeJijYVPm3dK"
}
```

### Paano Baguhin ang Admin Key:

#### Option 1: Online BCrypt Generator (Pinakamadali)
1. Pumunta sa: https://bcrypt-generator.com/
2. I-enter ang desired admin key (halimbawa: `MyNewAdminKey2024`)
3. Set rounds to: **11**
4. Click "Generate Hash"
5. Copy ang hash
6. I-update ang `appsettings.json`:
   ```json
   "Admin": {
     "KeyHash": "PASTE_YOUR_NEW_HASH_HERE"
   }
   ```
7. Restart ang application

#### Option 2: PowerShell Script
```powershell
$adminKey = "MyNewAdminKey2024"  # CHANGE THIS
$hash = [BCrypt.Net.BCrypt]::HashPassword($adminKey)
Write-Host "Admin Key: $adminKey"
Write-Host "Hash: $hash"
```

## ✅ Verification Checklist

### Para ma-verify na gumagana ang admin account:

1. **Check Console Output:**
   - Kapag nag-start ang app, dapat may message:
     ```
     [Admin Init] Admin account created successfully!
     [Admin Init] Email: admin
     [Admin Init] Password: admin123
     [Admin Init] Admin Key: admin123
     ```

2. **Test Login:**
   - Subukan mag-login gamit ang credentials sa taas
   - Dapat lalabas ang admin key modal
   - Matapos ma-verify, dapat mapunta sa Admin Dashboard

3. **Check Database:**
   - Sa Firebase Console, check ang `users` collection
   - Dapat may document na may:
     - Email: `admin`
     - Role: `admin`
     - Status: `approved`

## 🛠️ Troubleshooting

### Problem: Hindi makapag-login bilang admin

**Solution 1: Check kung naka-create ang admin account**
- I-check ang console output sa startup
- Kung walang message, baka may error sa initialization

**Solution 2: Manual Admin Creation**
- Pumunta sa `/Setup/InitialAdmin`
- Gumawa ng admin account manually
- **Note:** Gamitin ang email na `admin` (walang @)

**Solution 3: Check Admin Key**
- I-verify na tama ang admin key hash sa appsettings.json
- Kung nagbago ka ng admin key, siguraduhing na-update ang hash

### Problem: "Invalid admin key" error

**Solution:**
1. I-check ang `appsettings.json` - dapat may `Admin:KeyHash`
2. Kung wala o mali, generate ng bagong hash (tingnan sa taas)
3. Restart ang application

### Problem: Admin account hindi naka-redirect sa dashboard

**Solution:**
1. I-check ang `Login.cshtml.cs` - dapat may redirect logic
2. I-verify na tama ang role claim sa authentication
3. I-check ang authorization policy sa `Program.cs`

## 📌 Important Notes

1. **Security:**
   - **HUWAG** i-commit ang `appsettings.json` sa git kung may sensitive data
   - I-change ang default password at admin key sa production
   - Gamitin ang strong passwords sa production environment

2. **Email Format:**
   - Ang admin account ay gumagamit ng `admin` (walang @)
   - Regular users ay kailangan ng valid email format (may @)
   - Ang login system ay automatic na nakikilala kung admin o regular user

3. **First Time Setup:**
   - Sa unang run ng application, automatic na nililikha ang admin account
   - Hindi mo na kailangan mag-manual setup
   - Pwede mo agad gamitin ang credentials para mag-login

## 🎯 Quick Reference

### Admin Login Flow:
```
1. Enter: admin (email)
2. Enter: admin123 (password)
3. Click: Login
4. Modal appears → Enter: admin123 (admin key)
5. Click: Verify
6. Redirect to: /Admin/Dashboard ✅
```

### Admin Account Info:
- **Email:** `admin`
- **Password:** `admin123`
- **Admin Key:** `admin123`
- **Role:** `admin`
- **Status:** `approved`

## 📞 Support

Kung may problema:
1. I-check ang console logs para sa error messages
2. I-verify ang appsettings.json configuration
3. I-test ang login flow step by step
4. I-check ang Firebase connection (kung gumagamit ng Firebase)

---

**Last Updated:** 2024
**Version:** 1.0



















