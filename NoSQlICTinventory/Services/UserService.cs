using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using Google.Cloud.Firestore;
using Microsoft.Extensions.Caching.Memory;
using NoSQlICTinventory.Models;

namespace NoSQlICTinventory.Services;

public class UserService
{
    private readonly FirestoreDb? _db;
    private readonly bool _useInMemory;
    private readonly DualDatabaseService? _dualDb;
    private readonly IMemoryCache? _cache;
    private const string CollectionName = "users";
    private static readonly ConcurrentDictionary<string, AppUser> InMemoryUsers = new();
    private static bool _seeded;

    public UserService(FirestoreDb? db = null, ServiceModeOptions? options = null, DualDatabaseService? dualDb = null, IMemoryCache? cache = null)
    {
        _db = db;
        _useInMemory = db is null || (options?.UseMockData ?? false);
        _dualDb = dualDb;
        _cache = cache;

        if (_useInMemory)
        {
            SeedInMemoryData();
        }
    }

    public async Task<AppUser?> GetByEmailAsync(string email)
    {
        if (_useInMemory)
        {
            string key = email.ToLower();
            AppUser? match = InMemoryUsers.Values.FirstOrDefault(u => u.Email == key);
            return await Task.FromResult(match);
        }

        QuerySnapshot snapshot = await _db!.Collection(CollectionName)
            .WhereEqualTo("Email", email.ToLower())
            .Limit(1)
            .GetSnapshotAsync();

        return snapshot.Documents.FirstOrDefault()?.ConvertTo<AppUser>();
    }

    public async Task<AppUser?> GetByIdAsync(string id)
    {
        if (_useInMemory)
        {
            InMemoryUsers.TryGetValue(id, out var user);
            return await Task.FromResult(user);
        }

        DocumentSnapshot snap = await _db!.Collection(CollectionName).Document(id).GetSnapshotAsync();
        return snap.Exists ? snap.ConvertTo<AppUser>() : null;
    }

    public async Task<IReadOnlyList<AppUser>> GetAllAsync()
    {
        if (_useInMemory)
        {
            return await Task.FromResult(InMemoryUsers.Values.ToList());
        }

        QuerySnapshot snapshot = await _db!.Collection(CollectionName).GetSnapshotAsync();
        return snapshot.Documents.Select(d => d.ConvertTo<AppUser>()).ToList();
    }

    public async Task<string> CreateAsync(string email, string passwordHash)
    {
        if (_useInMemory)
        {
            var user = new AppUser
            {
                Id = Guid.NewGuid().ToString(),
                Email = email.ToLower(),
                PasswordHash = passwordHash,
                CreatedAt = Timestamp.GetCurrentTimestamp()
            };
            InMemoryUsers[user.Id] = user;
            return await Task.FromResult(user.Id);
        }

        DocumentReference doc = _db!.Collection(CollectionName).Document();
        var firestoreUser = new AppUser
        {
            Id = doc.Id,
            Email = email.ToLower(),
            PasswordHash = passwordHash,
            CreatedAt = Timestamp.GetCurrentTimestamp()
        };
        await doc.SetAsync(firestoreUser);
        
        // Sync to MySQL
        if (_dualDb != null)
        {
            await _dualDb.SyncUserToMySqlAsync(firestoreUser);
        }
        
        // Invalidate cache
        InvalidateUserCache();
        
        return doc.Id;
    }

    public async Task<string> CreateUserAsync(AppUser user)
    {
        if (_useInMemory)
        {
            if (string.IsNullOrEmpty(user.Id))
            {
                user.Id = Guid.NewGuid().ToString();
            }
            user.Email = user.Email.ToLower();
            if (user.CreatedAt == default(Timestamp))
            {
                user.CreatedAt = Timestamp.GetCurrentTimestamp();
            }
            InMemoryUsers[user.Id] = user;
            return await Task.FromResult(user.Id);
        }

        DocumentReference doc = string.IsNullOrEmpty(user.Id) 
            ? _db!.Collection(CollectionName).Document() 
            : _db!.Collection(CollectionName).Document(user.Id);
        
        user.Id = doc.Id;
        user.Email = user.Email.ToLower();
        if (user.CreatedAt == default(Timestamp))
        {
            user.CreatedAt = Timestamp.GetCurrentTimestamp();
        }
        await doc.SetAsync(user);
        
        // Sync to MySQL
        if (_dualDb != null)
        {
            await _dualDb.SyncUserToMySqlAsync(user);
        }
        
        // Invalidate cache
        InvalidateUserCache();
        
        return doc.Id;
    }

