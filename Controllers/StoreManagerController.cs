using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NorthwindMVC.Models;
using NorthwindMVC.Services;

namespace NorthwindMVC.Controllers;

[Authorize(Roles = "StoreManager,Admin")]
public class StoreManagerController : Controller
{
    private readonly NorthwindContext _db;
    private readonly BusinessRulesService _brService;

    public StoreManagerController(NorthwindContext db, BusinessRulesService brService)
    {
        _db = db;
        _brService = brService;
    }

    // ── UC-17: View Orders Dashboard ───────────────────────────────
    public async Task<IActionResult> PendingOrders()
    {
        // Run auto-reject timeout check (BR-011)
        await _brService.CheckAndAutoRejectOrdersAsync();

        var pendingOrders = await _db.Orders
            .Include(o => o.OrderDetails).ThenInclude(od => od.Product)
            .Include(o => o.StatusLogs)
            .Where(o => o.Status == "Pending")
            .OrderBy(o => o.OrderDate)
            .ToListAsync();

        var inProgressOrders = await _db.Orders
            .Include(o => o.OrderDetails).ThenInclude(od => od.Product)
            .Include(o => o.ShipperUser)
            .Where(o => o.Status == "Accepted" || o.Status == "Preparing" || o.Status == "Ready" || o.Status == "Delivering")
            .OrderByDescending(o => o.OrderDate)
            .ToListAsync();

        ViewBag.InProgressOrders = inProgressOrders;
        return View(pendingOrders);
    }

    // ── UC-18: Accept Order ────────────────────────────────────────
    [HttpPost]
    public async Task<IActionResult> AcceptOrder(int orderId)
    {
        var order = await _db.Orders.FindAsync(orderId);
        if (order == null) return NotFound();

        if (order.Status != "Pending")
        {
            TempData["Error"] = "Đơn hàng này đã được xử lý trước đó.";
            return RedirectToAction(nameof(PendingOrders));
        }

        var prevStatus = order.Status;
        order.Status = "Accepted"; // BR-009: Once Accepted, customer self-cancellation is locked

        _db.OrderStatusLogs.Add(new OrderStatusLog
        {
            OrderId = order.OrderId,
            PreviousStatus = prevStatus,
            NewStatus = "Accepted",
            ChangedBy = User.Identity?.Name ?? "Store Manager",
            Reason = "Cửa hàng đã xác nhận đơn hàng và chuyển sang bộ phận nhà bếp",
            CreatedAt = DateTime.Now
        });

        await _db.SaveChangesAsync();
        TempData["Success"] = $"Đã chấp nhận đơn hàng #{orderId} và chuyển tới nhà bếp!";
        return RedirectToAction(nameof(PendingOrders));
    }

    // ── UC-20: Reject Order ────────────────────────────────────────
    [HttpPost]
    public async Task<IActionResult> RejectOrder(int orderId, string reason)
    {
        var order = await _db.Orders.FindAsync(orderId);
        if (order == null) return NotFound();

        var prevStatus = order.Status;
        order.Status = "CancelledByStore";
        order.RejectReason = string.IsNullOrWhiteSpace(reason) ? "Hết món / Cửa hàng tạm đóng cửa" : reason;

        if (order.PaymentStatus == "PAID")
        {
            order.PaymentStatus = "REFUNDED"; // Mock Refund Process for online payment
        }

        _db.OrderStatusLogs.Add(new OrderStatusLog
        {
            OrderId = order.OrderId,
            PreviousStatus = prevStatus,
            NewStatus = "CancelledByStore",
            ChangedBy = User.Identity?.Name ?? "Store Manager",
            Reason = order.RejectReason,
            CreatedAt = DateTime.Now
        });

        await _db.SaveChangesAsync();
        TempData["Success"] = $"Đã từ chối đơn hàng #{orderId}. Lý do: {order.RejectReason}";
        return RedirectToAction(nameof(PendingOrders));
    }

    // ── UC-25 & UC-26 & UC-27: Assign Delivery ─────────────────────
    public async Task<IActionResult> AssignDelivery(int orderId)
    {
        var order = await _db.Orders
            .Include(o => o.OrderDetails).ThenInclude(od => od.Product)
            .FirstOrDefaultAsync(o => o.OrderId == orderId);

        if (order == null) return NotFound();

        // Get Available In-house Shippers (Role: Shipper)
        var shippers = await _db.AppUsers
            .Where(u => u.Role == "Shipper")
            .ToListAsync();

        ViewBag.Shippers = shippers;
        return View(order);
    }

