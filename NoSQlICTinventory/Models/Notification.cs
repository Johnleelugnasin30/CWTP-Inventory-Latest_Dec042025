using Google.Cloud.Firestore;

namespace NoSQlICTinventory.Models;

[FirestoreData]
public class Notification
{
    [FirestoreProperty] public string Id { get; set; } = string.Empty;
    [FirestoreProperty] public string Type { get; set; } = string.Empty; // "borrow_request", "return_request", "editor_message"
    [FirestoreProperty] public string Title { get; set; } = string.Empty;
    [FirestoreProperty] public string Message { get; set; } = string.Empty;
    [FirestoreProperty] public string? RelatedId { get; set; } // BorrowRequest Id, etc.
    [FirestoreProperty] public string? UserId { get; set; } // User who triggered the notification
    [FirestoreProperty] public string? UserEmail { get; set; }
    [FirestoreProperty] public string Status { get; set; } = "unread"; // unread, read
    [FirestoreProperty] public Timestamp CreatedAt { get; set; }
    [FirestoreProperty] public Timestamp? ReadAt { get; set; }
    [FirestoreProperty] public string? RecipientRole { get; set; } // "admin", "editor", "user"
}
















