using Microsoft.EntityFrameworkCore;
using QrScanner.Domain.Entities;
using QrScanner.Domain.Enums;

namespace QrScanner.Infrastructure.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        if (await db.Users.AnyAsync())
        {
            return;
        }

        db.Users.AddRange(
            new User
            {
                Username = "admin",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin123!"),
                Role = UserRole.Admin,
                CreatedAt = DateTime.UtcNow
            },
            new User
            {
                Username = "agent",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Agent123!"),
                Role = UserRole.Agent,
                CreatedAt = DateTime.UtcNow
            });

        await db.SaveChangesAsync();
    }
}
