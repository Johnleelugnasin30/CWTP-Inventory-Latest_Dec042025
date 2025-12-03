using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NoSQlICTinventory.Services;

namespace NoSQlICTinventory.Pages.QR;

public class OfflineModel : PageModel
{
    private readonly QrCodeSecurityService _securityService;
    private readonly ProductService? _productService;
    private readonly BorrowingService? _borrowingService;

    public OfflineModel(QrCodeSecurityService securityService, ProductService? productService = null, BorrowingService? borrowingService = null)
    {
        _securityService = securityService;
        _productService = productService;
        _borrowingService = borrowingService;
    }

    public QrCodeSecurityService.OfflineQrData? OfflineData { get; set; }
    public bool HasData { get; set; }
    public string? ErrorMessage { get; set; }

    public async Task<IActionResult> OnGetAsync(string? data = null)
    {
        if (string.IsNullOrEmpty(data))
        {
            ErrorMessage = "No offline data provided";
            return Page();
        }

        OfflineData = _securityService.ParseOfflineQrData(data);
        
        if (OfflineData == null)
        {
            ErrorMessage = "Invalid offline QR data";
            return Page();
        }

        HasData = true;

        // If online, try to fetch full data and redirect
        if (_productService != null && OfflineData.Type == "product")
        {
            var product = await _productService.GetAsync(OfflineData.Id);
            if (product != null)
            {
                return RedirectToPage("/QR/ProductDetail", new { id = OfflineData.Id });
            }
        }
        else if (_borrowingService != null && OfflineData.Type == "borrow")
        {
            var borrow = await _borrowingService.GetByIdAsync(OfflineData.Id);
            if (borrow != null)
            {
                return RedirectToPage("/QR/BorrowDetail", new { id = OfflineData.Id });
            }
        }

        return Page();
    }
}



