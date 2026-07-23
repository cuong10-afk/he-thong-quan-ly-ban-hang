using System.ComponentModel.DataAnnotations;

namespace NorthwindMVC.Models;

public class UserPenaltyLog
{
    [Key]
    public int LogId { get; set; }
    public int? UserId { get; set; }
    public string? PhoneNumber { get; set; }
    public int OrderId { get; set; }
    public string Reason { get; set; } = "Failed COD / Customer refusal";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
