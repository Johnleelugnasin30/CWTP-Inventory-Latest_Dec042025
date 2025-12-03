using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NoSQlICTinventory.Models;
using NoSQlICTinventory.Services;

namespace NoSQlICTinventory.Pages.User;

[Authorize(Policy = "ApprovedUserOrAdminOrEditor")]
public class ProfileModel : PageModel
{
    private readonly UserService _userService;

    public ProfileModel(UserService userService)
    {
        _userService = userService;
    }

    public AppUser? CurrentUser { get; set; }

    [BindProperty]
    public string? Nickname { get; set; }

    [BindProperty]
    public string? ProfilePictureUrl { get; set; }

    [TempData]
    public string? Message { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task OnGetAsync()
    {
        var userEmail = User.FindFirstValue(ClaimTypes.Email);
        if (!string.IsNullOrEmpty(userEmail))
        {
            CurrentUser = await _userService.GetByEmailAsync(userEmail);
            if (CurrentUser != null)
            {
                Nickname = CurrentUser.Nickname;
                ProfilePictureUrl = CurrentUser.ProfilePictureUrl;
            }
        }
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var userEmail = User.FindFirstValue(ClaimTypes.Email);
        if (string.IsNullOrEmpty(userEmail))
        {
            ErrorMessage = "User email not found. Please log in again.";
            return RedirectToPage();
        }

        var user = await _userService.GetByEmailAsync(userEmail);
        if (user == null)
        {
            ErrorMessage = "User account not found.";
            return RedirectToPage();
        }

        try
        {
            await _userService.UpdateProfileAsync(user.Id, Nickname, ProfilePictureUrl);
            Message = "Profile updated successfully!";
            CurrentUser = await _userService.GetByEmailAsync(userEmail);
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Error updating profile: {ex.Message}";
        }

        return RedirectToPage();
    }
}

