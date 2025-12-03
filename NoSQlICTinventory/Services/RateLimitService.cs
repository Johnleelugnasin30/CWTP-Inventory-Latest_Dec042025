using System.Collections.Concurrent;

namespace NoSQlICTinventory.Services;

/// <summary>
/// Thread-safe rate limiting service for login attempts and OTP verification.
/// Uses in-memory ConcurrentDictionary with TTL-based cleanup.
/// </summary>
public class RateLimitService
{
    private readonly ConcurrentDictionary<string, RateLimitEntry> _attempts = new();
    private readonly Timer _cleanupTimer;
    private readonly ILogger<RateLimitService>? _logger;

    public RateLimitService(ILogger<RateLimitService>? logger = null)
    {
        _logger = logger;
        // Cleanup expired entries every 5 minutes
        _cleanupTimer = new Timer(CleanupExpiredEntries, null, TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(5));
    }

    /// <summary>
    /// Check if an IP address or user is rate limited.
    /// </summary>
    /// <param name="key">IP address or user identifier</param>
    /// <param name="maxAttempts">Maximum attempts allowed</param>
    /// <param name="windowMinutes">Time window in minutes</param>
    /// <param name="lockoutMinutes">Lockout duration in minutes after exceeding limit</param>
    /// <returns>True if rate limited, false otherwise</returns>
    public bool IsRateLimited(string key, int maxAttempts = 5, int windowMinutes = 5, int lockoutMinutes = 10)
    {
        var now = DateTime.UtcNow;
        var entryKey = $"{key}:{maxAttempts}:{windowMinutes}";

        if (_attempts.TryGetValue(entryKey, out var entry))
        {
            // Check if still in lockout period
            if (entry.IsLockedOut && entry.LockoutUntil > now)
            {
                _logger?.LogWarning("Rate limit exceeded for {Key}, locked until {LockoutUntil}", key, entry.LockoutUntil);
                return true;
            }

            // Reset if lockout expired
            if (entry.IsLockedOut && entry.LockoutUntil <= now)
            {
                _attempts.TryRemove(entryKey, out _);
                return false;
            }

            // Check if within time window
            if (entry.FirstAttempt.AddMinutes(windowMinutes) >= now)
            {
                if (entry.AttemptCount >= maxAttempts)
                {
                    // Exceeded limit, start lockout
                    entry.IsLockedOut = true;
                    entry.LockoutUntil = now.AddMinutes(lockoutMinutes);
                    _logger?.LogWarning("Rate limit exceeded for {Key}, locking for {Minutes} minutes", key, lockoutMinutes);
                    return true;
                }
            }
            else
            {
                // Window expired, reset
                _attempts.TryRemove(entryKey, out _);
            }
        }

        return false;
    }

    /// <summary>
    /// Record an attempt (successful or failed).
    /// </summary>
    public void RecordAttempt(string key, bool isSuccess, int maxAttempts = 5, int windowMinutes = 5, int lockoutMinutes = 10)
    {
        var now = DateTime.UtcNow;
        var entryKey = $"{key}:{maxAttempts}:{windowMinutes}";
        
        if (isSuccess)
        {
            // Clear attempts on success
            _attempts.TryRemove(entryKey, out _);
            return;
        }

        _attempts.AddOrUpdate(entryKey,
            new RateLimitEntry
            {
                FirstAttempt = now,
                AttemptCount = 1,
                LastAttempt = now,
                IsLockedOut = false
            },
            (k, existing) =>
            {
                // Reset if window expired
                if (existing.FirstAttempt.AddMinutes(windowMinutes) < now)
                {
                    return new RateLimitEntry
                    {
                        FirstAttempt = now,
                        AttemptCount = 1,
                        LastAttempt = now,
                        IsLockedOut = false
                    };
                }

                existing.AttemptCount++;
                existing.LastAttempt = now;

                // Lock if exceeded
                if (existing.AttemptCount >= maxAttempts)
                {
                    existing.IsLockedOut = true;
                    existing.LockoutUntil = now.AddMinutes(lockoutMinutes);
                }

                return existing;
            });
    }

    /// <summary>
    /// Get remaining attempts before lockout.
    /// </summary>
    public int GetRemainingAttempts(string key, int maxAttempts = 5, int windowMinutes = 5)
    {
        var entryKey = $"{key}:{maxAttempts}:{windowMinutes}";
        if (_attempts.TryGetValue(entryKey, out var entry))
        {
            if (entry.IsLockedOut && entry.LockoutUntil > DateTime.UtcNow)
            {
                return 0;
            }
            return Math.Max(0, maxAttempts - entry.AttemptCount);
        }
        return maxAttempts;
    }

    /// <summary>
    /// Get lockout expiration time if currently locked out.
    /// </summary>
    public DateTime? GetLockoutUntil(string key, int maxAttempts = 5, int windowMinutes = 5)
    {
        var entryKey = $"{key}:{maxAttempts}:{windowMinutes}";
        if (_attempts.TryGetValue(entryKey, out var entry))
        {
            if (entry.IsLockedOut && entry.LockoutUntil > DateTime.UtcNow)
            {
                return entry.LockoutUntil;
            }
        }
        return null;
    }

    private void CleanupExpiredEntries(object? state)
    {
        var now = DateTime.UtcNow;
        var keysToRemove = new List<string>();

        foreach (var kvp in _attempts)
        {
            var entry = kvp.Value;
            // Remove if lockout expired and window expired
            if (entry.IsLockedOut && entry.LockoutUntil <= now)
            {
                keysToRemove.Add(kvp.Key);
            }
            // Remove if window expired (assuming 60 minute max window)
            else if (!entry.IsLockedOut && entry.FirstAttempt.AddMinutes(60) < now)
            {
                keysToRemove.Add(kvp.Key);
            }
        }

        foreach (var key in keysToRemove)
        {
            _attempts.TryRemove(key, out _);
        }
    }

    private class RateLimitEntry
    {
        public DateTime FirstAttempt { get; set; }
        public DateTime LastAttempt { get; set; }
        public int AttemptCount { get; set; }
        public bool IsLockedOut { get; set; }
        public DateTime LockoutUntil { get; set; }
    }
}

