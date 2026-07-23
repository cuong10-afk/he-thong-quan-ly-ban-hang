using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace NorthwindMVC.Models;

public partial class Order
{
    public int OrderId { get; set; }

    public string? CustomerId { get; set; }

    public int? EmployeeId { get; set; }

    public DateTime? OrderDate { get; set; }

    public DateTime? RequiredDate { get; set; }

    public DateTime? ShippedDate { get; set; }

    public int? ShipVia { get; set; }

    public decimal? Freight { get; set; }

    public string? ShipName { get; set; }

    public string? ShipAddress { get; set; }

    public string? ShipCity { get; set; }

    public string? ShipRegion { get; set; }

    public string? ShipPostalCode { get; set; }

    public string? ShipCountry { get; set; }

    // ── Fast Food Online Extensions ────────────────────────────────
    public string Status { get; set; } = "Pending"; 
    // Statuses: Pending, Accepted, Preparing, Ready, Delivering, Completed, Cancelled, CancelledByStore, DeliveryFailed

    public string PaymentMethod { get; set; } = "COD"; // COD | VNPAY
    public string PaymentStatus { get; set; } = "PENDING"; // PENDING | PAID | FAILED | REFUNDED
    
    public string? RecipientName { get; set; }
    public string? RecipientPhone { get; set; }
    public string? DeliveryAddress { get; set; }
    public decimal ShippingFee { get; set; } = 15000;
    
    public int? ShipperId { get; set; } // Reference to AppUser with role Shipper
    public string? DeliveryType { get; set; } // InHouse | External3PL
    public string? ExternalCourierInfo { get; set; }
    public string? RejectReason { get; set; }
    public string? DeliveryIssueReason { get; set; }

    [ForeignKey("CustomerId")]
    public virtual Customer? Customer { get; set; }

    [ForeignKey("EmployeeId")]
    public virtual Employee? Employee { get; set; }

    [ForeignKey("ShipperId")]
    public virtual AppUser? ShipperUser { get; set; }

    public virtual ICollection<OrderDetail> OrderDetails { get; set; } = new List<OrderDetail>();
    public virtual ICollection<OrderStatusLog> StatusLogs { get; set; } = new List<OrderStatusLog>();
    public virtual ICollection<Payment> Payments { get; set; } = new List<Payment>();
    public virtual ICollection<ProductReview> Reviews { get; set; } = new List<ProductReview>();

    [ForeignKey("ShipVia")]
    public virtual Shipper? ShipViaNavigation { get; set; }
}
