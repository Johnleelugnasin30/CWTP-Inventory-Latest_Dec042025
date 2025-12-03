using Google.Cloud.Firestore;

namespace NoSQlICTinventory.Models;

[FirestoreData]
public class QrScanLog
{
    [FirestoreProperty] public string Id { get; set; } = string.Empty;
    [FirestoreProperty] public string QrType { get; set; } = string.Empty; // "product", "borrow", "maintenance"
    [FirestoreProperty] public string EntityId { get; set; } = string.Empty; // Product ID or Borrow Request ID
    [FirestoreProperty] public string? UserId { get; set; }
    [FirestoreProperty] public string? UserEmail { get; set; }
    [FirestoreProperty] public string? UserRole { get; set; }
    [FirestoreProperty] public string? Action { get; set; } // "view", "borrow", "return", "checkin", "checkout"
    [FirestoreProperty] public string? IpAddress { get; set; }
    [FirestoreProperty] public string? UserAgent { get; set; }
    [FirestoreProperty] public Timestamp ScannedAt { get; set; }
    [FirestoreProperty] public bool IsSuccessful { get; set; } = true;
    [FirestoreProperty] public string? ErrorMessage { get; set; }
    [FirestoreProperty] public Dictionary<string, object>? Metadata { get; set; } // Additional context data
}



