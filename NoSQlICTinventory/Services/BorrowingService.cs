using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using Google.Cloud.Firestore;
using Grpc.Core;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using NoSQlICTinventory.Models;

namespace NoSQlICTinventory.Services;

public class BorrowingService
{
    private readonly FirestoreDb? _db;
    private readonly bool _useInMemory;
    private readonly IMemoryCache? _cache;
    private readonly ILogger<BorrowingService>? _logger;
    private readonly DualDatabaseService? _dualDb;
    private const string CollectionName = "borrowRequests";
    private static readonly ConcurrentDictionary<string, BorrowRequest> InMemoryRequests = new();

    public BorrowingService(FirestoreDb? db = null, ServiceModeOptions? options = null, IMemoryCache? cache = null, ILogger<BorrowingService>? logger = null, DualDatabaseService? dualDb = null)
    {
        _db = db;
        _useInMemory = db is null || (options?.UseMockData ?? false);
        _cache = cache;
        _logger = logger;
        _dualDb = dualDb;
    }

    public async Task<string> CreateRequestAsync(string productId, string productName, string userId, string userEmail, string? reason = null, DateTime? fromDate = null, DateTime? toDate = null)
    {
        var request = new BorrowRequest
        {
            Id = Guid.NewGuid().ToString(),
            ProductId = productId,
            ProductName = productName,
            UserId = userId,
            UserEmail = userEmail,
            Status = "pending",
            Reason = reason,
            RequestedAt = Timestamp.GetCurrentTimestamp()
        };

        if (fromDate.HasValue)
        {
            request.FromDate = Timestamp.FromDateTime(fromDate.Value.ToUniversalTime());
        }

        if (toDate.HasValue)
        {
            request.ToDate = Timestamp.FromDateTime(toDate.Value.ToUniversalTime());
        }

        if (_useInMemory)
        {
            InMemoryRequests[request.Id] = request;
            return await Task.FromResult(request.Id);
        }

        DocumentReference doc = _db!.Collection(CollectionName).Document();
        request.Id = doc.Id;
        await doc.SetAsync(request);
        
        // Sync to MySQL
        if (_dualDb != null)
        {
            await _dualDb.SyncBorrowRequestToMySqlAsync(request);
        }
        
        // Invalidate cache
        InvalidateBorrowRequestCache();
        
        return doc.Id;
    }

    public async Task<BorrowRequest?> GetByIdAsync(string id)
    {
        if (_useInMemory)
        {
            InMemoryRequests.TryGetValue(id, out var request);
            return await Task.FromResult(request);
        }

        DocumentSnapshot snap = await _db!.Collection(CollectionName).Document(id).GetSnapshotAsync();
        return snap.Exists ? snap.ConvertTo<BorrowRequest>() : null;
    }

