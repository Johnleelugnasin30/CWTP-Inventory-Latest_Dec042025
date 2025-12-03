using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NoSQlICTinventory.Models;
using NoSQlICTinventory.Services;

namespace NoSQlICTinventory.Pages.User;

[Authorize(Policy = "ApprovedUserOrAdminOrEditor")]
public class ProductDetailModel : PageModel
{
    private readonly ProductService _productService;
    private readonly BorrowingService _borrowingService;
    private readonly UserService _userService;

    public ProductDetailModel(ProductService productService, BorrowingService borrowingService, UserService userService)
    {
        _productService = productService;
        _borrowingService = borrowingService;
        _userService = userService;
    }

    public Product? Product { get; set; }
    public IReadOnlyList<BorrowRequest> MyRequests { get; set; } = Array.Empty<BorrowRequest>();

    [TempData]
    public string? Message { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    [BindProperty]
    public string? BorrowReason { get; set; }

    [BindProperty]
    public DateTime? FromDate { get; set; }

    [BindProperty]
    public DateTime? ToDate { get; set; }

    public async Task<IActionResult> OnGetAsync(string? id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return RedirectToPage("/User/Products");
        }

        Product = await _productService.GetAsync(id);
        
        if (Product == null)
        {
            return Page();
        }

        // Get user's borrowing requests for this product
        var userEmail = User.FindFirstValue(ClaimTypes.Email);
        if (!string.IsNullOrEmpty(userEmail))
        {
            var user = await _userService.GetByEmailAsync(userEmail);
            if (user != null)
            {
                var allRequests = await _borrowingService.GetByUserIdAsync(user.Id);
                MyRequests = allRequests.Where(r => r.ProductId == id).ToList();
            }
        }

        return Page();
    }

    public async Task<IActionResult> OnPostBorrowAsync(string productId)
    {
        if (string.IsNullOrEmpty(productId))
        {
            ErrorMessage = "Product ID is required.";
            return RedirectToPage(new { id = productId });
        }

        var product = await _productService.GetAsync(productId);
        if (product == null)
        {
            ErrorMessage = "Product not found.";
            return RedirectToPage("/User/Products");
        }

        // Check if product is available and has quantity > 0
        if (product.Quantity <= 0)
        {
            ErrorMessage = "This item is out of stock (quantity is 0) and cannot be borrowed.";
            return RedirectToPage(new { id = productId });
        }

        if (product.Status != "available")
        {
            ErrorMessage = $"This item is currently {product.Status} and cannot be borrowed.";
            return RedirectToPage(new { id = productId });
        }

        var userEmail = User.FindFirstValue(ClaimTypes.Email);
        if (string.IsNullOrEmpty(userEmail))
        {
            ErrorMessage = "User email not found. Please log in again.";
            return RedirectToPage(new { id = productId });
        }

        var user = await _userService.GetByEmailAsync(userEmail);
        if (user == null)
        {
            ErrorMessage = "User account not found. Please contact the administrator.";
            return RedirectToPage(new { id = productId });
        }

        // Check if user already has a pending or approved request for this product
        var existingRequests = await _borrowingService.GetByUserIdAsync(user.Id);
        if (existingRequests.Any(r => r.ProductId == productId && (r.Status == "pending" || r.Status == "approved")))
        {
            ErrorMessage = "You already have a borrowing request for this item.";
            return RedirectToPage(new { id = productId });
        }

        // Check if user already has any active borrow (approved but not returned)
        var activeBorrows = existingRequests.Where(r => r.Status == "approved" && r.ReturnDate == null).ToList();
        if (activeBorrows.Any())
        {
            ErrorMessage = "You can only borrow one item at a time. Please return your current borrowed item before requesting another one.";
            return RedirectToPage(new { id = productId });
        }

        // Validate dates
        if (!FromDate.HasValue || !ToDate.HasValue)
        {
            ErrorMessage = "Please select both From Date and To Date.";
            return RedirectToPage(new { id = productId });
        }

        if (FromDate.Value >= ToDate.Value)
        {
            ErrorMessage = "To Date must be after From Date.";
            return RedirectToPage(new { id = productId });
        }

        if (FromDate.Value < DateTime.Now)
        {
            ErrorMessage = "From Date cannot be in the past.";
            return RedirectToPage(new { id = productId });
        }

        try
        {
            var requestId = await _borrowingService.CreateRequestAsync(productId, product.Name, user.Id, userEmail, BorrowReason, FromDate.Value, ToDate.Value);
            
            Message = "✅ Borrowing request submitted successfully! Your request is now pending admin approval. You will receive an email notification at " + userEmail + " once the administrator reviews and approves your request.";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Error submitting request: {ex.Message}";
        }

        return RedirectToPage(new { id = productId });
    }

    public async Task<IActionResult> OnPostRequestReturnAsync(string requestId)
    {
        if (string.IsNullOrEmpty(requestId))
        {
            ErrorMessage = "Request ID is required.";
            return RedirectToPage("/User/Products");
        }

        var userEmail = User.FindFirstValue(ClaimTypes.Email);
        if (string.IsNullOrEmpty(userEmail))
        {
            ErrorMessage = "User email not found. Please log in again.";
            return RedirectToPage("/User/Products");
        }

        var user = await _userService.GetByEmailAsync(userEmail);
        if (user == null)
        {
            ErrorMessage = "User account not found.";
            return RedirectToPage("/User/Products");
        }

        // Verify the request belongs to this user
        var request = await _borrowingService.GetByIdAsync(requestId);
        if (request == null)
        {
            ErrorMessage = "Borrowing request not found.";
            return RedirectToPage("/User/Products");
        }

        if (request.UserId != user.Id)
        {
            ErrorMessage = "You can only return items you borrowed.";
            return RedirectToPage("/User/Products");
        }

        if (request.Status != "approved")
        {
            ErrorMessage = "Only approved borrowing requests can be returned.";
            return RedirectToPage("/User/Products");
        }

        if (request.ReturnDate != null)
        {
            ErrorMessage = "This item has already been returned.";
            return RedirectToPage("/User/Products");
        }

        try
        {
            // Request return (status changes to return_requested)
            await _borrowingService.RequestReturnAsync(requestId);
            
            var product = await _productService.GetAsync(request.ProductId);
            Message = $"Return request submitted successfully for {product?.Name ?? "item"}. Please wait for admin confirmation.";
            
            return RedirectToPage(new { id = request.ProductId });
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Error requesting return: {ex.Message}";
            return RedirectToPage("/User/Products");
        }
    }
}


