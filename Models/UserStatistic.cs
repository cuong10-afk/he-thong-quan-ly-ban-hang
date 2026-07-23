using System.ComponentModel.DataAnnotations;

namespace NorthwindMVC.Models;

public class UserStatistic
{
    [Key]
    public int Id { get; set; }
    public int? UserId { get; set; }
    public string? PhoneNumber { get; set; }
    public int TotalOrders { get; set; } = 0;
    public int CancelledOrders { get; set; } = 0;
    public int FailedCodCount { get; set; } = 0;
    public DateTime? CodBlockedUntil { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.Now;
}
