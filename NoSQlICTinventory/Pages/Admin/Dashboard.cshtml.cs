using System.Linq;
using System;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Caching.Memory;
using NoSQlICTinventory.Models;
using NoSQlICTinventory.Services;

namespace NoSQlICTinventory.Pages.Admin;

[Authorize(Policy = "AdminOrEditor")]
public class DashboardModel : PageModel
{
    private readonly ProductService _productService;
    private readonly UserService _userService;
    private readonly LoginHistoryService _loginHistoryService;
    private readonly EmailService _emailService;
    private readonly BorrowingService _borrowingService;
    private readonly OtpService _otpService;
    private readonly IMemoryCache _cache;

    public DashboardModel(
        ProductService productService,
        UserService userService,
        LoginHistoryService loginHistoryService,
        EmailService emailService,
        BorrowingService borrowingService,
        OtpService otpService,
        IMemoryCache cache)
    {
        _productService = productService;
        _userService = userService;
        _loginHistoryService = loginHistoryService;
        _emailService = emailService;
        _borrowingService = borrowingService;
        _otpService = otpService;
        _cache = cache;
    }

    // Statistics properties
    public Dictionary<string, int> ProductBorrowCounts { get; set; } = new();
    public Dictionary<string, int> StatusBreakdown { get; set; } = new();
    public Dictionary<string, TimeSpan> UserUsageTimes { get; set; } = new();
    public int SelectedDays { get; set; } = 7;
    public int TotalBorrows { get; set; }
    public int ActiveBorrows { get; set; }
    public int PendingRequests { get; set; }

    public IReadOnlyList<Product> Products { get; set; } = Array.Empty<Product>();
    public IReadOnlyList<AppUser> Users { get; set; } = Array.Empty<AppUser>();
    public IReadOnlyList<LoginHistory> RecentLogins { get; set; } = Array.Empty<LoginHistory>();
    public IReadOnlyList<BorrowRequest> PendingBorrowRequests { get; set; } = Array.Empty<BorrowRequest>();
    public AppUser? CurrentUser { get; set; }

    public int PendingUsers => Users.Count(u => u.Status?.Equals("pending", StringComparison.OrdinalIgnoreCase) == true);
    public int ApprovedUsers => Users.Count(u => u.Status?.Equals("approved", StringComparison.OrdinalIgnoreCase) == true);
    public int TotalUsers => Users.Count;
    public int AdminUsers => Users.Count(u => u.Role?.Equals("admin", StringComparison.OrdinalIgnoreCase) == true);
    public int TotalProducts { get; set; }
    public int TotalQuantity => Products.Sum(p => p.Quantity);
    public int CategoriesCount => Products.Select(p => p.Category).Distinct().Count();
    public int TodayLogins => RecentLogins.Count(h => h.Timestamp.ToDateTime().Date == DateTime.Today);
    public int TotalLogins => RecentLogins.Count;

