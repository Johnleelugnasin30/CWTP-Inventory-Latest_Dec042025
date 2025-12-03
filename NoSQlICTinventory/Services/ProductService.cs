using System.Collections.Concurrent;
using Google.Cloud.Firestore;
using Grpc.Core;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using NoSQlICTinventory.Models;

namespace NoSQlICTinventory.Services;

public class ProductService
{
    private readonly FirestoreDb? _db;
    private readonly bool _useInMemory;
    private readonly QrCodeService? _qrCodeService;
    private readonly IMemoryCache? _cache;
    private readonly ILogger<ProductService>? _logger;
    private readonly DualDatabaseService? _dualDb;
    private const string CollectionName = "products";
    private static readonly ConcurrentDictionary<string, Product> InMemoryProducts = new();
    private static bool _seeded;

    public ProductService(FirestoreDb? db = null, ServiceModeOptions? options = null, QrCodeService? qrCodeService = null, IMemoryCache? cache = null, ILogger<ProductService>? logger = null, DualDatabaseService? dualDb = null)
    {
        _db = db;
        _useInMemory = db is null || (options?.UseMockData ?? false);
        _qrCodeService = qrCodeService;
        _cache = cache;
        _logger = logger;
        _dualDb = dualDb;

        if (_useInMemory)
        {
            SeedProducts();
        }
    }

    public async Task<IReadOnlyList<Product>> GetAllAsync()
    {
        if (_useInMemory)
        {
            return await Task.FromResult(InMemoryProducts.Values
                .Where(p => !p.IsDeleted && !p.Name.StartsWith("[Category Placeholder:", StringComparison.OrdinalIgnoreCase))
                .ToList());
        }

        // Check cache first
        const string cacheKey = "products_all";
        if (_cache != null && _cache.TryGetValue(cacheKey, out IReadOnlyList<Product>? cached))
        {
            return cached!;
        }

        try
        {
            // Use Firestore filter - avoid OrderBy to prevent index requirement
            // Sort in memory instead to avoid needing composite index
            Query query = _db!.Collection(CollectionName)
                .WhereEqualTo("IsDeleted", false)
                .Limit(2000);

            QuerySnapshot snapshot = await query.GetSnapshotAsync();
            
            var products = snapshot.Documents
                .Select(d => d.ConvertTo<Product>())
                .Where(p => !p.Name.StartsWith("[Category Placeholder:", StringComparison.OrdinalIgnoreCase))
                .OrderBy(p => p.Name) // Sort in memory instead of Firestore
                .ToList();

            // Cache for 3 minutes
            if (_cache != null)
            {
                _cache.Set(cacheKey, products, TimeSpan.FromMinutes(3));
            }

            return products;
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.ResourceExhausted)
        {
            _logger?.LogWarning("Firestore quota exceeded in GetAllAsync, attempting to return cached data");
            
            // Try to return cached data even if expired
            if (_cache != null && _cache.TryGetValue(cacheKey, out IReadOnlyList<Product>? expiredCache))
            {
                return expiredCache!;
            }

            // Return empty list if no cache available
            _logger?.LogError("No cached data available, returning empty list");
            return new List<Product>();
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.FailedPrecondition)
        {
            _logger?.LogWarning("Firestore index required in GetAllAsync, fetching without filter and sorting in memory");
            
            // Fallback: Fetch all products and filter/sort in memory
            try
            {
                QuerySnapshot snapshot = await _db!.Collection(CollectionName)
                    .Limit(2000)
                    .GetSnapshotAsync();
                
                var products = snapshot.Documents
                    .Select(d => d.ConvertTo<Product>())
                    .Where(p => !p.IsDeleted && !p.Name.StartsWith("[Category Placeholder:", StringComparison.OrdinalIgnoreCase))
                    .OrderBy(p => p.Name)
                    .ToList();

                // Cache for 3 minutes
                if (_cache != null)
                {
                    _cache.Set(cacheKey, products, TimeSpan.FromMinutes(3));
                }

                return products;
            }
            catch (Exception fallbackEx)
            {
                _logger?.LogError(fallbackEx, "Error in fallback query for products");
                
                // Try to return cached data
                if (_cache != null && _cache.TryGetValue(cacheKey, out IReadOnlyList<Product>? errorCache))
                {
                    return errorCache!;
                }

                return new List<Product>();
            }
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error fetching products from Firestore");
            
            // Try to return cached data on any error
            if (_cache != null && _cache.TryGetValue(cacheKey, out IReadOnlyList<Product>? errorCache))
            {
                return errorCache!;
            }

            return new List<Product>();
        }
    }