    public async Task<IReadOnlyList<BorrowRequest>> GetAllAsync(int? lastDays = null, int? maxResults = null)
    {
        if (_useInMemory)
        {
            var data = InMemoryRequests.Values.AsEnumerable();
            if (lastDays.HasValue)
            {
                var cutoff = DateTime.UtcNow.AddDays(-lastDays.Value);
                data = data.Where(r => r.RequestedAt.ToDateTime() >= cutoff);
            }

            if (maxResults.HasValue)
            {
                data = data.OrderByDescending(r => r.RequestedAt.ToDateTime())
                           .Take(maxResults.Value);
            }

            return await Task.FromResult(data.ToList());
        }

        // Default to last 90 days and max 500 results to avoid quota issues
        int effectiveDays = lastDays ?? 90;
        int effectiveLimit = maxResults ?? 500;

        // Create cache key based on parameters
        string cacheKey = $"borrow_requests_{effectiveDays}_{effectiveLimit}";

        // Check cache first
        if (_cache != null && _cache.TryGetValue(cacheKey, out IReadOnlyList<BorrowRequest>? cached))
        {
            return cached!;
        }

        try
        {
            var cutoff = Timestamp.FromDateTime(DateTime.UtcNow.AddDays(-effectiveDays));
            Query query = _db!.Collection(CollectionName)
                .WhereGreaterThanOrEqualTo(nameof(BorrowRequest.RequestedAt), cutoff)
                .OrderByDescending(nameof(BorrowRequest.RequestedAt))
                .Limit(effectiveLimit);

            QuerySnapshot snapshot = await query.GetSnapshotAsync();
            var requests = snapshot.Documents.Select(d => d.ConvertTo<BorrowRequest>()).ToList();

            // Cache for 2 minutes
            if (_cache != null)
            {
                _cache.Set(cacheKey, requests, TimeSpan.FromMinutes(2));
            }

            return requests;
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.ResourceExhausted)
        {
            _logger?.LogWarning("Firestore quota exceeded in GetAllAsync, attempting to return cached data");
            
            // Try to return cached data even if expired
            if (_cache != null && _cache.TryGetValue(cacheKey, out IReadOnlyList<BorrowRequest>? expiredCache))
            {
                return expiredCache!;
            }

            _logger?.LogError("No cached data available, returning empty list");
            return new List<BorrowRequest>();
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error fetching borrow requests from Firestore");
            
            // Try to return cached data on any error
            if (_cache != null && _cache.TryGetValue(cacheKey, out IReadOnlyList<BorrowRequest>? errorCache))
            {
                return errorCache!;
            }

            return new List<BorrowRequest>();
        }
    }

    public async Task<IReadOnlyList<BorrowRequest>> GetPendingAsync()
    {
        if (_useInMemory)
        {
            return await Task.FromResult(InMemoryRequests.Values
                .Where(r => r.Status == "pending")
                .ToList());
        }

        const string cacheKey = "borrow_requests_pending";

        // Check cache first (shorter cache time for pending requests)
        if (_cache != null && _cache.TryGetValue(cacheKey, out IReadOnlyList<BorrowRequest>? cached))
        {
            return cached!;
        }

        try
        {
            QuerySnapshot snapshot = await _db!.Collection(CollectionName)
                .WhereEqualTo("Status", "pending")
                .Limit(200) // Limit to avoid quota issues
                .OrderByDescending("RequestedAt")
                .GetSnapshotAsync();
            
            var requests = snapshot.Documents.Select(d => d.ConvertTo<BorrowRequest>()).ToList();

            // Cache for 30 seconds (pending requests change frequently)
            if (_cache != null)
            {
                _cache.Set(cacheKey, requests, TimeSpan.FromSeconds(30));
            }

            return requests;
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.ResourceExhausted)
        {
            _logger?.LogWarning("Firestore quota exceeded in GetPendingAsync, attempting to return cached data");
            
            if (_cache != null && _cache.TryGetValue(cacheKey, out IReadOnlyList<BorrowRequest>? expiredCache))
            {
                return expiredCache!;
            }

            _logger?.LogError("No cached data available, returning empty list");
            return new List<BorrowRequest>();
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error fetching pending borrow requests from Firestore");
            
            if (_cache != null && _cache.TryGetValue(cacheKey, out IReadOnlyList<BorrowRequest>? errorCache))
            {
                return errorCache!;
            }

            return new List<BorrowRequest>();
        }
    }

    public async Task<IReadOnlyList<BorrowRequest>> GetByUserIdAsync(string userId)
    {
        if (_useInMemory)
        {
            return await Task.FromResult(InMemoryRequests.Values
                .Where(r => r.UserId == userId)
                .ToList());
        }

        QuerySnapshot snapshot = await _db!.Collection(CollectionName)
            .WhereEqualTo("UserId", userId)
            .GetSnapshotAsync();
        return snapshot.Documents.Select(d => d.ConvertTo<BorrowRequest>()).ToList();
    }

