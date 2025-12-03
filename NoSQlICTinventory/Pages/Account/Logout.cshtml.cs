using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NoSQlICTinventory.Services;

namespace NoSQlICTinventory.Pages.Account;

public class LogoutModel : PageModel
{
    private readonly LoginHistoryService _loginHistoryService;
    private readonly UserService _userService;

    public LogoutModel(LoginHistoryService loginHistoryService, UserService userService)
    {
        _loginHistoryService = loginHistoryService;
        _userService = userService;
    }

    public IActionResult OnGet() => RedirectToPage("/Index");

    public async Task<IActionResult> OnPostAsync()
    {
        // Record logout time
        var userEmail = User.FindFirstValue(ClaimTypes.Email);
        if (!string.IsNullOrEmpty(userEmail))
        {
            var user = await _userService.GetByEmailAsync(userEmail);
            if (user != null)
            {
                await _loginHistoryService.RecordLogoutAsync(user.Id);
            }
        }

        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToPage("/Index");
    }
}



