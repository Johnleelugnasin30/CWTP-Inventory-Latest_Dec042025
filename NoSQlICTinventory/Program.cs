using System.IO;
using System.Text;
using Google.Apis.Auth;
using Google.Apis.Auth.OAuth2;
using Google.Cloud.Firestore;
using Google.Cloud.Firestore.V1;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using NoSQlICTinventory.Data;
using NoSQlICTinventory.Models;
using NoSQlICTinventory.Services;
using NoSQlICTinventory;
using System.Diagnostics;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<EmailSettings>(
    builder.Configuration.GetSection("EmailSettings"));

string? credentialJson = builder.Configuration["Firebase:CredentialJson"];
string? credentialPath = builder.Configuration["Firebase:CredentialPath"];
string? projectId = builder.Configuration["Firebase:ProjectId"];
bool useMock = false;
FirestoreDb? firestore = null;

if (string.IsNullOrWhiteSpace(projectId))
{
    useMock = true;
}
else
{
    try
    {
        var clientBuilder = new FirestoreClientBuilder();
        if (!string.IsNullOrWhiteSpace(credentialJson))
        {
            using var jsonStream = new MemoryStream(Encoding.UTF8.GetBytes(credentialJson));
            var serviceAccount = ServiceAccountCredential.FromServiceAccountData(jsonStream);
            clientBuilder.GoogleCredential = GoogleCredential.FromServiceAccountCredential(serviceAccount);
        }
        else
        {
            if (string.IsNullOrWhiteSpace(credentialPath))
            {
                credentialPath = Path.Combine(builder.Environment.ContentRootPath, "firebase-service-account.json");
            }

            if (!File.Exists(credentialPath))
            {
                throw new FileNotFoundException(
                    $"Firebase credential file not found at '{credentialPath}'. " +
                    "Either place your service-account JSON there, set Firebase:CredentialPath, or provide Firebase:CredentialJson.");
            }

            using var fileStream = new FileStream(credentialPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            var serviceAccount = ServiceAccountCredential.FromServiceAccountData(fileStream);
            clientBuilder.GoogleCredential = GoogleCredential.FromServiceAccountCredential(serviceAccount);
        }

        FirestoreClient client = clientBuilder.Build();
        firestore = FirestoreDb.Create(projectId, client);
        builder.Services.AddSingleton(firestore);
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[Firebase disabled] {ex.Message}");
        useMock = true;
    }
}

// Configure MySQL Database
bool useMySql = builder.Configuration.GetValue<bool>("Database:UseMySql", true);
string? mySqlConnectionString = builder.Configuration.GetConnectionString("MySqlConnection");

if (useMySql && !string.IsNullOrWhiteSpace(mySqlConnectionString))
{
    try
    {
        builder.Services.AddDbContext<ApplicationDbContext>(options =>
            options.UseMySql(mySqlConnectionString, 
                ServerVersion.AutoDetect(mySqlConnectionString),
                mysqlOptions =>
                {
                    mysqlOptions.EnableRetryOnFailure(
                        maxRetryCount: 3,
                        maxRetryDelay: TimeSpan.FromSeconds(30),
                        errorNumbersToAdd: null);
                }));

        // Database will be created on first use via EnsureCreated()
        // This is handled automatically by Entity Framework
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[MySQL Error] {ex.Message}");
        Console.WriteLine("[MySQL] Continuing with Firestore only mode.");
        useMySql = false;
    }
}
else
{
    Console.WriteLine("[MySQL] MySQL is disabled or connection string not configured.");
    useMySql = false;
}

builder.Services.AddSingleton(new ServiceModeOptions { UseMockData = useMock, UseMySql = useMySql });
builder.Services.AddMemoryCache();
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<PublicUrlResolver>();
builder.Services.AddSingleton<QrCodeSecurityService>(sp =>
{
    var hmacService = sp.GetRequiredService<HmacSigningService>();
    var config = sp.GetRequiredService<IConfiguration>();
    var logger = sp.GetService<ILogger<QrCodeSecurityService>>();
    return new QrCodeSecurityService(hmacService, config, logger);
});
builder.Services.AddSingleton<QrCodeService>(sp =>
{
    var env = sp.GetRequiredService<IWebHostEnvironment>();
    var securityService = sp.GetService<QrCodeSecurityService>();
    var urlResolver = sp.GetService<PublicUrlResolver>();
    return new QrCodeService(env, securityService, urlResolver);
});
builder.Services.AddSingleton<ImageUploadService>();

// Register DualDatabaseService FIRST (before services that depend on it)
// Note: Using Scoped lifetime because it depends on ApplicationDbContext which is scoped
builder.Services.AddScoped<DualDatabaseService>(sp =>
{
    // Get DbContext - it may be null if MySQL is not configured
    var dbContext = sp.GetService<ApplicationDbContext>();
    var options = sp.GetRequiredService<ServiceModeOptions>();
    return new DualDatabaseService(dbContext, options);
});

// Now register services that depend on DualDatabaseService
// Note: Changed to Scoped because DualDatabaseService is now scoped
builder.Services.AddScoped<UserService>(sp =>
{
    var db = sp.GetService<FirestoreDb>();
    var options = sp.GetRequiredService<ServiceModeOptions>();
    var dualDb = sp.GetService<DualDatabaseService>();
    return new UserService(db, options, dualDb);
});
builder.Services.AddScoped<ProductService>(sp =>
{
    var db = sp.GetService<FirestoreDb>();
    var options = sp.GetRequiredService<ServiceModeOptions>();
    var qrService = sp.GetRequiredService<QrCodeService>();
    var cache = sp.GetService<IMemoryCache>();
    var logger = sp.GetService<ILogger<ProductService>>();
    var dualDb = sp.GetService<DualDatabaseService>();
    return new ProductService(db, options, qrService, cache, logger, dualDb);
});
builder.Services.AddSingleton<OtpService>();
builder.Services.AddSingleton<EmailService>(sp =>
{
    var options = sp.GetRequiredService<IOptions<EmailSettings>>();
    var env = sp.GetService<IWebHostEnvironment>();
    var emailLog = sp.GetService<EmailLogService>();
    var serviceMode = sp.GetRequiredService<ServiceModeOptions>();
    return new EmailService(options, env, emailLog, serviceMode);
});
builder.Services.AddSingleton<AuditService>();
builder.Services.AddSingleton<RateLimitService>();
builder.Services.AddSingleton<HmacSigningService>();
builder.Services.AddSingleton<EmailLogService>(sp =>
{
    var db = sp.GetService<FirestoreDb>();
    var options = sp.GetRequiredService<ServiceModeOptions>();
    return new EmailLogService(db, options);
});
builder.Services.AddScoped<BorrowingService>(sp =>
{
    var db = sp.GetService<FirestoreDb>();
    var options = sp.GetRequiredService<ServiceModeOptions>();
    var cache = sp.GetService<IMemoryCache>();
    var logger = sp.GetService<ILogger<BorrowingService>>();
    var dualDb = sp.GetService<DualDatabaseService>();
    return new BorrowingService(db, options, cache, logger, dualDb);
});
// Register LoginHistoryService with DualDatabaseService support (removed duplicate registration)
builder.Services.AddScoped<LoginHistoryService>(sp =>
{
    var db = sp.GetService<FirestoreDb>();
    var options = sp.GetRequiredService<ServiceModeOptions>();
    var dualDb = sp.GetService<DualDatabaseService>();
    return new LoginHistoryService(db, options, dualDb);
});
builder.Services.AddSingleton<CategoryImageService>(sp =>
{
    var db = sp.GetService<FirestoreDb>();
    var options = sp.GetRequiredService<ServiceModeOptions>();
    return new CategoryImageService(db, options);
});
builder.Services.AddSingleton<NotificationService>(sp =>
{
    var db = sp.GetService<FirestoreDb>();
    var options = sp.GetRequiredService<ServiceModeOptions>();
    return new NotificationService(db, options);
});
builder.Services.AddScoped<QrScanAnalyticsService>(sp =>
{
    var db = sp.GetService<FirestoreDb>();
    var options = sp.GetRequiredService<ServiceModeOptions>();
    var cache = sp.GetService<IMemoryCache>();
    var logger = sp.GetService<ILogger<QrScanAnalyticsService>>();
    var dualDb = sp.GetService<DualDatabaseService>();
    return new QrScanAnalyticsService(db, options, cache, logger, dualDb);
});

builder.Services.AddScoped<AdminInitializationService>(sp =>
{
    var userService = sp.GetRequiredService<UserService>();
    var db = sp.GetService<FirestoreDb>();
    var options = sp.GetRequiredService<ServiceModeOptions>();
    return new AdminInitializationService(userService, db, options);
});

builder.Services.AddRazorPages();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/Denied";
        options.ExpireTimeSpan = TimeSpan.FromHours(2); // Reduced to 2 hours for better security
        options.SlidingExpiration = true;
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest; // Will be SameSite in production
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.Name = ".ICTInventory.Auth";
        options.Events.OnSigningOut = async context =>
        {
            // Record logout when session expires or user signs out
            var loginHistoryService = context.HttpContext.RequestServices.GetRequiredService<LoginHistoryService>();
            var userService = context.HttpContext.RequestServices.GetRequiredService<UserService>();
            var userEmail = context.HttpContext.User?.Identity?.Name ?? "";
            if (!string.IsNullOrEmpty(userEmail))
            {
                var user = await userService.GetByEmailAsync(userEmail);
                if (user != null)
                {
                    await loginHistoryService.RecordLogoutAsync(user.Id);
                }
            }
        };
        options.Events.OnValidatePrincipal = async context =>
        {
            // Regenerate cookie on privilege change (role/status change)
            // This is handled by checking session version stored with user
            var userService = context.HttpContext.RequestServices.GetRequiredService<UserService>();
            var userId = context.Principal?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (!string.IsNullOrEmpty(userId))
            {
                var user = await userService.GetByIdAsync(userId);
                if (user != null)
                {
                    // Check if role or status changed (simplified - in production, store session version)
                    var currentRole = context.Principal?.FindFirst("role")?.Value;
                    var currentStatus = context.Principal?.FindFirst("status")?.Value;
                    if (currentRole != user.Role || currentStatus != user.Status)
                    {
                        context.RejectPrincipal();
                        await context.HttpContext.SignOutAsync();
                    }
                }
            }
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireClaim("role", "admin"));
    options.AddPolicy("EditorOnly", policy => policy.RequireClaim("role", "editor"));
    options.AddPolicy("UserAdminOnly", policy => policy.RequireClaim("role", "useradmin"));
    options.AddPolicy("AdminOrEditor", policy => policy.RequireAssertion(context =>
        context.User.HasClaim("role", "admin") || context.User.HasClaim("role", "editor")));
    options.AddPolicy("ApprovedUser", policy => policy.RequireClaim("status", "approved"));
    options.AddPolicy("ApprovedUserOrAdminOrEditor", policy => policy.RequireAssertion(context =>
        context.User.HasClaim("status", "approved") || 
        context.User.HasClaim("role", "admin") || 
        context.User.HasClaim("role", "editor") ||
        context.User.HasClaim("role", "useradmin")));
});

