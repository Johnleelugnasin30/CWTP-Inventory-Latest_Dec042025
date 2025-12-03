using Google.Cloud.Firestore;

namespace NoSQlICTinventory.Models;

[FirestoreData]
public class AuditLog
{
    [FirestoreProperty] public string Id { get; set; } = string.Empty;
    [FirestoreProperty] public string ActorId { get; set; } = string.Empty;
    [FirestoreProperty] public string ActionType { get; set; } = string.Empty;
    [FirestoreProperty] public string TargetCollection { get; set; } = string.Empty;
    [FirestoreProperty] public string TargetId { get; set; } = string.Empty;
    [FirestoreProperty] public Dictionary<string, object> Diff { get; set; } = new();
    [FirestoreProperty] public Timestamp Timestamp { get; set; }
    [FirestoreProperty] public string? IpAddress { get; set; }
    [FirestoreProperty] public string? UserAgent { get; set; }
}

