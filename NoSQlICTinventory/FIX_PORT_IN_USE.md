# Fix: "Address Already in Use" Error

## The Problem
Error: `Failed to bind to address http://127.0.0.1:5062: address already in use`

This means another instance of your application is already running on port 5062.

## Quick Fix:

### Method 1: Stop in Visual Studio
1. In Visual Studio, click the **Stop** button (red square) in the toolbar
2. Or press **Shift+F5**
3. Then run again (F5)

### Method 2: Stop via Task Manager
1. Press `Ctrl+Shift+Esc` to open Task Manager
2. Find `NoSQlICTinventory.exe` or `dotnet.exe`
3. Right-click → **End Task**
4. Run your application again

### Method 3: Stop via PowerShell (Command Line)
```powershell
# Find and stop the process
Get-Process | Where-Object {$_.ProcessName -like "*NoSQlICTinventory*"} | Stop-Process -Force

# Or stop all dotnet processes (be careful!)
Get-Process dotnet | Stop-Process -Force
```

### Method 4: Use Different Port
If you want to run multiple instances, change the port in `Properties/launchSettings.json`:
```json
"applicationUrl": "http://localhost:5063"
```

## Prevention:
- Always stop the application before running it again
- Use Ctrl+C in terminal to stop `dotnet run`
- In Visual Studio, use Stop button (Shift+F5)

## After Stopping:
1. Wait 2-3 seconds for the port to be released
2. Run your application again
3. Should work now!


