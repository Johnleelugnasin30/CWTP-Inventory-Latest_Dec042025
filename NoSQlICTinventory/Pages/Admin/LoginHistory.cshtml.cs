using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using NoSQlICTinventory.Models;
using NoSQlICTinventory.Services;

namespace NoSQlICTinventory.Pages.Admin;

[Authorize(Policy = "AdminOrEditor")]
public class LoginHistoryModel : PageModel
{
    private readonly LoginHistoryService _loginHistoryService;
    private readonly UserService _userService;

    public LoginHistoryModel(LoginHistoryService loginHistoryService, UserService userService)
    {
        _loginHistoryService = loginHistoryService;
        _userService = userService;
    }

    public IReadOnlyList<LoginHistory> LoginHistory { get; set; } = Array.Empty<LoginHistory>();
    public IReadOnlyList<AppUser> Users { get; set; } = Array.Empty<AppUser>();
    
    [BindProperty(SupportsGet = true)]
    public string? FilterRole { get; set; }
    
    [BindProperty(SupportsGet = true)]
    public string? FilterEmail { get; set; }

    public int UserLogins { get; set; }
    public int TodayLogins { get; set; }

    public async Task OnGetAsync()
    {
        var allHistory = await _loginHistoryService.GetAllAsync(1000);
        Users = await _userService.GetAllAsync();

        // Filter to show only user logins (exclude admin and editor)
        var userUserIds = Users
            .Where(u => u.Role?.Equals("user", StringComparison.OrdinalIgnoreCase) == true)
            .Select(u => u.Id)
            .ToHashSet();
        
        var filtered = allHistory
            .Where(h => userUserIds.Contains(h.UserId))
            .AsEnumerable();
        
        if (!string.IsNullOrEmpty(FilterEmail))
        {
            filtered = filtered.Where(h => h.Email.Contains(FilterEmail, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrEmpty(FilterRole))
        {
            // Only allow filtering by "user" role
            if (FilterRole.Equals("user", StringComparison.OrdinalIgnoreCase))
            {
                var userIds = Users
                    .Where(u => u.Role?.Equals("user", StringComparison.OrdinalIgnoreCase) == true)
                    .Select(u => u.Id)
                    .ToHashSet();
                
                filtered = filtered.Where(h => userIds.Contains(h.UserId));
            }
        }

        LoginHistory = filtered.OrderByDescending(h => h.Timestamp.ToDateTime()).ToList();

        // Calculate statistics - only for users
        UserLogins = LoginHistory.Count;
        TodayLogins = LoginHistory.Count(h => h.Timestamp.ToDateTime().Date == DateTime.Today);
    }
}
