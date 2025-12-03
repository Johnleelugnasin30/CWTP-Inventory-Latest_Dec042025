using Google.Cloud.Firestore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NoSQlICTinventory.Models;
using NoSQlICTinventory.Services;

namespace NoSQlICTinventory.Pages.Admin;

[Authorize(Policy = "AdminOrEditor")]
public class StatisticsModel : PageModel
{
    private readonly BorrowingService _borrowingService;
    private readonly ProductService _productService;
    private readonly LoginHistoryService _loginHistoryService;

    public StatisticsModel(BorrowingService borrowingService, ProductService productService, LoginHistoryService loginHistoryService)
    {
        _borrowingService = borrowingService;
        _productService = productService;
        _loginHistoryService = loginHistoryService;
    }

    public Dictionary<string, int> ProductBorrowCounts { get; set; } = new();
    public Dictionary<string, int> StatusBreakdown { get; set; } = new();
    public Dictionary<string, TimeSpan> UserUsageTimes { get; set; } = new();
    public int SelectedDays { get; set; } = 7;
    public int TotalProducts { get; set; }
    public int TotalBorrows { get; set; }
    public int ActiveBorrows { get; set; }
    public int PendingRequests { get; set; }

    [BindProperty(SupportsGet = true)]
    public int? Days { get; set; }

    public async Task OnGetAsync()
    {
        SelectedDays = Days ?? 7;
        var cutoffDate = DateTime.UtcNow.AddDays(-SelectedDays);

        // Use time filter in query instead of fetching all and filtering in memory
        // This reduces Firestore reads significantly
        var filteredRequests = await _borrowingService.GetAllAsync(lastDays: SelectedDays, maxResults: 1000);
        
        // Group by product name and count - filter out null/empty names
        ProductBorrowCounts = filteredRequests
            .Where(r => !string.IsNullOrWhiteSpace(r.ProductName))
            .GroupBy(r => r.ProductName)
            .ToDictionary(g => g.Key, g => g.Count())
            .OrderByDescending(kvp => kvp.Value)
            .Take(10) // Top 10 most borrowed
            .ToDictionary(kvp => kvp.Key, kvp => kvp.Value);

        // If no recent data, try to get all-time data (fallback)
        if (!ProductBorrowCounts.Any() && SelectedDays <= 30)
        {
            var allTimeRequests = await _borrowingService.GetAllAsync(lastDays: 365, maxResults: 2000);
            ProductBorrowCounts = allTimeRequests
                .Where(r => !string.IsNullOrWhiteSpace(r.ProductName))
                .GroupBy(r => r.ProductName)
                .ToDictionary(g => g.Key, g => g.Count())
                .OrderByDescending(kvp => kvp.Value)
                .Take(10)
                .ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
        }

        // Calculate status breakdown (most useful for inventory management) - filter out null/empty statuses
        var allProducts = await _productService.GetAllAsync();
        StatusBreakdown = allProducts
            .Where(p => !string.IsNullOrWhiteSpace(p.Status))
            .GroupBy(p => p.Status)
            .ToDictionary(g => g.Key, g => g.Count());

        // Calculate KPIs - use filtered requests for accurate counts
        TotalProducts = allProducts.Count;
        TotalBorrows = filteredRequests.Count(r => r.Status == "approved" || r.Status == "returned");
        ActiveBorrows = filteredRequests.Count(r => r.Status == "approved" && r.ReturnDate == null);
        PendingRequests = filteredRequests.Count(r => r.Status == "pending");

        // Calculate user system usage time - limit to recent logins
        var loginHistory = await _loginHistoryService.GetAllAsync(limit: 500);
        
        var recentLogins = loginHistory
            .Where(l => l.Timestamp.ToDateTime() >= cutoffDate)
            .GroupBy(l => l.Email)
            .ToList();

        UserUsageTimes = recentLogins.ToDictionary(
            g => g.Key,
            g =>
            {
                var totalTime = TimeSpan.Zero;
                foreach (var login in g.OrderBy(l => l.Timestamp.ToDateTime()))
                {
                    var loginTime = login.Timestamp.ToDateTime();   
                    var logoutTime = login.LogoutTimestamp?.ToDateTime() ?? DateTime.UtcNow;
                    totalTime += logoutTime - loginTime;
                }
                return totalTime;
            }
        );
    }
}

