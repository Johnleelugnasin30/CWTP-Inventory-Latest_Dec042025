using Google.Cloud.Firestore;

namespace NoSQlICTinventory.Models;

[FirestoreData]
public class BorrowRequest
{
    [FirestoreProperty] public string Id { get; set; } = string.Empty;
    [FirestoreProperty] public string ProductId { get; set; } = string.Empty;
    [FirestoreProperty] public string ProductName { get; set; } = string.Empty;
    [FirestoreProperty] public string UserId { get; set; } = string.Empty;
    [FirestoreProperty] public string UserEmail { get; set; } = string.Empty;
    [FirestoreProperty] public string Status { get; set; } = "pending"; // pending, approved, rejected, returned
    [FirestoreProperty] public string? Reason { get; set; }
    [FirestoreProperty] public Timestamp RequestedAt { get; set; }
    [FirestoreProperty] public Timestamp? ProcessedAt { get; set; }
    [FirestoreProperty] public string? ProcessedBy { get; set; }
    [FirestoreProperty] public string? RejectionReason { get; set; }
    
    // Date fields - user sets from/to dates when requesting
    [FirestoreProperty] public Timestamp? FromDate { get; set; } // User's requested start date
    [FirestoreProperty] public Timestamp? ToDate { get; set; } // User's requested end date
    [FirestoreProperty] public Timestamp? BorrowDate { get; set; } // Actual borrow date (when approved)
    [FirestoreProperty] public Timestamp? DueDate { get; set; } // Calculated due date
    [FirestoreProperty] public Timestamp? ReturnDate { get; set; }
    [FirestoreProperty] public string? QrCodeUrl { get; set; } // QR code for this specific borrow request
    
    // Extension fields
    [FirestoreProperty] public Timestamp? ExtensionRequestDate { get; set; } // When user requested extension
    [FirestoreProperty] public Timestamp? ExtensionToDate { get; set; } // New end date requested by user
    [FirestoreProperty] public string? ExtensionStatus { get; set; } // "pending", "approved", "rejected"
    [FirestoreProperty] public Timestamp? ExtensionApprovedDate { get; set; }
    [FirestoreProperty] public string? ExtensionApprovedBy { get; set; }
}

