using Microsoft.EntityFrameworkCore;
using Sever.Models;
using BC = BCrypt.Net.BCrypt;

namespace Sever
{
    public static class DataSeeder
    {
        public static async Task SeedAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<NorthwindContext>();

            try
            {
                // Seed Admin
                var adminExists = await db.AppUsers.AnyAsync(u => u.Username == "admin");
                if (!adminExists)
                {
                    var hash = BC.HashPassword("Admin@123");
                    db.AppUsers.Add(new AppUser
                    {
                        Username = "admin",
                        Email = "admin@northwind.com",
                        PasswordHash = hash,
                        Role = "Admin"
                    });
                    await db.SaveChangesAsync();
                    Console.WriteLine("[Seed] Đã tạo tài khoản: admin / Admin@123");
                }
                else
                {
                    Console.WriteLine("[Seed] Tài khoản admin đã tồn tại.");
                }

                // Seed User mặc định
                var userExists = await db.AppUsers.AnyAsync(u => u.Username == "user1");
                if (!userExists)
                {
                    var hashU = BC.HashPassword("User@123");
                    db.AppUsers.Add(new AppUser
                    {
                        Username = "user1",
                        Email = "user1@northwind.com",
                        PasswordHash = hashU,
                        Role = "User"
                    });
                    await db.SaveChangesAsync();
                    Console.WriteLine("[Seed] Đã tạo tài khoản: user1 / User@123");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Seed] Lỗi: {ex.Message}");
                Console.WriteLine("[Seed] → Hãy chạy script tạo bảng AppUsers trong SSMS trước!");
            }
        }
    }
}
