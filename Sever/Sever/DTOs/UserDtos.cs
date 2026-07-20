namespace Sever.DTOs;

public class AppUserDto
{
    public int Id { get; set; }
    public string Username { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string Role { get; set; } = null!;
    public bool IsActive { get; set; }
    public string? CustomerId { get; set; }
    public DateTime CreatedAt { get; set; }
}

public record ChangeRoleRequest(string NewRole);
public record ChangePasswordRequest(string OldPassword, string NewPassword);

