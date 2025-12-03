using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using Google.Cloud.Firestore;
using NoSQlICTinventory.Models;

namespace NoSQlICTinventory.Services;

public class AdminMessageService
{
    private readonly FirestoreDb? _db;
    private readonly bool _useInMemory;
    private const string CollectionName = "adminMessages";
    private static readonly ConcurrentDictionary<string, AdminMessage> InMemoryMessages = new();

    public AdminMessageService(FirestoreDb? db = null, ServiceModeOptions? options = null)
    {
        _db = db;
        _useInMemory = db is null || (options?.UseMockData ?? false);
    }

    public async Task<string> CreateAsync(string userId, string userEmail, string userName, string subject, string message)
    {
        var adminMessage = new AdminMessage
        {
            Id = Guid.NewGuid().ToString(),
            UserId = userId,
            UserEmail = userEmail,
            UserName = userName,
            Subject = subject,
            Message = message,
            Status = "unread",
            CreatedAt = Timestamp.GetCurrentTimestamp()
        };

        if (_useInMemory)
        {
            InMemoryMessages[adminMessage.Id] = adminMessage;
            return await Task.FromResult(adminMessage.Id);
        }

        DocumentReference doc = _db!.Collection(CollectionName).Document();
        adminMessage.Id = doc.Id;
        await doc.SetAsync(adminMessage);
        return doc.Id;
    }

    public async Task<IReadOnlyList<AdminMessage>> GetUnreadAsync(int limit = 100)
    {
        if (_useInMemory)
        {
            return await Task.FromResult(InMemoryMessages.Values
                .Where(m => m.Status == "unread")
                .OrderByDescending(m => m.CreatedAt.ToDateTime())
                .Take(limit)
                .ToList());
        }

        // Get all messages and filter in memory to avoid index requirement
        QuerySnapshot snapshot = await _db!.Collection(CollectionName)
            .OrderByDescending("CreatedAt")
            .Limit(limit * 2) // Get more to filter
            .GetSnapshotAsync();
        
        var allMessages = snapshot.Documents.Select(d => d.ConvertTo<AdminMessage>()).ToList();
        return allMessages.Where(m => m.Status == "unread")
            .OrderByDescending(m => m.CreatedAt.ToDateTime())
            .Take(limit)
            .ToList();
    }

    public async Task<IReadOnlyList<AdminMessage>> GetAllAsync(int limit = 100)
    {
        if (_useInMemory)
        {
            return await Task.FromResult(InMemoryMessages.Values
                .OrderByDescending(m => m.CreatedAt.ToDateTime())
                .Take(limit)
                .ToList());
        }

        QuerySnapshot snapshot = await _db!.Collection(CollectionName)
            .OrderByDescending("CreatedAt")
            .Limit(limit)
            .GetSnapshotAsync();
        
        return snapshot.Documents.Select(d => d.ConvertTo<AdminMessage>()).ToList();
    }

    public async Task MarkAsReadAsync(string messageId)
    {
        if (_useInMemory)
        {
            if (InMemoryMessages.TryGetValue(messageId, out var message))
            {
                message.Status = "read";
                message.ReadAt = Timestamp.GetCurrentTimestamp();
                InMemoryMessages[messageId] = message;
            }
            return;
        }

        await _db!.Collection(CollectionName).Document(messageId).UpdateAsync(new Dictionary<string, object>
        {
            { "Status", "read" },
            { "ReadAt", Timestamp.GetCurrentTimestamp() }
        });
    }

    public async Task<int> GetUnreadCountAsync()
    {
        if (_useInMemory)
        {
            return await Task.FromResult(InMemoryMessages.Values.Count(m => m.Status == "unread"));
        }

        // Get all messages and filter in memory to avoid index requirement
        QuerySnapshot snapshot = await _db!.Collection(CollectionName)
            .GetSnapshotAsync();
        
        return snapshot.Documents.Select(d => d.ConvertTo<AdminMessage>())
            .Count(m => m.Status == "unread");
    }
}

