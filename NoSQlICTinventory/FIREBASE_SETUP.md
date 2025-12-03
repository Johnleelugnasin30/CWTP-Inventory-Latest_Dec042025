# Firebase Setup Guide

## Step 1: Create Firebase Project

1. Go to [Firebase Console](https://console.firebase.google.com/)
2. Click "Add project" or select existing project
3. Enter your project name (e.g., "inventorydb-ba961")
4. Follow the setup wizard
5. **Copy your Project ID** - you'll need this later

## Step 2: Enable Firestore Database

1. In Firebase Console, go to **Firestore Database**
2. Click **Create Database**
3. Choose **Start in production mode** (or test mode for development)
4. Select a location (choose closest to your users)
5. Click **Enable**

## Step 3: Create Service Account

1. Go to **Project Settings** (gear icon)
2. Click **Service Accounts** tab
3. Click **Generate New Private Key**
4. Click **Generate Key** - this downloads a JSON file
5. **Save this file securely** - it contains your credentials

## Step 4: Configure Your Application

### Option A: Using JSON File (Recommended for Development)

1. Copy the downloaded JSON file to your project root folder
2. Rename it to `firebase-service-account.json`
3. Update `appsettings.json`:
   ```json
   {
     "Firebase": {
       "ProjectId": "your-project-id-here",
       "CredentialPath": "firebase-service-account.json"
     }
   }
   ```

### Option B: Using User Secrets (Recommended for Production)

1. Right-click on project → **Manage User Secrets**
2. Add this to `secrets.json`:
   ```json
   {
     "Firebase:ProjectId": "your-project-id-here",
     "Firebase:CredentialPath": "C:\\Path\\To\\firebase-service-account.json"
   }
   ```

### Option C: Using Environment Variables

Set these environment variables:
- `Firebase__ProjectId=your-project-id`
- `Firebase__CredentialPath=C:\Path\To\firebase-service-account.json`

## Step 5: Update appsettings.json

Replace `your-project-id` with your actual Firebase Project ID.

## Step 6: Test Connection

Run the application:
```bash
dotnet run
```

Check the console output - you should see:
- No "[Firebase disabled]" message
- Application starts successfully

## Security Notes

⚠️ **IMPORTANT:**
- Never commit `firebase-service-account.json` to Git
- Add it to `.gitignore`
- Use User Secrets for production
- Keep your service account key secure

## Troubleshooting

### Error: "Firebase credential file not found"
- Check the file path in `appsettings.json`
- Make sure the file exists at that location
- Check file permissions

### Error: "Invalid project ID"
- Verify your Project ID in Firebase Console
- Make sure there are no extra spaces

### Error: "Permission denied"
- Check Firestore Database rules
- Make sure service account has proper permissions

## Firestore Security Rules (Development)

For development, you can use these rules:
```
rules_version = '2';
service cloud.firestore {
  match /databases/{database}/documents {
    match /{document=**} {
      allow read, write: if request.auth != null;
    }
  }
}
```

For production, set up proper security rules based on your needs.


