using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NoSQlICTinventory.Services;

namespace NoSQlICTinventory.Pages.Account;

public class ForgotPasswordModel : PageModel
{
    private readonly UserService _userService;
    private readonly EmailService _emailService;
    private readonly OtpService _otpService;

    public ForgotPasswordModel(UserService userService, EmailService emailService, OtpService otpService)
    {
        _userService = userService;
        _emailService = emailService;
        _otpService = otpService;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    [TempData]
    public string? Message { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        try
        {
            var user = await _userService.GetByEmailAsync(Input.Email);
            if (user == null)
            {
                // Don't reveal if email exists for security
                Message = "If an account with that email exists, password reset instructions have been sent.";
                return Page();
            }

            // Generate OTP
            string otp = await _otpService.GenerateAndStoreAsync(Input.Email);
            
            // Send password reset email
            await _emailService.SendPasswordResetEmailAsync(Input.Email, otp);
            
            Message = "Password reset instructions have been sent to your email. Please check your inbox.";
            return RedirectToPage("/Account/ResetPassword", new { email = Input.Email });
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Error sending reset email: {ex.Message}";
            return Page();
        }
    }

    public class InputModel
    {
        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;
    }
}