    public async Task<IReadOnlyList<Product>> GetDeletedAsync()
    {
        if (_useInMemory)
        {
            return await Task.FromResult(InMemoryProducts.Values.Where(p => p.IsDeleted).ToList());
        }

        QuerySnapshot snapshot = await _db!.Collection(CollectionName)
            .WhereEqualTo("IsDeleted", true)
            .GetSnapshotAsync();
        return snapshot.Documents.Select(d => d.ConvertTo<Product>()).ToList();
    }

    public async Task<Product?> GetAsync(string id)
    {
        if (_useInMemory)
        {
            InMemoryProducts.TryGetValue(id, out var product);
            return await Task.FromResult(product);
        }

        DocumentSnapshot snap = await _db!.Collection(CollectionName).Document(id).GetSnapshotAsync();
        var foundProduct = snap.Exists ? snap.ConvertTo<Product>() : null;
        // Return product even if deleted (for recycle bin access)
        return foundProduct;
    }

    public async Task<string> CreateAsync(Product product, string updatedBy)
    {
        product.Id = Guid.NewGuid().ToString();
        product.LastUpdatedAt = Timestamp.GetCurrentTimestamp();
        product.LastUpdatedBy = updatedBy;

        // Set category-based image URL if ImageUrl is empty
        if (string.IsNullOrWhiteSpace(product.ImageUrl))
        {
            product.ImageUrl = CategoryImageService.GetImageUrl(product.Category);
        }

        // Set status automatically based on quantity
        if (string.IsNullOrWhiteSpace(product.Status))
        {
            if (product.Quantity > 0)
            {
                product.Status = "available";
            }
            else
            {
                product.Status = "borrowed";
            }
        }

        // Generate QR code for the product
        if (_qrCodeService != null && string.IsNullOrWhiteSpace(product.QrUrl))
        {
            try
            {
                // Generate QR code with signed URL (long-lived for products)
                product.QrUrl = _qrCodeService.GenerateQrCode(
                    product.Id,
                    qrData: null, // Will use default format (/QR/Asset/{id})
                    product.ImageUrl,
                    product.Name,
                    product.Description,
                    action: null,
                    useSignedUrl: true
                );
                product.QrData = $"/QR/Asset/{product.Id}"; // Store QR data for reference
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error generating QR code for product: {ex.Message}");
                // Continue without QR code - it's not critical
            }
        }

        if (_useInMemory)
        {
            InMemoryProducts[product.Id] = product;
            return await Task.FromResult(product.Id);
        }

        DocumentReference doc = _db!.Collection(CollectionName).Document(product.Id);
        await doc.SetAsync(product);
        
        // Sync to MySQL
        if (_dualDb != null)
        {
            await _dualDb.SyncProductToMySqlAsync(product);
        }
        
        // Invalidate cache
        _cache?.Remove("products_all");
        
        return doc.Id;
    }

