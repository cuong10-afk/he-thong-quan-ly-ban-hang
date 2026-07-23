using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NorthwindMVC.Models;
using NorthwindMVC.Services;

namespace NorthwindMVC.Controllers;

public class UserController : Controller
{
    private readonly NorthwindContext _db;
    private readonly BusinessRulesService _brService;
    private readonly VnPayService _vnPayService;
    private const string CartKey = "Cart";

    public UserController(NorthwindContext db, BusinessRulesService brService, VnPayService vnPayService)
    {
        _db = db;
        _brService = brService;
        _vnPayService = vnPayService;
    }

    // ── Products ─────────────────────────────────────────────────
    [AllowAnonymous]
    public async Task<IActionResult> Products(string? search, int? categoryId, int page = 1)
    {
        // Run auto-reject background check on pending orders (BR-011)
        await _brService.CheckAndAutoRejectOrdersAsync();

        const int pageSize = 12;
        var query = _db.Products.Include(p => p.Category)
            .Where(p => !p.Discontinued).AsQueryable();

        if (!string.IsNullOrEmpty(search))
            query = query.Where(p => p.ProductName.Contains(search));
        if (categoryId.HasValue)
            query = query.Where(p => p.CategoryId == categoryId);

        var total = await query.CountAsync();
        var items = await query.OrderBy(p => p.ProductName)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        ViewBag.Search     = search;
        ViewBag.CategoryId = categoryId;
        ViewBag.Page       = page;
        ViewBag.TotalPages = (int)Math.Ceiling(total / (double)pageSize);
        ViewBag.Total      = total;
        ViewBag.Categories = await _db.Categories.ToListAsync();
        ViewBag.CartCount  = GetCart().Sum(c => c.Quantity);
        return View(items);
    }

    // ── Cart ──────────────────────────────────────────────────────
    [AllowAnonymous]
    [HttpPost]
    public async Task<IActionResult> AddToCart(int productId, int quantity = 1)
    {
        var product = await _db.Products.FindAsync(productId);
        if (product == null) return NotFound();

        var cart = GetCart();
        var item = cart.FirstOrDefault(c => c.ProductId == productId);

        var currentQty = item?.Quantity ?? 0;
        var newQty = currentQty + quantity;

        // BR-002: Maximum Item Quantity Limit (20 units)
        if (newQty > BusinessRulesService.MaxItemQuantity)
        {
            TempData["Error"] = $"Rất tiếc! Mỗi sản phẩm chỉ được đặt tối đa {BusinessRulesService.MaxItemQuantity} đơn vị theo quy định chống spam (BR-002).";
            return RedirectToAction(nameof(Products));
        }

        if (item != null)
            item.Quantity = newQty;
        else
            cart.Add(new CartItem
            {
                ProductId   = product.ProductId,
                ProductName = product.ProductName,
                UnitPrice   = (decimal)(product.UnitPrice ?? 0),
                Quantity    = quantity
            });

        SaveCart(cart);
        TempData["Success"] = $"Đã thêm '{product.ProductName}' vào giỏ hàng!";
        return RedirectToAction(nameof(Products));
    }

    [AllowAnonymous]
    public IActionResult Cart()
    {
        var cart = GetCart();
        ViewBag.Total = cart.Sum(c => c.UnitPrice * c.Quantity);
        return View(cart);
    }

    [AllowAnonymous]
    [HttpPost]
    public IActionResult UpdateCart(int productId, int quantity)
    {
        var cart = GetCart();
        var item = cart.FirstOrDefault(c => c.ProductId == productId);
        if (item != null)
        {
            if (quantity <= 0) 
            {
                cart.Remove(item);
            }
            else
            {
                // BR-002 Check
                if (quantity > BusinessRulesService.MaxItemQuantity)
                {
                    TempData["Error"] = $"Số lượng tối đa cho mỗi món là {BusinessRulesService.MaxItemQuantity}.";
                    quantity = BusinessRulesService.MaxItemQuantity;
                }
                item.Quantity = quantity;
            }
        }
        SaveCart(cart);
        return RedirectToAction(nameof(Cart));
    }

    [AllowAnonymous]
    [HttpPost]
    public IActionResult RemoveFromCart(int productId)
    {
        var cart = GetCart();
        cart.RemoveAll(c => c.ProductId == productId);
        SaveCart(cart);
        return RedirectToAction(nameof(Cart));
    }

