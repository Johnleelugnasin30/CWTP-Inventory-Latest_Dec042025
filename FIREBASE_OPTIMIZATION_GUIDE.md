# Firebase/Firestore Quota Optimization Guide

## Current Issues
- **ResourceExhausted Error**: Firebase quota exceeded
- **Full Table Scans**: `GetAllAsync()` methods fetch entire collections
- **No Caching**: Repeated queries for the same data
- **Multiple Queries**: Dashboard loads data from multiple services separately

## Immediate Optimizations (High Priority)

### 1. **Implement Aggressive Caching** ✅ (Partially Done)
- ✅ Dashboard already uses 5-minute cache
- ⚠️ **TODO**: Add caching to:
  - `ProductService.GetAllAsync()` - Cache for 2-3 minutes
  - `BorrowingService.GetAllAsync()` - Cache for 1-2 minutes
  - `BorrowingService.GetPendingAsync()` - Cache for 30 seconds (frequent updates)
  - `LoginHistoryService.GetAllAsync()` - Cache for 5 minutes
  - Statistics page - Cache for 5 minutes

### 2. **Add Query Limits & Filters**
- ✅ `BorrowingService.GetAllAsync()` already supports `lastDays` and `maxResults`
- ⚠️ **TODO**: 
  - `ProductService.GetAllAsync()` - Add default limit of 1000 items
  - `LoginHistoryService.GetAllAsync()` - Already has limit (1000), but reduce to 500 for admin pages
  - Always use time-based filters (last 30/90 days) instead of fetching all history

### 3. **Avoid Full Collection Scans**
**Current Problem:**
```csharp
// BAD: Fetches ALL products
QuerySnapshot snapshot = await _db!.Collection(CollectionName).GetSnapshotAsync();
```

**Solution:**
```csharp
// GOOD: Use filters and limits
Query query = _db!.Collection(CollectionName)
    .WhereEqualTo("IsDeleted", false)
    .Limit(1000)
    .OrderBy("Name");
```

### 4. **Combine Multiple Queries**
**Current Problem:**
- Dashboard makes 4+ separate Firestore queries
- Each query counts against quota

**Solution:**
- Batch read operations where possible
- Use single cached result set for multiple calculations
- Already implemented in Dashboard via `DashboardStats` class

## Medium-Term Optimizations

### 5. **Pagination for Large Collections**
- Implement pagination for:
  - Borrow Requests (show 50 per page)
  - Login History (show 100 per page)
  - Products Inventory (show 100 per page)

### 6. **Index Optimization**
- Create Firestore composite indexes for common queries:
  - `borrowRequests`: `Status + RequestedAt`
  - `loginHistory`: `UserId + Timestamp`
  - `products`: `IsDeleted + Category`

### 7. **Reduce Write Operations**
- Batch writes when possible
- Use `UpdateAsync` instead of `SetAsync` for partial updates
- Defer non-critical writes (audit logs, analytics)

## Long-Term Strategy: MySQL Migration

### Why MySQL?
- **Cost**: MySQL is cheaper for large datasets
- **Queries**: Better for complex queries and aggregations
- **Scalability**: Handles millions of records efficiently
- **Quota**: No daily read/write limits

### Migration Plan

#### Phase 1: Dual-Write (Hybrid)
1. Keep Firestore for real-time data (products, active borrows)
2. Move to MySQL:
   - Login History (archive after 30 days)
   - Old Borrow Requests (archive after 90 days)
   - Statistics/Analytics data
   - Audit logs

#### Phase 2: Read from MySQL
- Admin pages read from MySQL for historical data
- Firestore only for current/active data

#### Phase 3: Full Migration (Optional)
- Move all data to MySQL
- Use Firestore only for real-time features (if needed)

## Best Practices Going Forward

### DO ✅
1. **Always use time filters**: `GetAllAsync(lastDays: 30)`
2. **Set reasonable limits**: `Limit(500)` for lists
3. **Cache frequently accessed data**: 1-5 minutes for admin pages
4. **Use specific queries**: `WhereEqualTo()`, `WhereGreaterThan()`
5. **Batch operations**: Combine multiple reads when possible
6. **Handle quota errors gracefully**: Show user-friendly messages

### DON'T ❌
1. **Don't fetch entire collections**: Always use filters/limits
2. **Don't query on every page load**: Use caching
3. **Don't use full table scans**: Always add `Where` clauses
4. **Don't ignore errors**: Handle `ResourceExhausted` gracefully
5. **Don't write on every read**: Cache results, not individual queries

## Implementation Priority

### Priority 1 (Do Now) 🔴
1. Add caching to `ProductService.GetAllAsync()`
2. Add caching to `BorrowingService` methods
3. Add default limits to all `GetAllAsync()` methods
4. Add error handling for quota exhaustion

### Priority 2 (This Week) 🟡
1. Implement pagination for admin pages
2. Add time-based filters to all history queries
3. Optimize Statistics page queries
4. Create Firestore indexes

### Priority 3 (Next Month) 🟢
1. Design MySQL schema for historical data
2. Implement dual-write pattern
3. Migrate login history to MySQL
4. Migrate old borrow requests to MySQL

## Monitoring

### Track These Metrics
- Firestore read operations per day
- Cache hit rate
- Quota usage percentage
- Query response times

### Alerts
- Set up alerts when quota usage > 80%
- Monitor cache effectiveness
- Track slow queries (>1 second)

## Code Examples

### Cached Service Method
```csharp
public async Task<IReadOnlyList<Product>> GetAllAsync()
{
    const string cacheKey = "products_all";
    if (_cache.TryGetValue(cacheKey, out IReadOnlyList<Product>? cached))
        return cached!;

    var products = await FetchFromFirestore();
    _cache.Set(cacheKey, products, TimeSpan.FromMinutes(3));
    return products;
}
```

### Filtered Query
```csharp
public async Task<IReadOnlyList<BorrowRequest>> GetRecentAsync(int days = 30)
{
    var cutoff = Timestamp.FromDateTime(DateTime.UtcNow.AddDays(-days));
    Query query = _db!.Collection(CollectionName)
        .WhereGreaterThanOrEqualTo("RequestedAt", cutoff)
        .OrderByDescending("RequestedAt")
        .Limit(500);
    
    return await query.GetSnapshotAsync();
}
```

### Error Handling
```csharp
try
{
    return await _db!.Collection(CollectionName).GetSnapshotAsync();
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.ResourceExhausted)
{
    // Return cached data or empty list
    _logger.LogWarning("Firestore quota exceeded, using cache");
    return GetCachedData() ?? new List<T>();
}
```