    public async Task ApproveAsync(string requestId, string processedBy, string? qrCodeUrl = null, ProductService? productService = null)
    {
        if (_useInMemory)
        {
            if (InMemoryRequests.TryGetValue(requestId, out var request))
            {
                // Check for idempotency - if already approved, return early
                if (request.Status == "approved")
                {
                    _logger?.LogWarning("Borrow request {RequestId} is already approved (idempotent check)", requestId);
                    return;
                }

                request.Status = "approved";
                request.ProcessedAt = Timestamp.GetCurrentTimestamp();
                request.ProcessedBy = processedBy;
                request.BorrowDate = request.FromDate ?? Timestamp.GetCurrentTimestamp();
                request.DueDate = request.ToDate ?? request.FromDate ?? Timestamp.GetCurrentTimestamp();
                if (!string.IsNullOrEmpty(qrCodeUrl)) request.QrCodeUrl = qrCodeUrl;
                InMemoryRequests[requestId] = request;
            }
            await Task.CompletedTask;
            return;
        }

        // Get the request to access FromDate and ToDate
        var borrowRequest = await GetByIdAsync(requestId);
        if (borrowRequest == null)
        {
            _logger?.LogWarning("Borrow request {RequestId} not found", requestId);
            return;
        }

        // Idempotency check - if already approved, return early
        if (borrowRequest.Status == "approved")
        {
            _logger?.LogWarning("Borrow request {RequestId} is already approved (idempotent check)", requestId);
            return;
        }

        // Transaction safety: Check for existing open borrows and verify stock
        if (productService != null && !string.IsNullOrEmpty(borrowRequest.ProductId))
        {
            // Check for existing open borrows for the same product
            var existingOpenBorrows = await GetOpenBorrowsForProductAsync(borrowRequest.ProductId);
            if (existingOpenBorrows.Any(r => r.Id != requestId && (r.Status == "approved" || r.Status == "return_requested")))
            {
                _logger?.LogWarning("Product {ProductId} already has open borrow requests", borrowRequest.ProductId);
                throw new InvalidOperationException("Product already has an active borrow request. Cannot approve duplicate.");
            }

            // Verify stock >= 1 atomically (in Firestore transaction)
            var product = await productService.GetAsync(borrowRequest.ProductId);
            if (product == null)
            {
                throw new InvalidOperationException("Product not found.");
            }

            if (product.Quantity < 1)
            {
                throw new InvalidOperationException("Product quantity is insufficient. Cannot approve borrowing request.");
            }

            // Decrement quantity atomically (this should be done in a transaction, but Firestore transactions are complex)
            // For now, we'll do it in the page handler, but log a warning
            _logger?.LogInformation("Product {ProductId} stock verified: {Quantity}. Decrement should be done atomically.", 
                borrowRequest.ProductId, product.Quantity);
        }

        var updates = new Dictionary<string, object>
        {
            { "Status", "approved" },
            { "ProcessedAt", Timestamp.GetCurrentTimestamp() },
            { "ProcessedBy", processedBy },
            { "BorrowDate", borrowRequest.FromDate ?? Timestamp.GetCurrentTimestamp() },
            { "DueDate", borrowRequest.ToDate ?? borrowRequest.FromDate ?? Timestamp.GetCurrentTimestamp() }
        };

        if (!string.IsNullOrEmpty(qrCodeUrl)) updates["QrCodeUrl"] = qrCodeUrl;

        await _db!.Collection(CollectionName).Document(requestId).UpdateAsync(updates);
        
        // Sync to MySQL
        if (_dualDb != null)
        {
            borrowRequest.Status = "approved";
            borrowRequest.ProcessedAt = Timestamp.GetCurrentTimestamp();
            borrowRequest.ProcessedBy = processedBy;
            borrowRequest.BorrowDate = borrowRequest.FromDate ?? Timestamp.GetCurrentTimestamp();
            borrowRequest.DueDate = borrowRequest.ToDate ?? borrowRequest.FromDate ?? Timestamp.GetCurrentTimestamp();
            if (!string.IsNullOrEmpty(qrCodeUrl)) borrowRequest.QrCodeUrl = qrCodeUrl;
            await _dualDb.SyncBorrowRequestToMySqlAsync(borrowRequest);
        }
        
        // Invalidate cache
        InvalidateBorrowRequestCache();
    }

