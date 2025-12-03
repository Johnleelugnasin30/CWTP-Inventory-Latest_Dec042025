using Google.Cloud.Firestore;

namespace NoSQlICTinventory.Models;

[FirestoreData]
public class LoginHistory
{
    [FirestoreProperty] public string Id { get; set; } = string.Empty;
    [FirestoreProperty] public string UserId { get; set; } = string.Empty;
    [FirestoreProperty] public string Email { get; set; } = string.Empty;
    [FirestoreProperty] public Timestamp Timestamp { get; set; }
    [FirestoreProperty] public Timestamp? LogoutTimestamp { get; set; }
    [FirestoreProperty] public string IpAddress { get; set; } = string.Empty;
}

