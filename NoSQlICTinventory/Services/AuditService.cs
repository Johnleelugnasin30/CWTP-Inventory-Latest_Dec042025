using System.Collections.Concurrent;
using Google.Cloud.Firestore;
using NoSQlICTinventory.Models;

namespace NoSQlICTinventory.Services;

public class AuditService
{
    private readonly FirestoreDb? _db;
    private readonly bool _useInMemory;
    private static readonly ConcurrentBag<AuditLog> InMemoryLogs = new();

    public AuditService(FirestoreDb? db = null, ServiceModeOptions? options = null)
    {
        _db = db;
        _useInMemory = db is null || (options?.UseMockData ?? false);
    }

    public async Task LogAsync(string actorId, string actionType, string targetCollection, string targetId, Dictionary<string, object> diff, string? ipAddress = null, string? userAgent = null)
    {
        var log = new AuditLog
        {
            Id = Guid.NewGuid().ToString(),
            ActorId = actorId,
            ActionType = actionType,
            TargetCollection = targetCollection,
            TargetId = targetId,
            Diff = diff,
            Timestamp = Timestamp.GetCurrentTimestamp(),
            IpAddress = ipAddress,
            UserAgent = userAgent
        };

        if (_useInMemory)
        {
            InMemoryLogs.Add(log);
            await Task.CompletedTask;
            return;
        }

        await _db!.Collection("auditLogs").Document().SetAsync(log);
    }
}

