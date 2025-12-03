using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NoSQlICTinventory.Services;

namespace NoSQlICTinventory.Pages
{
    public class IndexModel : PageModel
    {
        private readonly ILogger<IndexModel> _logger;
        private readonly ProductService _productService;
        private readonly UserService _userService;

        public IndexModel(ILogger<IndexModel> logger, ProductService productService, UserService userService)
        {
            _logger = logger;
            _productService = productService;
            _userService = userService;
        }

        public int TotalAssets { get; set; }
        public int ActiveUsers { get; set; }
        public int PendingApprovals { get; set; }
        public int TotalCategories { get; set; }

        public async Task OnGetAsync()
        {
            try
            {
                var products = await _productService.GetAllAsync();
                var users = await _userService.GetAllAsync();

                TotalAssets = products.Count;
                ActiveUsers = users.Count(u => u.Status?.Equals("approved", StringComparison.OrdinalIgnoreCase) == true);
                PendingApprovals = users.Count(u => u.Status?.Equals("pending", StringComparison.OrdinalIgnoreCase) == true);
                TotalCategories = products.Select(p => p.Category).Distinct().Count();
            }
            catch
            {
                // If services fail, use default values
                TotalAssets = 0;
                ActiveUsers = 0;
                PendingApprovals = 0;
                TotalCategories = 0;
            }
        }
    }
}