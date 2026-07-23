using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using NorthwindMVC.Models;

namespace NorthwindMVC.Services;

public class BusinessRulesService
{
    private readonly NorthwindContext _db;

    public BusinessRulesService(NorthwindContext db)
    {
        _db = db;
    }

    // BR-001: Minimum Order Value (30,000 VND)
    public const decimal MinOrderValue = 30000m;

    // BR-002: Maximum Item Quantity per item (20 units)
    public const int MaxItemQuantity = 20;

    // BR-005: COD Payment Limit (< 2,000,000 VND)
    public const decimal CodMaxLimit = 2000000m;

    // BR-013: Maximum Concurrent Deliveries per In-House Shipper (3 orders)
    public const int MaxConcurrentDeliveries = 3;

    // BR-014: Password Complexity (Min 8 chars, >=1 digit, >=1 special char)
    public (bool IsValid, string Message) ValidatePasswordComplexity(string password)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < 8)
            return (false, "Mật khẩu phải có ít nhất 8 ký tự.");

        if (!password.Any(char.IsDigit))
            return (false, "Mật khẩu phải chứa ít nhất 1 chữ số.");

        if (!password.Any(ch => !char.IsLetterOrDigit(ch)))
            return (false, "Mật khẩu phải chứa ít nhất 1 ký tự đặc biệt (!@#$%^&*...).");

        return (true, string.Empty);
    }

    // BR-003: Mandatory Guest Info (Valid VN phone format: 10 digits)
    public (bool IsValid, string Message) ValidateGuestInfo(string? name, string? phone)
    {
        if (string.IsNullOrWhiteSpace(name))
            return (false, "Vui lòng nhập họ và tên người nhận.");

        if (string.IsNullOrWhiteSpace(phone))
            return (false, "Vui lòng nhập số điện thoại người nhận.");

        var cleanPhone = phone.Trim();
        if (!Regex.IsMatch(cleanPhone, @"^(0[3|5|7|8|9])+([0-9]{8})$"))
            return (false, "Số điện thoại không hợp lệ (Phải đúng định dạng 10 chữ số VN).");

        return (true, string.Empty);
    }

    // BR-007: Anti-Fraud / No-Show Policy Check
    public async Task<bool> IsCodBlockedAsync(int? userId, string? phone)
    {
        var stat = await _db.UserStatistics.FirstOrDefaultAsync(s => 
            (userId.HasValue && s.UserId == userId) || 
            (!string.IsNullOrEmpty(phone) && s.PhoneNumber == phone));

        if (stat == null) return false;

        if (stat.CodBlockedUntil.HasValue && stat.CodBlockedUntil.Value > DateTime.Now)
        {
            return true;
        }

        return false;
    }

    // Record Failed COD Delivery for BR-007
    public async Task RecordFailedCodAsync(int? userId, string? phone, int orderId)
    {
        var stat = await _db.UserStatistics.FirstOrDefaultAsync(s => 
            (userId.HasValue && s.UserId == userId) || 
            (!string.IsNullOrEmpty(phone) && s.PhoneNumber == phone));

        if (stat == null)
        {
            stat = new UserStatistic
            {
                UserId = userId,
                PhoneNumber = phone,
                FailedCodCount = 1,
                UpdatedAt = DateTime.Now
            };
            _db.UserStatistics.Add(stat);
        }
        else
        {
            stat.FailedCodCount++;
            stat.UpdatedAt = DateTime.Now;
        }

        // Add penalty log entry
        _db.UserPenaltyLogs.Add(new UserPenaltyLog
        {
            UserId = userId,
            PhoneNumber = phone,
            OrderId = orderId,
            Reason = "Giao hàng COD thất bại / Khách từ chối nhận hàng (Boom hàng)",
            CreatedAt = DateTime.Now
        });

        // Check if failed count within 30 days >= 3
        var recentFailuresCount = await _db.UserPenaltyLogs.CountAsync(p => 
            ((userId.HasValue && p.UserId == userId) || (!string.IsNullOrEmpty(phone) && p.PhoneNumber == phone))
            && p.CreatedAt >= DateTime.Now.AddDays(-30));

        if (recentFailuresCount >= 3)
        {
            stat.CodBlockedUntil = DateTime.Now.AddDays(30);
        }

        await _db.SaveChangesAsync();
    }

    // BR-008 & BR-009: Customer Order Cancellation Window
    public (bool CanCancel, string Reason) CanUserCancelOrder(Order order)
    {
        if (order.Status.Equals("Pending", StringComparison.OrdinalIgnoreCase))
        {
            return (true, string.Empty);
        }

        return (false, "Đơn hàng đã được nhà hàng tiếp nhận/chế biến nên không thể tự hủy.");
    }

    // BR-011: Auto-Reject Timeout (10 minutes)
    public async Task CheckAndAutoRejectOrdersAsync()
    {
        var timeoutThreshold = DateTime.Now.AddMinutes(-10);
        var expiredPendingOrders = await _db.Orders
            .Where(o => o.Status == "Pending" && o.OrderDate <= timeoutThreshold)
            .ToListAsync();

        foreach (var order in expiredPendingOrders)
        {
            var prevStatus = order.Status;
            order.Status = "Cancelled";
            order.RejectReason = "Tự động hủy do cửa hàng quá tải (Quá 10 phút chưa duyệt)";

            _db.OrderStatusLogs.Add(new OrderStatusLog
            {
                OrderId = order.OrderId,
                PreviousStatus = prevStatus,
                NewStatus = "Cancelled",
                ChangedBy = "System (Auto-Reject BR-011)",
                Reason = order.RejectReason,
                CreatedAt = DateTime.Now
            });
        }

        if (expiredPendingOrders.Any())
        {
            await _db.SaveChangesAsync();
        }
    }

    // BR-012 & BR-013: Validate In-House Shipper Assignment
    public async Task<(bool CanAssign, string Message)> CanAssignShipperAsync(int shipperId)
    {
        var shipper = await _db.AppUsers.FirstOrDefaultAsync(u => u.Id == shipperId && u.Role == "Shipper");
        if (shipper == null)
            return (false, "Không tìm thấy Shipper trong hệ thống.");

        if (!shipper.IsOnline)
            return (false, "Shipper hiện đang Ngoại tuyến (Offline).");

        var activeDeliveriesCount = await _db.Orders.CountAsync(o => o.ShipperId == shipperId && o.Status == "Delivering");
        if (activeDeliveriesCount >= MaxConcurrentDeliveries)
            return (false, $"Shipper đã đạt giới hạn tối đa {MaxConcurrentDeliveries} đơn đang giao đồng thời.");

        return (true, string.Empty);
    }
}
