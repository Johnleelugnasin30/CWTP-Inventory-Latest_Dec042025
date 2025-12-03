using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NoSQlICTinventory.Services;

namespace NoSQlICTinventory.Pages.Admin;

[Authorize(Policy = "AdminOrEditor")]
public class CategoriesModel : PageModel
{
    private readonly ProductService _productService;
    private readonly CategoryImageService _categoryImageService;

    public CategoriesModel(ProductService productService, CategoryImageService categoryImageService)
    {
        _productService = productService;
        _categoryImageService = categoryImageService;
    }

    public IReadOnlyList<string> Categories { get; set; } = Array.Empty<string>();
    public Dictionary<string, int> CategoryProductCounts { get; set; } = new();
    public Dictionary<string, string> CategoryImageUrls { get; set; } = new();

    [TempData]
    public string? Message { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    [BindProperty]
    public string? OldCategoryName { get; set; }

    [BindProperty]
    public string? NewCategoryName { get; set; }

    [BindProperty]
    public string? CategoryToDelete { get; set; }

    [BindProperty]
    public string? NewCategory { get; set; }

    [BindProperty]
    public string? CategoryImageUrl { get; set; }

    [BindProperty]
    public string? CategoryForImage { get; set; }

    public async Task OnGetAsync()
    {
        Categories = await _productService.GetAllCategoriesAsync();
        var products = await _productService.GetAllAsync();
        CategoryProductCounts = Categories.ToDictionary(
            c => c,
            c => products.Count(p => p.Category.Equals(c, StringComparison.OrdinalIgnoreCase))
        );

        // Get custom image URLs for all categories
        var customImages = await _categoryImageService.GetAllCustomImageUrlsAsync();
        foreach (var category in Categories)
        {
            var imageUrl = await _categoryImageService.GetImageUrlAsync(category);
            CategoryImageUrls[category] = imageUrl;
        }
    }

    public async Task<IActionResult> OnPostUpdateCategoryAsync()
    {
        if (string.IsNullOrWhiteSpace(OldCategoryName) || string.IsNullOrWhiteSpace(NewCategoryName))
        {
            ErrorMessage = "Category names are required.";
            return RedirectToPage();
        }

        if (OldCategoryName.Equals(NewCategoryName, StringComparison.OrdinalIgnoreCase))
        {
            ErrorMessage = "New category name must be different from the old one.";
            return RedirectToPage();
        }

        try
        {
            var userEmail = User.Identity?.Name ?? "admin";
            await _productService.UpdateCategoryAsync(OldCategoryName, NewCategoryName, userEmail);
            Message = $"Category '{OldCategoryName}' has been updated to '{NewCategoryName}'.";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Error updating category: {ex.Message}";
        }

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteCategoryAsync()
    {
        if (string.IsNullOrWhiteSpace(CategoryToDelete))
        {
            ErrorMessage = "Category name is required.";
            return RedirectToPage();
        }

        if (CategoryToDelete.Equals("Other", StringComparison.OrdinalIgnoreCase))
        {
            ErrorMessage = "Cannot delete the 'Other' category.";
            return RedirectToPage();
        }

        try
        {
            var userEmail = User.Identity?.Name ?? "admin";
            await _productService.DeleteCategoryAsync(CategoryToDelete, userEmail);
            Message = $"Category '{CategoryToDelete}' has been deleted. All products in this category have been moved to 'Other'.";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Error deleting category: {ex.Message}";
        }

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostAddCategoryAsync()
    {
        if (string.IsNullOrWhiteSpace(NewCategory))
        {
            ErrorMessage = "Category name is required.";
            return RedirectToPage();
        }

        // Check if category already exists
        var existingCategories = await _productService.GetAllCategoriesAsync();
        if (existingCategories.Any(c => c.Equals(NewCategory, StringComparison.OrdinalIgnoreCase)))
        {
            ErrorMessage = $"Category '{NewCategory}' already exists.";
            return RedirectToPage();
        }

        try
        {
            // Create a placeholder product with this category so it appears in dropdowns
            // This product will be hidden from normal views but ensures the category is available
            var userEmail = User.Identity?.Name ?? "admin";
            var placeholderProduct = new NoSQlICTinventory.Models.Product
            {
                Name = $"[Category Placeholder: {NewCategory}]",
                Description = $"Placeholder product for category '{NewCategory}'. This product is used to make the category available in dropdowns.",
                Category = NewCategory,
                Quantity = 0,
                Status = "available",
                ImageUrl = NoSQlICTinventory.Services.CategoryImageService.GetImageUrl(NewCategory)
            };

            await _productService.CreateAsync(placeholderProduct, userEmail);
            Message = $"Category '{NewCategory}' has been added successfully and is now available in all dropdowns.";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Error adding category: {ex.Message}";
        }

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostUpdateCategoryImageAsync()
    {
        if (string.IsNullOrWhiteSpace(CategoryForImage))
        {
            ErrorMessage = "Category name is required.";
            return RedirectToPage();
        }

        try
        {
            await _categoryImageService.SetImageUrlAsync(CategoryForImage, CategoryImageUrl ?? string.Empty);
            Message = $"Image URL for category '{CategoryForImage}' has been updated successfully.";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Error updating category image: {ex.Message}";
        }

        return RedirectToPage();
    }
}

