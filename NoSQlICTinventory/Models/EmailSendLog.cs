using Google.Cloud.Firestore;

namespace NoSQlICTinventory.Models;

[FirestoreData]
public class EmailSendLog
{
    [FirestoreProperty] public string Id { get; set; } = string.Empty;
    [FirestoreProperty] public string Template { get; set; } = string.Empty; // e.g., "OTP", "Approval", "BorrowApproval"
    [FirestoreProperty] public string Recipient { get; set; } = string.Empty;
    [FirestoreProperty] public bool Success { get; set; }
    [FirestoreProperty] public string? ErrorMessage { get; set; }
    [FirestoreProperty] public string? UserId { get; set; }
    [FirestoreProperty] public string? RequestId { get; set; } // For borrow requests, etc.
    [FirestoreProperty] public Timestamp Timestamp { get; set; }
}