    public async Task UpdateAsync(Product product, string updatedBy)
    {
        product.LastUpdatedAt = Timestamp.GetCurrentTimestamp();
        product.LastUpdatedBy = updatedBy;

        // Get the original product to check if category changed
        var originalProduct = await GetAsync(product.Id);
        
        // Update category-based image URL if category changed or ImageUrl is empty
        bool categoryChanged = originalProduct != null && !originalProduct.Category.Equals(product.Category, StringComparison.OrdinalIgnoreCase);
        
        if (categoryChanged || string.IsNullOrWhiteSpace(product.ImageUrl))
        {
            product.ImageUrl = CategoryImageService.GetImageUrl(product.Category);
        }

        // Regenerate QR code with updated product information (always regenerate to ensure it's up to date)
        if (_qrCodeService != null)
        {
            try
            {
                // Regenerate QR code with signed URL and updated information
                product.QrUrl = _qrCodeService.GenerateQrCode(
                    product.Id,
                    qrData: null, // Will use default format (/QR/Asset/{id})
                    product.ImageUrl, // Use updated image URL (may be new category image)
                    product.Name,
                    product.Description,
                    action: null,
                    useSignedUrl: true
                );
                product.QrData = $"/QR/Asset/{product.Id}"; // Store QR data for reference
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error regenerating QR code for product: {ex.Message}");
                // Continue without QR code update - it's not critical
            }
        }

        if (_useInMemory)
        {
            InMemoryProducts[product.Id] = product;
            await Task.CompletedTask;
            return;
        }

        // Invalidate cache BEFORE updating to ensure fresh data
        _cache?.Remove("products_all");
        
        // Use UpdateAsync instead of SetAsync to avoid overwriting fields that might not be in the model
        var updates = new Dictionary<string, object>
        {
            { "Name", product.Name },
            { "Description", product.Description },
            { "Category", product.Category },
            { "Quantity", product.Quantity },
            { "Status", product.Status },
            { "ImageUrl", product.ImageUrl },
            { "LastUpdatedAt", product.LastUpdatedAt },
            { "LastUpdatedBy", product.LastUpdatedBy },
            { "QrData", product.QrData ?? "" },
            { "QrUrl", product.QrUrl ?? "" }
        };

        await _db!.Collection(CollectionName).Document(product.Id).UpdateAsync(updates);
        
        // Sync to MySQL
        if (_dualDb != null)
        {
            await _dualDb.SyncProductToMySqlAsync(product);
        }
        
        // Invalidate cache
        _cache?.Remove("products_all");
    }

    public async Task DeleteAsync(string id, string deletedBy)
    {
        // Soft delete - move to recycle bin
        var product = await GetAsync(id);
        if (product == null) return;

        product.IsDeleted = true;
        product.DeletedAt = Timestamp.GetCurrentTimestamp();
        product.DeletedBy = deletedBy;

        if (_useInMemory)
        {
            InMemoryProducts[product.Id] = product;
            await Task.CompletedTask;
            return;
        }

        await _db!.Collection(CollectionName).Document(id).UpdateAsync(new Dictionary<string, object>
        {
            { "IsDeleted", true },
            { "DeletedAt", Timestamp.GetCurrentTimestamp() },
            { "DeletedBy", deletedBy }
        });
        
        // Sync to MySQL
        if (_dualDb != null && product != null)
        {
            product.IsDeleted = true;
            product.DeletedAt = Timestamp.GetCurrentTimestamp();
            product.DeletedBy = deletedBy;
            await _dualDb.SyncProductToMySqlAsync(product);
        }
        
        // Invalidate cache
        _cache?.Remove("products_all");
    }

    public async Task RestoreAsync(string id, string restoredBy)
    {
        var product = await GetAsync(id);
        if (product == null) return;

        product.IsDeleted = false;
        product.DeletedAt = null;
        product.DeletedBy = null;
        product.LastUpdatedBy = restoredBy;
        product.LastUpdatedAt = Timestamp.GetCurrentTimestamp();

        if (_useInMemory)
        {
            InMemoryProducts[product.Id] = product;
            await Task.CompletedTask;
            return;
        }

        var updates = new Dictionary<string, object>
        {
            { "IsDeleted", false },
            { "LastUpdatedBy", restoredBy },
            { "LastUpdatedAt", Timestamp.GetCurrentTimestamp() }
        };
        
        // Clear deleted fields using FieldValue.Delete to remove them from document
        updates["DeletedAt"] = FieldValue.Delete;
        updates["DeletedBy"] = FieldValue.Delete;
        
        await _db!.Collection(CollectionName).Document(id).UpdateAsync(updates);
        
        // Sync to MySQL
        if (_dualDb != null && product != null)
        {
            product.IsDeleted = false;
            product.DeletedAt = default(Timestamp?);
            product.DeletedBy = null;
            product.LastUpdatedBy = restoredBy;
            product.LastUpdatedAt = Timestamp.GetCurrentTimestamp();
            await _dualDb.SyncProductToMySqlAsync(product);
        }
        
        // Invalidate cache
        _cache?.Remove("products_all");
    }

