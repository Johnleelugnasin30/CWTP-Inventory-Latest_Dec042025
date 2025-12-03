using System.Linq;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NoSQlICTinventory.Models;
using NoSQlICTinventory.Services;

namespace NoSQlICTinventory.Pages.Editor;

[Authorize(Policy = "EditorOnly")]
public class DashboardModel : PageModel
{
    private readonly ProductService _productService;

    public DashboardModel(ProductService productService)
    {
        _productService = productService;
    }

    public IReadOnlyList<Product> Products { get; set; } = Array.Empty<Product>();

    public int TotalProducts => Products.Count;
    public int TotalQuantity => Products.Sum(p => p.Quantity);
    public int CategoriesCount => Products.Select(p => p.Category).Distinct().Count();

    [TempData]
    public string? Message { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task OnGetAsync()
    {
        Products = await _productService.GetAllAsync();
    }
}

