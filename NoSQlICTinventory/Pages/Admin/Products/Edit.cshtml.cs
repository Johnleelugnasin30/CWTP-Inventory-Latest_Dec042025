using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NoSQlICTinventory.Models;
using NoSQlICTinventory.Services;

namespace NoSQlICTinventory.Pages.Admin.Products;

[Authorize(Policy = "AdminOrEditor")]
public class EditModel : PageModel
{
    private readonly ProductService _productService;

    public EditModel(ProductService productService)
    {
        _productService = productService;
    }

    [BindProperty]
    public Product Product { get; set; } = new();

    public IReadOnlyList<string> Categories { get; set; } = Array.Empty<string>();

    public async Task<IActionResult> OnGetAsync(string? id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return RedirectToPage("/Admin/Products");
        }

        var product = await _productService.GetAsync(id);
        if (product == null)
        {
            TempData["ErrorMessage"] = "Product not found.";
            return RedirectToPage("/Admin/Products");
        }

        Product = product;
        Categories = await _productService.GetAllCategoriesAsync();
        
        // Set default QR data if empty
        if (string.IsNullOrEmpty(Product.QrData))
        {
            Product.QrData = $"/QR/ProductDetail/{Product.Id}";
        }
        
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        try
        {
            string userEmail = User.Identity?.Name ?? "admin@example.com";
            
            // Ensure QR data is set correctly if empty
            if (string.IsNullOrWhiteSpace(Product.QrData))
            {
                Product.QrData = $"/QR/ProductDetail/{Product.Id}";
            }
            
            // Image URL and QR code will be automatically updated based on category in ProductService
            await _productService.UpdateAsync(Product, userEmail);
            TempData["Message"] = "Product updated successfully! QR code has been regenerated with the latest information including category image.";
            return RedirectToPage("/Admin/Products");
        }
        catch (Exception ex)
        {
            ModelState.AddModelError("", $"Error updating product: {ex.Message}");
            return Page();
        }
    }
}