    public async Task ApproveAsync(string userId)
    {
        if (_useInMemory)
        {
            if (InMemoryUsers.TryGetValue(userId, out var user))
            {
                user.Status = "approved";
                user.ApprovedAt = Timestamp.GetCurrentTimestamp();
                InMemoryUsers[userId] = user;
            }
            return;
        }

        await _db!.Collection(CollectionName).Document(userId).UpdateAsync(new Dictionary<string, object>
        {
            { "Status", "approved" },
            { "ApprovedAt", Timestamp.GetCurrentTimestamp() }
        });
        
        // Sync to MySQL
        if (_dualDb != null)
        {
            var user = await GetByIdAsync(userId);
            if (user != null)
            {
                user.Status = "approved";
                user.ApprovedAt = Timestamp.GetCurrentTimestamp();
                await _dualDb.SyncUserToMySqlAsync(user);
            }
        }
        
        // Invalidate cache
        InvalidateUserCache();
    }

    public async Task UpdateLastLoginAsync(string userId)
    {
        if (_useInMemory)
        {
            if (InMemoryUsers.TryGetValue(userId, out var user))
            {
                user.LastLoginAt = Timestamp.GetCurrentTimestamp();
                InMemoryUsers[userId] = user;
            }
            return;
        }

        await _db!.Collection(CollectionName).Document(userId)
            .UpdateAsync("LastLoginAt", Timestamp.GetCurrentTimestamp());
        
        // Sync to MySQL
        if (_dualDb != null)
        {
            var user = await GetByIdAsync(userId);
            if (user != null)
            {
                user.LastLoginAt = Timestamp.GetCurrentTimestamp();
                await _dualDb.SyncUserToMySqlAsync(user);
            }
        }
    }

    public async Task RejectAsync(string userId)
    {
        if (_useInMemory)
        {
            InMemoryUsers.TryRemove(userId, out _);
            return;
        }

        await _db!.Collection(CollectionName).Document(userId).DeleteAsync();
        
        // Invalidate cache
        InvalidateUserCache();
    }

    public async Task UpdateRoleAndStatusAsync(string userId, string role, string status)
    {
        if (_useInMemory)
        {
            if (InMemoryUsers.TryGetValue(userId, out var user))
            {
                user.Role = role;
                user.Status = status;
                if (status == "approved")
                {
                    user.ApprovedAt = Timestamp.GetCurrentTimestamp();
                }
                InMemoryUsers[userId] = user;
            }
            return;
        }

        var updates = new Dictionary<string, object>
        {
            { "Role", role },
            { "Status", status }
        };
        
        if (status == "approved")
        {
            updates["ApprovedAt"] = Timestamp.GetCurrentTimestamp();
        }

        await _db!.Collection(CollectionName).Document(userId).UpdateAsync(updates);
        
        // Sync to MySQL
        if (_dualDb != null)
        {
            var user = await GetByIdAsync(userId);
            if (user != null)
            {
                user.Role = role;
                user.Status = status;
                if (status == "approved")
                {
                    user.ApprovedAt = Timestamp.GetCurrentTimestamp();
                }
                await _dualDb.SyncUserToMySqlAsync(user);
            }
        }
    }

    public async Task UpdateUserAsync(string userId, string email, string role, string status, string? nickname = null, string? profilePictureUrl = null)
    {
        if (_useInMemory)
        {
            if (InMemoryUsers.TryGetValue(userId, out var user))
            {
                user.Email = email.ToLower();
                user.Role = role;
                user.Status = status;
                if (nickname != null) user.Nickname = nickname;
                if (profilePictureUrl != null) user.ProfilePictureUrl = profilePictureUrl;
                if (status == "approved" && user.ApprovedAt == null)
                {
                    user.ApprovedAt = Timestamp.GetCurrentTimestamp();
                }
                InMemoryUsers[userId] = user;
            }
            return;
        }

        var updates = new Dictionary<string, object>
        {
            { "Email", email.ToLower() },
            { "Role", role },
            { "Status", status }
        };
        
        if (nickname != null) updates["Nickname"] = nickname;
        if (profilePictureUrl != null) updates["ProfilePictureUrl"] = profilePictureUrl;
        
        if (status == "approved")
        {
            var existingUser = await GetByIdAsync(userId);
            if (existingUser?.ApprovedAt == null)
            {
                updates["ApprovedAt"] = Timestamp.GetCurrentTimestamp();
            }
        }

        await _db!.Collection(CollectionName).Document(userId).UpdateAsync(updates);
        
        // Sync to MySQL
        if (_dualDb != null)
        {
            var user = await GetByIdAsync(userId);
            if (user != null)
            {
                user.Email = email.ToLower();
                user.Role = role;
                user.Status = status;
                if (nickname != null) user.Nickname = nickname;
                if (profilePictureUrl != null) user.ProfilePictureUrl = profilePictureUrl;
                if (status == "approved" && user.ApprovedAt == null)
                {
                    user.ApprovedAt = Timestamp.GetCurrentTimestamp();
                }
                await _dualDb.SyncUserToMySqlAsync(user);
            }
        }
        
        // Invalidate cache
        InvalidateUserCache();
    }

