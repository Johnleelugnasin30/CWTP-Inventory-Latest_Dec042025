using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using Google.Cloud.Firestore;
using NoSQlICTinventory.Models;

namespace NoSQlICTinventory.Services;

public class NotificationService
{
    private readonly FirestoreDb? _db;
    private readonly bool _useInMemory;
    private const string CollectionName = "notifications";
    private static readonly ConcurrentDictionary<string, Notification> InMemoryNotifications = new();

    public NotificationService(FirestoreDb? db = null, ServiceModeOptions? options = null)
    {
        _db = db;
        _useInMemory = db is null || (options?.UseMockData ?? false);
    }

    public async Task<string> CreateAsync(string type, string title, string message, string? relatedId = null, string? userId = null, string? userEmail = null, string? recipientRole = null)
    {
        var notification = new Notification
        {
            Id = Guid.NewGuid().ToString(),
            Type = type,
            Title = title,
            Message = message,
            RelatedId = relatedId,
            UserId = userId,
            UserEmail = userEmail,
            Status = "unread",
            CreatedAt = Timestamp.GetCurrentTimestamp(),
            RecipientRole = recipientRole
        };

        if (_useInMemory)
        {
            InMemoryNotifications[notification.Id] = notification;
            return await Task.FromResult(notification.Id);
        }

        DocumentReference doc = _db!.Collection(CollectionName).Document();
        notification.Id = doc.Id;
        await doc.SetAsync(notification);
        return doc.Id;
    }

    public async Task<IReadOnlyList<Notification>> GetUnreadByRoleAsync(string role, int limit = 50)
    {
        if (_useInMemory)
        {
            return await Task.FromResult(InMemoryNotifications.Values
                .Where(n => n.Status == "unread" && (n.RecipientRole == role || string.IsNullOrEmpty(n.RecipientRole)))
                .OrderByDescending(n => n.CreatedAt.ToDateTime())
                .Take(limit)
                .ToList());
        }

        QuerySnapshot snapshot = await _db!.Collection(CollectionName)
            .WhereEqualTo("Status", "unread")
            .OrderByDescending("CreatedAt")
            .Limit(limit * 2)
            .GetSnapshotAsync();
        
        var allNotifications = snapshot.Documents.Select(d => d.ConvertTo<Notification>()).ToList();
        return allNotifications
            .Where(n => n.RecipientRole == role || string.IsNullOrEmpty(n.RecipientRole))
            .OrderByDescending(n => n.CreatedAt.ToDateTime())
            .Take(limit)
            .ToList();
    }

    public async Task<IReadOnlyList<Notification>> GetUnreadByUserIdAsync(string userId, int limit = 50)
    {
        if (_useInMemory)
        {
            return await Task.FromResult(InMemoryNotifications.Values
                .Where(n => n.Status == "unread" && n.UserId == userId)
                .OrderByDescending(n => n.CreatedAt.ToDateTime())
                .Take(limit)
                .ToList());
        }

        QuerySnapshot snapshot = await _db!.Collection(CollectionName)
            .WhereEqualTo("Status", "unread")
            .WhereEqualTo("UserId", userId)
            .OrderByDescending("CreatedAt")
            .Limit(limit)
            .GetSnapshotAsync();
        
        return snapshot.Documents.Select(d => d.ConvertTo<Notification>()).ToList();
    }

    public async Task<int> GetUnreadCountByRoleAsync(string role)
    {
        if (_useInMemory)
        {
            return await Task.FromResult(InMemoryNotifications.Values
                .Count(n => n.Status == "unread" && (n.RecipientRole == role || string.IsNullOrEmpty(n.RecipientRole))));
        }

        QuerySnapshot snapshot = await _db!.Collection(CollectionName)
            .WhereEqualTo("Status", "unread")
            .GetSnapshotAsync();
        
        return snapshot.Documents.Select(d => d.ConvertTo<Notification>())
            .Count(n => n.RecipientRole == role || string.IsNullOrEmpty(n.RecipientRole));
    }

    public async Task<int> GetUnreadCountByUserIdAsync(string userId)
    {
        if (_useInMemory)
        {
            return await Task.FromResult(InMemoryNotifications.Values
                .Count(n => n.Status == "unread" && n.UserId == userId));
        }

        QuerySnapshot snapshot = await _db!.Collection(CollectionName)
            .WhereEqualTo("Status", "unread")
            .WhereEqualTo("UserId", userId)
            .GetSnapshotAsync();
        
        return snapshot.Documents.Count();
    }

    public async Task MarkAsReadAsync(string notificationId)
    {
        if (_useInMemory)
        {
            if (InMemoryNotifications.TryGetValue(notificationId, out var notification))
            {
                notification.Status = "read";
                notification.ReadAt = Timestamp.GetCurrentTimestamp();
                InMemoryNotifications[notificationId] = notification;
            }
            return;
        }

        await _db!.Collection(CollectionName).Document(notificationId).UpdateAsync(new Dictionary<string, object>
        {
            { "Status", "read" },
            { "ReadAt", Timestamp.GetCurrentTimestamp() }
        });
    }

    public async Task MarkAllAsReadByRoleAsync(string role)
    {
        var unread = await GetUnreadByRoleAsync(role, 1000);
        foreach (var notification in unread)
        {
            await MarkAsReadAsync(notification.Id);
        }
    }
}
