var app = builder.Build();

// Production startup guard: Check for default admin credentials
if (!app.Environment.IsDevelopment())
{
    using (var scope = app.Services.CreateScope())
    {
        var userService = scope.ServiceProvider.GetRequiredService<UserService>();
        var adminUser = await userService.GetByEmailAsync("admin");
        if (adminUser != null)
        {
            // Check if password is still default
            bool isDefaultPassword = BCrypt.Net.BCrypt.Verify("admin123", adminUser.PasswordHash);
            if (isDefaultPassword)
            {
                throw new InvalidOperationException(
                    "SECURITY ERROR: Default admin credentials detected in production! " +
                    "Please change the admin password before deploying to production. " +
                    "Application startup aborted.");
            }
        }
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

// Security Headers Middleware
app.Use(async (context, next) =>
{
    // HSTS
    if (!context.Request.IsHttps && app.Environment.IsProduction())
    {
        context.Response.Headers.Append("Strict-Transport-Security", "max-age=31536000; includeSubDomains");
    }

    // X-Frame-Options
    context.Response.Headers.Append("X-Frame-Options", "DENY");

    // X-Content-Type-Options
    context.Response.Headers.Append("X-Content-Type-Options", "nosniff");

    // Referrer-Policy
    context.Response.Headers.Append("Referrer-Policy", "no-referrer");

    // Content Security Policy
    var csp = "default-src 'self'; " +
              "img-src 'self' data: https:; " +
              "style-src 'self' 'unsafe-inline' https://cdnjs.cloudflare.com https://fonts.googleapis.com; " +
              "script-src 'self' 'unsafe-inline' 'unsafe-eval'; " + // 'unsafe-eval' for Razor Pages
              "font-src 'self' data: https://cdnjs.cloudflare.com https://fonts.gstatic.com; " +
              "connect-src 'self'; " +
              "frame-ancestors 'none';";
    context.Response.Headers.Append("Content-Security-Policy", csp);

    // X-XSS-Protection (legacy but still useful)
    context.Response.Headers.Append("X-XSS-Protection", "1; mode=block");

    await next();
});

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// Error handling middleware (before authentication to catch all errors)
app.UseMiddleware<ErrorHandlingMiddleware>();

app.UseAuthentication();
app.UseAuthorization();

app.MapRazorPages();

// Initialize database and admin account on startup
using (var scope = app.Services.CreateScope())
{
    // Initialize MySQL database
    var dbContext = scope.ServiceProvider.GetService<ApplicationDbContext>();
    if (dbContext != null)
    {
        try
        {
            await DatabaseInitializer.InitializeAsync(app.Services);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[MySQL] Error initializing database: {ex.Message}");
            Console.WriteLine($"[MySQL] Application will continue with Firestore only.");
        }
    }

    // Initialize admin accounts (only in development or if explicitly enabled)
    if (app.Environment.IsDevelopment() || builder.Configuration.GetValue<bool>("AllowDefaultAdmin", false))
    {
        var adminInit = scope.ServiceProvider.GetRequiredService<AdminInitializationService>();
        await adminInit.InitializeAdminAsync();
    }
    else
    {
        Console.WriteLine("[Security] Default admin initialization skipped in production. Use AllowDefaultAdmin=true to enable.");
    }
}

app.Run();
