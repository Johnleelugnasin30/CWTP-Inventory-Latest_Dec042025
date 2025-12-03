using System.Collections.Concurrent;
using Google.Cloud.Firestore;
using NoSQlICTinventory.Models;

namespace NoSQlICTinventory.Services;

public class OtpService
{
    private readonly FirestoreDb? _db;
    private readonly bool _useInMemory;
    private readonly Random _random = new();
    private const string CollectionName = "otpChallenges";

    private static readonly ConcurrentDictionary<string, (string Hash, DateTime ExpiresAt)> InMemoryOtps = new();

    public OtpService(FirestoreDb? db = null, ServiceModeOptions? options = null)
    {
        _db = db;
        _useInMemory = db is null || (options?.UseMockData ?? false);
    }

    public async Task<string> GenerateAndStoreAsync(string email, bool rememberFor3Days = false)
    {
        string code = _random.Next(100000, 999999).ToString();
        string hash = BCrypt.Net.BCrypt.HashPassword(code);
        
        DateTime expirationDate = rememberFor3Days 
            ? DateTime.UtcNow.AddDays(3) 
            : DateTime.UtcNow.AddMinutes(5);

        if (_useInMemory)
        {
            InMemoryOtps[email.ToLower()] = (hash, expirationDate);
            return await Task.FromResult(code);
        }

        await _db!.Collection(CollectionName).Document(email.ToLower()).SetAsync(new
        {
            Email = email.ToLower(),
            CodeHash = hash,
            ExpiresAt = Timestamp.FromDateTime(expirationDate),
            RememberFor3Days = rememberFor3Days
        }, SetOptions.Overwrite);

        return code;
    }
    
    public async Task<bool> HasValidRememberedOtpAsync(string email)
    {
        if (_useInMemory)
        {
            if (!InMemoryOtps.TryGetValue(email.ToLower(), out var entry))
            {
                return await Task.FromResult(false);
            }
            // Check if it's a remembered OTP (3 days) and still valid
            return await Task.FromResult(entry.ExpiresAt > DateTime.UtcNow);
        }

        DocumentSnapshot snapshot = await _db!.Collection(CollectionName).Document(email.ToLower()).GetSnapshotAsync();
        if (!snapshot.Exists)
        {
            return false;
        }

        var data = snapshot.ToDictionary();
        if (!data.TryGetValue("ExpiresAt", out object? expiresObj) || expiresObj is not Timestamp expiresAt)
        {
            return false;
        }

        // Check if it's a remembered OTP (has RememberFor3Days flag) and still valid
        bool isRemembered = data.TryGetValue("RememberFor3Days", out object? rememberObj) && rememberObj is bool remember && remember;
        if (!isRemembered)
        {
            return false; // Not a remembered OTP
        }

        return expiresAt.ToDateTime() > DateTime.UtcNow;
    }

    public async Task<bool> ValidateAsync(string email, string code)
    {
        if (_useInMemory)
        {
            if (!InMemoryOtps.TryGetValue(email.ToLower(), out var entry))
            {
                return await Task.FromResult(false);
            }

            if (entry.ExpiresAt < DateTime.UtcNow)
            {
                InMemoryOtps.TryRemove(email.ToLower(), out _);
                return false;
            }

            return await Task.FromResult(BCrypt.Net.BCrypt.Verify(code, entry.Hash));
        }

        DocumentSnapshot snapshot = await _db!.Collection(CollectionName).Document(email.ToLower()).GetSnapshotAsync();
        if (!snapshot.Exists)
        {
            return false;
        }

        var data = snapshot.ToDictionary();
        if (!data.TryGetValue("CodeHash", out object? hashObj) || hashObj is not string hash)
        {
            return false;
        }

        if (!data.TryGetValue("ExpiresAt", out object? expiresObj) || expiresObj is not Timestamp expiresAt)
        {
            return false;
        }

        if (expiresAt.ToDateTime() < DateTime.UtcNow)
        {
            return false;
        }

        return BCrypt.Net.BCrypt.Verify(code, hash);
    }

    public async Task ClearAsync(string email)
    {
        if (_useInMemory)
        {
            InMemoryOtps.TryRemove(email.ToLower(), out _);
            await Task.CompletedTask;
            return;
        }

        await _db!.Collection(CollectionName).Document(email.ToLower()).DeleteAsync();
    }
}