    // ── Checkout ─────────────────────────────────────────────────
    [AllowAnonymous]
    public async Task<IActionResult> Checkout()
    {
        var cart = GetCart();
        if (!cart.Any()) return RedirectToAction(nameof(Cart));

        var total = cart.Sum(c => c.UnitPrice * c.Quantity);
        ViewBag.Total = total;

        int? userId = User.Identity?.IsAuthenticated == true ? int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value) : null;
        string? phone = null;

        if (userId.HasValue)
        {
            var appUser = await _db.AppUsers.FindAsync(userId.Value);
            ViewBag.RecipientName = appUser?.FullName ?? appUser?.Username;
            ViewBag.RecipientPhone = appUser?.PhoneNumber;
            ViewBag.DeliveryAddress = appUser?.Address;
            phone = appUser?.PhoneNumber;
        }

        // BR-007: Anti-Fraud Check for COD
        ViewBag.IsCodBlocked = await _brService.IsCodBlockedAsync(userId, phone);
        ViewBag.IsCodAllowed = total < BusinessRulesService.CodMaxLimit && !ViewBag.IsCodBlocked;

        return View(cart);
    }

    [AllowAnonymous]
    [HttpPost]
    public async Task<IActionResult> PlaceOrder(string recipientName, string recipientPhone, string deliveryAddress, string paymentMethod)
    {
        var cart = GetCart();
        if (!cart.Any()) return RedirectToAction(nameof(Cart));

        var subTotal = cart.Sum(c => c.UnitPrice * c.Quantity);

        // BR-001: Minimum Order Value (30,000 VND)
        if (subTotal < BusinessRulesService.MinOrderValue)
        {
            TempData["Error"] = $"Đơn hàng phải có giá trị tối thiểu từ {BusinessRulesService.MinOrderValue:N0} VNĐ trở lên để tiến hành thanh toán (BR-001).";
            return RedirectToAction(nameof(Checkout));
        }

        int? userId = User.Identity?.IsAuthenticated == true ? int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value) : null;

        // BR-003: Mandatory Guest Info (If guest or not filled)
        var guestCheck = _brService.ValidateGuestInfo(recipientName, recipientPhone);
        if (!guestCheck.IsValid)
        {
            TempData["Error"] = guestCheck.Message;
            return RedirectToAction(nameof(Checkout));
        }

        if (string.IsNullOrWhiteSpace(deliveryAddress))
        {
            TempData["Error"] = "Vui lòng nhập địa chỉ giao hàng chi tiết.";
            return RedirectToAction(nameof(Checkout));
        }

        // BR-006: Mandatory Online Payment if Total >= 2,000,000 VND
        if (subTotal >= BusinessRulesService.CodMaxLimit && paymentMethod == "COD")
        {
            TempData["Error"] = $"Đơn hàng từ {BusinessRulesService.CodMaxLimit:N0} VNĐ trở lên bắt buộc thanh toán qua cổng Online (VNPAY) (BR-006).";
            return RedirectToAction(nameof(Checkout));
        }

        // BR-007: Anti-Fraud COD Check
        if (paymentMethod == "COD")
        {
            var isBlocked = await _brService.IsCodBlockedAsync(userId, recipientPhone);
            if (isBlocked)
            {
                TempData["Error"] = "Tài khoản / Số điện thoại của bạn tạm thời bị khóa phương thức COD do lịch sử bùng hàng 3 lần trong 30 ngày qua (BR-007). Vui lòng chọn VNPAY.";
                return RedirectToAction(nameof(Checkout));
            }
        }

        var order = new Order
        {
            OrderDate       = DateTime.Now,
            RequiredDate    = DateTime.Now.AddHours(1),
            Status          = "Pending",
            PaymentMethod   = paymentMethod,
            PaymentStatus   = paymentMethod == "VNPAY" ? "PENDING" : "PENDING",
            RecipientName   = recipientName,
            RecipientPhone  = recipientPhone,
            DeliveryAddress = deliveryAddress,
            ShipAddress     = deliveryAddress,
            ShippingFee     = 15000
        };

        _db.Orders.Add(order);
        await _db.SaveChangesAsync();

        // Lock Price Integrity (BR-004)
        foreach (var item in cart)
        {
            _db.OrderDetails.Add(new OrderDetail
            {
                OrderId   = order.OrderId,
                ProductId = item.ProductId,
                UnitPrice = item.UnitPrice,
                Quantity  = (short)item.Quantity,
                Discount  = 0
            });
        }

        // Log Initial Status
        _db.OrderStatusLogs.Add(new OrderStatusLog
        {
            OrderId = order.OrderId,
            PreviousStatus = "None",
            NewStatus = "Pending",
            ChangedBy = userId.HasValue ? $"User #{userId}" : "Guest",
            Reason = "Khách hàng khởi tạo đơn hàng thành công",
            CreatedAt = DateTime.Now
        });

        // Add Payment Record
        _db.Payments.Add(new Payment
        {
            OrderId = order.OrderId,
            PaymentMethod = paymentMethod,
            Amount = subTotal + order.ShippingFee,
            PaymentStatus = "PENDING",
            TransactionRef = $"FFO-{order.OrderId}-{DateTime.Now.Ticks}",
            CreatedAt = DateTime.Now
        });

        await _db.SaveChangesAsync();

        // Clear session cart
        HttpContext.Session.Remove(CartKey);

        if (paymentMethod == "VNPAY")
        {
            var clientIp = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
            var payUrl = _vnPayService.CreatePaymentUrl(order.OrderId, subTotal + order.ShippingFee, clientIp);
            return Redirect(payUrl);
        }

        TempData["Success"] = $"Đặt hàng thành công! Mã đơn hàng của bạn là #{order.OrderId}";
        return RedirectToAction(nameof(TrackOrder), new { id = order.OrderId });
    }

    // ── VNPAY Payment Callback ────────────────────────────────────
    [AllowAnonymous]
    public async Task<IActionResult> VnPayCallback(string vnp_ResponseCode, string vnp_TxnRef)
    {
        if (string.IsNullOrEmpty(vnp_TxnRef)) return RedirectToAction(nameof(Products));

        var parts = vnp_TxnRef.Split('_');
        if (parts.Length > 0 && int.TryParse(parts[0], out int orderId))
        {
            var order = await _db.Orders.FirstOrDefaultAsync(o => o.OrderId == orderId);
            var payment = await _db.Payments.FirstOrDefaultAsync(p => p.OrderId == orderId);

            if (order != null && payment != null)
            {
                if (vnp_ResponseCode == "00") // Success
                {
                    order.PaymentStatus = "PAID";
                    payment.PaymentStatus = "SUCCESS";
                    payment.UpdatedAt = DateTime.Now;

                    _db.OrderStatusLogs.Add(new OrderStatusLog
                    {
                        OrderId = order.OrderId,
                        PreviousStatus = order.Status,
                        NewStatus = order.Status,
                        ChangedBy = "VNPAY API",
                        Reason = "Thanh toán Online VNPAY thành công",
                        CreatedAt = DateTime.Now
                    });
                    await _db.SaveChangesAsync();

                    TempData["Success"] = $"Thanh toán VNPAY thành công cho đơn hàng #{order.OrderId}!";
                    return RedirectToAction(nameof(TrackOrder), new { id = order.OrderId });
                }
                else
                {
                    order.PaymentStatus = "FAILED";
                    payment.PaymentStatus = "FAILED";
                    payment.UpdatedAt = DateTime.Now;
                    await _db.SaveChangesAsync();

                    TempData["Error"] = $"Thanh toán VNPAY thất bại hoặc bị hủy (Mã lỗi: {vnp_ResponseCode}).";
                    return RedirectToAction(nameof(TrackOrder), new { id = order.OrderId });
                }
            }
        }
        return RedirectToAction(nameof(Products));
    }

    // ── Track Order Status Timeline (UC-13) ──────────────────────
    [AllowAnonymous]
    public async Task<IActionResult> TrackOrder(int id)
    {
        var order = await _db.Orders
            .Include(o => o.OrderDetails).ThenInclude(od => od.Product)
            .Include(o => o.StatusLogs)
            .Include(o => o.ShipperUser)
            .FirstOrDefaultAsync(o => o.OrderId == id);

        if (order == null) return NotFound();
        return View(order);
    }

    // ── My Orders History (UC-15) ────────────────────────────────
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> MyOrders(int page = 1)
    {
        const int pageSize = 10;
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var appUser = await _db.AppUsers.FindAsync(userId);

        var query = _db.Orders
            .Include(o => o.OrderDetails)
            .Where(o => o.RecipientPhone == appUser!.PhoneNumber || o.CustomerId == appUser.CustomerId || o.RecipientName == appUser.Username || o.RecipientName == appUser.FullName);

        var total = await query.CountAsync();
        var items = await query.OrderByDescending(o => o.OrderDate)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        ViewBag.Page = page;
        ViewBag.TotalPages = (int)Math.Ceiling(total / (double)pageSize);
        return View(items);
    }

    // ── Cancel Order (UC-14 & BR-008 & BR-009) ────────────────────
    [AllowAnonymous]
    [HttpPost]
    public async Task<IActionResult> CancelOrder(int orderId, string? reason)
    {
        var order = await _db.Orders.FindAsync(orderId);
        if (order == null) return NotFound();

        // Enforce BR-008 & BR-009
        var canCancelCheck = _brService.CanUserCancelOrder(order);
        if (!canCancelCheck.CanCancel)
        {
            TempData["Error"] = canCancelCheck.Reason;
            return RedirectToAction(nameof(TrackOrder), new { id = orderId });
        }

        var prevStatus = order.Status;
        order.Status = "Cancelled";
        order.RejectReason = string.IsNullOrWhiteSpace(reason) ? "Khách hàng tự hủy đơn hàng" : reason;

        _db.OrderStatusLogs.Add(new OrderStatusLog
        {
            OrderId = order.OrderId,
            PreviousStatus = prevStatus,
            NewStatus = "Cancelled",
            ChangedBy = User.Identity?.IsAuthenticated == true ? User.Identity.Name! : "Guest",
            Reason = order.RejectReason,
            CreatedAt = DateTime.Now
        });

        await _db.SaveChangesAsync();
        TempData["Success"] = $"Đã hủy đơn hàng #{orderId} thành công.";
        return RedirectToAction(nameof(TrackOrder), new { id = orderId });
    }

    // ── Rate / Review Item (UC-16 & BR-010) ──────────────────────
    [Authorize(Roles = "Customer")]
    [HttpPost]
    public async Task<IActionResult> SubmitReview(int orderId, int productId, int rating, string comment)
    {
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var order = await _db.Orders.FirstOrDefaultAsync(o => o.OrderId == orderId);

        if (order == null) return NotFound();

        // BR-010: Review Eligibility (Order must be Completed)
        if (!order.Status.Equals("Completed", StringComparison.OrdinalIgnoreCase))
        {
            TempData["Error"] = "Chỉ những đơn hàng đã hoàn thành (Completed) mới được phép gửi đánh giá (BR-010).";
            return RedirectToAction(nameof(TrackOrder), new { id = orderId });
        }

        var existingReview = await _db.ProductReviews.FirstOrDefaultAsync(r => r.OrderId == orderId && r.ProductId == productId && r.UserId == userId);
        if (existingReview != null)
        {
            TempData["Error"] = "Bạn đã gửi đánh giá cho sản phẩm này trong đơn hàng này rồi.";
            return RedirectToAction(nameof(TrackOrder), new { id = orderId });
        }

        _db.ProductReviews.Add(new ProductReview
        {
            UserId = userId,
            ProductId = productId,
            OrderId = orderId,
            Rating = Math.Clamp(rating, 1, 5),
            Comment = comment,
            CreatedAt = DateTime.Now
        });

        await _db.SaveChangesAsync();
        TempData["Success"] = "Cảm ơn bạn đã gửi đánh giá sản phẩm!";
        return RedirectToAction(nameof(TrackOrder), new { id = orderId });
    }

    // ── Helpers Giỏ hàng (Session) ───────────────────────────────
    private List<CartItem> GetCart()
    {
        var json = HttpContext.Session.GetString(CartKey);
        return string.IsNullOrEmpty(json)
            ? new List<CartItem>()
            : JsonSerializer.Deserialize<List<CartItem>>(json)!;
    }

    private void SaveCart(List<CartItem> cart)
        => HttpContext.Session.SetString(CartKey, JsonSerializer.Serialize(cart));
}

public class CartItem
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
}