    public async Task DeleteUserAsync(string userId)
    {
        await RejectAsync(userId);
        // Invalidate cache
        InvalidateUserCache();
    }

    public async Task UpdatePasswordAsync(string userId, string newPasswordHash)
    {
        if (_useInMemory)
        {
            if (InMemoryUsers.TryGetValue(userId, out var user))
            {
                user.PasswordHash = newPasswordHash;
                InMemoryUsers[userId] = user;
            }
            return;
        }

        await _db!.Collection(CollectionName).Document(userId).UpdateAsync("PasswordHash", newPasswordHash);
        
        // Sync to MySQL
        if (_dualDb != null)
        {
            var user = await GetByIdAsync(userId);
            if (user != null)
            {
                user.PasswordHash = newPasswordHash;
                await _dualDb.SyncUserToMySqlAsync(user);
            }
        }
    }

    public async Task UpdateProfileAsync(string userId, string? nickname, string? profilePictureUrl, string? firstName = null, string? lastName = null)
    {
        if (_useInMemory)
        {
            if (InMemoryUsers.TryGetValue(userId, out var user))
            {
                user.Nickname = nickname;
                user.ProfilePictureUrl = profilePictureUrl;
                if (firstName != null) user.FirstName = firstName;
                if (lastName != null) user.LastName = lastName;
                InMemoryUsers[userId] = user;
            }
            return;
        }

        var updates = new Dictionary<string, object>();
        // Always update nickname (even if empty string to clear it)
        updates["Nickname"] = nickname ?? "";
        if (profilePictureUrl != null)
        {
            updates["ProfilePictureUrl"] = profilePictureUrl;
        }
        if (firstName != null)
        {
            updates["FirstName"] = firstName;
        }
        if (lastName != null)
        {
            updates["LastName"] = lastName;
        }

        await _db!.Collection(CollectionName).Document(userId).UpdateAsync(updates);
        
        // Sync to MySQL
        if (_dualDb != null)
        {
            var user = await GetByIdAsync(userId);
            if (user != null)
            {
                user.Nickname = nickname;
                if (profilePictureUrl != null) user.ProfilePictureUrl = profilePictureUrl;
                if (firstName != null) user.FirstName = firstName;
                if (lastName != null) user.LastName = lastName;
                await _dualDb.SyncUserToMySqlAsync(user);
            }
        }
    }

    private void SeedInMemoryData()
    {
        if (_seeded)
        {
            return;
        }

        // Admin account - will be created/updated by AdminInitializationService
        var admin = new AppUser
        {
            Id = Guid.NewGuid().ToString(),
            Email = "admin",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("admin123"),
            Role = "admin",
            Status = "approved",
            CreatedAt = Timestamp.GetCurrentTimestamp(),
            ApprovedAt = Timestamp.GetCurrentTimestamp()
        };
        
        var user = new AppUser
        {
            Id = Guid.NewGuid().ToString(),
            Email = "user@example.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("UserPass123!"),
            Role = "user",
            Status = "approved",
            CreatedAt = Timestamp.GetCurrentTimestamp(),
            ApprovedAt = Timestamp.GetCurrentTimestamp()
        };

        InMemoryUsers[admin.Id] = admin;
        InMemoryUsers[user.Id] = user;
        _seeded = true;
    }
    
    private void InvalidateUserCache()
    {
        if (_cache == null) return;
        
        // Remove all dashboard cache entries that include user data
        // Dashboard cache keys follow pattern: admin_dashboard_{days}
        for (int days = 7; days <= 365; days = days < 30 ? days + 7 : days < 90 ? days + 30 : days + 90)
        {
            _cache.Remove($"admin_dashboard_{days}");
        }
        
        // Also remove the default cache key (7 days)
        _cache.Remove("admin_dashboard_7");
    }
}

