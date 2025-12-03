using System.Collections.Concurrent;
using Google.Cloud.Firestore;
using NoSQlICTinventory.Models;

namespace NoSQlICTinventory.Services;

public class LoginHistoryService
{
    private readonly FirestoreDb? _db;
    private readonly bool _useInMemory;
    private readonly DualDatabaseService? _dualDb;
    private static readonly ConcurrentBag<LoginHistory> InMemoryHistory = new();

    public LoginHistoryService(FirestoreDb? db = null, ServiceModeOptions? options = null, DualDatabaseService? dualDb = null)
    {
        _db = db;
        _useInMemory = db is null || (options?.UseMockData ?? false);
        _dualDb = dualDb;
    }

    public async Task RecordAsync(AppUser user, string ipAddress)
    {
        // First, mark any previous unclosed sessions as logged out (with current time as logout)
        // Wrap in try-catch to prevent login failures if there's an issue with logout recording
        try
        {
            await RecordLogoutAsync(user.Id);
        }
        catch (Exception)
        {
            // Log error but don't fail login if logout recording fails
            // This can happen if Firestore index is not set up yet
            // The login will still proceed
        }

        var entry = new LoginHistory
        {
            Id = Guid.NewGuid().ToString(),
            UserId = user.Id,
            Email = user.Email,
            IpAddress = ipAddress,
            Timestamp = Timestamp.GetCurrentTimestamp()
        };

        if (_useInMemory)
        {
            InMemoryHistory.Add(entry);
            await Task.CompletedTask;
            return;
        }

        try
        {
            await _db!.Collection("loginHistory").Document().SetAsync(entry);
            
            // Sync to MySQL if dual database is enabled
            if (_dualDb != null)
            {
                try
                {
                    await _dualDb.SyncLoginHistoryToMySqlAsync(entry);
                }
                catch (Exception mysqlEx)
                {
                    // Log but don't fail - MySQL sync is optional
                    Console.WriteLine($"[MySQL Sync] Error syncing login history: {mysqlEx.Message}");
                }
            }
        }
        catch (Exception)
        {
            // LoginHistory table may have been deleted - silently fail
            // Don't prevent login if history recording fails
        }
    }

    public async Task<IReadOnlyList<LoginHistory>> GetAllAsync(int limit = 1000)
    {
        if (_useInMemory)
        {
            return await Task.FromResult(InMemoryHistory
                .OrderByDescending(h => h.Timestamp.ToDateTime())
                .Take(limit)
                .ToList());
        }

        try
        {
            QuerySnapshot snapshot = await _db!.Collection("loginHistory")
                .OrderByDescending("Timestamp")
                .Limit(limit)
                .GetSnapshotAsync();
            
            return snapshot.Documents.Select(d => d.ConvertTo<LoginHistory>()).ToList();
        }
        catch (Exception)
        {
            // LoginHistory table may have been deleted - return empty list
            return new List<LoginHistory>();
        }
    }

    public async Task<IReadOnlyList<LoginHistory>> GetByUserAsync(string userId, int limit = 100)
    {
        if (_useInMemory)
        {
            return await Task.FromResult(InMemoryHistory
                .Where(h => h.UserId == userId)
                .OrderByDescending(h => h.Timestamp.ToDateTime())
                .Take(limit)
                .ToList());
        }

        try
        {
            // Query without ordering to avoid composite index requirement
            // We'll sort in memory instead
            QuerySnapshot snapshot = await _db!.Collection("loginHistory")
                .WhereEqualTo("UserId", userId)
                .Limit(limit * 2) // Get more records to ensure we have enough after sorting
                .GetSnapshotAsync();
            
            // Sort in memory to avoid needing composite index
            return snapshot.Documents
                .Select(d => d.ConvertTo<LoginHistory>())
                .OrderByDescending(h => h.Timestamp.ToDateTime())
                .Take(limit)
                .ToList();
        }
        catch (Exception)
        {
            // LoginHistory table may have been deleted - return empty list
            return new List<LoginHistory>();
        }
    }

    public async Task<IReadOnlyList<LoginHistory>> GetByUserIdAsync(string userId, int limit = 100)
    {
        return await GetByUserAsync(userId, limit);
    }

    public async Task RecordLogoutAsync(string userId)
    {
        if (_useInMemory)
        {
            var latestLoginEntry = InMemoryHistory
                .Where(h => h.UserId == userId && h.LogoutTimestamp == null)
                .OrderByDescending(h => h.Timestamp.ToDateTime())
                .FirstOrDefault();
            
            if (latestLoginEntry != null)
            {
                latestLoginEntry.LogoutTimestamp = Timestamp.GetCurrentTimestamp();
            }
            await Task.CompletedTask;
            return;
        }

        try
        {
            // Get login entries for this user (without ordering to avoid index requirement)
            // We'll filter and sort in memory instead
            QuerySnapshot snapshot = await _db!.Collection("loginHistory")
                .WhereEqualTo("UserId", userId)
                .Limit(100) // Get recent entries (reasonable limit)
                .GetSnapshotAsync();
            
            // Filter and sort in memory to avoid composite index requirement
            var latestLoginRecord = snapshot.Documents
                .Select(d => d.ConvertTo<LoginHistory>())
                .Where(h => h.LogoutTimestamp == null)
                .OrderByDescending(h => h.Timestamp.ToDateTime())
                .FirstOrDefault();
            
            if (latestLoginRecord != null)
            {
                // Update the logout timestamp
                var docRef = _db!.Collection("loginHistory").Document(latestLoginRecord.Id);
                await docRef.UpdateAsync(new Dictionary<string, object>
                {
                    { "LogoutTimestamp", Timestamp.GetCurrentTimestamp() }
                });
                
                // Sync to MySQL if dual database is enabled
                if (_dualDb != null)
                {
                    try
                    {
                        latestLoginRecord.LogoutTimestamp = Timestamp.GetCurrentTimestamp();
                        await _dualDb.SyncLoginHistoryToMySqlAsync(latestLoginRecord);
                    }
                    catch (Exception mysqlEx)
                    {
                        // Log but don't fail - MySQL sync is optional
                        Console.WriteLine($"[MySQL Sync] Error syncing logout: {mysqlEx.Message}");
                    }
                }
            }
        }
        catch (Exception)
        {
            // If query fails (e.g., index not set up), silently continue
            // This prevents login failures due to missing indexes
        }
    }
}