    public async Task PermanentDeleteAsync(string id)
    {
        // Permanent delete - remove from database
        Product? product = await GetAsync(id);
        
        if (_useInMemory)
        {
            InMemoryProducts.TryRemove(id, out _);
            if (product != null && _qrCodeService != null)
            {
                _qrCodeService.DeleteQrCode(product.QrUrl);
            }
            await Task.CompletedTask;
            return;
        }

        await _db!.Collection(CollectionName).Document(id).DeleteAsync();
        
        // Delete from MySQL
        if (_dualDb != null)
        {
            await _dualDb.DeleteProductFromMySqlAsync(id);
        }
        
        if (product != null && _qrCodeService != null)
        {
            _qrCodeService.DeleteQrCode(product.QrUrl);
        }
        
        // Invalidate cache
        _cache?.Remove("products_all");
    }

    /// <summary>
    /// Adjusts product quantity with transaction safety and validation rules.
    /// </summary>
    public async Task<AdjustQuantityResult> AdjustQuantityAsync(
        string productId, 
        int newQuantity, 
        string adjustedBy, 
        string reason, 
        string? reference = null,
        bool isInline = false,
        string? ipAddress = null,
        string? userAgent = null,
        BorrowingService? borrowingService = null,
        AuditService? auditService = null,
        string? attachmentUrl = null)
    {
        if (string.IsNullOrEmpty(productId))
            throw new ArgumentException("Product ID is required", nameof(productId));
        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("Reason is required", nameof(reason));
        if (newQuantity < 0)
            throw new ArgumentException("Quantity cannot be negative", nameof(newQuantity));

        var product = await GetAsync(productId);
        if (product == null)
            throw new InvalidOperationException("Product not found");

        int oldQuantity = product.Quantity;
        int delta = newQuantity - oldQuantity;

        // Get active borrow count for this product
        int activeBorrowCount = 0;
        if (borrowingService != null)
        {
            var allBorrows = await borrowingService.GetAllAsync();
            activeBorrowCount = allBorrows.Count(b => 
                b.ProductId == productId && 
                b.Status == "approved" && 
                b.ReturnDate == null);
        }

        // Validation: Cannot set below active borrow count
        if (newQuantity < activeBorrowCount)
        {
            throw new InvalidOperationException(
                $"Cannot set quantity below {activeBorrowCount} while {activeBorrowCount} item(s) are checked out.");
        }

        // Update status based on quantity
        string newStatus = newQuantity == 0 ? "Out of stock" : "available";
        if (product.Status == "broken")
        {
            newStatus = "broken"; // Preserve broken status
        }

        if (_useInMemory)
        {
            product.Quantity = newQuantity;
            product.Status = newStatus;
            product.LastUpdatedAt = Timestamp.GetCurrentTimestamp();
            product.LastUpdatedBy = adjustedBy;
            InMemoryProducts[product.Id] = product;

            // Log audit
            if (auditService != null)
            {
                var diff = new Dictionary<string, object>
                {
                    { "Quantity", new Dictionary<string, object> { { "old", oldQuantity }, { "new", newQuantity }, { "delta", delta } } },
                    { "Status", new Dictionary<string, object> { { "old", product.Status }, { "new", newStatus } } },
                    { "Reason", reason },
                    { "Reference", reference ?? "" },
                    { "IsInline", isInline }
                };
                await auditService.LogAsync(adjustedBy, "stock_adjust", "products", productId, diff, ipAddress, userAgent);
            }

            // Sync to MySQL
            if (_dualDb != null)
            {
                await _dualDb.SyncProductToMySqlAsync(product);
            }

            _cache?.Remove("products_all");

            return new AdjustQuantityResult
            {
                Success = true,
                OldQuantity = oldQuantity,
                NewQuantity = newQuantity,
                Delta = delta,
                NewStatus = newStatus
            };
        }

        // Use Firestore transaction for atomicity
        try
        {
            await _db!.RunTransactionAsync(async transaction =>
            {
                // Re-read product within transaction to get latest state
                DocumentSnapshot snapshot = await transaction.GetSnapshotAsync(
                    _db.Collection(CollectionName).Document(productId));
                
                if (!snapshot.Exists)
                {
                    throw new InvalidOperationException("Product not found");
                }

                var currentProduct = snapshot.ConvertTo<Product>();
                int currentQuantity = currentProduct.Quantity;

                // Re-validate with current state
                if (newQuantity < activeBorrowCount)
                {
                    throw new InvalidOperationException(
                        $"Cannot set quantity below {activeBorrowCount} while {activeBorrowCount} item(s) are checked out.");
                }

                // Update product
                var updates = new Dictionary<string, object>
                {
                    { "Quantity", newQuantity },
                    { "Status", newStatus },
                    { "LastUpdatedAt", Timestamp.GetCurrentTimestamp() },
                    { "LastUpdatedBy", adjustedBy }
                };

                transaction.Update(_db.Collection(CollectionName).Document(productId), updates);
            });

            // Update local product object
            product.Quantity = newQuantity;
            product.Status = newStatus;
            product.LastUpdatedAt = Timestamp.GetCurrentTimestamp();
            product.LastUpdatedBy = adjustedBy;

            // Log audit
            if (auditService != null)
            {
                var diff = new Dictionary<string, object>
                {
                    { "Quantity", new Dictionary<string, object> { { "old", oldQuantity }, { "new", newQuantity }, { "delta", delta } } },
                    { "Status", new Dictionary<string, object> { { "old", product.Status }, { "new", newStatus } } },
                    { "Reason", reason },
                    { "Reference", reference ?? "" },
                    { "IsInline", isInline }
                };
                await auditService.LogAsync(adjustedBy, "stock_adjust", "products", productId, diff, ipAddress, userAgent);
            }

            // Sync to MySQL
            if (_dualDb != null)
            {
                await _dualDb.SyncProductToMySqlAsync(product);
            }

            // Invalidate cache
            _cache?.Remove("products_all");

            return new AdjustQuantityResult
            {
                Success = true,
                OldQuantity = oldQuantity,
                NewQuantity = newQuantity,
                Delta = delta,
                NewStatus = newStatus
            };
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error adjusting quantity for product {ProductId}", productId);
            throw;
        }
    }

