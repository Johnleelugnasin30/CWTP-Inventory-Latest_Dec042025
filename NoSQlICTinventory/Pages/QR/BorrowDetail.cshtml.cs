using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NoSQlICTinventory.Models;
using NoSQlICTinventory.Services;

namespace NoSQlICTinventory.Pages.QR;

public class BorrowDetailModel : PageModel
{
    private readonly BorrowingService _borrowingService;
    private readonly ProductService _productService;
    private readonly UserService _userService;
    private readonly QrScanAnalyticsService _qrScanAnalytics;
    private readonly QrCodeSecurityService? _securityService;

    public BorrowDetailModel(BorrowingService borrowingService, ProductService productService,
        UserService userService, QrScanAnalyticsService qrScanAnalytics, QrCodeSecurityService? securityService = null)
    {
        _borrowingService = borrowingService;
        _productService = productService;
        _userService = userService;
        _qrScanAnalytics = qrScanAnalytics;
        _securityService = securityService;
    }

    public BorrowRequest? BorrowRequest { get; set; }
    public Product? Product { get; set; }
    public bool IsAuthenticated { get; set; }
    public string? UserRole { get; set; }
    public string? UserId { get; set; }
    public bool CanReturn { get; set; }
    public bool CanManage { get; set; }
    public string StatusBadgeClass { get; set; } = "badge-secondary";
    public string StatusIcon { get; set; } = "fa-question-circle";

    public async Task<IActionResult> OnGetAsync(string? id, string? token = null)
    {
        // Verify signed token if provided
        if (!string.IsNullOrEmpty(token) && _securityService != null)
        {
            var requestUrl = $"{Request.Scheme}://{Request.Host}{Request.Path}{Request.QueryString}";
            var verification = _securityService.VerifySignedQrUrl(requestUrl, "borrow");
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
            TempData["QrError"] = "Borrow request ID is required";
            return RedirectToPage("/QR/Error");
        }

        // Get user info if authenticated
        var userEmail = User.FindFirstValue(ClaimTypes.Email);
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var userRole = User.FindFirstValue("role");

        IsAuthenticated = User.Identity?.IsAuthenticated ?? false;
        UserRole = userRole;
        UserId = userId;

        BorrowRequest = await _borrowingService.GetByIdAsync(id);

        if (BorrowRequest == null)
        {
            // Log failed scan
            await LogQrScanAsync("borrow", id, "view", false, "Borrow request not found");
            return NotFound();
        }

        // Get product details
        Product = await _productService.GetAsync(BorrowRequest.ProductId);

        // Log QR scan
        await LogQrScanAsync("borrow", id, "view", true);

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
                StatusBadgeClass = "badge-danger";
                StatusIcon = "fa-times-circle";
                break;
            case "returned":
                StatusBadgeClass = "badge-info";
                StatusIcon = "fa-undo";
                break;
        }

        // Determine permissions based on status
        // Borrower can request return when status is "approved"
        CanReturn = IsAuthenticated &&
                   BorrowRequest.Status == "approved" &&
                   BorrowRequest.ReturnDate == null &&
                   BorrowRequest.UserId == userId;

        // Admin/Editor can process return when status is "return_requested"
        CanManage = IsAuthenticated &&
                   (UserRole == "admin" || UserRole == "editor") &&
                   BorrowRequest.Status == "return_requested";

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


