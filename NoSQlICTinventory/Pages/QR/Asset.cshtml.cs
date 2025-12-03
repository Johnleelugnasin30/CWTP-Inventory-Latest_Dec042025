using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NoSQlICTinventory.Models;
using NoSQlICTinventory.Services;

namespace NoSQlICTinventory.Pages.QR;

[AllowAnonymous]
public class AssetModel : PageModel
{
    private readonly ProductService _productService;
    private readonly BorrowingService _borrowingService;
    private readonly UserService _userService;
    private readonly QrScanAnalyticsService _qrScanAnalytics;
    private readonly PublicUrlResolver _urlResolver;

    public AssetModel(ProductService productService, BorrowingService borrowingService,
        UserService userService, QrScanAnalyticsService qrScanAnalytics, PublicUrlResolver urlResolver)
    {
        _productService = productService;
        _borrowingService = borrowingService;
        _userService = userService;
        _qrScanAnalytics = qrScanAnalytics;
        _urlResolver = urlResolver;
    }

    public Product? Product { get; set; }
    public BorrowRequest? CurrentBorrow { get; set; }
    public AppUser? CurrentBorrower { get; set; }
    public bool IsAuthenticated { get; set; }
    public string? UserRole { get; set; }
    public string? UserId { get; set; }
    public bool IsBorrower { get; set; }
    public bool IsAdmin { get; set; }
    public string AvailabilityStatus { get; set; } = "Unknown";
    public string StatusBadgeClass { get; set; } = "badge-secondary";
    public string StatusIcon { get; set; } = "fa-question-circle";

    public async Task<IActionResult> OnGetAsync(string? id)
    {
        if (string.IsNullOrEmpty(id))
        {
            await LogQrScanAsync("product", id ?? "unknown", "view", false, "Product ID is required");
            return NotFound();
        }

        // Get user info if authenticated
        var userEmail = User.FindFirstValue(ClaimTypes.Email);
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var userRole = User.FindFirstValue("role");

        IsAuthenticated = User.Identity?.IsAuthenticated ?? false;
        UserRole = userRole;
        UserId = userId;
        IsAdmin = userRole == "admin" || userRole == "editor";
        
        // Security: Only allow viewing product details, not sensitive data
        // Public users can only see basic product info

        // Get product
        Product = await _productService.GetAsync(id);
        if (Product == null)
        {
            await LogQrScanAsync("product", id, "view", false, "Product not found");
            return NotFound();
        }

        // Log QR scan
        await LogQrScanAsync("product", id, "view", true);

        // Get current borrow if any
        // Security: Only show borrow info to the borrower or admins
        if (IsAuthenticated && !string.IsNullOrEmpty(userId))
        {
            var allBorrows = await _borrowingService.GetAllAsync();
            
            // User can only see their own borrows
            if (!IsAdmin)
            {
                CurrentBorrow = allBorrows.FirstOrDefault(b => 
                    b.ProductId == Product.Id && 
                    b.UserId == userId && 
                    (b.Status == "approved" || b.Status == "return_requested") &&
                    b.ReturnDate == null);
                
                IsBorrower = CurrentBorrow != null;
            }
            else
            {
                // Admins can see any active borrow
                var activeBorrow = allBorrows.FirstOrDefault(b => 
                    b.ProductId == Product.Id && 
                    b.Status == "approved" && 
                    b.ReturnDate == null);
                
                if (activeBorrow != null)
                {
                    CurrentBorrow = activeBorrow;
                    if (!string.IsNullOrEmpty(activeBorrow.UserId))
                    {
                        CurrentBorrower = await _userService.GetByIdAsync(activeBorrow.UserId);
                    }
                }
                
                // Also check if current user is the borrower
                var userBorrow = allBorrows.FirstOrDefault(b => 
                    b.ProductId == Product.Id && 
                    b.UserId == userId && 
                    (b.Status == "approved" || b.Status == "return_requested") &&
                    b.ReturnDate == null);
                
                if (userBorrow != null)
                {
                    CurrentBorrow = userBorrow;
                    IsBorrower = true;
                }
            }
        }

        // Determine availability status
        if (Product.Status == "broken")
        {
            AvailabilityStatus = "Under Maintenance";
            StatusBadgeClass = "badge-warning";
            StatusIcon = "fa-tools";
        }
        else if (Product.Status == "borrowed" || CurrentBorrow != null)
        {
            AvailabilityStatus = "Currently Borrowed";
            StatusBadgeClass = "badge-danger";
            StatusIcon = "fa-hand-holding";
        }
        else if (Product.Status == "available" && Product.Quantity > 0)
        {
            AvailabilityStatus = $"Available ({Product.Quantity} in stock)";
            StatusBadgeClass = "badge-success";
            StatusIcon = "fa-check-circle";
        }
        else if (Product.Quantity == 0)
        {
            AvailabilityStatus = "Out of Stock";
            StatusBadgeClass = "badge-danger";
            StatusIcon = "fa-times-circle";
        }
        else
        {
            AvailabilityStatus = "Available";
            StatusBadgeClass = "badge-success";
            StatusIcon = "fa-check-circle";
        }

        return Page();
    }

    private async Task LogQrScanAsync(string qrType, string entityId, string? action, bool isSuccessful, string? errorMessage = null)
    {
        try
        {
            var userEmail = User.FindFirstValue(ClaimTypes.Email);
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var userRole = User.FindFirstValue("role");
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
            var userAgent = Request.Headers["User-Agent"].ToString();

            await _qrScanAnalytics.LogScanAsync(
                qrType: qrType,
                entityId: entityId,
                userId: userId,
                userEmail: userEmail,
                userRole: userRole,
                action: action ?? "view",
                ipAddress: ipAddress,
                userAgent: userAgent,
                isSuccessful: isSuccessful,
                errorMessage: errorMessage
            );
        }
        catch
        {
            // Don't fail if logging fails
        }
    }
}