    private void SeedProducts()
    {
        if (_seeded)
        {
            return;
        }

        var timestamp = Timestamp.GetCurrentTimestamp();
        var samples = new[]
        {
            new Product
            {
                Id = Guid.NewGuid().ToString(),
                Name = "Dell Latitude 7420",
                Description = "Intel Core i7-1185G7, 16GB RAM, 512GB SSD, 14-inch FHD Display",
                Category = "Laptop",
                Quantity = 8,
                QrUrl = "/qr/demo-laptop1.png",
                LastUpdatedBy = "admin@example.com",
                LastUpdatedAt = timestamp
            },
            new Product
            {
                Id = Guid.NewGuid().ToString(),
                Name = "HP EliteBook 840 G8",
                Description = "Intel Core i5-1135G7, 8GB RAM, 256GB SSD, 14-inch Display",
                Category = "Laptop",
                Quantity = 5,
                QrUrl = "/qr/demo-laptop2.png",
                LastUpdatedBy = "admin@example.com",
                LastUpdatedAt = timestamp
            },
            new Product
            {
                Id = Guid.NewGuid().ToString(),
                Name = "Lenovo ThinkPad X1 Carbon",
                Description = "Intel Core i7-1165G7, 16GB RAM, 1TB SSD, 14-inch 4K Display",
                Category = "Laptop",
                Quantity = 3,
                QrUrl = "/qr/demo-laptop3.png",
                LastUpdatedBy = "admin@example.com",
                LastUpdatedAt = timestamp
            },
            new Product
            {
                Id = Guid.NewGuid().ToString(),
                Name = "Dell OptiPlex 7090",
                Description = "Intel Core i5-11500, 8GB RAM, 256GB SSD, Windows 11 Pro",
                Category = "Desktop",
                Quantity = 12,
                QrUrl = "/qr/demo-desktop1.png",
                LastUpdatedBy = "admin@example.com",
                LastUpdatedAt = timestamp
            },
            new Product
            {
                Id = Guid.NewGuid().ToString(),
                Name = "HP ProDesk 600 G6",
                Description = "Intel Core i7-10700, 16GB RAM, 512GB SSD, Windows 11 Pro",
                Category = "Desktop",
                Quantity = 6,
                QrUrl = "/qr/demo-desktop2.png",
                LastUpdatedBy = "admin@example.com",
                LastUpdatedAt = timestamp
            },
            new Product
            {
                Id = Guid.NewGuid().ToString(),
                Name = "Canon EOS R6",
                Description = "20.1MP Full-Frame Mirrorless Camera, 4K Video Recording",
                Category = "Camera",
                Quantity = 4,
                QrUrl = "/qr/demo-camera1.png",
                LastUpdatedBy = "admin@example.com",
                LastUpdatedAt = timestamp
            },
            new Product
            {
                Id = Guid.NewGuid().ToString(),
                Name = "Sony Alpha 7 III",
                Description = "24.2MP Full-Frame Mirrorless Camera, 4K HDR Video",
                Category = "Camera",
                Quantity = 3,
                QrUrl = "/qr/demo-camera2.png",
                LastUpdatedBy = "admin@example.com",
                LastUpdatedAt = timestamp
            },
            new Product
            {
                Id = Guid.NewGuid().ToString(),
                Name = "Nikon D850",
                Description = "45.7MP Full-Frame DSLR Camera, 4K UHD Video",
                Category = "Camera",
                Quantity = 2,
                QrUrl = "/qr/demo-camera3.png",
                LastUpdatedBy = "admin@example.com",
                LastUpdatedAt = timestamp
            }
        };

        foreach (var product in samples)
        {
            InMemoryProducts[product.Id] = product;
        }

        _seeded = true;
    }

