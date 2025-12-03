using System.Collections.Concurrent;
using Google.Cloud.Firestore;
using NoSQlICTinventory.Models;

namespace NoSQlICTinventory.Services;

public class CategoryImageService
{
    private readonly FirestoreDb? _db;
    private readonly bool _useInMemory;
    private const string CollectionName = "categoryImages";
    
    // Category-based default image URLs using placeholder images
    private static readonly Dictionary<string, string> DefaultCategoryImages = new()
    {
        { "Laptop", "https://images.unsplash.com/photo-1496181133206-80ce9b88a853?w=400&h=300&fit=crop" },
        { "Desktop", "https://images.unsplash.com/photo-1527864550417-7fd91fc51a46?w=400&h=300&fit=crop" },
        { "Camera", "https://images.unsplash.com/photo-1516035069371-29a1b244cc32?w=400&h=300&fit=crop" },
        { "Printer", "https://images.unsplash.com/photo-1611224923853-80b023f02d71?w=400&h=300&fit=crop" },
        { "Monitor", "https://images.unsplash.com/photo-1527443224154-c4a3942d3acf?w=400&h=300&fit=crop" },
        { "Other", "https://images.unsplash.com/photo-1563013544-6ae67c8e4e5a?w=400&h=300&fit=crop" }
    };

    // In-memory storage for custom category images
    private static readonly ConcurrentDictionary<string, string> CustomCategoryImages = new();

    public CategoryImageService(FirestoreDb? db = null, ServiceModeOptions? options = null)
    {
        _db = db;
        _useInMemory = db is null || (options?.UseMockData ?? false);
    }

    public async Task<string> GetImageUrlAsync(string category)
    {
        if (string.IsNullOrWhiteSpace(category))
            return DefaultCategoryImages["Other"];

        // Check for custom image URL first
        string? customUrl = null;
        
        if (_useInMemory)
        {
            CustomCategoryImages.TryGetValue(category, out customUrl);
        }
        else if (_db != null)
        {
            try
            {
                var doc = await _db.Collection(CollectionName).Document(category).GetSnapshotAsync();
                if (doc.Exists)
                {
                    customUrl = doc.GetValue<string>("ImageUrl");
                }
            }
            catch
            {
                // If Firestore fails, fall back to defaults
            }
        }

        // Return custom URL if available, otherwise check defaults, otherwise return "Other"
        if (!string.IsNullOrWhiteSpace(customUrl))
            return customUrl;

        return DefaultCategoryImages.TryGetValue(category, out var defaultUrl)
            ? defaultUrl
            : DefaultCategoryImages["Other"];
    }

    public static string GetImageUrl(string category)
    {
        // Static method for backward compatibility
        if (string.IsNullOrWhiteSpace(category))
            return DefaultCategoryImages["Other"];

        // Check custom images first
        if (CustomCategoryImages.TryGetValue(category, out var customUrl))
            return customUrl;

        return DefaultCategoryImages.TryGetValue(category, out var defaultUrl)
            ? defaultUrl
            : DefaultCategoryImages["Other"];
    }

    public async Task SetImageUrlAsync(string category, string imageUrl)
    {
        if (string.IsNullOrWhiteSpace(category))
            return;

        if (_useInMemory)
        {
            if (string.IsNullOrWhiteSpace(imageUrl))
            {
                CustomCategoryImages.TryRemove(category, out _);
            }
            else
            {
                CustomCategoryImages[category] = imageUrl;
            }
        }
        else if (_db != null)
        {
            try
            {
                var docRef = _db.Collection(CollectionName).Document(category);
                if (string.IsNullOrWhiteSpace(imageUrl))
                {
                    await docRef.DeleteAsync();
                }
                else
                {
                    await docRef.SetAsync(new Dictionary<string, object>
                    {
                        { "Category", category },
                        { "ImageUrl", imageUrl },
                        { "UpdatedAt", Timestamp.GetCurrentTimestamp() }
                    });
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error saving category image URL: {ex.Message}");
                throw;
            }
        }
    }

    public async Task<Dictionary<string, string>> GetAllCustomImageUrlsAsync()
    {
        var result = new Dictionary<string, string>();

        if (_useInMemory)
        {
            foreach (var kvp in CustomCategoryImages)
            {
                result[kvp.Key] = kvp.Value;
            }
        }
        else if (_db != null)
        {
            try
            {
                var snapshot = await _db.Collection(CollectionName).GetSnapshotAsync();
                foreach (var doc in snapshot.Documents)
                {
                    var category = doc.Id;
                    var imageUrl = doc.GetValue<string>("ImageUrl");
                    if (!string.IsNullOrWhiteSpace(imageUrl))
                    {
                        result[category] = imageUrl;
                    }
                }
            }
            catch
            {
                // Return empty dictionary if Firestore fails
            }
        }

        return result;
    }
}

