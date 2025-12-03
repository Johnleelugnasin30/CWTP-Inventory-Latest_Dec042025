using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NoSQlICTinventory.Models;
using NoSQlICTinventory.Services;

namespace NoSQlICTinventory.Pages.Admin;

[Authorize(Policy = "AdminOrEditor")]
public class InventoryModel : PageModel
{
    private readonly ProductService _productService;
    private readonly BorrowingService _borrowingService;
    private readonly AuditService _auditService;

    public InventoryModel(ProductService productService, BorrowingService borrowingService, AuditService auditService)
    {
        _productService = productService;
        _borrowingService = borrowingService;
        _auditService = auditService;
    }

    public IReadOnlyList<Product> Products { get; set; } = Array.Empty<Product>();
    public Dictionary<string, bool> ProductHasActiveBorrows { get; set; } = new();
    public Dictionary<string, int> ActiveBorrowCounts { get; set; } = new();
    public IReadOnlyList<string> Categories { get; set; } = Array.Empty<string>();

    [TempData]
    public string? Message { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? CategoryFilter { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? SearchQuery { get; set; }

    public async Task OnGetAsync()
    {
        // Get all categories for the dropdown
        Categories = await _productService.GetAllCategoriesAsync();
        
        var allProducts = await _productService.GetAllAsync();
        
        // Filter by search query if provided
        if (!string.IsNullOrWhiteSpace(SearchQuery))
        {
            allProducts = allProducts
                .Where(p => p.Name.Contains(SearchQuery, StringComparison.OrdinalIgnoreCase) ||
                           (p.Description != null && p.Description.Contains(SearchQuery, StringComparison.OrdinalIgnoreCase)))
                .ToList();
        }
        
        // Filter by category if provided
        if (!string.IsNullOrWhiteSpace(CategoryFilter))
        {
            Products = allProducts
                .Where(p => p.Category.Equals(CategoryFilter, StringComparison.OrdinalIgnoreCase))
                .OrderBy(p => p.Category)
                .ThenBy(p => p.Name)
                .ToList();
        }
        else
        {
            // Sort by category, then by name
            Products = allProducts
                .OrderBy(p => p.Category)
                .ThenBy(p => p.Name)
                .ToList();
        }
        
        // Check for active borrows (approved but not returned) for each product
        var allBorrows = await _borrowingService.GetAllAsync();
        ProductHasActiveBorrows = Products.ToDictionary(
            p => p.Id,
            p => allBorrows.Any(b => b.ProductId == p.Id && 
                                     b.Status == "approved" && 
                                     b.ReturnDate == null)
        );
        
        // Calculate active borrow counts for each product
        ActiveBorrowCounts = Products.ToDictionary(
            p => p.Id,
            p => allBorrows.Count(b => b.ProductId == p.Id && 
                                       b.Status == "approved" && 
                                       b.ReturnDate == null)
        );
    }

    public async Task<IActionResult> OnPostDeleteAsync(string id)
    {
        if (string.IsNullOrEmpty(id))
        {
            ErrorMessage = "Product ID is required.";
            return RedirectToPage();
        }

        try
        {
            var product = await _productService.GetAsync(id);
            if (product == null)
            {
                ErrorMessage = "Product not found.";
                return RedirectToPage();
            }

            // Check if product can be deleted
            var allBorrows = await _borrowingService.GetAllAsync();
            var activeBorrowCount = allBorrows.Count(b => 
                b.ProductId == id && 
                b.Status == "approved" && 
                b.ReturnDate == null);

            // Only prevent deletion if there are active borrows
            if (activeBorrowCount > 0)
            {
                ErrorMessage = $"Cannot delete product while {activeBorrowCount} item(s) are checked out.";
                return RedirectToPage();
            }

            var userEmail = User.Identity?.Name ?? "admin";
            await _productService.DeleteAsync(id, userEmail);
            Message = "Product moved to recycle bin successfully.";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Error deleting product: {ex.Message}";
        }

        return RedirectToPage();
    }

    [ValidateAntiForgeryToken]
    public async Task<IActionResult> OnPostAdjustQuantityAsync(
        string productId,
        int newQuantity,
        string reason,
        string? reference = null,
        bool isInline = false,
        string? attachmentUrl = null)
    {
        if (string.IsNullOrEmpty(productId))
        {
            return new JsonResult(new { success = false, error = "Product ID is required" });
        }

        // Reason required for modal, optional for inline (auto-generated)
        if (!isInline && string.IsNullOrWhiteSpace(reason))
        {
            return new JsonResult(new { success = false, error = "Reason is required for stock adjustments" });
        }

        try
        {
            var userEmail = User.Identity?.Name ?? "admin";
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
            var userAgent = Request.Headers["User-Agent"].ToString();

            // Get current product state for concurrency check
            var currentProduct = await _productService.GetAsync(productId);
            if (currentProduct == null)
            {
                return new JsonResult(new { success = false, error = "Product not found", requiresRefresh = true });
            }

            var result = await _productService.AdjustQuantityAsync(
                productId,
                newQuantity,
                userEmail,
                reason,
                reference,
                isInline,
                ipAddress,
                userAgent,
                _borrowingService,
                _auditService,
                attachmentUrl);

            // Check if quantity changed during transaction (concurrency conflict)
            var updatedProduct = await _productService.GetAsync(productId);
            if (updatedProduct != null && updatedProduct.Quantity != newQuantity)
            {
                return new JsonResult(new 
                { 
                    success = false, 
                    error = "Quantity changed by another admin—refreshed.",
                    requiresRefresh = true,
                    currentQuantity = updatedProduct.Quantity
                });
            }

            return new JsonResult(new
            {
                success = true,
                oldQuantity = result.OldQuantity,
                newQuantity = result.NewQuantity,
                delta = result.Delta,
                newStatus = result.NewStatus
            });
        }
        catch (InvalidOperationException ex)
        {
            return new JsonResult(new { success = false, error = ex.Message });
        }
        catch (Exception ex)
        {
            return new JsonResult(new { success = false, error = "An error occurred. Please try again." });
        }
    }
}

