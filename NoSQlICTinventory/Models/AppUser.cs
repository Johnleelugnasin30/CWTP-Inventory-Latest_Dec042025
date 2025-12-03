using Google.Cloud.Firestore;

namespace NoSQlICTinventory.Models;

[FirestoreData]
public class AppUser
{
    [FirestoreProperty] public string Id { get; set; } = string.Empty;
    [FirestoreProperty] public string Email { get; set; } = string.Empty;
    [FirestoreProperty] public string PasswordHash { get; set; } = string.Empty;
    [FirestoreProperty] public string Role { get; set; } = "user";
    [FirestoreProperty] public string Status { get; set; } = "pending";
    [FirestoreProperty] public Timestamp CreatedAt { get; set; }
    [FirestoreProperty] public Timestamp? ApprovedAt { get; set; }
    [FirestoreProperty] public Timestamp? LastLoginAt { get; set; }
    [FirestoreProperty] public string? Nickname { get; set; }
    [FirestoreProperty] public string? FirstName { get; set; }
    [FirestoreProperty] public string? LastName { get; set; }
    [FirestoreProperty] public string? ProfilePictureUrl { get; set; }
    
    // Computed property for full name
    public string FullName => !string.IsNullOrWhiteSpace(FirstName) || !string.IsNullOrWhiteSpace(LastName)
        ? $"{FirstName ?? ""} {LastName ?? ""}".Trim()
        : !string.IsNullOrWhiteSpace(Nickname) ? Nickname : Email;
}

