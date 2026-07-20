using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sever.DTOs;
using Sever.Models;
using System.Security.Claims;

namespace Sever.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "User")]
public class OrdersController : ControllerBase
{
    private readonly NorthwindContext _db;
    public OrdersController(NorthwindContext db) => _db = db;

    private int GetUserId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");

    // Lấy hoặc tạo CustomerId cho User đang login
    private async Task<string?> GetOrCreateCustomerIdAsync()
    {
        var userId = GetUserId();
        var appUser = await _db.AppUsers.FindAsync(userId);
        if (appUser == null) return null;

        // Nếu đã có CustomerId thì dùng luôn
        if (!string.IsNullOrEmpty(appUser.CustomerId))
            return appUser.CustomerId;

        // Tự tạo Customer record khi đặt hàng lần đầu
        var customerId = GenerateCustomerId(appUser.Username);
        while (await _db.Customers.AnyAsync(c => c.CustomerId == customerId))
        {
            var rand = new Random();
            customerId = customerId.Substring(0, 4) + (char)('A' + rand.Next(0, 26));
        }

        var customer = new Customer
        {
            CustomerId = customerId,
            CompanyName = appUser.Username,
            ContactName = appUser.Username,
        };
        _db.Customers.Add(customer);

        appUser.CustomerId = customerId;
        await _db.SaveChangesAsync();

        return customerId;
    }

    private static string GenerateCustomerId(string name)
    {
        var id = new string(name.Where(char.IsLetter).Take(5).ToArray()).ToUpper();
        return id.PadRight(5, 'X')[..5];
    }

