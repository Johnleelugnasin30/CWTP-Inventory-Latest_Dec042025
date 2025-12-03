using System.Collections.Concurrent;
using Google.Cloud.Firestore;
using NoSQlICTinventory.Models;

namespace NoSQlICTinventory.Services;

/// <summary>
/// Service for logging email send attempts and failures.
/// Provides admin dashboard with failed email tracking and resend capability.
/// </summary>
public class EmailLogService
{
    private readonly FirestoreDb? _db;
    private readonly bool _useInMemory;
    private static readonly ConcurrentBag<EmailSendLog> InMemoryLogs = new();

    public EmailLogService(FirestoreDb? db = null, ServiceModeOptions? options = null)
    {
        _db = db;
        _useInMemory = db is null || (options?.UseMockData ?? false);
    }

    /// <summary>
    /// Log an email send attempt.
    /// </summary>
    public async Task LogEmailAsync(string template, string recipient, bool success, string? errorMessage = null, string? userId = null, string? requestId = null)
    {
        var log = new EmailSendLog
        {
            Id = Guid.NewGuid().ToString(),
            Template = template,
            Recipient = recipient,
            Success = success,
            ErrorMessage = errorMessage,
            UserId = userId,
            RequestId = requestId,
            Timestamp = Timestamp.GetCurrentTimestamp()
        };

        if (_useInMemory)
        {
            InMemoryLogs.Add(log);
            await Task.CompletedTask;
            return;
        }

        try
        {
            await _db!.Collection("emailLogs").Document().SetAsync(log);
        }
        catch (Exception ex)
        {
            // Don't fail the application if email logging fails
            Console.WriteLine($"[EmailLog] Failed to log email: {ex.Message}");
        }
    }

    /// <summary>
    /// Get failed emails for admin dashboard.
    /// </summary>
    public async Task<IReadOnlyList<EmailSendLog>> GetFailedEmailsAsync(int limit = 50)
    {
        if (_useInMemory)
        {
            return InMemoryLogs
                .Where(log => !log.Success)
                .OrderByDescending(log => log.Timestamp.ToDateTime())
                .Take(limit)
                .ToList();
        }

        try
        {
            var snapshot = await _db!.Collection("emailLogs")
                .WhereEqualTo("Success", false)
                .OrderByDescending("Timestamp")
                .Limit(limit)
                .GetSnapshotAsync();

            return snapshot.Documents
                .Select(doc => doc.ConvertTo<EmailSendLog>())
                .ToList();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[EmailLog] Error fetching failed emails: {ex.Message}");
            return new List<EmailSendLog>();
        }
    }

    /// <summary>
    /// Get email logs for a specific user.
    /// </summary>
    public async Task<IReadOnlyList<EmailSendLog>> GetUserEmailLogsAsync(string userId, int limit = 20)
    {
        if (_useInMemory)
        {
            return InMemoryLogs
                .Where(log => log.UserId == userId)
                .OrderByDescending(log => log.Timestamp.ToDateTime())
                .Take(limit)
                .ToList();
        }

        try
        {
            var snapshot = await _db!.Collection("emailLogs")
                .WhereEqualTo("UserId", userId)
                .OrderByDescending("Timestamp")
                .Limit(limit)
                .GetSnapshotAsync();

            return snapshot.Documents
                .Select(doc => doc.ConvertTo<EmailSendLog>())
                .ToList();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[EmailLog] Error fetching user email logs: {ex.Message}");
            return new List<EmailSendLog>();
        }
    }
}