    [TempData]
    public string? Message { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    [BindProperty]
    public string? NotifySubject { get; set; }

    [BindProperty]
    public string? NotifyMessage { get; set; }

    public async Task OnGetAsync()
    {
        // Always load current user (not cached)
        var userEmail = User.Identity?.Name ?? "";
        if (!string.IsNullOrEmpty(userEmail))
        {
            CurrentUser = await _userService.GetByEmailAsync(userEmail);
        }

        // Check for cache-busting parameter to force fresh data after user operations
        var forceRefresh = Request.Query.ContainsKey("refresh") && Request.Query["refresh"] == "true";
        
        SelectedDays = 7;
        var cacheKey = $"admin_dashboard_{SelectedDays}";
        
        // If force refresh, remove cache before getting data
        if (forceRefresh)
        {
            _cache.Remove(cacheKey);
        }

        var stats = await _cache.GetOrCreateAsync(cacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5);

            var products = await _productService.GetAllAsync();
            var users = await _userService.GetAllAsync();
            var recentLogins = await _loginHistoryService.GetAllAsync(50);
            var pendingBorrowRequests = await _borrowingService.GetPendingAsync();

            var cutoffDate = DateTime.UtcNow.AddDays(-SelectedDays);

            // For Super Admin, get ALL requests (not filtered by days) for KPI counts
            // For charts, still use filtered data
            var userEmail = User.Identity?.Name ?? "";
            var isSuperAdmin = string.Equals(userEmail, "admin", StringComparison.OrdinalIgnoreCase);
            
            // Get all requests for KPI calculations (Super Admin sees all)
            var allRequestsForKPI = isSuperAdmin 
                ? await _borrowingService.GetAllAsync(365, 10000) // Get all from last year
                : await _borrowingService.GetAllAsync(SelectedDays, 500);
            
            // Read only recent requests for charts - GetAllAsync already filters by days
            var allRequests = await _borrowingService.GetAllAsync(SelectedDays, 500);

            // Additional filtering to ensure we only get requests within the selected days
            var filteredRequests = allRequests
                .Where(r => r.RequestedAt != null && r.RequestedAt.ToDateTime() >= cutoffDate)
                .ToList();

            // Get product borrow counts - use ProductName if available, otherwise fetch product name
            var productBorrowCounts = new Dictionary<string, int>();
            foreach (var request in filteredRequests)
            {
                string productName;
                if (!string.IsNullOrWhiteSpace(request.ProductName))
                {
                    productName = request.ProductName;
                }
                else if (!string.IsNullOrWhiteSpace(request.ProductId))
                {
                    // Fetch product name from ProductId
                    var product = products.FirstOrDefault(p => p.Id == request.ProductId);
                    productName = product?.Name ?? $"Product {request.ProductId.Substring(0, Math.Min(8, request.ProductId.Length))}";
                }
                else
                {
                    productName = "Unknown Product";
                }
                
                if (productBorrowCounts.ContainsKey(productName))
                {
                    productBorrowCounts[productName]++;
                }
                else
                {
                    productBorrowCounts[productName] = 1;
                }
            }
            
            productBorrowCounts = productBorrowCounts
                .OrderByDescending(kvp => kvp.Value)
                .Take(10)
                .ToDictionary(kvp => kvp.Key, kvp => kvp.Value);

            var statusBreakdown = products
                .Where(p => !string.IsNullOrWhiteSpace(p.Status))
                .GroupBy(p => p.Status)
                .ToDictionary(g => g.Key, g => g.Count());

            // Use allRequestsForKPI for Super Admin, allRequests for others
            var requestsForCounts = isSuperAdmin ? allRequestsForKPI : allRequests;
            
            var totalBorrows = requestsForCounts.Count(r => r.Status == "approved" || r.Status == "returned");
            var activeBorrows = requestsForCounts.Count(r => r.Status == "approved" && r.ReturnDate == null);
            var pendingCount = requestsForCounts.Count(r => r.Status == "pending");
            
            // Total Products count - all products for Super Admin
            var totalProductsCount = products.Count;

            var loginHistory = await _loginHistoryService.GetAllAsync(500);

            var groupedLogins = loginHistory
                .Where(l => l.Timestamp.ToDateTime() >= cutoffDate)
                .GroupBy(l => l.Email)
                .ToList();

            var usage = groupedLogins.ToDictionary(
                g => g.Key,
                g =>
                {
                    var totalTime = TimeSpan.Zero;
                    foreach (var login in g.OrderBy(l => l.Timestamp.ToDateTime()))
                    {
                        var loginTime = login.Timestamp.ToDateTime();
                        var logoutTime = login.LogoutTimestamp?.ToDateTime() ?? DateTime.UtcNow;
                        totalTime += logoutTime - loginTime;
                    }
                    return totalTime;
                });

            return new DashboardStats
            {
                Products = products,
                Users = users,
                RecentLogins = recentLogins,
                PendingBorrowRequests = pendingBorrowRequests,
                ProductBorrowCounts = productBorrowCounts,
                StatusBreakdown = statusBreakdown,
                TotalBorrows = totalBorrows,
                ActiveBorrows = activeBorrows,
                PendingRequests = pendingCount,
                TotalProducts = totalProductsCount,
                UserUsageTimes = usage
            };
        });

