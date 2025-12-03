using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NoSQlICTinventory.Services;

namespace NoSQlICTinventory.Pages.Account;

public class LoginModel : PageModel
{
    private readonly UserService _userService;
    private readonly LoginHistoryService _historyService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<LoginModel> _logger;
    private readonly OtpService _otpService;
    private readonly EmailService _emailService;
    private readonly RateLimitService _rateLimitService;
    private readonly EmailLogService _emailLogService;

    public LoginModel(
        UserService userService,
        LoginHistoryService historyService,
        IConfiguration configuration,
        ILogger<LoginModel> logger,
        OtpService otpService,
        EmailService emailService,
        RateLimitService rateLimitService,
        EmailLogService emailLogService)
    {
        _userService = userService;
        _historyService = historyService;
        _configuration = configuration;
        _logger = logger;
        _otpService = otpService;
        _emailService = emailService;
        _rateLimitService = rateLimitService;
        _emailLogService = emailLogService;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    [BindProperty(SupportsGet = true)]
    public string Mode { get; set; } = "user";

    public string? Message { get; set; }
    public string? ErrorMessage { get; set; }

    public void OnGet()
    {
        Mode = string.IsNullOrEmpty(Mode) ? "user" : Mode;
    }

    public async Task<IActionResult> OnPostRequestOtpAsync([FromBody] OtpRequestModel request)
    {
        // Rate limiting check
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var rateLimitKey = $"otp:{ipAddress}:{request.Email?.ToLower()}";
        
        if (_rateLimitService.IsRateLimited(rateLimitKey, maxAttempts: 5, windowMinutes: 5, lockoutMinutes: 10))
        {
            var lockoutUntil = _rateLimitService.GetLockoutUntil(rateLimitKey);
            var message = lockoutUntil.HasValue
                ? $"Too many OTP requests. Please try again after {lockoutUntil.Value:HH:mm:ss}."
                : "Too many OTP requests. Please try again later.";
            return new JsonResult(new { success = false, message, rateLimited = true });
        }

        if (string.IsNullOrEmpty(request.Email) || string.IsNullOrEmpty(request.Password))
        {
            _rateLimitService.RecordAttempt(rateLimitKey, false);
            return new JsonResult(new { success = false, message = "Email and password are required." });
        }

        // Don't send OTP for admin/editor/useradmin login
        var checkUser = await _userService.GetByEmailAsync(request.Email.Trim());
        if (checkUser != null && 
            (string.Equals(checkUser.Role, "admin", StringComparison.OrdinalIgnoreCase) ||
             string.Equals(checkUser.Role, "editor", StringComparison.OrdinalIgnoreCase) ||
             string.Equals(checkUser.Role, "useradmin", StringComparison.OrdinalIgnoreCase)))
        {
            if (BCrypt.Net.BCrypt.Verify(request.Password, checkUser.PasswordHash))
            {
                return new JsonResult(new { success = false, message = "Admin/Editor/UserAdmin login detected. Please use admin key modal." });
            }
        }
        
        // Also check for default admin/useradmin login
        if ((string.Equals(request.Email.Trim(), "admin", StringComparison.OrdinalIgnoreCase) 
            && request.Password == "admin123") ||
            (string.Equals(request.Email.Trim(), UserAdminEmail, StringComparison.OrdinalIgnoreCase) 
            && request.Password == UserAdminPassword))
        {
            return new JsonResult(new { success = false, message = "Admin/UserAdmin login detected. Please use admin key modal." });
        }

        // Validate email format for regular users
        if (!request.Email.Contains("@"))
        {
            return new JsonResult(new { success = false, message = "Please enter a valid email address." });
        }

        var user = await _userService.GetByEmailAsync(request.Email.Trim());
        if (user == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            return new JsonResult(new { success = false, message = "Invalid credentials." });
        }

        if (!string.Equals(user.Status, "approved", StringComparison.OrdinalIgnoreCase))
        {
            return new JsonResult(new { success = false, message = "Your account is still pending approval." });
        }

        // Generate and send OTP
        try
        {
            // Check if user has valid remembered OTP (3 days)
            bool hasValidRememberedOtp = await _otpService.HasValidRememberedOtpAsync(user.Email);
            if (hasValidRememberedOtp)
            {
                // User has valid "remember me" status (3 days) - no need to send OTP
                _rateLimitService.RecordAttempt(rateLimitKey, true);
                return new JsonResult(new { success = true, skipOtp = true, message = "You are remembered. You can login without OTP." });
            }

            // No valid remembered OTP, generate new OTP with default 5-minute expiration
            // Will be extended to 3 days if "Remember me" checkbox is checked during verification
            string newOtp = await _otpService.GenerateAndStoreAsync(user.Email, rememberFor3Days: false);
            try
            {
                await _emailService.SendOtpAsync(user.Email, newOtp);
                await _emailLogService.LogEmailAsync("OTP", user.Email, true, userId: user.Id);
                _rateLimitService.RecordAttempt(rateLimitKey, true);
                return new JsonResult(new { success = true, message = "Verification code sent to your email." });
            }
            catch (Exception emailEx)
            {
                await _emailLogService.LogEmailAsync("OTP", user.Email, false, emailEx.Message, user.Id);
                _rateLimitService.RecordAttempt(rateLimitKey, false);
                throw;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending OTP to {Email}", user.Email);
            _rateLimitService.RecordAttempt(rateLimitKey, false);
            return new JsonResult(new { success = false, message = "Error sending OTP. Please try again." });
        }
    }

    public async Task<IActionResult> OnPostAsync()
    {
        Mode = string.IsNullOrEmpty(Mode) ? "user" : Mode;

        // Rate limiting check for login attempts
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var rateLimitKey = $"login:{ipAddress}:{Input.Email?.ToLower()}";
        
        if (_rateLimitService.IsRateLimited(rateLimitKey, maxAttempts: 5, windowMinutes: 5, lockoutMinutes: 10))
        {
            var lockoutUntil = _rateLimitService.GetLockoutUntil(rateLimitKey);
            ErrorMessage = lockoutUntil.HasValue
                ? $"Too many login attempts. Please try again after {lockoutUntil.Value:HH:mm:ss}."
                : "Too many login attempts. Please try again later.";
            return Page();
        }

        // Validate required fields manually (allow "admin" without email format)
        if (string.IsNullOrWhiteSpace(Input.Email) || string.IsNullOrWhiteSpace(Input.Password))
        {
            _rateLimitService.RecordAttempt(rateLimitKey, false);
            ErrorMessage = "Email/Username and Password are required.";
            return Page();
        }

        // Check for admin, editor, or useradmin login - check if user exists and has admin/editor/useradmin role
        var potentialAdminUser = await _userService.GetByEmailAsync(Input.Email.Trim());
        bool isAdminOrEditorLogin = false;
        
        if (potentialAdminUser != null && 
            (string.Equals(potentialAdminUser.Role, "admin", StringComparison.OrdinalIgnoreCase) ||
             string.Equals(potentialAdminUser.Role, "editor", StringComparison.OrdinalIgnoreCase) ||
             string.Equals(potentialAdminUser.Role, "useradmin", StringComparison.OrdinalIgnoreCase)))
        {
            // Verify password
            if (BCrypt.Net.BCrypt.Verify(Input.Password, potentialAdminUser.PasswordHash))
            {
                isAdminOrEditorLogin = true;
            }
        }
        
        // Also check for default admin/useradmin login (Email: admin/useradmin, Password: admin123)
        bool isDefaultAdminLogin = string.Equals(Input.Email.Trim(), "admin", StringComparison.OrdinalIgnoreCase) 
            && Input.Password == "admin123";
        bool isDefaultUserAdminLogin = string.Equals(Input.Email.Trim(), UserAdminEmail, StringComparison.OrdinalIgnoreCase) 
            && Input.Password == UserAdminPassword;
        
        if (isDefaultAdminLogin)
        {
            potentialAdminUser = await _userService.GetByEmailAsync("admin") 
                ?? await _userService.GetByEmailAsync("Admin");
            if (potentialAdminUser != null)
            {
                isAdminOrEditorLogin = true;
            }
        }
        
        if (isDefaultUserAdminLogin)
        {
            potentialAdminUser = await _userService.GetByEmailAsync(UserAdminEmail);
            if (potentialAdminUser != null)
            {
                isAdminOrEditorLogin = true;
            }
        }

        // Also check for useradmin login
        bool isUserAdminLogin = false;
        if (string.Equals(Input.Email.Trim(), UserAdminEmail, StringComparison.OrdinalIgnoreCase) 
            && Input.Password == UserAdminPassword)
        {
            var userAdminUser = await _userService.GetByEmailAsync(UserAdminEmail);
            if (userAdminUser != null)
            {
                isUserAdminLogin = true;
                potentialAdminUser = userAdminUser;
            }
        }

        if ((isAdminOrEditorLogin || isUserAdminLogin) && potentialAdminUser != null)
        {
            // If admin key not provided, return to show modal
            if (string.IsNullOrEmpty(Input.AdminKey))
            {
                ErrorMessage = "ADMIN_KEY_REQUIRED"; // Special flag for frontend
                return Page();
            }

            // Admin/Editor/UserAdmin login flow - verify admin key
            string? adminKeyHash = _configuration["Admin:KeyHash"];
            if (string.IsNullOrEmpty(adminKeyHash) ||
                !BCrypt.Net.BCrypt.Verify(Input.AdminKey, adminKeyHash))
            {
                _rateLimitService.RecordAttempt(rateLimitKey, false);
                ErrorMessage = "Invalid admin key.";
                return Page();
            }

            if (!string.Equals(potentialAdminUser.Status, "approved", StringComparison.OrdinalIgnoreCase))
            {
                ErrorMessage = "Account is not approved.";
                return Page();
            }

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, potentialAdminUser.Id),
                new Claim(ClaimTypes.Email, potentialAdminUser.Email),
                new Claim("role", potentialAdminUser.Role),
                new Claim("status", potentialAdminUser.Status)
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

            await _userService.UpdateLastLoginAsync(potentialAdminUser.Id);
            await _historyService.RecordAsync(potentialAdminUser, HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown");
            _rateLimitService.RecordAttempt(rateLimitKey, true);

            _logger.LogInformation("{Role} {Email} signed in.", potentialAdminUser.Role, potentialAdminUser.Email);

            // Redirect based on role
            if (string.Equals(potentialAdminUser.Role, "useradmin", StringComparison.OrdinalIgnoreCase))
            {
                return RedirectToPage("/User/Dashboard");
            }
            else if (string.Equals(potentialAdminUser.Role, "editor", StringComparison.OrdinalIgnoreCase))
            {
                return RedirectToPage("/Editor/Dashboard");
            }

            return RedirectToPage("/Admin/Dashboard");
        }

        // Regular user login flow - validate email format for non-admin/editor users
        if (!isAdminOrEditorLogin && !Input.Email.Contains("@"))
        {
            ErrorMessage = "Please enter a valid email address.";
            return Page();
        }

        var user = await _userService.GetByEmailAsync(Input.Email.Trim());
        if (user == null || !BCrypt.Net.BCrypt.Verify(Input.Password, user.PasswordHash))
        {
            _rateLimitService.RecordAttempt(rateLimitKey, false);
            ErrorMessage = "Invalid credentials.";
            return Page();
        }

        if (!string.Equals(user.Status, "approved", StringComparison.OrdinalIgnoreCase))
        {
            _rateLimitService.RecordAttempt(rateLimitKey, false);
            ErrorMessage = "Your account is still pending approval.";
            return Page();
        }

        // Check if user has valid "remember me" status (3 days) - skip OTP if valid
        bool hasValidRememberedOtp = await _otpService.HasValidRememberedOtpAsync(user.Email);
        
        if (!hasValidRememberedOtp)
        {
            // OTP is required if user doesn't have valid "remember me" status
            // Allow "SKIP_OTP" only if it's a remembered user (shouldn't happen, but handle gracefully)
            if (string.IsNullOrEmpty(Input.Otp) || (Input.Otp != "SKIP_OTP" && string.IsNullOrWhiteSpace(Input.Otp)))
            {
                // OTP required - return to show modal
                ErrorMessage = "OTP_REQUIRED";
                return Page();
            }

            // If OTP is "SKIP_OTP", this shouldn't happen for non-remembered users, but handle it
            if (Input.Otp == "SKIP_OTP")
            {
                ErrorMessage = "OTP_REQUIRED";
                return Page();
            }

            // Validate OTP (with rate limiting)
            var otpRateLimitKey = $"otp_verify:{ipAddress}:{user.Email}";
            if (_rateLimitService.IsRateLimited(otpRateLimitKey, maxAttempts: 5, windowMinutes: 5, lockoutMinutes: 10))
            {
                var lockoutUntil = _rateLimitService.GetLockoutUntil(otpRateLimitKey);
                ErrorMessage = lockoutUntil.HasValue
                    ? $"Too many OTP verification attempts. Please try again after {lockoutUntil.Value:HH:mm:ss}."
                    : "Too many OTP verification attempts. Please try again later.";
                return Page();
            }

            bool isValidOtp = await _otpService.ValidateAsync(user.Email, Input.Otp);
            if (!isValidOtp)
            {
                _rateLimitService.RecordAttempt(otpRateLimitKey, false);
                _rateLimitService.RecordAttempt(rateLimitKey, false);
                ErrorMessage = "Invalid or expired verification code.";
                return Page();
            }
            _rateLimitService.RecordAttempt(otpRateLimitKey, true);

            // If "Remember me" is checked, store OTP with 3-day expiration (no need to send OTP for 3 days)
            if (Input.RememberOtp)
            {
                // Store a dummy OTP with 3-day expiration to mark "remember me" status
                await _otpService.GenerateAndStoreAsync(user.Email, rememberFor3Days: true);
            }
            else
            {
                // Clear OTP after successful validation
                await _otpService.ClearAsync(user.Email);
            }
        }
        // If hasValidRememberedOtp is true, skip OTP validation entirely (user is remembered for 3 days)

            var userClaims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim("role", user.Role),
                new Claim("status", user.Status)
            };

            var userIdentity = new ClaimsIdentity(userClaims, CookieAuthenticationDefaults.AuthenticationScheme);
            var userPrincipal = new ClaimsPrincipal(userIdentity);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, userPrincipal);

            await _userService.UpdateLastLoginAsync(user.Id);
            await _historyService.RecordAsync(user, HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown");
            _rateLimitService.RecordAttempt(rateLimitKey, true);

            _logger.LogInformation("User {Email} signed in.", user.Email);

            // Check if user needs to set nickname (for regular users only)
            bool needsNickname = string.IsNullOrEmpty(user.Nickname) && 
                                 string.Equals(user.Role, "user", StringComparison.OrdinalIgnoreCase);

            // Redirect based on role
            if (string.Equals(user.Role, "editor", StringComparison.OrdinalIgnoreCase))
            {
                return RedirectToPage("/Editor/Dashboard");
            }
            else if (string.Equals(user.Role, "admin", StringComparison.OrdinalIgnoreCase))
            {
                return RedirectToPage("/Admin/Dashboard");
            }

            // For regular users, redirect to dashboard
            return RedirectToPage("/User/Dashboard");
    }

    public class InputModel
    {
        [Required]
        public string Email { get; set; } = string.Empty;

        [Required, DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        public string? AdminKey { get; set; }
        
        public string? Otp { get; set; }
        
        public bool RememberOtp { get; set; }
    }

    public class OtpRequestModel
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    private const string UserAdminEmail = "useradmin";
    private const string UserAdminPassword = "admin123";
}


