using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NoSQlICTinventory.Services;
using BCrypt.Net;

namespace NoSQlICTinventory.Pages.Account;

public class ResetPasswordModel : PageModel
{
    private readonly UserService _userService;
    private readonly OtpService _otpService;

    public ResetPasswordModel(UserService userService, OtpService otpService)
    {
        _userService = userService;
        _otpService = otpService;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    [TempData]
    public string? Message { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task OnGetAsync(string? email)
    {
        if (!string.IsNullOrEmpty(email))
        {
            Input.Email = email;
        }
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        try
        {
            // Verify OTP
            bool isValidOtp = await _otpService.ValidateAsync(Input.Email, Input.Otp);
            if (!isValidOtp)
            {
                ErrorMessage = "Invalid or expired OTP. Please request a new one.";
                return Page();
            }

            // Get user
            var user = await _userService.GetByEmailAsync(Input.Email);
            if (user == null)
            {
                ErrorMessage = "User not found.";
                return Page();
            }

            // Update password
            string passwordHash = BCrypt.Net.BCrypt.HashPassword(Input.NewPassword);
            await _userService.UpdatePasswordAsync(user.Id, passwordHash);

            // Clear OTP after successful reset
            await _otpService.ClearAsync(Input.Email);

            Message = "Password has been reset successfully. You can now login with your new password.";
            return RedirectToPage("/Account/Login");
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Error resetting password: {ex.Message}";
            return Page();
        }
    }

    public class InputModel
    {
        [Required]
        public string Email { get; set; } = string.Empty;

        [Required]
        [StringLength(6, MinimumLength = 6)]
        public string Otp { get; set; } = string.Empty;

        [Required]
        [MinLength(6)]
        public string NewPassword { get; set; } = string.Empty;

        [Required]
        [Compare("NewPassword", ErrorMessage = "Passwords do not match.")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}

