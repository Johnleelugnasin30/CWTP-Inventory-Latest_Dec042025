using Google.Cloud.Firestore;

namespace NoSQlICTinventory.Models;

[FirestoreData]
public class Product
{
    [FirestoreProperty] public string Id { get; set; } = string.Empty;
    [FirestoreProperty] public string Name { get; set; } = string.Empty;
    [FirestoreProperty] public string Description { get; set; } = string.Empty;
    [FirestoreProperty] public string Category { get; set; } = string.Empty;
    [FirestoreProperty] public int Quantity { get; set; }
    [FirestoreProperty] public string ImageUrl { get; set; } = string.Empty;
    [FirestoreProperty] public string QrUrl { get; set; } = string.Empty;
    [FirestoreProperty] public string QrData { get; set; } = string.Empty; // Editable QR code data
    [FirestoreProperty] public string Status { get; set; } = "available"; // available, borrowed, broken
    [FirestoreProperty] public string LastUpdatedBy { get; set; } = string.Empty;
    [FirestoreProperty] public Timestamp LastUpdatedAt { get; set; }
    [FirestoreProperty] public bool IsDeleted { get; set; } = false;
    [FirestoreProperty] public Timestamp? DeletedAt { get; set; }
    [FirestoreProperty] public string? DeletedBy { get; set; }
}

