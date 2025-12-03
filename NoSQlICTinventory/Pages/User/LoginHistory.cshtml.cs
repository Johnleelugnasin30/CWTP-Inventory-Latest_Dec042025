using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NoSQlICTinventory.Models;
using NoSQlICTinventory.Services;

namespace NoSQlICTinventory.Pages.User;

[Authorize(Policy = "ApprovedUserOrAdminOrEditor")]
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

    public async Task OnGetAsync()
    {
        var userEmail = User.Identity?.Name ?? "";
        if (string.IsNullOrEmpty(userEmail))
        {
            LoginHistory = Array.Empty<LoginHistory>();
            return;
        }

        var user = await _userService.GetByEmailAsync(userEmail);
        if (user == null)
        {
            LoginHistory = Array.Empty<LoginHistory>();
            return;
        }

        // Get only this user's login history
        LoginHistory = await _loginHistoryService.GetByUserIdAsync(user.Id, 100);
    }
}