    public async Task<IReadOnlyList<string>> GetAllCategoriesAsync()
    {
        // Get all products including placeholders for category listing
        IReadOnlyList<Product> allProducts;
        
        if (_useInMemory)
        {
            allProducts = await Task.FromResult(InMemoryProducts.Values
                .Where(p => !p.IsDeleted)
                .ToList());
        }
        else
        {
            QuerySnapshot snapshot = await _db!.Collection(CollectionName)
                .GetSnapshotAsync();
            
            allProducts = snapshot.Documents
                .Select(d => d.ConvertTo<Product>())
                .Where(p => !p.IsDeleted)
                .ToList();
        }
        
        return allProducts
            .Select(p => p.Category)
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Distinct()
            .OrderBy(c => c)
            .ToList();
    }

    public async Task UpdateCategoryAsync(string oldCategory, string newCategory, string updatedBy)
    {
        if (string.IsNullOrWhiteSpace(oldCategory) || string.IsNullOrWhiteSpace(newCategory))
            return;

        if (oldCategory.Equals(newCategory, StringComparison.OrdinalIgnoreCase))
            return;

        // Get ALL products including placeholders - this is critical for category updates
        IReadOnlyList<Product> allProducts;
        if (_useInMemory)
        {
            allProducts = InMemoryProducts.Values
                .Where(p => !p.IsDeleted)
                .ToList();
        }
        else
        {
            QuerySnapshot snapshot = await _db!.Collection(CollectionName)
                .WhereEqualTo("IsDeleted", false)
                .GetSnapshotAsync();
            
            allProducts = snapshot.Documents
                .Select(d => d.ConvertTo<Product>())
                .ToList();
        }
        
        // Update ALL products with this category, including placeholders
        var productsToUpdate = allProducts
            .Where(p => p.Category.Equals(oldCategory, StringComparison.OrdinalIgnoreCase))
            .ToList();

        // Get custom image URL for the old category to preserve it
        var categoryImageService = new CategoryImageService(_db, _useInMemory ? new ServiceModeOptions { UseMockData = true } : null);
        var oldCategoryCustomImage = await categoryImageService.GetImageUrlAsync(oldCategory);
        var oldCategoryDefaultImage = CategoryImageService.GetImageUrl(oldCategory);
        var newCategoryDefaultImage = CategoryImageService.GetImageUrl(newCategory);
        var newCategoryCustomImage = await categoryImageService.GetImageUrlAsync(newCategory);
        
        // If old category had a custom image (different from default), preserve it for the new category
        if (oldCategoryCustomImage != oldCategoryDefaultImage && !string.IsNullOrWhiteSpace(oldCategoryCustomImage))
        {
            // Copy the custom image to the new category
            await categoryImageService.SetImageUrlAsync(newCategory, oldCategoryCustomImage);
            newCategoryCustomImage = oldCategoryCustomImage;
        }
        
        foreach (var product in productsToUpdate)
        {
            product.Category = newCategory;
            product.LastUpdatedBy = updatedBy;
            product.LastUpdatedAt = Timestamp.GetCurrentTimestamp();
            
            // Preserve custom category images - check if product was using category image
            var wasUsingOldCategoryImage = string.IsNullOrWhiteSpace(product.ImageUrl) || 
                                          product.ImageUrl == oldCategoryDefaultImage || 
                                          product.ImageUrl == oldCategoryCustomImage;
            
            // Only update image if it was using the category's image (default or custom)
            // If it has a custom product-specific image, preserve it
            if (wasUsingOldCategoryImage)
            {
                // Use the new category's image (which now has the old category's custom image if it existed)
                product.ImageUrl = newCategoryCustomImage;
            }
            // If product has a custom image that doesn't match category images, preserve it (no change needed)

            if (_useInMemory)
            {
                InMemoryProducts[product.Id] = product;
            }
            else
            {
                await _db!.Collection(CollectionName).Document(product.Id).UpdateAsync(new Dictionary<string, object>
                {
                    { "Category", newCategory },
                    { "LastUpdatedBy", updatedBy },
                    { "LastUpdatedAt", Timestamp.GetCurrentTimestamp() },
                    { "ImageUrl", product.ImageUrl }
                });
            }
        }
        
        // Invalidate cache after category update
        _cache?.Remove("products_all");
    }

