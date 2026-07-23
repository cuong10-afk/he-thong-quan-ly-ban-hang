namespace NorthwindMVC.Models;

public class AppUser
{
    public int Id { get; set; }
    public string Username { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string PasswordHash { get; set; } = null!;
    public string Role { get; set; } = "Customer"; // Customer | StoreManager | Kitchen | Shipper | Admin
    public string? CustomerId { get; set; }
    public string? FullName { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Address { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public bool IsActive { get; set; } = true; // false = bị khóa

    // Security - BR-015 Account Lockout
    public int FailedLoginCount { get; set; } = 0;
    public DateTime? LockoutEnd { get; set; }

    // Shipper Status - BR-012 & BR-013
    public bool IsOnline { get; set; } = false;
    public int CurrentLoad { get; set; } = 0; // Concurrent active orders in "Delivering" status
}
