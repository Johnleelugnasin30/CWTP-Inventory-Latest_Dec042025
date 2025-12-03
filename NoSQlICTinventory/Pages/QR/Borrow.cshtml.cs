using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NoSQlICTinventory.Models;
using NoSQlICTinventory.Services;

namespace NoSQlICTinventory.Pages.QR;

[AllowAnonymous]
public class BorrowModel : PageModel
{
    private readonly BorrowingService _borrowingService;
    private readonly ProductService _productService;
    private readonly UserService _userService;
    private readonly QrScanAnalyticsService _qrScanAnalytics;
    private readonly QrCodeSecurityService? _securityService;
    private readonly PublicUrlResolver _urlResolver;

    public BorrowModel(BorrowingService borrowingService, ProductService productService,
        UserService userService, QrScanAnalyticsService qrScanAnalytics, 
        QrCodeSecurityService? securityService, PublicUrlResolver urlResolver)
    {
        _borrowingService = borrowingService;
        _productService = productService;
        _userService = userService;
        _qrScanAnalytics = qrScanAnalytics;
        _securityService = securityService;
        _urlResolver = urlResolver;
    }

    public BorrowRequest? BorrowRequest { get; set; }
    public Product? Product { get; set; }
    public AppUser? Borrower { get; set; }
    public bool IsAuthenticated { get; set; }
    public string? UserRole { get; set; }
    public string? UserId { get; set; }
    public bool IsBorrower { get; set; }
    public bool IsAdmin { get; set; }
    public bool CanRequestReturn { get; set; }
    public bool CanProcessReturn { get; set; }
    public string StatusBadgeClass { get; set; } = "badge-secondary";
    public string StatusIcon { get; set; } = "fa-question-circle";

    public async Task<IActionResult> OnGetAsync(string? id, string? token = null)
    {
        if (string.IsNullOrEmpty(id))
        {
            return NotFound();
        }

        // Verify signed token if provided
        if (!string.IsNullOrEmpty(token) && _securityService != null)
        {
            var requestUrl = $"{Request.Scheme}://{Request.Host}{Request.Path}{Request.QueryString}";
            var verification = _securityService.VerifySignedQrUrl(requestUrl, "borrow");
            if (!verification.IsValid)
            {
                TempData["QrError"] = verification.ErrorMessage ?? "Invalid or expired QR code";
                return RedirectToPage("/QR/Error");
            }
            id = verification.EntityId; // Use verified ID
        }

        // Get user info if authenticated
        var userEmail = User.FindFirstValue(ClaimTypes.Email);
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var userRole = User.FindFirstValue("role");

        IsAuthenticated = User.Identity?.IsAuthenticated ?? false;
        UserRole = userRole;
        UserId = userId;
        IsAdmin = userRole == "admin" || userRole == "editor";

        // Get borrow request
        BorrowRequest = await _borrowingService.GetByIdAsync(id);
        if (BorrowRequest == null)
        {
            await LogQrScanAsync("borrow", id, "view", false, "Borrow request not found");
            return NotFound();
        }

        // Get product and borrower
        Product = await _productService.GetAsync(BorrowRequest.ProductId);
        if (!string.IsNullOrEmpty(BorrowRequest.UserId))
        {
            Borrower = await _userService.GetByIdAsync(BorrowRequest.UserId);
        }

        // Log QR scan
        await LogQrScanAsync("borrow", id, "view", true);

        // Determine permissions - Security: Only borrower or admin can see details
        IsBorrower = IsAuthenticated && !string.IsNullOrEmpty(userId) && BorrowRequest.UserId == userId;
        
        // Security: Only the borrower can request return
        CanRequestReturn = IsBorrower && 
                          BorrowRequest.Status == "approved" && 
                          BorrowRequest.ReturnDate == null;
        
        // Security: Only admins can process returns
        CanProcessReturn = IsAdmin && 
                          BorrowRequest.Status == "return_requested";
        
        // Security: If not borrower and not admin, don't show sensitive info
        if (!IsBorrower && !IsAdmin)
        {
            // Public users can only see basic status, not personal details
            Borrower = null;
        }

        // Determine status badge
        switch (BorrowRequest.Status.ToLower())
        {
            case "approved":
                StatusBadgeClass = "badge-success";
                StatusIcon = "fa-check-circle";
                break;
            case "pending":
                StatusBadgeClass = "badge-warning";
                StatusIcon = "fa-clock";
                break;
            case "rejected":
            case "denied":
                StatusBadgeClass = "badge-danger";
                StatusIcon = "fa-times-circle";
                break;
            case "return_requested":
                StatusBadgeClass = "badge-warning";
                StatusIcon = "fa-undo";
                break;
            case "returned":
                StatusBadgeClass = "badge-info";
                StatusIcon = "fa-check-double";
                break;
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

