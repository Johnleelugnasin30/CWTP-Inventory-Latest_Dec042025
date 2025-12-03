# Firestore Composite Indexes Required

This document lists all required Firestore composite indexes for optimal query performance.

## How to Create Indexes

1. Go to [Firebase Console](https://console.firebase.google.com/)
2. Select your project
3. Navigate to Firestore Database > Indexes
4. Click "Create Index"
5. Enter the collection name and fields as specified below

Alternatively, when you run a query that requires an index, Firestore will provide a link in the error message that you can click to create the index automatically.

## Required Indexes

### 1. BorrowRequests Collection

#### Index: BorrowRequests by UserId + Status
- **Collection**: `borrowRequests`
- **Fields**:
  - `UserId` (Ascending)
  - `Status` (Ascending)
- **Query Scope**: Collection
- **Used by**: `BorrowingService.GetByUserIdAsync()` with status filter

#### Index: BorrowRequests by Status + RequestedAt (Descending)
- **Collection**: `borrowRequests`
- **Fields**:
  - `Status` (Ascending)
  - `RequestedAt` (Descending)
- **Query Scope**: Collection
- **Used by**: `BorrowingService.GetPendingAsync()` and similar queries

#### Index: BorrowRequests by ProductId + Status
- **Collection**: `borrowRequests`
- **Fields**:
  - `ProductId` (Ascending)
  - `Status` (Ascending)
- **Query Scope**: Collection
- **Used by**: Transaction safety checks for duplicate borrows

### 2. LoginHistory Collection

#### Index: LoginHistory by UserId + Timestamp (Descending)
- **Collection**: `loginHistory`
- **Fields**:
  - `UserId` (Ascending)
  - `Timestamp` (Descending)
- **Query Scope**: Collection
- **Used by**: User login history queries

### 3. Products Collection

#### Index: Products by IsDeleted + Name (Ascending)
- **Collection**: `products`
- **Fields**:
  - `IsDeleted` (Ascending)
  - `Name` (Ascending)
- **Query Scope**: Collection
- **Used by**: `ProductService.GetAllAsync()` (currently sorted in memory, but index would improve performance)

**Note**: Currently, `ProductService.GetAllAsync()` sorts in memory to avoid index requirements. Creating this index would allow server-side sorting.

### 4. EmailLogs Collection

#### Index: EmailLogs by Success + Timestamp (Descending)
- **Collection**: `emailLogs`
- **Fields**:
  - `Success` (Ascending)
  - `Timestamp` (Descending)
- **Query Scope**: Collection
- **Used by**: `EmailLogService.GetFailedEmailsAsync()`

#### Index: EmailLogs by UserId + Timestamp (Descending)
- **Collection**: `emailLogs`
- **Fields**:
  - `UserId` (Ascending)
  - `Timestamp` (Descending)
- **Query Scope**: Collection
- **Used by**: `EmailLogService.GetUserEmailLogsAsync()`

### 5. AuditLogs Collection

#### Index: AuditLogs by ActorId + Timestamp (Descending)
- **Collection**: `auditLogs`
- **Fields**:
  - `ActorId` (Ascending)
  - `Timestamp` (Descending)
- **Query Scope**: Collection
- **Used by**: Audit log queries by user

#### Index: AuditLogs by TargetCollection + TargetId + Timestamp (Descending)
- **Collection**: `auditLogs`
- **Fields**:
  - `TargetCollection` (Ascending)
  - `TargetId` (Ascending)
  - `Timestamp` (Descending)
- **Query Scope**: Collection
- **Used by**: Audit log queries for specific resources

## Index Creation Status

You can check index creation status in the `/Admin/FirebaseTest` page, which should display:
- Current index readiness
- Missing indexes
- Query performance metrics

## Performance Notes

1. **Single-field indexes** are created automatically by Firestore
2. **Composite indexes** must be created manually for queries that:
   - Filter on multiple fields
   - Filter and order by different fields
   - Use range queries on multiple fields

3. **Index costs**: Each index uses storage and counts toward your Firestore quota. Monitor index usage in Firebase Console.

## Best Practices

1. Create indexes proactively for known query patterns
2. Monitor query performance in Firebase Console
3. Use pagination to limit query results (already implemented in services)
4. Cache frequently accessed data (already implemented with `IMemoryCache`)

## Troubleshooting

If you see errors like:
```
The query requires an index. You can create it here: [link]
```

1. Click the provided link to create the index automatically
2. Wait for the index to build (can take several minutes for large collections)
3. Retry the query once the index is ready

---

**Last Updated**: 2025-01-02