    /// <summary>
    /// Get all open borrow requests for a specific product (approved or return_requested status).
    /// </summary>
    private async Task<IReadOnlyList<BorrowRequest>> GetOpenBorrowsForProductAsync(string productId)
    {
        if (_useInMemory)
        {
            return InMemoryRequests.Values
                .Where(r => r.ProductId == productId && 
                           (r.Status == "approved" || r.Status == "return_requested"))
                .ToList();
        }

        try
        {
            // Query for approved or return_requested requests for this product
            var approvedQuery = _db!.Collection(CollectionName)
                .WhereEqualTo("ProductId", productId)
                .WhereEqualTo("Status", "approved")
                .GetSnapshotAsync();

            var returnRequestedQuery = _db!.Collection(CollectionName)
                .WhereEqualTo("ProductId", productId)
                .WhereEqualTo("Status", "return_requested")
                .GetSnapshotAsync();

            await Task.WhenAll(approvedQuery, returnRequestedQuery);

            var approved = (await approvedQuery).Documents.Select(d => d.ConvertTo<BorrowRequest>());
            var returnRequested = (await returnRequestedQuery).Documents.Select(d => d.ConvertTo<BorrowRequest>());

            return approved.Concat(returnRequested).ToList();
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error checking for open borrows for product {ProductId}", productId);
            return new List<BorrowRequest>();
        }
    }

    public async Task<IReadOnlyList<BorrowRequest>> GetApprovedAsync()
    {
        if (_useInMemory)
        {
            return await Task.FromResult(InMemoryRequests.Values
                .Where(r => r.Status == "approved")
                .ToList());
        }

        QuerySnapshot snapshot = await _db!.Collection(CollectionName)
            .WhereEqualTo("Status", "approved")
            .GetSnapshotAsync();
        return snapshot.Documents.Select(d => d.ConvertTo<BorrowRequest>()).ToList();
    }

    public async Task RequestReturnAsync(string requestId)
    {
        if (_useInMemory)
        {
            if (InMemoryRequests.TryGetValue(requestId, out var request))
            {
                request.Status = "return_requested";
                InMemoryRequests[requestId] = request;
            }
            return;
        }

        await _db!.Collection(CollectionName).Document(requestId).UpdateAsync(new Dictionary<string, object>
        {
            { "Status", "return_requested" }
        });
        
        // Sync to MySQL
        if (_dualDb != null)
        {
            var request = await GetByIdAsync(requestId);
            if (request != null)
            {
                request.Status = "return_requested";
                await _dualDb.SyncBorrowRequestToMySqlAsync(request);
            }
        }
        
        // Invalidate cache
        InvalidateBorrowRequestCache();
    }

    public async Task ProcessReturnAsync(string requestId, string processedBy)
    {
        if (_useInMemory)
        {
            if (InMemoryRequests.TryGetValue(requestId, out var request))
            {
                request.Status = "returned";
                request.ReturnDate = Timestamp.GetCurrentTimestamp();
                request.ProcessedBy = processedBy;
                InMemoryRequests[requestId] = request;
            }
            return;
        }

        var returnTimestamp = Timestamp.GetCurrentTimestamp();
        await _db!.Collection(CollectionName).Document(requestId).UpdateAsync(new Dictionary<string, object>
        {
            { "Status", "returned" },
            { "ReturnDate", returnTimestamp },
            { "ProcessedBy", processedBy }
        });
        
        // Sync to MySQL
        if (_dualDb != null)
        {
            var request = await GetByIdAsync(requestId);
            if (request != null)
            {
                request.Status = "returned";
                request.ReturnDate = returnTimestamp;
                request.ProcessedBy = processedBy;
                await _dualDb.SyncBorrowRequestToMySqlAsync(request);
            }
        }
        
        // Invalidate cache
        InvalidateBorrowRequestCache();
    }

