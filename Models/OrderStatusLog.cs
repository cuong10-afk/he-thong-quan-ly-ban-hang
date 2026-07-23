using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NorthwindMVC.Models;

public class OrderStatusLog
{
    [Key]
    public int LogId { get; set; }
    public int OrderId { get; set; }
    public string PreviousStatus { get; set; } = string.Empty;
    public string NewStatus { get; set; } = string.Empty;
    public string ChangedBy { get; set; } = string.Empty;
    public string? Reason { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    [ForeignKey("OrderId")]
    public virtual Order? Order { get; set; }
}