    [HttpPost]
    public async Task<IActionResult> ProcessAssignInHouse(int orderId, int shipperId)
    {
        var order = await _db.Orders.FindAsync(orderId);
        if (order == null) return NotFound();

        // BR-012 & BR-013 Check
        var check = await _brService.CanAssignShipperAsync(shipperId);
        if (!check.CanAssign)
        {
            TempData["Error"] = check.Message;
            return RedirectToAction(nameof(AssignDelivery), new { orderId });
        }

        var shipper = await _db.AppUsers.FindAsync(shipperId);

        var prevStatus = order.Status;
        order.Status = "Delivering";
        order.ShipperId = shipperId;
        order.DeliveryType = "InHouse";

        // Increment Shipper load
        if (shipper != null) shipper.CurrentLoad++;

        _db.OrderStatusLogs.Add(new OrderStatusLog
        {
            OrderId = order.OrderId,
            PreviousStatus = prevStatus,
            NewStatus = "Delivering",
            ChangedBy = User.Identity?.Name ?? "Store Manager",
            Reason = $"Đã phân công giao hàng cho Shipper nội bộ '{shipper?.FullName ?? shipper?.Username}'",
            CreatedAt = DateTime.Now
        });

        await _db.SaveChangesAsync();
        TempData["Success"] = $"Phân công giao đơn hàng #{orderId} cho Shipper thành công!";
        return RedirectToAction(nameof(PendingOrders));
    }

    [HttpPost]
    public async Task<IActionResult> ProcessAssign3PL(int orderId, string courierPartner)
    {
        var order = await _db.Orders.FindAsync(orderId);
        if (order == null) return NotFound();

        var prevStatus = order.Status;
        order.Status = "Delivering";
        order.DeliveryType = "External3PL";
        order.ExternalCourierInfo = $"{courierPartner} - Đã book tài xế ngoài (Mã vận đơn #{DateTime.Now.Ticks % 1000000})";

        _db.OrderStatusLogs.Add(new OrderStatusLog
        {
            OrderId = order.OrderId,
            PreviousStatus = prevStatus,
            NewStatus = "Delivering",
            ChangedBy = User.Identity?.Name ?? "Store Manager",
            Reason = $"Đã book đối tác vận chuyển ngoài 3PL ({courierPartner})",
            CreatedAt = DateTime.Now
        });

        await _db.SaveChangesAsync();
        TempData["Success"] = $"Đã gửi yêu cầu giao hàng tới đối tác 3PL ({courierPartner}) cho đơn #{orderId}!";
        return RedirectToAction(nameof(PendingOrders));
    }

    // ── UC-21 to UC-24: Manage Menu & Availability ─────────────────
    public async Task<IActionResult> ManageMenu(string? search, int? categoryId)
    {
        var query = _db.Products.Include(p => p.Category).AsQueryable();
        if (!string.IsNullOrEmpty(search)) query = query.Where(p => p.ProductName.Contains(search));
        if (categoryId.HasValue) query = query.Where(p => p.CategoryId == categoryId);

        ViewBag.Categories = await _db.Categories.ToListAsync();
        return View(await query.ToListAsync());
    }

    [HttpPost]
    public async Task<IActionResult> ToggleAvailability(int productId)
    {
        var product = await _db.Products.FindAsync(productId);
        if (product == null) return NotFound();

        product.Discontinued = !product.Discontinued;
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Đã đổi trạng thái món '{product.ProductName}' thành {(product.Discontinued ? "Tạm ngưng bán" : "Đang bán")}.";
        return RedirectToAction(nameof(ManageMenu));
    }

    [HttpPost]
    public async Task<IActionResult> UpdatePrice(int productId, decimal newPrice)
    {
        if (newPrice < 0)
        {
            TempData["Error"] = "Giá sản phẩm không được là số âm.";
            return RedirectToAction(nameof(ManageMenu));
        }

        var product = await _db.Products.FindAsync(productId);
        if (product == null) return NotFound();

        product.UnitPrice = newPrice;
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Đã cập nhật giá món '{product.ProductName}' thành {newPrice:N0} VNĐ.";
        return RedirectToAction(nameof(ManageMenu));
    }
}