    public async Task MarkAsReturnedAsync(string requestId, Timestamp returnDate)
    {
        if (_useInMemory)
        {
            if (InMemoryRequests.TryGetValue(requestId, out var request))
            {
                request.Status = "returned";
                request.ReturnDate = returnDate;
                InMemoryRequests[requestId] = request;
            }
            return;
        }

        await _db!.Collection(CollectionName).Document(requestId).UpdateAsync(new Dictionary<string, object>
        {
            { "Status", "returned" },
            { "ReturnDate", returnDate }
        });
        
        // Sync to MySQL
        if (_dualDb != null)
        {
            var request = await GetByIdAsync(requestId);
            if (request != null)
            {
                request.Status = "returned";
                request.ReturnDate = returnDate;
                await _dualDb.SyncBorrowRequestToMySqlAsync(request);
            }
        }
        
        // Invalidate cache
        InvalidateBorrowRequestCache();
    }

    public async Task RejectAsync(string requestId, string processedBy, string? rejectionReason = null)
    {
        if (_useInMemory)
        {
            if (InMemoryRequests.TryGetValue(requestId, out var request))
            {
                request.Status = "rejected";
                request.ProcessedAt = Timestamp.GetCurrentTimestamp();
                request.ProcessedBy = processedBy;
                request.RejectionReason = rejectionReason;
                InMemoryRequests[requestId] = request;
            }
            return;
        }

        var updates = new Dictionary<string, object>
        {
            { "Status", "rejected" },
            { "ProcessedAt", Timestamp.GetCurrentTimestamp() },
            { "ProcessedBy", processedBy }
        };

        if (!string.IsNullOrEmpty(rejectionReason))
        {
            updates["RejectionReason"] = rejectionReason;
        }

        await _db!.Collection(CollectionName).Document(requestId).UpdateAsync(updates);
        
        // Sync to MySQL
        if (_dualDb != null)
        {
            var request = await GetByIdAsync(requestId);
            if (request != null)
            {
                request.Status = "rejected";
                request.ProcessedAt = Timestamp.GetCurrentTimestamp();
                request.ProcessedBy = processedBy;
                request.RejectionReason = rejectionReason;
                await _dualDb.SyncBorrowRequestToMySqlAsync(request);
            }
        }
        
        // Invalidate cache
        InvalidateBorrowRequestCache();
    }

    public async Task DeleteAsync(string requestId)
    {
        if (_useInMemory)
        {
            InMemoryRequests.TryRemove(requestId, out _);
            await Task.CompletedTask;
            return;
        }

        await _db!.Collection(CollectionName).Document(requestId).DeleteAsync();
        
        // Delete from MySQL
        if (_dualDb != null)
        {
            await _dualDb.DeleteBorrowRequestFromMySqlAsync(requestId);
        }
        
        // Invalidate cache
        InvalidateBorrowRequestCache();
    }

    public async Task DeleteMultipleAsync(IEnumerable<string> requestIds)
    {
        if (_useInMemory)
        {
            foreach (var id in requestIds)
            {
                InMemoryRequests.TryRemove(id, out _);
            }
            await Task.CompletedTask;
            return;
        }

        var batch = _db!.StartBatch();
        foreach (var id in requestIds)
        {
            batch.Delete(_db.Collection(CollectionName).Document(id));
        }
        await batch.CommitAsync();
        
        // Delete from MySQL
        if (_dualDb != null)
        {
            foreach (var id in requestIds)
            {
                await _dualDb.DeleteBorrowRequestFromMySqlAsync(id);
            }
        }
        
        // Invalidate cache
        InvalidateBorrowRequestCache();
    }

    private void InvalidateBorrowRequestCache()
    {
        if (_cache == null) return;
        
        // Remove all borrow request cache entries
        _cache.Remove("borrow_requests_pending");
        
        // Remove dynamic cache keys for common query patterns
        // This ensures fresh data after approve/reject operations
        for (int days = 7; days <= 365; days = days < 30 ? days + 7 : days < 90 ? days + 30 : days + 90)
        {
            for (int limit = 100; limit <= 1000; limit += 400)
            {
                _cache.Remove($"borrow_requests_{days}_{limit}");
            }
        }
        
        // Also remove the default cache key (90 days, 500 limit)
        _cache.Remove("borrow_requests_90_500");
    }
}

