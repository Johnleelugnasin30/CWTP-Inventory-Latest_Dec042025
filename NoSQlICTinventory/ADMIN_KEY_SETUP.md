# Admin Key Setup Guide

## The Problem
You need TWO things to login as admin:
1. **Admin Account** (email + password) - Already exists
2. **Admin Key** - This is hashed in appsettings.json, you need the original key

## Solution: Generate a New Admin Key

### Option 1: Use PowerShell to Generate Hash (Easiest)

1. **Open PowerShell** in your project folder
2. **Run this command** (replace `YourAdminKey123` with your desired key):

```powershell
# Install BCrypt if needed (one time)
dotnet add package BCrypt.Net-Next

# Create a simple script
$adminKey = "YourAdminKey123"  # CHANGE THIS to your desired admin key
$hash = [BCrypt.Net.BCrypt]::HashPassword($adminKey)
Write-Host "Admin Key: $adminKey"
Write-Host "Hash: $hash"
Write-Host "`nCopy the hash above to appsettings.json"
```

### Option 2: Create a Simple Console App

1. Create a new file: `GenerateHash.cs`
2. Copy this code:

```csharp
using BCrypt.Net;

string adminKey = "YourAdminKey123"; // CHANGE THIS
string hash = BCrypt.Net.BCrypt.HashPassword(adminKey);
Console.WriteLine($"Admin Key: {adminKey}");
Console.WriteLine($"Hash: {hash}");
```

3. Run it to get the hash

### Option 3: Use Online BCrypt Generator

1. Go to: https://bcrypt-generator.com/
2. Enter your desired admin key (e.g., "AdminKey2024")
3. Click "Generate Hash"
4. Copy the hash
5. Update `appsettings.json`:

```json
"Admin": {
  "KeyHash": "PASTE_THE_HASH_HERE"
}
```

## Quick Setup Steps:

1. **Choose your admin key** (e.g., "AdminKey2024", "MySecureKey123")
2. **Generate the hash** using one of the methods above
3. **Update appsettings.json**:
   ```json
   "Admin": {
     "KeyHash": "YOUR_GENERATED_HASH_HERE"
   }
   ```
4. **Restart your application**
5. **Login with:**
   - Email: `admin@example.com`
   - Password: `AdminPass123!`
   - Admin Key: `YourAdminKey123` (the one you chose in step 1)

## Recommended Admin Key
For testing, you can use: `admin123`
Then generate its hash and update appsettings.json

## Important Notes:
- Keep your admin key secure
- Don't commit the actual admin key to Git (only the hash)
- The hash in appsettings.json is safe to commit (it's one-way encryption)


