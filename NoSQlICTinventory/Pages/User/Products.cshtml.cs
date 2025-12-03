using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NoSQlICTinventory.Models;
using NoSQlICTinventory.Services;
using System.Security.Claims;

namespace NoSQlICTinventory.Pages.User;

[Authorize(Policy = "ApprovedUserOrAdminOrEditor")]
public class ProductsModel : PageModel
{
    private readonly ProductService _productService;
    private readonly UserService _userService;
    private readonly CategoryImageService _categoryImageService;
    private readonly BorrowingService _borrowingService;

    public ProductsModel(ProductService productService, UserService userService, CategoryImageService categoryImageService, BorrowingService borrowingService)
    {
        _productService = productService;
        _userService = userService;
        _categoryImageService = categoryImageService;
        _borrowingService = borrowingService;
    }

    public IReadOnlyList<string> Categories { get; set; } = Array.Empty<string>();
    public Dictionary<string, int> CategoryProductCounts { get; set; } = new();
    public Dictionary<string, List<Product>> CategoryProducts { get; set; } = new();
    public Dictionary<string, string> CategoryImageUrls { get; set; } = new();
    public AppUser? CurrentUser { get; set; }

    public async Task OnGetAsync()
    {
        Categories = await _productService.GetAllCategoriesAsync();
        var allProducts = await _productService.GetAllAsync();
        
        CategoryProductCounts = Categories.ToDictionary(
            c => c,
            c => allProducts.Count(p => p.Category.Equals(c, StringComparison.OrdinalIgnoreCase))
        );

        CategoryProducts = Categories.ToDictionary(
            c => c,
            c => allProducts.Where(p => p.Category.Equals(c, StringComparison.OrdinalIgnoreCase)).ToList()
        );

        // Get custom category images
        foreach (var category in Categories)
        {
            var imageUrl = await _categoryImageService.GetImageUrlAsync(category);
            CategoryImageUrls[category] = imageUrl;
        }
        
        var userEmail = User.Identity?.Name ?? "";
        if (!string.IsNullOrEmpty(userEmail))
        {
            CurrentUser = await _userService.GetByEmailAsync(userEmail);
        }
    }

    public async Task<IActionResult> OnGetCategoryProductsAsync(string category)
    {
        var products = await _productService.GetByCategoryAsync(category);
        return new JsonResult(products.Select(p => new
        {
            id = p.Id,
            name = p.Name,
            description = p.Description,
            quantity = p.Quantity,
            status = p.Status,
            imageUrl = p.ImageUrl,
            category = p.Category
        }));
    }

    [BindProperty]
    public string? BorrowProductId { get; set; }

    [BindProperty]
    public string? BorrowReason { get; set; }

    [BindProperty]
    public DateTime? BorrowFromDate { get; set; }

    [BindProperty]
    public DateTime? BorrowToDate { get; set; }

    [TempData]
    public string? BorrowMessage { get; set; }

    [TempData]
    public string? BorrowErrorMessage { get; set; }

    public async Task<IActionResult> OnPostBorrowFromModalAsync()
    {
        if (string.IsNullOrEmpty(BorrowProductId))
        {
            BorrowErrorMessage = "Product ID is required.";
            return RedirectToPage();
        }

        var product = await _productService.GetAsync(BorrowProductId);
        if (product == null)
        {
            BorrowErrorMessage = "Product not found.";
            return RedirectToPage();
        }

        if (product.Quantity <= 0 || product.Status != "available")
        {
            BorrowErrorMessage = "This item is not available for borrowing.";
            return RedirectToPage();
        }

        var userEmail = User.FindFirstValue(ClaimTypes.Email);
        if (string.IsNullOrEmpty(userEmail))
        {
            BorrowErrorMessage = "User email not found. Please log in again.";
            return RedirectToPage();
        }

        var user = await _userService.GetByEmailAsync(userEmail);
        if (user == null)
        {
            BorrowErrorMessage = "User account not found. Please contact the administrator.";
            return RedirectToPage();
        }

        // Check if user already has a pending or approved request for this product
        var existingRequests = await _borrowingService.GetByUserIdAsync(user.Id);
        if (existingRequests.Any(r => r.ProductId == BorrowProductId && (r.Status == "pending" || (r.Status == "approved" && r.ReturnDate == null))))
        {
            BorrowErrorMessage = "You already have a borrowing request for this item.";
            return RedirectToPage();
        }

        if (!BorrowFromDate.HasValue || !BorrowToDate.HasValue)
        {
            BorrowErrorMessage = "Please select both from and to dates.";
            return RedirectToPage();
        }

        if (BorrowToDate.Value <= BorrowFromDate.Value)
        {
            BorrowErrorMessage = "To date must be after from date.";
            return RedirectToPage();
        }

        try
        {
            var requestId = await _borrowingService.CreateRequestAsync(
                BorrowProductId,
                product.Name,
                user.Id,
                userEmail,
                BorrowReason,
                BorrowFromDate.Value,
                BorrowToDate.Value
            );

            BorrowMessage = "Borrowing request submitted successfully! You will receive an email notification once the admin reviews your request.";
        }
        catch (Exception ex)
        {
            BorrowErrorMessage = $"Error submitting request: {ex.Message}";
        }

        return RedirectToPage();
    }
}



