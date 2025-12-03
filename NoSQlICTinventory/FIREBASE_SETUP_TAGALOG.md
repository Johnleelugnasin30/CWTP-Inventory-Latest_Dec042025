# Paano i-connect ang Firebase Database

## Hakbang 1: Gumawa ng Firebase Project

1. Pumunta sa [Firebase Console](https://console.firebase.google.com/)
2. Click **"Add project"** o piliin ang existing project
3. Ilagay ang project name (halimbawa: "inventorydb-ba961")
4. Sundin ang setup wizard
5. **Kopyahin ang Project ID** - kailangan mo ito mamaya

## Hakbang 2: I-enable ang Firestore Database

1. Sa Firebase Console, pumunta sa **Firestore Database**
2. Click **Create Database**
3. Piliin **Start in production mode** (o test mode para sa development)
4. Pumili ng location (pinakamalapit sa users mo)
5. Click **Enable**

## Hakbang 3: Gumawa ng Service Account

1. Pumunta sa **Project Settings** (gear icon)
2. Click **Service Accounts** tab
3. Click **Generate New Private Key**
4. Click **Generate Key** - magda-download ng JSON file
5. **I-save ang file na ito** - ito ang credentials mo

## Hakbang 4: I-configure ang Application

### Paraan A: Gamit ang JSON File (Recommended)

1. Kopyahin ang downloaded JSON file sa project root folder
2. I-rename sa `firebase-service-account.json`
3. I-update ang `appsettings.json`:
   ```json
   {
     "Firebase": {
       "ProjectId": "inventorydb-ba961",
       "CredentialPath": "firebase-service-account.json"
     }
   }
   ```

### Paraan B: Gamit ang User Secrets (Para sa Production)

1. Right-click sa project → **Manage User Secrets**
2. Idagdag ito sa `secrets.json`:
   ```json
   {
     "Firebase:ProjectId": "inventorydb-ba961",
     "Firebase:CredentialPath": "C:\\Path\\To\\firebase-service-account.json"
   }
   ```

## Hakbang 5: I-update ang appsettings.json

Palitan ang `ProjectId` sa `appsettings.json`:
```json
"Firebase": {
  "ProjectId": "inventorydb-ba961",  // <-- Ilagay ang Project ID mo dito
  "CredentialPath": "firebase-service-account.json"
}
```

## Hakbang 6: I-test ang Connection

1. I-run ang application:
   ```bash
   dotnet run
   ```

2. Check ang console output - dapat walang:
   - "[Firebase disabled]" message
   - Application dapat mag-start successfully

3. Mag-login bilang admin at pumunta sa **Admin Dashboard**
4. Click **"Test Firebase"** button
5. Dapat makita mo ang "Connected" status

## Security Notes

⚠️ **MAHALAGA:**
- **HUWAG** i-commit ang `firebase-service-account.json` sa Git
- Naka-add na ito sa `.gitignore`
- Gamitin ang User Secrets para sa production
- Panatilihing secure ang service account key

## Troubleshooting

### Error: "Firebase credential file not found"
- Check ang file path sa `appsettings.json`
- Siguraduhing nandun ang file
- Check ang file permissions

### Error: "Invalid project ID"
- I-verify ang Project ID sa Firebase Console
- Siguraduhing walang extra spaces

### Error: "Permission denied"
- Check ang Firestore Database rules
- Siguraduhing may proper permissions ang service account

## Firestore Security Rules (Para sa Development)

Para sa development, pwede mong gamitin ito:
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

Para sa production, mag-setup ng proper security rules.

## Quick Checklist

- [ ] Firebase project created
- [ ] Firestore Database enabled
- [ ] Service Account JSON downloaded
- [ ] JSON file saved as `firebase-service-account.json` sa project root
- [ ] `appsettings.json` updated with Project ID
- [ ] Application restarted
- [ ] Firebase test page shows "Connected"

## Need Help?

1. Check ang `FIREBASE_SETUP.md` para sa detailed English guide
2. Visit [Firebase Documentation](https://firebase.google.com/docs)
3. Check ang console logs kapag nag-run ang application


