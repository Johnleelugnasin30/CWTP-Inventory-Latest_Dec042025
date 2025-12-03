# Quick Fix: Admin Key Setup

## The Problem
You need an admin key to login, but the hash in appsettings.json doesn't tell you what the original key was.

## Easiest Solution: Use Online BCrypt Generator

### Step 1: Generate Hash
1. Go to: **https://bcrypt-generator.com/**
2. Enter your desired admin key (e.g., `admin123`)
3. Set rounds to: **11** (to match your current hash format)
4. Click **"Generate Hash"**
5. Copy the hash

### Step 2: Update appsettings.json
Replace the `KeyHash` value with your new hash:

```json
"Admin": {
  "KeyHash": "PASTE_YOUR_HASH_HERE"
}
```

### Step 3: Remember Your Admin Key
Write down what admin key you used (e.g., `admin123`) - you'll need it to login!

## Ready-to-Use Example

If you want to use `admin123` as your admin key:

1. Go to https://bcrypt-generator.com/
2. Enter: `admin123`
3. Rounds: `11`
4. Generate and copy the hash
5. Update appsettings.json

## Login Credentials (After Setup)

- **Email:** `admin@example.com`
- **Password:** `AdminPass123!`
- **Admin Key:** `admin123` (or whatever you chose)

## Alternative: Test Without Admin Key First

If you just want to test Firebase connection, you can:
1. Login as regular user first:
   - Email: `user@example.com`
   - Password: `UserPass123!`
2. Check if Firebase is working by registering a new user
3. Check Firebase Console to see if data appears

Then set up admin key later.


