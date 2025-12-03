using Google.Cloud.Firestore;
using Microsoft.EntityFrameworkCore;
using NoSQlICTinventory.Data;
using NoSQlICTinventory.Models;
using NoSQlICTinventory.Models.MySql;

namespace NoSQlICTinventory.Services;

/// <summary>
/// Service to sync data between Firestore and MySQL
/// </summary>
public class DualDatabaseService
{
    private readonly ApplicationDbContext? _dbContext;
    private readonly ServiceModeOptions? _options;

    public DualDatabaseService(ApplicationDbContext? dbContext, ServiceModeOptions? options)
    {
        _dbContext = dbContext;
        _options = options;
    }

    public bool ShouldUseMySql => _options?.UseMySql == true && _dbContext != null;

    // Product sync methods
    public async Task SyncProductToMySqlAsync(Product product)
    {
        if (!ShouldUseMySql) return;

        try
        {
            // Ensure database exists
            await _dbContext!.Database.EnsureCreatedAsync();
            
            var existing = await _dbContext!.Products.FindAsync(product.Id);
            if (existing != null)
            {
                // Update existing
                existing.Name = product.Name;
                existing.Description = product.Description;
                existing.Category = product.Category;
                existing.Quantity = product.Quantity;
                existing.Status = product.Status;
                existing.ImageUrl = product.ImageUrl;
                existing.QrUrl = product.QrUrl;
                existing.QrData = product.QrData;
                existing.LastUpdatedBy = product.LastUpdatedBy;
                existing.LastUpdatedAt = (product.LastUpdatedAt != default(Timestamp)) 
                    ? product.LastUpdatedAt.ToDateTime() 
                    : DateTime.UtcNow;
                existing.IsDeleted = product.IsDeleted;
                existing.DeletedAt = product.DeletedAt?.ToDateTime();
                existing.DeletedBy = product.DeletedBy;
                _dbContext.Products.Update(existing);
            }
            else
            {
                // Create new
                var mysqlProduct = new MySqlProduct
                {
                    Id = product.Id,
                    Name = product.Name,
                    Description = product.Description,
                    Category = product.Category,
                    Quantity = product.Quantity,
                    Status = product.Status,
                    ImageUrl = product.ImageUrl,
                    QrUrl = product.QrUrl,
                    QrData = product.QrData,
                    LastUpdatedBy = product.LastUpdatedBy,
                    LastUpdatedAt = (product.LastUpdatedAt != default(Timestamp)) 
                        ? product.LastUpdatedAt.ToDateTime() 
                        : DateTime.UtcNow,
                    IsDeleted = product.IsDeleted,
                    DeletedAt = product.DeletedAt?.ToDateTime(),
                    DeletedBy = product.DeletedBy
                };
                await _dbContext.Products.AddAsync(mysqlProduct);
            }
            var changes = await _dbContext.SaveChangesAsync();
            if (changes > 0)
            {
                Console.WriteLine($"[MySQL Sync] Successfully synced product {product.Id} to MySQL ({changes} changes)");
            }
        }
        catch (Exception ex)
        {
            // Log error but don't fail the operation
            Console.WriteLine($"[MySQL Sync] Error syncing product {product.Id}: {ex.Message}");
            if (ex.InnerException != null)
            {
                Console.WriteLine($"[MySQL Sync] Inner exception: {ex.InnerException.Message}");
            }
            // Don't throw - allow Firestore to continue working even if MySQL fails
        }
    }

