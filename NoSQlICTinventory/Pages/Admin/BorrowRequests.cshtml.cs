using System.Security.Claims;
using Google.Cloud.Firestore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NoSQlICTinventory.Models;
using NoSQlICTinventory.Services;

namespace NoSQlICTinventory.Pages.Admin;

[Authorize(Policy = "AdminOrEditor")]
public class BorrowRequestsModel : PageModel
{
    private readonly BorrowingService _borrowingService;
    private readonly ProductService _productService;
    private readonly EmailService _emailService;
    private readonly UserService _userService;
    private readonly QrCodeService? _qrCodeService;
    private readonly IHttpContextAccessor? _httpContextAccessor;

    public BorrowRequestsModel(BorrowingService borrowingService, ProductService productService, EmailService emailService, UserService userService, QrCodeService? qrCodeService = null, IHttpContextAccessor? httpContextAccessor = null)
    {
        _borrowingService = borrowingService;
        _productService = productService;
        _emailService = emailService;
        _userService = userService;
        _qrCodeService = qrCodeService;
        _httpContextAccessor = httpContextAccessor;
    }

    public IReadOnlyList<BorrowRequest> Requests { get; set; } = Array.Empty<BorrowRequest>();
    public IReadOnlyList<BorrowRequest> PendingRequests { get; set; } = Array.Empty<BorrowRequest>();
    public Dictionary<string, AppUser> UserLookup { get; set; } = new();

