using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NorthwindMVC.Models;

namespace NorthwindMVC.Controllers;

[Authorize(Roles = "Kitchen,StoreManager,Admin")]
public class KitchenController : Controller
{
    private readonly NorthwindContext _db;

    public KitchenController(NorthwindContext db)
    {
        _db = db;
    }

    // ── UC-28: Kitchen Display System (KDS) Queue ─────────────────
    public async Task<IActionResult> Queue()
    {
        var orders = await _db.Orders
            .Include(o => o.OrderDetails).ThenInclude(od => od.Product)
            .Where(o => o.Status == "Accepted" || o.Status == "Preparing")
            .OrderBy(o => o.OrderDate)
            .ToListAsync();

        var readyOrders = await _db.Orders
            .Include(o => o.OrderDetails).ThenInclude(od => od.Product)
            .Where(o => o.Status == "Ready")
            .OrderByDescending(o => o.OrderDate)
            .Take(10)
            .ToListAsync();

        ViewBag.ReadyOrders = readyOrders;
        return View(orders);
    }

    // ── UC-29: Start Cooking (Preparing) ───────────────────────────
    [HttpPost]
    public async Task<IActionResult> StartCooking(int orderId)
    {
        var order = await _db.Orders.FindAsync(orderId);
        if (order == null) return NotFound();

        var prevStatus = order.Status;
        order.Status = "Preparing";

        _db.OrderStatusLogs.Add(new OrderStatusLog
        {
            OrderId = order.OrderId,
            PreviousStatus = prevStatus,
            NewStatus = "Preparing",
            ChangedBy = User.Identity?.Name ?? "Kitchen Staff",
            Reason = "Nhà bếp bắt đầu chế biến món ăn",
            CreatedAt = DateTime.Now
        });

        await _db.SaveChangesAsync();
        TempData["Success"] = $"Đã chuyển đơn hàng #{orderId} sang trạng thái Đang Chế Biến!";
        return RedirectToAction(nameof(Queue));
    }

    // ── UC-29: Mark Ready for Pickup (Ready) ──────────────────────
    [HttpPost]
    public async Task<IActionResult> MarkReady(int orderId)
    {
        var order = await _db.Orders.FindAsync(orderId);
        if (order == null) return NotFound();

        var prevStatus = order.Status;
        order.Status = "Ready";

        _db.OrderStatusLogs.Add(new OrderStatusLog
        {
            OrderId = order.OrderId,
            PreviousStatus = prevStatus,
            NewStatus = "Ready",
            ChangedBy = User.Identity?.Name ?? "Kitchen Staff",
            Reason = "Món ăn đã chế biến xong, sẵn sàng cho Shipper lấy hàng",
            CreatedAt = DateTime.Now
        });

        await _db.SaveChangesAsync();
        TempData["Success"] = $"Đơn hàng #{orderId} đã Sẵn Sàng Giao!";
        return RedirectToAction(nameof(Queue));
    }
}