    public async Task DeleteProductFromMySqlAsync(string productId)
    {
        if (!ShouldUseMySql) return;

        try
        {
            var product = await _dbContext!.Products.FindAsync(productId);
            if (product != null)
            {
                _dbContext.Products.Remove(product);
                await _dbContext.SaveChangesAsync();
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[MySQL Sync] Error deleting product {productId}: {ex.Message}");
        }
    }

    // BorrowRequest sync methods
    public async Task SyncBorrowRequestToMySqlAsync(BorrowRequest request)
    {
        if (!ShouldUseMySql) return;

        try
        {
            // Ensure database exists
            await _dbContext!.Database.EnsureCreatedAsync();
            
            var existing = await _dbContext!.BorrowRequests.FindAsync(request.Id);
            if (existing != null)
            {
                // Update existing
                existing.ProductId = request.ProductId;
                existing.ProductName = request.ProductName;
                existing.UserId = request.UserId;
                existing.UserEmail = request.UserEmail;
                existing.Status = request.Status;
                existing.Reason = request.Reason;
                existing.RequestedAt = (request.RequestedAt != default(Timestamp)) 
                    ? request.RequestedAt.ToDateTime() 
                    : DateTime.UtcNow;
                existing.ProcessedAt = request.ProcessedAt?.ToDateTime();
                existing.ProcessedBy = request.ProcessedBy;
                existing.RejectionReason = request.RejectionReason;
                existing.FromDate = request.FromDate?.ToDateTime();
                existing.ToDate = request.ToDate?.ToDateTime();
                existing.BorrowDate = request.BorrowDate?.ToDateTime();
                existing.DueDate = request.DueDate?.ToDateTime();
                existing.ReturnDate = request.ReturnDate?.ToDateTime();
                existing.QrCodeUrl = request.QrCodeUrl;
                existing.ExtensionRequestDate = request.ExtensionRequestDate?.ToDateTime();
                existing.ExtensionToDate = request.ExtensionToDate?.ToDateTime();
                existing.ExtensionStatus = request.ExtensionStatus;
                existing.ExtensionApprovedDate = request.ExtensionApprovedDate?.ToDateTime();
                existing.ExtensionApprovedBy = request.ExtensionApprovedBy;
                _dbContext.BorrowRequests.Update(existing);
            }
            else
            {
                // Create new
                var mysqlRequest = new MySqlBorrowRequest
                {
                    Id = request.Id,
                    ProductId = request.ProductId,
                    ProductName = request.ProductName,
                    UserId = request.UserId,
                    UserEmail = request.UserEmail,
                    Status = request.Status,
                    Reason = request.Reason,
                    RequestedAt = (request.RequestedAt != default(Timestamp)) 
                        ? request.RequestedAt.ToDateTime() 
                        : DateTime.UtcNow,
                    ProcessedAt = request.ProcessedAt?.ToDateTime(),
                    ProcessedBy = request.ProcessedBy,
                    RejectionReason = request.RejectionReason,
                    FromDate = request.FromDate?.ToDateTime(),
                    ToDate = request.ToDate?.ToDateTime(),
                    BorrowDate = request.BorrowDate?.ToDateTime(),
                    DueDate = request.DueDate?.ToDateTime(),
                    ReturnDate = request.ReturnDate?.ToDateTime(),
                    QrCodeUrl = request.QrCodeUrl,
                    ExtensionRequestDate = request.ExtensionRequestDate?.ToDateTime(),
                    ExtensionToDate = request.ExtensionToDate?.ToDateTime(),
                    ExtensionStatus = request.ExtensionStatus,
                    ExtensionApprovedDate = request.ExtensionApprovedDate?.ToDateTime(),
                    ExtensionApprovedBy = request.ExtensionApprovedBy
                };
                await _dbContext.BorrowRequests.AddAsync(mysqlRequest);
            }
            var changes = await _dbContext.SaveChangesAsync();
            if (changes > 0)
            {
                Console.WriteLine($"[MySQL Sync] Successfully synced borrow request {request.Id} to MySQL ({changes} changes)");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[MySQL Sync] Error syncing borrow request {request.Id}: {ex.Message}");
            if (ex.InnerException != null)
            {
                Console.WriteLine($"[MySQL Sync] Inner exception: {ex.InnerException.Message}");
            }
            // Don't throw - borrow requests are less critical
        }
    }

    public async Task DeleteBorrowRequestFromMySqlAsync(string requestId)
    {
        if (!ShouldUseMySql) return;

        try
        {
            var request = await _dbContext!.BorrowRequests.FindAsync(requestId);
            if (request != null)
            {
                _dbContext.BorrowRequests.Remove(request);
                await _dbContext.SaveChangesAsync();
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[MySQL Sync] Error deleting borrow request {requestId}: {ex.Message}");
        }
    }

    // User sync methods
    public async Task SyncUserToMySqlAsync(AppUser user)
    {
        if (!ShouldUseMySql) return;

        try
        {
            var existing = await _dbContext!.Users.FindAsync(user.Id);
            if (existing != null)
            {
                existing.Email = user.Email;
                existing.PasswordHash = user.PasswordHash;
                existing.Role = user.Role;
                existing.Status = user.Status;
                existing.CreatedAt = (user.CreatedAt != default(Timestamp)) 
                    ? user.CreatedAt.ToDateTime() 
                    : DateTime.UtcNow;
                existing.ApprovedAt = (user.ApprovedAt != null && user.ApprovedAt != default(Timestamp?)) 
                    ? user.ApprovedAt.Value.ToDateTime() 
                    : null;
                existing.LastLoginAt = (user.LastLoginAt != null && user.LastLoginAt != default(Timestamp?)) 
                    ? user.LastLoginAt.Value.ToDateTime() 
                    : null;
                existing.Nickname = user.Nickname;
                existing.ProfilePictureUrl = user.ProfilePictureUrl;
                _dbContext.Users.Update(existing);
            }
            else
            {
                var mysqlUser = new MySqlUser
                {
                    Id = user.Id,
                    Email = user.Email,
                    PasswordHash = user.PasswordHash,
                    Role = user.Role,
                    Status = user.Status,
                    CreatedAt = (user.CreatedAt != default(Timestamp)) 
                        ? user.CreatedAt.ToDateTime() 
                        : DateTime.UtcNow,
                    ApprovedAt = (user.ApprovedAt != null && user.ApprovedAt != default(Timestamp?)) 
                        ? user.ApprovedAt.Value.ToDateTime() 
                        : null,
                    LastLoginAt = (user.LastLoginAt != null && user.LastLoginAt != default(Timestamp?)) 
                        ? user.LastLoginAt.Value.ToDateTime() 
                        : null,
                    Nickname = user.Nickname,
                    ProfilePictureUrl = user.ProfilePictureUrl
                };
                await _dbContext.Users.AddAsync(mysqlUser);
            }
            var changes = await _dbContext.SaveChangesAsync();
            if (changes > 0)
            {
                Console.WriteLine($"[MySQL Sync] Successfully synced user {user.Id} to MySQL ({changes} changes)");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[MySQL Sync] Error syncing user {user.Id}: {ex.Message}");
            if (ex.InnerException != null)
            {
                Console.WriteLine($"[MySQL Sync] Inner exception: {ex.InnerException.Message}");
            }
        }
    }

    // LoginHistory sync (handles missing table gracefully)
    public async Task SyncLoginHistoryToMySqlAsync(LoginHistory history)
    {
        if (!ShouldUseMySql) return;

        try
        {
            // Ensure database and table exist
            await _dbContext!.Database.EnsureCreatedAsync();

            var mysqlHistory = new MySqlLoginHistory
            {
                Id = history.Id,
                UserId = history.UserId,
                Email = history.Email,
                Timestamp = history.Timestamp.ToDateTime(),
                LogoutTimestamp = history.LogoutTimestamp?.ToDateTime(),
                IpAddress = history.IpAddress
            };

            var existing = await _dbContext.LoginHistory.FindAsync(history.Id);
            if (existing != null)
            {
                existing.LogoutTimestamp = mysqlHistory.LogoutTimestamp;
                existing.IpAddress = mysqlHistory.IpAddress;
                _dbContext.LoginHistory.Update(existing);
            }
            else
            {
                await _dbContext.LoginHistory.AddAsync(mysqlHistory);
            }
            var changes = await _dbContext.SaveChangesAsync();
            if (changes > 0)
            {
                Console.WriteLine($"[MySQL Sync] Successfully synced login history {history.Id} to MySQL ({changes} changes)");
            }
        }
        catch (Exception ex)
        {
            // Log but don't fail - LoginHistory is optional
            Console.WriteLine($"[MySQL Sync] Error syncing login history {history.Id}: {ex.Message}");
            if (ex.InnerException != null)
            {
                Console.WriteLine($"[MySQL Sync] Inner exception: {ex.InnerException.Message}");
            }
        }
    }

    // QrScanLog sync methods
    public async Task SyncQrScanLogToMySqlAsync(QrScanLog log)
    {
        if (!ShouldUseMySql) return;

        try
        {
            // Ensure database exists
            await _dbContext!.Database.EnsureCreatedAsync();
            
            // Serialize metadata dictionary to JSON string
            string? metadataJson = null;
            if (log.Metadata != null && log.Metadata.Count > 0)
            {
                metadataJson = System.Text.Json.JsonSerializer.Serialize(log.Metadata);
            }

            var mysqlLog = new MySqlQrScanLog
            {
                Id = log.Id,
                QrType = log.QrType,
                EntityId = log.EntityId,
                UserId = log.UserId,
                UserEmail = log.UserEmail,
                UserRole = log.UserRole,
                Action = log.Action,
                IpAddress = log.IpAddress,
                UserAgent = log.UserAgent,
                ScannedAt = log.ScannedAt.ToDateTime(),
                IsSuccessful = log.IsSuccessful,
                ErrorMessage = log.ErrorMessage,
                Metadata = metadataJson
            };

            // QR scan logs are append-only, so we just insert
            await _dbContext.QrScanLogs.AddAsync(mysqlLog);
            var changes = await _dbContext.SaveChangesAsync();
            if (changes > 0)
            {
                Console.WriteLine($"[MySQL Sync] Successfully synced QR scan log {log.Id} to MySQL ({changes} changes)");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[MySQL Sync] Error syncing QR scan log {log.Id}: {ex.Message}");
            if (ex.InnerException != null)
            {
                Console.WriteLine($"[MySQL Sync] Inner exception: {ex.InnerException.Message}");
            }
            // Don't throw - QR scan logging is not critical
        }
    }
}

