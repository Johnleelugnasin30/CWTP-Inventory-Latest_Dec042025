using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NoSQlICTinventory.Models;
using NoSQlICTinventory.Services;

namespace NoSQlICTinventory.Pages.User;

[Authorize(Policy = "ApprovedUserOrAdminOrEditor")]
public class DashboardModel : PageModel
{
    private readonly UserService _userService;
    private readonly BorrowingService _borrowingService;

    public DashboardModel(UserService userService, BorrowingService borrowingService)
    {
        _userService = userService;
        _borrowingService = borrowingService;
    }

    public AppUser? CurrentUser { get; set; }
    public IReadOnlyList<BorrowRequest> MyBorrows { get; set; } = Array.Empty<BorrowRequest>();
    public int PendingRequestsCount { get; set; }
    public int ActiveBorrowsCount { get; set; }

    public async Task OnGetAsync()
    {
        var userEmail = User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "";
        if (!string.IsNullOrEmpty(userEmail))
        {
            CurrentUser = await _userService.GetByEmailAsync(userEmail);
            
            if (CurrentUser != null)
            {
                // Get user's borrow requests
                MyBorrows = await _borrowingService.GetByUserIdAsync(CurrentUser.Id);
                PendingRequestsCount = MyBorrows.Count(r => r.Status == "pending");
                ActiveBorrowsCount = MyBorrows.Count(r => r.Status == "approved" && r.ReturnDate == null);
            }
        }
    }
}

