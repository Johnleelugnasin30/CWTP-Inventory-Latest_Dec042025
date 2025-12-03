using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NoSQlICTinventory.Models;
using NoSQlICTinventory.Services;

namespace NoSQlICTinventory.Pages.User;

[Authorize(Policy = "ApprovedUserOrAdminOrEditor")]
public class SettingsModel : PageModel
{
    private readonly UserService _userService;
    private readonly ProductService _productService;
    private readonly BorrowingService _borrowingService;
    private readonly LoginHistoryService _loginHistoryService;
    public SettingsModel(UserService userService, ProductService productService, BorrowingService borrowingService, LoginHistoryService loginHistoryService)
    {
        _userService = userService;
        _productService = productService;
        _borrowingService = borrowingService;
        _loginHistoryService = loginHistoryService;
    }

    public AppUser? CurrentUser { get; set; }
    
    // System Information Stats
    public int TotalProducts { get; set; }
    public int AvailableProducts { get; set; }
    public int MyBorrowRequests { get; set; }
    public int MyPendingRequests { get; set; }
    public int MyApprovedRequests { get; set; }
    public int TotalLogins { get; set; }

    [TempData]
    public string? Message { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task OnGetAsync()
    {
        var userEmail = User.Identity?.Name ?? "";
        if (!string.IsNullOrEmpty(userEmail))
        {
            // Always fetch fresh data from database (real-time)
            CurrentUser = await _userService.GetByEmailAsync(userEmail);
            
            if (CurrentUser != null)
            {
                // Fetch system statistics from database (real-time data)
                try
                {
                    // Get all products from database
                    var products = await _productService.GetAllAsync();
                    TotalProducts = products.Count;
                    AvailableProducts = products.Count(p => p.Status == "available" && p.Quantity > 0);
                    
                    // Get user's borrow requests from database
                    var myRequests = await _borrowingService.GetByUserIdAsync(CurrentUser.Id);
                    MyBorrowRequests = myRequests.Count;
                    MyPendingRequests = myRequests.Count(r => r.Status == "pending");
                    MyApprovedRequests = myRequests.Count(r => r.Status == "approved");
                    
                    // Get login history from database
                    var loginHistory = await _loginHistoryService.GetByUserIdAsync(CurrentUser.Id);
                    TotalLogins = loginHistory.Count;
                }
                catch (Exception ex)
                {
                    // If services fail, use default values
                    TotalProducts = 0;
                    AvailableProducts = 0;
                    MyBorrowRequests = 0;
                    MyPendingRequests = 0;
                    MyApprovedRequests = 0;
                    TotalLogins = 0;
                    Console.WriteLine($"Error fetching settings data: {ex.Message}");
                }
            }
        }
    }

    // Removed UpdateProfile handler - nickname is now set during registration only

    // Removed ChangePassword handler - password changes are now handled via ForgotPassword/ResetPassword flow

}

