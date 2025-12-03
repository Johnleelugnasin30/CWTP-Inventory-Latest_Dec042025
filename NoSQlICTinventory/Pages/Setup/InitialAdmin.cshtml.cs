using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NoSQlICTinventory.Models;
using NoSQlICTinventory.Services;
using Google.Cloud.Firestore;

namespace NoSQlICTinventory.Pages.Setup;

public class InitialAdminModel : PageModel
{
    private readonly UserService _userService;
    private readonly FirestoreDb? _firestore;
    private readonly ServiceModeOptions _serviceMode;

    public InitialAdminModel(
        UserService userService,
        FirestoreDb? firestore,
        ServiceModeOptions serviceMode)
    {
        _userService = userService;
        _firestore = firestore;
        _serviceMode = serviceMode;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public bool IsFirebaseConnected => !_serviceMode.UseMockData && _firestore != null;
    public bool HasExistingAdmin { get; set; }
    public string? Message { get; set; }
    public string? ErrorMessage { get; set; }

    public async Task OnGetAsync()
    {
        // Check if admin already exists
        var allUsers = await _userService.GetAllAsync();
        HasExistingAdmin = allUsers.Any(u => 
            string.Equals(u.Role, "admin", StringComparison.OrdinalIgnoreCase) &&
            string.Equals(u.Status, "approved", StringComparison.OrdinalIgnoreCase));
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        // Check if admin already exists
        var allUsers = await _userService.GetAllAsync();
        HasExistingAdmin = allUsers.Any(u => 
            string.Equals(u.Role, "admin", StringComparison.OrdinalIgnoreCase) &&
            string.Equals(u.Status, "approved", StringComparison.OrdinalIgnoreCase));

        if (HasExistingAdmin)
        {
            ErrorMessage = "An admin account already exists. Please login instead.";
            return Page();
        }

        // Check if email already exists
        var existingUser = await _userService.GetByEmailAsync(Input.Email);
        if (existingUser != null)
        {
            ErrorMessage = "This email is already registered.";
            return Page();
        }

        // Create admin account
        string passwordHash = BCrypt.Net.BCrypt.HashPassword(Input.Password);
        string userId = await _userService.CreateAsync(Input.Email, passwordHash);

        // Update user to admin and approved status
        await _userService.UpdateRoleAndStatusAsync(userId, "admin", "approved");

        Message = "Admin account created successfully! You can now login.";
        return Page();
    }

    public class InputModel
    {
        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required, DataType(DataType.Password), MinLength(6)]
        public string Password { get; set; } = string.Empty;

        [Required, DataType(DataType.Password), Compare(nameof(Password))]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}

