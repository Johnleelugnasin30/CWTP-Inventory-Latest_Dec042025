using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NoSQlICTinventory.Models;
using NoSQlICTinventory.Services;

namespace NoSQlICTinventory.Pages.QR;

public class ProductDetailModel : PageModel
{
    private readonly ProductService _productService;
    private readonly BorrowingService _borrowingService;
    private readonly UserService _userService;
    private readonly QrScanAnalyticsService _qrScanAnalytics;
    private readonly QrCodeSecurityService? _securityService;

    public ProductDetailModel(ProductService productService, BorrowingService borrowingService, 
        UserService userService, QrScanAnalyticsService qrScanAnalytics, QrCodeSecurityService? securityService = null)
    {
        _productService = productService;
        _borrowingService = borrowingService;
        _userService = userService;
        _qrScanAnalytics = qrScanAnalytics;
        _securityService = securityService;
    }

    public Product? Product { get; set; }
    public bool HasActiveBorrows { get; set; }
    public string AvailabilityStatus { get; set; } = "Unknown";
    public string StatusBadgeClass { get; set; } = "badge-secondary";
    public string StatusIcon { get; set; } = "fa-question-circle";
    public bool IsAuthenticated { get; set; }
    public string? UserRole { get; set; }
    public string? UserId { get; set; }
    public bool CanBorrow { get; set; }
    public bool CanManage { get; set; }

    public async Task<IActionResult> OnGetAsync(string? id, string? token = null)
    {
        // Verify signed token if provided
        if (!string.IsNullOrEmpty(token) && _securityService != null)
        {
            var requestUrl = $"{Request.Scheme}://{Request.Host}{Request.Path}{Request.QueryString}";
            var verification = _securityService.VerifySignedQrUrl(requestUrl, "product");
            if (!verification.IsValid)
            {
                // Show friendly error page instead of BadRequest
                TempData["QrError"] = verification.ErrorMessage ?? "Invalid or expired QR code";
                return RedirectToPage("/QR/Error");
            }
            id = verification.EntityId; // Use verified ID
        }

        if (string.IsNullOrEmpty(id))
        {
            TempData["QrError"] = "Product ID is required";
            return RedirectToPage("/QR/Error");
        }
        
        // Get user info if authenticated
        var userEmail = User.FindFirstValue(ClaimTypes.Email);
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var userRole = User.FindFirstValue("role");
        
        IsAuthenticated = User.Identity?.IsAuthenticated ?? false;
        UserRole = userRole;
        UserId = userId;

        Product = await _productService.GetAsync(id);
        
        if (Product == null)
        {
            // Log failed scan
            await LogQrScanAsync("product", id, "view", false, "Product not found");
            return NotFound();
        }

        // Log QR scan
        await LogQrScanAsync("product", id, "view", true);

        // Check for active borrows (approved but not returned)
        var allBorrows = await _borrowingService.GetAllAsync();
        HasActiveBorrows = allBorrows.Any(b => b.ProductId == Product.Id && 
                                               b.Status == "approved" && 
                                               b.ReturnDate == null);

        // Determine availability status
        if (Product.Status == "broken")
        {
            AvailabilityStatus = "Under Maintenance";
            StatusBadgeClass = "badge-warning";
            StatusIcon = "fa-tools";
        }
        else if (HasActiveBorrows || Product.Status == "borrowed")
        {
            AvailabilityStatus = "Not Available (Currently Borrowed)";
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

        // Determine permissions
        CanBorrow = IsAuthenticated && 
                   Product.Status == "available" && 
                   Product.Quantity > 0 && 
                   !HasActiveBorrows &&
                   (UserRole == "user" || UserRole == "admin" || UserRole == "editor");
        
        CanManage = IsAuthenticated && 
                   (UserRole == "admin" || UserRole == "editor");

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










