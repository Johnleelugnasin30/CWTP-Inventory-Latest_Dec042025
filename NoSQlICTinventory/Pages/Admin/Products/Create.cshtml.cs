using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NoSQlICTinventory.Models;
using NoSQlICTinventory.Services;

namespace NoSQlICTinventory.Pages.Admin.Products;

[Authorize(Policy = "AdminOrEditor")]
public class CreateModel : PageModel
{
    private readonly ProductService _productService;

    public CreateModel(ProductService productService)
    {
        _productService = productService;
    }

    [BindProperty]
    public Product Product { get; set; } = new();

    public IReadOnlyList<string> Categories { get; set; } = Array.Empty<string>();

    public async Task OnGetAsync()
    {
        // Status will be automatically set based on quantity in CreateAsync
        Categories = await _productService.GetAllCategoriesAsync();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        // Basic validation
        if (string.IsNullOrWhiteSpace(Product.Name))
        {
            ModelState.AddModelError("Product.Name", "Product name is required.");
        }
        if (string.IsNullOrWhiteSpace(Product.Category))
        {
            ModelState.AddModelError("Product.Category", "Category is required.");
        }
        if (Product.Quantity < 0)
        {
            ModelState.AddModelError("Product.Quantity", "Quantity cannot be negative.");
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        try
        {
            string userEmail = User.Identity?.Name ?? "admin@example.com";
            
            // Product ID will be generated in CreateAsync
            await _productService.CreateAsync(Product, userEmail);
            TempData["Message"] = "Product created successfully!";
            return RedirectToPage("/Admin/Products");
        }
        catch (Exception ex)
        {
            ModelState.AddModelError("", $"Error creating product: {ex.Message}");
            return Page();
        }
    }
}