    // GET /api/orders — Lịch sử đơn của user đang login
    [HttpGet]
    public async Task<ActionResult<PagedResult<OrderDto>>> GetMyOrders(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 10)
    {
        var appUser = await _db.AppUsers.FindAsync(GetUserId());
        if (appUser == null || string.IsNullOrEmpty(appUser.CustomerId))
            return Ok(new PagedResult<OrderDto> { Items = new(), Total = 0, Page = page, PageSize = pageSize });

        var query = _db.Orders
            .Include(o => o.OrderDetails).ThenInclude(d => d.Product)
            .Where(o => o.CustomerId == appUser.CustomerId);

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(o => o.OrderDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(o => new OrderDto
            {
                OrderId = o.OrderId,
                CustomerId = o.CustomerId,
                OrderDate = o.OrderDate,
                RequiredDate = o.RequiredDate,
                ShippedDate = o.ShippedDate,
                Freight = o.Freight,
                ShipName = o.ShipName,
                ShipAddress = o.ShipAddress,
                ShipCity = o.ShipCity,
                ShipCountry = o.ShipCountry,
                Status = o.ShippedDate.HasValue ? "Shipped" : "Processing",
                Total = o.OrderDetails.Sum(d => (decimal)(d.UnitPrice * d.Quantity * (decimal)(1 - d.Discount))),
                OrderDetails = o.OrderDetails.Select(d => new OrderDetailDto
                {
                    ProductId = d.ProductId,
                    ProductName = d.Product.ProductName,
                    UnitPrice = d.UnitPrice,
                    Quantity = d.Quantity,
                    Discount = d.Discount,
                    LineTotal = d.UnitPrice * d.Quantity * (decimal)(1 - d.Discount)
                }).ToList()
            }).ToListAsync();

        return Ok(new PagedResult<OrderDto> { Items = items, Total = total, Page = page, PageSize = pageSize });
    }

    // GET /api/orders/{id}
    [HttpGet("{id}")]
    public async Task<ActionResult<OrderDto>> GetOrder(int id)
    {
        var appUser = await _db.AppUsers.FindAsync(GetUserId());
        var o = await _db.Orders
            .Include(o => o.OrderDetails).ThenInclude(d => d.Product)
            .FirstOrDefaultAsync(o => o.OrderId == id && o.CustomerId == appUser!.CustomerId);

        if (o == null) return NotFound();

        return Ok(new OrderDto
        {
            OrderId = o.OrderId,
            CustomerId = o.CustomerId,
            OrderDate = o.OrderDate,
            RequiredDate = o.RequiredDate,
            ShippedDate = o.ShippedDate,
            Freight = o.Freight,
            ShipName = o.ShipName,
            ShipAddress = o.ShipAddress,
            ShipCity = o.ShipCity,
            ShipCountry = o.ShipCountry,
            Status = o.ShippedDate.HasValue ? "Shipped" : "Processing",
            Total = o.OrderDetails.Sum(d => d.UnitPrice * d.Quantity * (decimal)(1 - d.Discount)),
            OrderDetails = o.OrderDetails.Select(d => new OrderDetailDto
            {
                ProductId = d.ProductId,
                ProductName = d.Product.ProductName,
                UnitPrice = d.UnitPrice,
                Quantity = d.Quantity,
                Discount = d.Discount,
                LineTotal = d.UnitPrice * d.Quantity * (decimal)(1 - d.Discount)
            }).ToList()
        });
    }

    // POST /api/orders — Tạo đơn hàng mới từ giỏ hàng
    [HttpPost]
    public async Task<ActionResult<OrderDto>> CreateOrder([FromBody] CreateOrderRequest req)
    {
        if (!req.Items.Any())
            return BadRequest(new { message = "Đơn hàng phải có ít nhất 1 sản phẩm." });

        var customerId = await GetOrCreateCustomerIdAsync();
        if (customerId == null)
            return BadRequest(new { message = "Không tìm thấy thông tin tài khoản." });

        var productIds = req.Items.Select(i => i.ProductId).ToList();
        var products = await _db.Products
            .Where(p => productIds.Contains(p.ProductId) && !p.Discontinued)
            .ToDictionaryAsync(p => p.ProductId);

        foreach (var item in req.Items)
            if (!products.ContainsKey(item.ProductId))
                return BadRequest(new { message = $"Sản phẩm ID {item.ProductId} không tồn tại hoặc ngừng kinh doanh." });

        var order = new Order
        {
            CustomerId = customerId,
            OrderDate = DateTime.Now,
            RequiredDate = DateTime.Now.AddDays(7),
            ShipName = req.ShipName,
            ShipAddress = req.ShipAddress,
            ShipCity = req.ShipCity,
            ShipCountry = req.ShipCountry,
            Freight = req.Freight ?? 0,
            ShipVia = req.ShipVia ?? 1,
        };

        _db.Orders.Add(order);
        await _db.SaveChangesAsync();

        foreach (var item in req.Items)
        {
            var product = products[item.ProductId];
            _db.OrderDetails.Add(new OrderDetail
            {
                OrderId = order.OrderId,
                ProductId = item.ProductId,
                UnitPrice = product.UnitPrice ?? 0,
                Quantity = item.Quantity,
                Discount = item.Discount
            });
        }
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetOrder), new { id = order.OrderId },
            new { orderId = order.OrderId, message = "Đặt hàng thành công!" });
    }

    // DELETE /api/orders/{id} — Hủy đơn chưa shipped
    [HttpDelete("{id}")]
    public async Task<IActionResult> CancelOrder(int id)
    {
        var appUser = await _db.AppUsers.FindAsync(GetUserId());
        var order = await _db.Orders
            .Include(o => o.OrderDetails)
            .FirstOrDefaultAsync(o => o.OrderId == id && o.CustomerId == appUser!.CustomerId);

        if (order == null) return NotFound();
        if (order.ShippedDate.HasValue)
            return BadRequest(new { message = "Không thể hủy đơn hàng đã được giao." });

        _db.OrderDetails.RemoveRange(order.OrderDetails);
        _db.Orders.Remove(order);
        await _db.SaveChangesAsync();

        return Ok(new { message = "Đã hủy đơn hàng thành công." });
    }

    // PUT /api/orders/{id}/receive — User xác nhận đã nhận hàng
    [HttpPut("{id}/receive")]
    public async Task<IActionResult> ReceiveOrder(int id)
    {
        var appUser = await _db.AppUsers.FindAsync(GetUserId());
        var order = await _db.Orders
            .FirstOrDefaultAsync(o => o.OrderId == id && o.CustomerId == appUser!.CustomerId);

        if (order == null) return NotFound(new { message = "Không tìm thấy đơn hàng." });
        if (order.ShippedDate.HasValue)
            return BadRequest(new { message = "Đơn hàng đã được nhận từ trước." });

        order.ShippedDate = DateTime.Now;
        await _db.SaveChangesAsync();

        return Ok(new { message = "Xác nhận đã nhận hàng thành công!" });
    }
}