    public async Task DeleteCategoryAsync(string category, string deletedBy)
    {
        if (string.IsNullOrWhiteSpace(category))
            return;

        var products = await GetAllAsync();
        var productsInCategory = products.Where(p => p.Category.Equals(category, StringComparison.OrdinalIgnoreCase)).ToList();

        // Move all products in this category to "Other" category
        foreach (var product in productsInCategory)
        {
            product.Category = "Other";
            product.LastUpdatedBy = deletedBy;
            product.LastUpdatedAt = Timestamp.GetCurrentTimestamp();
            
            // Update image URL to "Other" category image
            if (string.IsNullOrWhiteSpace(product.ImageUrl) || 
                product.ImageUrl == CategoryImageService.GetImageUrl(category))
            {
                product.ImageUrl = CategoryImageService.GetImageUrl("Other");
            }

            if (_useInMemory)
            {
                InMemoryProducts[product.Id] = product;
            }
            else
            {
                await _db!.Collection(CollectionName).Document(product.Id).UpdateAsync(new Dictionary<string, object>
                {
                    { "Category", "Other" },
                    { "LastUpdatedBy", deletedBy },
                    { "LastUpdatedAt", Timestamp.GetCurrentTimestamp() },
                    { "ImageUrl", product.ImageUrl }
                });
            }
        }
    }

    public async Task<IReadOnlyList<Product>> GetByCategoryAsync(string category)
    {
        var products = await GetAllAsync();
        return products.Where(p => p.Category.Equals(category, StringComparison.OrdinalIgnoreCase)).ToList();
    }
}

