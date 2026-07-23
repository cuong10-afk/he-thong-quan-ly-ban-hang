using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NorthwindMVC.Models;
using NorthwindMVC.Services;

namespace NorthwindMVC.Controllers;

[Authorize(Roles = "Shipper,StoreManager,Admin")]
public class ShipperController : Controller
{
    private readonly NorthwindContext _db;
    private readonly BusinessRulesService _brService;

    public ShipperController(NorthwindContext db, BusinessRulesService brService)
    {
        _db = db;
        _brService = brService;
    }

    // ── Toggle Online / Offline Working Status (BR-012) ───────────
    [HttpPost]
    public async Task<IActionResult> ToggleOnlineStatus()
    {
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var shipper = await _db.AppUsers.FindAsync(userId);
        if (shipper == null) return NotFound();

        shipper.IsOnline = !shipper.IsOnline;
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Đã chuyển trạng thái làm việc thành {(shipper.IsOnline ? "ONLINE (Đang sẵn sàng nhận đơn)" : "OFFLINE (Ngoại tuyến)")}.";
        return RedirectToAction(nameof(Tasks));
    }

    // ── UC-30: View Assigned Tasks ────────────────────────────────
    public async Task<IActionResult> Tasks()
    {
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var shipper = await _db.AppUsers.FindAsync(userId);

        var activeTasks = await _db.Orders
            .Include(o => o.OrderDetails).ThenInclude(od => od.Product)
            .Where(o => o.ShipperId == userId && o.Status == "Delivering")
            .OrderByDescending(o => o.OrderDate)
            .ToListAsync();

        var completedTasks = await _db.Orders
            .Include(o => o.OrderDetails).ThenInclude(od => od.Product)
            .Where(o => o.ShipperId == userId && (o.Status == "Completed" || o.Status == "DeliveryFailed"))
            .OrderByDescending(o => o.OrderDate)
            .Take(10)
            .ToListAsync();

        ViewBag.Shipper = shipper;
        ViewBag.CompletedTasks = completedTasks;
        return View(activeTasks);
    }

    // ── UC-31: Complete Delivery Successfully ─────────────────────
    [HttpPost]
    public async Task<IActionResult> CompleteDelivery(int orderId)
    {
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var order = await _db.Orders.FirstOrDefaultAsync(o => o.OrderId == orderId && o.ShipperId == userId);

        if (order == null) return NotFound();

        var prevStatus = order.Status;
        order.Status = "Completed";
        order.ShipperId = userId;
        order.ShippedDate = DateTime.Now;

        if (order.PaymentMethod == "COD")
        {
            order.PaymentStatus = "PAID";
        }

        // Decrement Shipper active load
        var shipper = await _db.AppUsers.FindAsync(userId);
        if (shipper != null && shipper.CurrentLoad > 0)
        {
            shipper.CurrentLoad--;
        }

        _db.OrderStatusLogs.Add(new OrderStatusLog
        {
            OrderId = order.OrderId,
            PreviousStatus = prevStatus,
            NewStatus = "Completed",
            ChangedBy = User.Identity?.Name ?? "Shipper",
            Reason = "Giao hàng thành công tới tay khách hàng",
            CreatedAt = DateTime.Now
        });

        await _db.SaveChangesAsync();
        TempData["Success"] = $"Đã hoàn thành giao đơn hàng #{orderId} thành công!";
        return RedirectToAction(nameof(Tasks));
    }

    // ── UC-32: Report Delivery Issue / Customer Refusal (Boom Hàng) ─
    [HttpPost]
    public async Task<IActionResult> ReportIssue(int orderId, string issueReason)
    {
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var order = await _db.Orders.FirstOrDefaultAsync(o => o.OrderId == orderId && o.ShipperId == userId);

        if (order == null) return NotFound();

        var prevStatus = order.Status;
        order.Status = "DeliveryFailed";
        order.DeliveryIssueReason = string.IsNullOrWhiteSpace(issueReason) ? "Khách hàng từ chối nhận hàng (Boom hàng)" : issueReason;

        // Decrement Shipper active load
        var shipper = await _db.AppUsers.FindAsync(userId);
        if (shipper != null && shipper.CurrentLoad > 0)
        {
            shipper.CurrentLoad--;
        }

        // BR-007: Record Failed COD Penalty
        await _brService.RecordFailedCodAsync(null, order.RecipientPhone, order.OrderId);

        _db.OrderStatusLogs.Add(new OrderStatusLog
        {
            OrderId = order.OrderId,
            PreviousStatus = prevStatus,
            NewStatus = "DeliveryFailed",
            ChangedBy = User.Identity?.Name ?? "Shipper",
            Reason = $"Giao hàng thất bại: {order.DeliveryIssueReason}",
            CreatedAt = DateTime.Now
        });

        await _db.SaveChangesAsync();
        TempData["Error"] = $"Đã ghi nhận giao hàng thất bại cho đơn #{orderId}. Hệ thống đã tính vào lịch sử phạt bùng hàng (BR-007).";
        return RedirectToAction(nameof(Tasks));
    }
}
