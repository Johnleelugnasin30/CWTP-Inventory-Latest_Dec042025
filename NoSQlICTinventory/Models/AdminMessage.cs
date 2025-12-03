using Google.Cloud.Firestore;

namespace NoSQlICTinventory.Models;

[FirestoreData]
public class AdminMessage
{
    [FirestoreProperty] public string Id { get; set; } = string.Empty;
    [FirestoreProperty] public string UserId { get; set; } = string.Empty;
    [FirestoreProperty] public string UserEmail { get; set; } = string.Empty;
    [FirestoreProperty] public string UserName { get; set; } = string.Empty;
    [FirestoreProperty] public string Subject { get; set; } = string.Empty;
    [FirestoreProperty] public string Message { get; set; } = string.Empty;
    [FirestoreProperty] public string Status { get; set; } = "unread"; // unread, read, replied
    [FirestoreProperty] public Timestamp CreatedAt { get; set; }
    [FirestoreProperty] public Timestamp? ReadAt { get; set; }
}



