    [TempData]
    public string? Message { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    [BindProperty]
    public string? RejectionReason { get; set; }

    [BindProperty]
    public List<string> SelectedRequestIds { get; set; } = new();

    public bool IsSuperAdmin { get; set; }

    public async Task OnGetAsync()
    {
        // Use time filter (last 90 days) and limit to reduce Firestore reads
        // Pending requests are cached separately with shorter cache time
        Requests = await _borrowingService.GetAllAsync(lastDays: 90, maxResults: 500);
        PendingRequests = await _borrowingService.GetPendingAsync();
        
        // Load user information for display names
        var allUsers = await _userService.GetAllAsync();
        UserLookup = allUsers.ToDictionary(u => u.Id, u => u);
        // Also create lookup by email for backward compatibility
        foreach (var user in allUsers)
        {
            if (!string.IsNullOrEmpty(user.Email) && !UserLookup.ContainsKey(user.Email))
            {
                // Create a temporary key for email lookup
                var emailKey = $"email_{user.Email}";
                UserLookup[emailKey] = user;
            }
        }
        
        var userEmail = User.FindFirst(ClaimTypes.Email)?.Value ?? User.Identity?.Name ?? "";
        IsSuperAdmin = string.Equals(userEmail, "admin", StringComparison.OrdinalIgnoreCase);
    }

    public async Task<IActionResult> OnGetGetRequestAsync(string requestId)
    {
        if (string.IsNullOrEmpty(requestId))
        {
            return BadRequest();
        }

        var request = await _borrowingService.GetByIdAsync(requestId);
        if (request == null)
        {
            return NotFound();
        }

        var statusLabel = request.Status?.ToLower() == "return_requested" ? "Returning" : 
                         request.Status?.ToLower() == "approved" ? "Approved" :
                         (request.Status?.ToLower() == "rejected" || request.Status?.ToLower() == "denied") ? "Denied" :
                         request.Status?.ToLower() == "returned" ? "Returned" :
                         "Pending";

        return new JsonResult(new
        {
            id = request.Id,
            status = request.Status,
            statusLabel = statusLabel,
            borrowDate = request.BorrowDate?.ToDateTime().ToLocalTime().ToString("yyyy-MM-ddTHH:mm"),
            dueDate = request.DueDate?.ToDateTime().ToLocalTime().ToString("yyyy-MM-ddTHH:mm"),
            returnDate = request.ReturnDate?.ToDateTime().ToLocalTime().ToString("yyyy-MM-ddTHH:mm")
        });
    }

    public async Task<IActionResult> OnPostApproveAsync(string requestId)
    {
        if (string.IsNullOrEmpty(requestId))
        {
            var errorMsg = "Request ID is required.";
            if (Request.Headers.ContainsKey("X-Requested-With") && Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return BadRequest(new { success = false, error = errorMsg });
            }
            ErrorMessage = errorMsg;
            return RedirectToPage();
        }

        var request = await _borrowingService.GetByIdAsync(requestId);
        if (request == null)
        {
            var errorMsg = "Borrowing request not found.";
            if (Request.Headers.ContainsKey("X-Requested-With") && Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return BadRequest(new { success = false, error = errorMsg });
            }
            ErrorMessage = errorMsg;
            return RedirectToPage();
        }
        
        // Validate request is in a state that can be approved
        if (request.Status?.ToLower() != "pending")
        {
            var errorMsg = $"Request is already {request.Status}. Cannot approve.";
            if (Request.Headers.ContainsKey("X-Requested-With") && Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return BadRequest(new { success = false, error = errorMsg });
            }
            ErrorMessage = errorMsg;
            return RedirectToPage();
        }

        // Validate that user has set from/to dates
        if (request.FromDate == null || request.ToDate == null)
        {
            var errorMsg = "User must specify From Date and To Date when requesting. Please ask the user to resubmit with dates.";
            if (Request.Headers.ContainsKey("X-Requested-With") && Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return BadRequest(new { success = false, error = errorMsg });
            }
            ErrorMessage = errorMsg;
            return RedirectToPage();
        }

        var product = await _productService.GetAsync(request.ProductId);
        if (product == null)
        {
            var errorMsg = "Product not found.";
            if (Request.Headers.ContainsKey("X-Requested-With") && Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return BadRequest(new { success = false, error = errorMsg });
            }
            ErrorMessage = errorMsg;
            return RedirectToPage();
        }

        // Check if product is still available
        if (product.Status != "available")
        {
            var errorMsg = $"Product is currently {product.Status} and cannot be borrowed.";
            if (Request.Headers.ContainsKey("X-Requested-With") && Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return BadRequest(new { success = false, error = errorMsg });
            }
            ErrorMessage = errorMsg;
            return RedirectToPage();
        }

        var adminEmail = User.FindFirst(ClaimTypes.Email)?.Value ?? User.Identity?.Name ?? "admin";

        try
        {
            // Check if product has available quantity
            if (product.Quantity <= 0)
            {
                var errorMsg = "Product quantity is zero. Cannot approve borrowing request.";
                if (Request.Headers.ContainsKey("X-Requested-With") && Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    return BadRequest(new { success = false, error = errorMsg });
                }
                ErrorMessage = errorMsg;
                return RedirectToPage();
            }

            // Use user's requested dates
            var borrowDate = request.FromDate!.Value.ToDateTime();
            var dueDate = request.ToDate!.Value.ToDateTime();

            // Generate QR code for this borrow request
            string? qrCodeUrl = null;
            if (_qrCodeService != null)
            {
                try
                {
                    qrCodeUrl = _qrCodeService.GenerateBorrowRequestQrCode(
                        requestId,
                        product.Id,
                        product.Name,
                        borrowDate,
                        dueDate,
                        product.ImageUrl,
                        action: null,
                        useSignedUrl: true
                    );
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error generating QR code: {ex.Message}");
                    // Continue without QR code - it's not critical
                }
            }

            // Decrease product quantity by 1 BEFORE approving
            product.Quantity -= 1;
            
            // Update product status based on quantity
            // If quantity = 0, mark as borrowed (all items borrowed)
            // Otherwise, keep as available
            if (product.Quantity == 0)
            {
                product.Status = "borrowed";
            }
            else
            {
                product.Status = "available";
            }
            
            // Update the product FIRST (this will also clear cache)
            await _productService.UpdateAsync(product, adminEmail);

            // Then approve the request using user's dates (with transaction safety)
            await _borrowingService.ApproveAsync(
                requestId,
                adminEmail,
                qrCodeUrl,
                _productService
            );

            // Send approval email with QR code and due date information
            try
            {
                // Get base URL for QR code image embedding
                string? baseUrl = null;
                if (_httpContextAccessor?.HttpContext != null)
                {
                    var httpRequest = _httpContextAccessor.HttpContext.Request;
                    baseUrl = $"{httpRequest.Scheme}://{httpRequest.Host}";
                }
                
                await _emailService.SendBorrowApprovalEmailAsync(request.UserEmail, request.ProductName, request.Reason, dueDate, qrCodeUrl, baseUrl);
                
                Message = "Borrowing request approved successfully. Email notification with QR code sent to user.";
            }
            catch (Exception ex)
            {
                Message = "Borrowing request approved successfully. However, failed to send email notification.";
                Console.WriteLine($"Failed to send approval email: {ex.Message}");
            }
            
            // Return JSON for AJAX requests
            if (Request.Headers.ContainsKey("X-Requested-With") && Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                // Force fresh read from Firestore (bypass cache) to ensure we have the latest data
                var updatedRequest = await _borrowingService.GetByIdAsync(requestId);
                if (updatedRequest == null)
                {
                    return BadRequest(new { success = false, error = "Request not found after approval" });
                }
                
                var statusLabel = updatedRequest.Status?.ToLower() == "approved" ? "Approved" : 
                                 updatedRequest.Status?.ToLower() == "rejected" ? "Rejected" :
                                 updatedRequest.Status?.ToLower() == "denied" ? "Denied" :
                                 updatedRequest.Status ?? "Pending";
                
                return new JsonResult(new
                {
                    success = true,
                    id = requestId,
                    status = updatedRequest.Status ?? "approved",
                    statusLabel = statusLabel,
                    borrowDate = updatedRequest.BorrowDate?.ToDateTime().ToLocalTime().ToString("yyyy-MM-ddTHH:mm"),
                    dueDate = updatedRequest.DueDate?.ToDateTime().ToLocalTime().ToString("yyyy-MM-ddTHH:mm"),
                    qrCodeUrl = updatedRequest.QrCodeUrl
                });
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Error approving request: {ex.Message}";
            Console.WriteLine($"Error in OnPostApproveAsync: {ex}");
            if (Request.Headers.ContainsKey("X-Requested-With") && Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return BadRequest(new { success = false, error = ErrorMessage });
            }
        }

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRejectAsync(string requestId)
    {
        if (string.IsNullOrEmpty(requestId))
        {
            var errorMsg = "Request ID is required.";
            if (Request.Headers.ContainsKey("X-Requested-With") && Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return BadRequest(new { success = false, error = errorMsg });
            }
            ErrorMessage = errorMsg;
            return RedirectToPage();
        }

        var request = await _borrowingService.GetByIdAsync(requestId);
        if (request == null)
        {
            var errorMsg = "Borrowing request not found.";
            if (Request.Headers.ContainsKey("X-Requested-With") && Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return BadRequest(new { success = false, error = errorMsg });
            }
            ErrorMessage = errorMsg;
            return RedirectToPage();
        }
        
        // Validate request is in a state that can be rejected
        if (request.Status?.ToLower() != "pending")
        {
            var errorMsg = $"Request is already {request.Status}. Cannot reject.";
            if (Request.Headers.ContainsKey("X-Requested-With") && Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return BadRequest(new { success = false, error = errorMsg });
            }
            ErrorMessage = errorMsg;
            return RedirectToPage();
        }

        var adminEmail = User.FindFirst(ClaimTypes.Email)?.Value ?? User.Identity?.Name ?? "admin";

        try
        {
            // Reject the request
            await _borrowingService.RejectAsync(requestId, adminEmail, RejectionReason);

            // Send rejection email
            try
            {
                await _emailService.SendBorrowRejectionEmailAsync(request.UserEmail, request.ProductName, RejectionReason);
                
                Message = "Borrowing request rejected. Email notification sent to user.";
            }
            catch (Exception ex)
            {
                Message = "Borrowing request rejected. However, failed to send email notification.";
                Console.WriteLine($"Failed to send rejection email: {ex.Message}");
            }
            
            // Return JSON for AJAX requests
            if (Request.Headers.ContainsKey("X-Requested-With") && Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                // Force fresh read from Firestore (bypass cache) to ensure we have the latest data
                var updatedRequest = await _borrowingService.GetByIdAsync(requestId);
                if (updatedRequest == null)
                {
                    return BadRequest(new { success = false, error = "Request not found after rejection" });
                }
                
                var statusLabel = updatedRequest.Status?.ToLower() == "rejected" ? "Rejected" : 
                                 updatedRequest.Status?.ToLower() == "denied" ? "Denied" :
                                 updatedRequest.Status ?? "Pending";
                
                return new JsonResult(new
                {
                    success = true,
                    id = requestId,
                    status = updatedRequest.Status ?? "rejected",
                    statusLabel = statusLabel
                });
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Error rejecting request: {ex.Message}";
            Console.WriteLine($"Error in OnPostRejectAsync: {ex}");
            if (Request.Headers.ContainsKey("X-Requested-With") && Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return BadRequest(new { success = false, error = ErrorMessage });
            }
            return RedirectToPage();
        }

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostProcessReturnAsync(string requestId)
    {
        if (string.IsNullOrEmpty(requestId))
        {
            ErrorMessage = "Request ID is required.";
            return RedirectToPage();
        }

        var request = await _borrowingService.GetByIdAsync(requestId);
        if (request == null)
        {
            ErrorMessage = "Borrowing request not found.";
            return RedirectToPage();
        }

        if (request.Status != "approved" && request.Status != "return_requested")
        {
            ErrorMessage = "Only approved or return-requested items can be processed for return.";
            return RedirectToPage();
        }

        try
        {
            var adminEmail = User.FindFirst(ClaimTypes.Email)?.Value ?? User.Identity?.Name ?? "admin";
            
            // Get the product FIRST before processing return to ensure we have the latest data
            var product = await _productService.GetAsync(request.ProductId);
            if (product == null)
            {
                ErrorMessage = "Product not found.";
                return RedirectToPage();
            }

            // Process the return
            await _borrowingService.ProcessReturnAsync(requestId, adminEmail);

            // Update product stock and status
            // Increase quantity by 1
            product.Quantity += 1;
            
            // Update product status based on quantity
            // If quantity > 0, set to available
            // If quantity is still 0, keep as borrowed
            if (product.Quantity > 0)
            {
                product.Status = "available";
            }
            
            // Update the product (this will also clear cache)
            await _productService.UpdateAsync(product, adminEmail);

            // Send return confirmation email
            try
            {
                await _emailService.SendReturnConfirmationEmailAsync(request.UserEmail, request.ProductName);
                Message = $"Return processed successfully. Stock updated. Confirmation email sent to {request.UserEmail}.";
            }
            catch (Exception ex)
            {
                Message = "Return processed successfully. Stock updated. However, failed to send confirmation email.";
                Console.WriteLine($"Failed to send return confirmation email: {ex.Message}");
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Error processing return: {ex.Message}";
        }

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteSelectedAsync()
    {
        var userEmail = User.FindFirst(ClaimTypes.Email)?.Value ?? User.Identity?.Name ?? "";
        var isSuperAdmin = string.Equals(userEmail, "admin", StringComparison.OrdinalIgnoreCase);
        
        if (!isSuperAdmin)
        {
            ErrorMessage = "Only super admin can delete transactions.";
            return RedirectToPage();
        }

        if (SelectedRequestIds == null || !SelectedRequestIds.Any())
        {
            ErrorMessage = "No transactions selected for deletion.";
            return RedirectToPage();
        }

        try
        {
            await _borrowingService.DeleteMultipleAsync(SelectedRequestIds);
            Message = $"Successfully deleted {SelectedRequestIds.Count} transaction(s).";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Error deleting transactions: {ex.Message}";
        }

        return RedirectToPage();
    }

    public async Task<IActionResult> OnGetExportCsvAsync()
    {
        var userEmail = User.FindFirst(ClaimTypes.Email)?.Value ?? User.Identity?.Name ?? "";
        var isSuperAdmin = string.Equals(userEmail, "admin", StringComparison.OrdinalIgnoreCase);
        
        if (!isSuperAdmin)
        {
            return Forbid();
        }

        var allRequests = await _borrowingService.GetAllAsync();
        
        var csv = new System.Text.StringBuilder();
        csv.AppendLine("User Email,Product Name,Reason,Status,Requested Date,Borrow Date,Due Date,Return Date,Processed By");
        
        foreach (var request in allRequests.OrderByDescending(r => r.RequestedAt.ToDateTime()))
        {
            csv.AppendLine($"{request.UserEmail}," +
                          $"\"{request.ProductName}\"," +
                          $"\"{request.Reason ?? ""}\"," +
                          $"{request.Status}," +
                          $"{request.RequestedAt.ToDateTime().ToLocalTime():yyyy-MM-dd HH:mm:ss}," +
                          $"{(request.BorrowDate?.ToDateTime().ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss") ?? "")}," +
                          $"{(request.DueDate?.ToDateTime().ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss") ?? "")}," +
                          $"{(request.ReturnDate?.ToDateTime().ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss") ?? "")}," +
                          $"{request.ProcessedBy ?? ""}");
        }

        var bytes = System.Text.Encoding.UTF8.GetBytes(csv.ToString());
        return File(bytes, "text/csv", $"borrow_history_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
    }
}