        Products = stats?.Products ?? new List<Product>();
        Users = stats?.Users ?? new List<AppUser>();
        RecentLogins = stats?.RecentLogins ?? new List<LoginHistory>();
        PendingBorrowRequests = stats?.PendingBorrowRequests ?? new List<BorrowRequest>();
        ProductBorrowCounts = stats?.ProductBorrowCounts ?? new Dictionary<string, int>();
        StatusBreakdown = stats?.StatusBreakdown ?? new Dictionary<string, int>();
        TotalBorrows = stats?.TotalBorrows ?? 0;
        ActiveBorrows = stats?.ActiveBorrows ?? 0;
        PendingRequests = stats?.PendingRequests ?? 0;
        TotalProducts = stats?.TotalProducts ?? Products.Count;
        UserUsageTimes = stats?.UserUsageTimes ?? new Dictionary<string, TimeSpan>();
    }

    public int PendingBorrowRequestsCount => PendingBorrowRequests.Count;

    private sealed class DashboardStats
    {
        public IReadOnlyList<Product> Products { get; init; } = Array.Empty<Product>();
        public IReadOnlyList<AppUser> Users { get; init; } = Array.Empty<AppUser>();
        public IReadOnlyList<LoginHistory> RecentLogins { get; init; } = Array.Empty<LoginHistory>();
        public IReadOnlyList<BorrowRequest> PendingBorrowRequests { get; init; } = Array.Empty<BorrowRequest>();
        public Dictionary<string, int> ProductBorrowCounts { get; init; } = new();
        public Dictionary<string, int> StatusBreakdown { get; init; } = new();
        public Dictionary<string, TimeSpan> UserUsageTimes { get; init; } = new();
        public int TotalBorrows { get; init; }
        public int ActiveBorrows { get; init; }
        public int PendingRequests { get; init; }
        public int TotalProducts { get; init; }
    }

    public async Task<IActionResult> OnPostApproveAsync(string userId)
    {
        if (string.IsNullOrEmpty(userId))
        {
            ErrorMessage = "User ID is required.";
            return RedirectToPage();
        }

        // Get user information before approving
        var user = await _userService.GetByIdAsync(userId);
        if (user == null)
        {
            ErrorMessage = "User not found.";
            return RedirectToPage();
        }

        // Approve the user
        await _userService.ApproveAsync(userId);
        
        // Invalidate dashboard cache to ensure fresh data on reload
        _cache.Remove("admin_dashboard_7");
        _cache.Remove("admin_dashboard_30");
        _cache.Remove("admin_dashboard_90");

        // Send approval email notification with contextual information
        try
        {
            DateTime regDate = user.CreatedAt.ToDateTime();
            await _emailService.SendApprovalEmailAsync(user.Email, user.Email, regDate, user.Role ?? "user");
            Message = "User approved successfully. Approval email sent to user.";
        }
        catch (Exception ex)
        {
            // User is approved but email failed - still show success but log the error
            Message = "User approved successfully. However, failed to send approval email. Please notify the user manually.";
            Console.WriteLine($"Failed to send approval email: {ex.Message}");
        }

        // Redirect with cache-busting parameter to force fresh data
        return RedirectToPage(new { refresh = true });
    }

    public async Task<IActionResult> OnPostEditUserAsync(string userId, string email, string role, string status)
    {
        if (string.IsNullOrEmpty(userId))
        {
            ErrorMessage = "User ID is required.";
            return RedirectToPage();
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            ErrorMessage = "Email is required.";
            return RedirectToPage();
        }

        try
        {
            var existingUser = await _userService.GetByIdAsync(userId);
            if (existingUser == null)
            {
                ErrorMessage = "User not found.";
                return RedirectToPage();
            }

            bool wasApproved = existingUser.Status?.Equals("approved", StringComparison.OrdinalIgnoreCase) == true;
            bool isNowApproved = status?.Equals("approved", StringComparison.OrdinalIgnoreCase) == true;

            // Update the user
            await _userService.UpdateUserAsync(userId, email, role, status ?? "pending");
            
            // Invalidate dashboard cache to ensure fresh data on reload
            _cache.Remove("admin_dashboard_7");
            _cache.Remove("admin_dashboard_30");
            _cache.Remove("admin_dashboard_90");

            // Send approval email if status changed from non-approved to approved
            if (!wasApproved && isNowApproved)
            {
                try
                {
                    DateTime regDate = existingUser.CreatedAt.ToDateTime();
                    await _emailService.SendApprovalEmailAsync(email, email, regDate, role);
                    Message = "User updated successfully. Approval email sent to user.";
                }
                catch (Exception ex)
                {
                    Message = "User updated successfully. However, failed to send approval email.";
                    Console.WriteLine($"Failed to send approval email: {ex.Message}");
                }
            }
            else
            {
                Message = "User updated successfully.";
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Error updating user: {ex.Message}";
        }

        // Redirect with cache-busting parameter to force fresh data
        return RedirectToPage(new { refresh = true });
    }

    public async Task<IActionResult> OnPostDeleteUserAsync(string userId, string? reason = null)
    {
        if (string.IsNullOrEmpty(userId))
        {
            ErrorMessage = "User ID is required.";
            return RedirectToPage();
        }

        var user = await _userService.GetByIdAsync(userId);
        if (user == null)
        {
            ErrorMessage = "User not found.";
            return RedirectToPage();
        }

        // Prevent deleting yourself
        var currentUserEmail = User.Identity?.Name;
        if (user.Email.Equals(currentUserEmail, StringComparison.OrdinalIgnoreCase))
        {
            ErrorMessage = "You cannot delete your own account.";
            return RedirectToPage();
        }

        try
        {
            // Delete user account
            await _userService.DeleteUserAsync(userId);
            
            // Invalidate dashboard cache to ensure fresh data on reload
            _cache.Remove("admin_dashboard_7");
            _cache.Remove("admin_dashboard_30");
            _cache.Remove("admin_dashboard_90");

            // Send deletion email
            try
            {
                await _emailService.SendAccountDeletionEmailAsync(user.Email, reason);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to send deletion email: {ex.Message}");
            }

            // Clear OTP (including 30-day remembered OTP) for deleted user
            try
            {
                await _otpService.ClearAsync(user.Email);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error clearing OTP for deleted user {user.Email}: {ex.Message}");
            }

            Message = $"User '{user.Email}' deleted successfully.";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Error deleting user: {ex.Message}";
        }

        // Redirect with cache-busting parameter to force fresh data
        return RedirectToPage(new { refresh = true });
    }

    public async Task<IActionResult> OnPostRejectAsync(string userId)
    {
        if (string.IsNullOrEmpty(userId))
        {
            ErrorMessage = "User ID is required.";
            return RedirectToPage();
        }

        // Get user email before rejection to clear OTP
        var user = await _userService.GetByIdAsync(userId);
        string? userEmail = user?.Email;

        // Reject user account
        await _userService.RejectAsync(userId);
        
        // Invalidate dashboard cache to ensure fresh data on reload
        _cache.Remove("admin_dashboard_7");
        _cache.Remove("admin_dashboard_30");
        _cache.Remove("admin_dashboard_90");

        // Clear OTP (including 30-day remembered OTP) for rejected user
        if (!string.IsNullOrEmpty(userEmail))
        {
            try
            {
                await _otpService.ClearAsync(userEmail);
            }
            catch (Exception ex)
            {
                // Log error but don't fail the rejection
                Console.WriteLine($"Error clearing OTP for rejected user {userEmail}: {ex.Message}");
            }
        }

        Message = "User registration rejected and removed. OTP data has been cleared.";
        // Redirect with cache-busting parameter to force fresh data
        return RedirectToPage(new { refresh = true });
    }

    public async Task<IActionResult> OnPostCreateEditorAsync(string email, string password)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            ErrorMessage = "Email/Username is required.";
            return RedirectToPage();
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            ErrorMessage = "Password is required.";
            return RedirectToPage();
        }

        // Check if user already exists
        var existingUser = await _userService.GetByEmailAsync(email.Trim());
        if (existingUser != null)
        {
            ErrorMessage = "A user with this email/username already exists.";
            return RedirectToPage();
        }

        try
        {
            // Create editor account
            var editorUser = new AppUser
            {
                Id = Guid.NewGuid().ToString(),
                Email = email.Trim(),
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
                Role = "editor",
                Status = "approved",
                CreatedAt = Google.Cloud.Firestore.Timestamp.GetCurrentTimestamp(),
                ApprovedAt = Google.Cloud.Firestore.Timestamp.GetCurrentTimestamp()
            };

            await _userService.CreateUserAsync(editorUser);
            
            // Invalidate dashboard cache to ensure fresh data on reload
            _cache.Remove("admin_dashboard_7");
            _cache.Remove("admin_dashboard_30");
            _cache.Remove("admin_dashboard_90");
            
            Message = $"Editor account '{email}' created successfully. The editor can now login using the same admin key modal.";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Error creating editor account: {ex.Message}";
        }

        return RedirectToPage();
    }

}

