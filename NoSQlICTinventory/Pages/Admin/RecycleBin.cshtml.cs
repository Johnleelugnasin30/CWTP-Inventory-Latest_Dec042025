using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NoSQlICTinventory.Models;
using NoSQlICTinventory.Services;

namespace NoSQlICTinventory.Pages.Admin;

[Authorize(Policy = "AdminOnly")]
public class RecycleBinModel : PageModel
{
    private readonly ProductService _productService;

    public RecycleBinModel(ProductService productService)
    {
        _productService = productService;
    }

    public IReadOnlyList<Product> DeletedProducts { get; set; } = Array.Empty<Product>();

    [TempData]
    public string? Message { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task OnGetAsync()
    {
        DeletedProducts = await _productService.GetDeletedAsync();
    }

    public async Task<IActionResult> OnPostRestoreAsync(string id)
    {
        if (string.IsNullOrEmpty(id))
        {
            ErrorMessage = "Product ID is required.";
            return RedirectToPage();
        }

        try
        {
            var userEmail = User.Identity?.Name ?? "admin";
            await _productService.RestoreAsync(id, userEmail);
            Message = "Product restored successfully.";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Error restoring product: {ex.Message}";
        }

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostPermanentDeleteAsync(string id)
    {
        if (string.IsNullOrEmpty(id))
        {
            ErrorMessage = "Product ID is required.";
            return RedirectToPage();
        }

        try
        {
            await _productService.PermanentDeleteAsync(id);
            Message = "Product permanently deleted.";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Error deleting product: {ex.Message}";
        }

        return RedirectToPage();
    }
}












