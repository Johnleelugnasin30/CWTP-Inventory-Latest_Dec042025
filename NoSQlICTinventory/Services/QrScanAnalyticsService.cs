using System.Collections.Concurrent;
using Google.Cloud.Firestore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using NoSQlICTinventory.Models;

namespace NoSQlICTinventory.Services;

public class QrScanAnalyticsService
{
    private readonly FirestoreDb? _db;
    private readonly bool _useInMemory;
    private readonly IMemoryCache? _cache;
    private readonly ILogger<QrScanAnalyticsService>? _logger;
    private readonly DualDatabaseService? _dualDb;
    private const string CollectionName = "qrScanLogs";
    private static readonly ConcurrentBag<QrScanLog> InMemoryLogs = new();

    public QrScanAnalyticsService(FirestoreDb? db = null, ServiceModeOptions? options = null, 
        IMemoryCache? cache = null, ILogger<QrScanAnalyticsService>? logger = null, 
        DualDatabaseService? dualDb = null)
    {
        _db = db;
        _useInMemory = db is null || (options?.UseMockData ?? false);
        _cache = cache;
        _logger = logger;
        _dualDb = dualDb;
    }

    public async Task LogScanAsync(string qrType, string entityId, string? userId = null, 
        string? userEmail = null, string? userRole = null, string? action = "view",
        string? ipAddress = null, string? userAgent = null, bool isSuccessful = true,
        string? errorMessage = null, Dictionary<string, object>? metadata = null)
    {
        var log = new QrScanLog
        {
            Id = Guid.NewGuid().ToString(),
            QrType = qrType,
            EntityId = entityId,
            UserId = userId,
            UserEmail = userEmail,
            UserRole = userRole,
            Action = action,
            IpAddress = ipAddress,
            UserAgent = userAgent,
            ScannedAt = Timestamp.GetCurrentTimestamp(),
            IsSuccessful = isSuccessful,
            ErrorMessage = errorMessage,
            Metadata = metadata
        };

        if (_useInMemory)
        {
            InMemoryLogs.Add(log);
            await Task.CompletedTask;
            return;
        }

        try
        {
            await _db!.Collection(CollectionName).Document().SetAsync(log);
            
            // Sync to MySQL if available
            if (_dualDb != null)
            {
                await _dualDb.SyncQrScanLogToMySqlAsync(log);
            }
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error logging QR scan: {Message}", ex.Message);
            // Don't throw - logging failures shouldn't break the app
        }
    }

    public async Task<IReadOnlyList<QrScanLog>> GetScansByEntityAsync(string entityId, int? limit = null)
    {
        if (_useInMemory)
        {
            var logs = InMemoryLogs
                .Where(l => l.EntityId == entityId)
                .OrderByDescending(l => l.ScannedAt.ToDateTime())
                .ToList();
            
            if (limit.HasValue)
            {
                return logs.Take(limit.Value).ToList();
            }
            return logs;
        }

        try
        {
            Query query = _db!.Collection(CollectionName)
                .WhereEqualTo(nameof(QrScanLog.EntityId), entityId)
                .OrderByDescending(nameof(QrScanLog.ScannedAt))
                .Limit(limit ?? 100);

            QuerySnapshot snapshot = await query.GetSnapshotAsync();
            return snapshot.Documents.Select(d => d.ConvertTo<QrScanLog>()).ToList();
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error getting QR scans for entity {EntityId}: {Message}", entityId, ex.Message);
            return new List<QrScanLog>();
        }
    }

    public async Task<IReadOnlyList<QrScanLog>> GetScansByUserAsync(string userId, int? limit = null)
    {
        if (_useInMemory)
        {
            var logs = InMemoryLogs
                .Where(l => l.UserId == userId)
                .OrderByDescending(l => l.ScannedAt.ToDateTime())
                .ToList();
            
            if (limit.HasValue)
            {
                return logs.Take(limit.Value).ToList();
            }
            return logs;
        }

        try
        {
            Query query = _db!.Collection(CollectionName)
                .WhereEqualTo(nameof(QrScanLog.UserId), userId)
                .OrderByDescending(nameof(QrScanLog.ScannedAt))
                .Limit(limit ?? 100);

            QuerySnapshot snapshot = await query.GetSnapshotAsync();
            return snapshot.Documents.Select(d => d.ConvertTo<QrScanLog>()).ToList();
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error getting QR scans for user {UserId}: {Message}", userId, ex.Message);
            return new List<QrScanLog>();
        }
    }

    public async Task<Dictionary<string, int>> GetScanStatisticsAsync(DateTime? fromDate = null, DateTime? toDate = null)
    {
        if (_useInMemory)
        {
            var logs = InMemoryLogs.AsEnumerable();
            
            if (fromDate.HasValue)
            {
                logs = logs.Where(l => l.ScannedAt.ToDateTime() >= fromDate.Value);
            }
            if (toDate.HasValue)
            {
                logs = logs.Where(l => l.ScannedAt.ToDateTime() <= toDate.Value);
            }

            return new Dictionary<string, int>
            {
                ["total"] = logs.Count(),
                ["products"] = logs.Count(l => l.QrType == "product"),
                ["borrows"] = logs.Count(l => l.QrType == "borrow"),
                ["successful"] = logs.Count(l => l.IsSuccessful),
                ["failed"] = logs.Count(l => !l.IsSuccessful)
            };
        }

        try
        {
            Query query = _db!.Collection(CollectionName);
            
            if (fromDate.HasValue)
            {
                query = query.WhereGreaterThanOrEqualTo(nameof(QrScanLog.ScannedAt), 
                    Timestamp.FromDateTime(fromDate.Value.ToUniversalTime()));
            }
            if (toDate.HasValue)
            {
                query = query.WhereLessThanOrEqualTo(nameof(QrScanLog.ScannedAt), 
                    Timestamp.FromDateTime(toDate.Value.ToUniversalTime()));
            }

            QuerySnapshot snapshot = await query.GetSnapshotAsync();
            var logs = snapshot.Documents.Select(d => d.ConvertTo<QrScanLog>()).ToList();

            return new Dictionary<string, int>
            {
                ["total"] = logs.Count,
                ["products"] = logs.Count(l => l.QrType == "product"),
                ["borrows"] = logs.Count(l => l.QrType == "borrow"),
                ["successful"] = logs.Count(l => l.IsSuccessful),
                ["failed"] = logs.Count(l => !l.IsSuccessful)
            };
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error getting QR scan statistics: {Message}", ex.Message);
            return new Dictionary<string, int>();
        }
    }

    public async Task<IReadOnlyList<QrScanLog>> GetRecentScansAsync(int limit = 50)
    {
        if (_useInMemory)
        {
            return InMemoryLogs
                .OrderByDescending(l => l.ScannedAt.ToDateTime())
                .Take(limit)
                .ToList();
        }

        try
        {
            Query query = _db!.Collection(CollectionName)
                .OrderByDescending(nameof(QrScanLog.ScannedAt))
                .Limit(limit);

            QuerySnapshot snapshot = await query.GetSnapshotAsync();
            return snapshot.Documents.Select(d => d.ConvertTo<QrScanLog>()).ToList();
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error getting recent QR scans: {Message}", ex.Message);
            return new List<QrScanLog>();
        }
    }
}



