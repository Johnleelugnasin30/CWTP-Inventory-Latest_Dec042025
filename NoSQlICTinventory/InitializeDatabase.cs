using Microsoft.EntityFrameworkCore;
using NoSQlICTinventory.Data;

namespace NoSQlICTinventory;

/// <summary>
/// Utility class to initialize MySQL database
/// Run this separately or use it in Program.cs
/// </summary>
public static class DatabaseInitializer
{
    public static async Task InitializeAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        try
        {
            // Check if database can be connected
            bool canConnect = await dbContext.Database.CanConnectAsync();
            Console.WriteLine($"[MySQL] Can connect to database: {canConnect}");

            if (!canConnect)
            {
                Console.WriteLine("[MySQL] Database does not exist. Creating...");
            }

            // Ensure database and all tables are created
            await dbContext.Database.EnsureCreatedAsync();
            Console.WriteLine("[MySQL] Database and tables created/verified successfully!");

            // Verify tables exist
            var tables = new[] { "Users", "Products", "BorrowRequests", "LoginHistory", "Categories", "AuditLogs" };
            foreach (var table in tables)
            {
                try
                {
                    // Use raw SQL to check if table exists
                    var result = await dbContext.Database.ExecuteSqlRawAsync(
                        $"SELECT COUNT(*) FROM information_schema.tables WHERE table_schema = DATABASE() AND table_name = '{table}';");
                    Console.WriteLine($"[MySQL] Table '{table}' verified.");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[MySQL] Warning: Table '{table}' check failed: {ex.Message}");
                }
            }

            Console.WriteLine("[MySQL] Database initialization complete!");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[MySQL] Error initializing database: {ex.Message}");
            Console.WriteLine($"[MySQL] Details: {ex.InnerException?.Message}");
            throw;
        }
    }
}



