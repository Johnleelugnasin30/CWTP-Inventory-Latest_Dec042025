using Google.Cloud.Firestore;
using NoSQlICTinventory.Models;

namespace NoSQlICTinventory.Services;

public class AdminInitializationService
{
    private readonly UserService _userService;
    private readonly FirestoreDb? _db;
    private readonly bool _useInMemory;
    private const string AdminEmail = "admin";
    private const string AdminPassword = "admin123";
    private const string UserAdminEmail = "useradmin";
    private const string UserAdminPassword = "admin123";

    public AdminInitializationService(UserService userService, FirestoreDb? db = null, ServiceModeOptions? options = null)
    {
        _userService = userService;
        _db = db;
        _useInMemory = db is null || (options?.UseMockData ?? false);
    }

    public async Task InitializeAdminAsync()
    {
        try
        {
            // Initialize admin account
            await InitializeUserAsync(AdminEmail, AdminPassword, "admin");
            
            // Initialize useradmin account
            await InitializeUserAsync(UserAdminEmail, UserAdminPassword, "useradmin");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Admin Init] Error initializing accounts: {ex.Message}");
        }
    }

    private async Task InitializeUserAsync(string email, string password, string role)
    {
        try
        {
            // Check if account already exists
            var existingUser = await _userService.GetByEmailAsync(email);
            
            if (existingUser != null)
            {
                // User exists, ensure it has correct role and status
                if (!string.Equals(existingUser.Role, role, StringComparison.OrdinalIgnoreCase) ||
                    !string.Equals(existingUser.Status, "approved", StringComparison.OrdinalIgnoreCase))
                {
                    await _userService.UpdateRoleAndStatusAsync(existingUser.Id, role, "approved");
                    Console.WriteLine($"[Admin Init] Updated existing {role} account role and status.");
                }
                else
                {
                    Console.WriteLine($"[Admin Init] {role} account already exists and is properly configured.");
                }
                return;
            }

            // Create new account
            string passwordHash = BCrypt.Net.BCrypt.HashPassword(password);
            string userId = await _userService.CreateAsync(email, passwordHash);
            
            // Set role and approved status
            await _userService.UpdateRoleAndStatusAsync(userId, role, "approved");
            
            Console.WriteLine($"[Admin Init] {role} account created successfully!");
            Console.WriteLine($"[Admin Init] Email: {email}");
            Console.WriteLine($"[Admin Init] Password: {password}");
            if (role == "admin" || role == "useradmin")
            {
                Console.WriteLine($"[Admin Init] Admin Key: admin123 (from appsettings.json)");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Admin Init] Error initializing {role} account: {ex.Message}");
        }
    }
}





