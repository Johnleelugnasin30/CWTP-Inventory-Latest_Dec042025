using System.Security.Claims;
using Google.Cloud.Firestore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NoSQlICTinventory.Models;
using NoSQlICTinventory.Services;

namespace NoSQlICTinventory.Pages.Editor;

[Authorize(Policy = "EditorOnly")]
public class BorrowedItemsModel : PageModel
{
    private readonly BorrowingService _borrowingService;
    private readonly ProductService _productService;
    private readonly EmailService _emailService;
    public BorrowedItemsModel(BorrowingService borrowingService, ProductService productService, EmailService emailService)
    {
        _borrowingService = borrowingService;
        _productService = productService;
        _emailService = emailService;
    }

    public IReadOnlyList<BorrowRequest> BorrowedItems { get; set; } = Array.Empty<BorrowRequest>();

    [TempData]
    public string? Message { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task OnGetAsync()
    {
        var allRequests = await _borrowingService.GetAllAsync();
        BorrowedItems = allRequests.Where(r => (r.Status == "approved" || r.Status == "return_requested") && r.ReturnDate == null).ToList();
    }

    public async Task<IActionResult> OnPostSendReminderAsync(string requestId)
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

        try
        {
            var dueDate = request.DueDate?.ToDateTime() ?? DateTime.UtcNow.AddDays(7);
            await _emailService.SendBorrowReminderEmailAsync(request.UserEmail, request.ProductName, dueDate);
            Message = $"Reminder email sent to {request.UserEmail}.";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Error sending reminder email: {ex.Message}";
        }

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostSendRemindersToAllAsync()
    {
        var allRequests = await _borrowingService.GetAllAsync();
        var borrowedItems = allRequests.Where(r => r.Status == "approved" && r.ReturnDate == null).ToList();
        
        int successCount = 0;
        int failCount = 0;

        foreach (var request in borrowedItems)
        {
            try
            {
                var dueDate = request.DueDate?.ToDateTime() ?? DateTime.UtcNow.AddDays(7);
                await _emailService.SendBorrowReminderEmailAsync(request.UserEmail, request.ProductName, dueDate);
                successCount++;
            }
            catch
            {
                failCount++;
            }
        }

        if (successCount > 0)
        {
            Message = $"Reminder emails sent to {successCount} user(s)." + (failCount > 0 ? $" {failCount} failed." : "");
        }
        else
        {
            ErrorMessage = "Failed to send reminder emails.";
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
            
            // Process the return
            await _borrowingService.MarkAsReturnedAsync(requestId, Timestamp.FromDateTime(DateTime.UtcNow));

            // Get the product and update stock
            var product = await _productService.GetAsync(request.ProductId);
            if (product != null)
            {
                // Increase quantity by 1
                product.Quantity += 1;
                
                // Update product status - if it was "borrowed" and now has quantity > 0, set to "available"
                if (product.Status == "borrowed" && product.Quantity > 0)
                {
                    product.Status = "available";
                }
                else if (product.Status != "available" && product.Quantity > 0)
                {
                    product.Status = "available";
                }
                
                await _productService.UpdateAsync(product, adminEmail);
            }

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
}

