using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NoSQlICTinventory.Models;
using NoSQlICTinventory.Services;

namespace NoSQlICTinventory.Pages.Admin;

[Authorize(Policy = "AdminOrEditor")]
public class ProductsModel : PageModel
{
    private readonly ProductService _productService;
    private readonly BorrowingService _borrowingService;

    public ProductsModel(ProductService productService, BorrowingService borrowingService)
    {
        _productService = productService;
        _borrowingService = borrowingService;
    }

    public IReadOnlyList<Product> Products { get; set; } = Array.Empty<Product>();
    public Dictionary<string, bool> ProductHasActiveBorrows { get; set; } = new();

    [TempData]
    public string? Message { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? SearchQuery { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? CategoryFilter { get; set; }

    public async Task OnGetAsync(string? searchQuery = null, string? categoryFilter = null)
    {
        // Use query parameters or bind properties
        SearchQuery = searchQuery ?? SearchQuery;
        CategoryFilter = categoryFilter ?? CategoryFilter;

        var allProducts = await _productService.GetAllAsync();
        
        // Apply filters
        var filteredProducts = allProducts.AsEnumerable();
        
        if (!string.IsNullOrWhiteSpace(SearchQuery))
        {
            var query = SearchQuery.ToLower();
            filteredProducts = filteredProducts.Where(p => 
                p.Name.ToLower().Contains(query) ||
                (p.Description != null && p.Description.ToLower().Contains(query)) ||
                (p.Category != null && p.Category.ToLower().Contains(query))
            );
        }
        
        if (!string.IsNullOrWhiteSpace(CategoryFilter))
        {
            filteredProducts = filteredProducts.Where(p => 
                p.Category != null && p.Category.Equals(CategoryFilter, StringComparison.OrdinalIgnoreCase)
            );
        }
        
        Products = filteredProducts.ToList();
        
        // Check for active borrows (approved but not returned) for each product
        var allBorrows = await _borrowingService.GetAllAsync();
        ProductHasActiveBorrows = Products.ToDictionary(
            p => p.Id,
            p => allBorrows.Any(b => b.ProductId == p.Id && 
                                     b.Status == "approved" && 
                                     b.ReturnDate == null)
        );
    }

    public async Task<IActionResult> OnPostDeleteAsync(string id)
    {
        // Only admin can delete products
        var userRole = User.FindFirst("role")?.Value ?? "";
        if (!string.Equals(userRole, "admin", StringComparison.OrdinalIgnoreCase))
        {
            ErrorMessage = "Only administrators can delete products.";
            return RedirectToPage();
        }

        if (string.IsNullOrEmpty(id))
        {
            ErrorMessage = "Product ID is required.";
            return RedirectToPage();
        }

        try
        {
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

    public async Task<IActionResult> OnPostPermanentDeleteAsync(string id)
    {
        // Only super admin can permanently delete
        var userEmail = User.Identity?.Name ?? "";
        var isSuperAdmin = string.Equals(userEmail, "admin", StringComparison.OrdinalIgnoreCase);
        
        if (!isSuperAdmin)
        {
            ErrorMessage = "Only super admin can permanently delete products.";
            return RedirectToPage();
        }

        if (string.IsNullOrEmpty(id))
        {
            ErrorMessage = "Product ID is required.";
            return RedirectToPage();
        }

        try
        {
            await _productService.PermanentDeleteAsync(id);
            Message = "Product permanently deleted from database.";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Error permanently deleting product: {ex.Message}";
        }

        return RedirectToPage();
    }
}

