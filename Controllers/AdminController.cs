using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NorthwindMVC.Models;
using NorthwindMVC.Services;
using BC = BCrypt.Net.BCrypt;

namespace NorthwindMVC.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly NorthwindContext _db;
    private readonly BusinessRulesService _brService;

    public AdminController(NorthwindContext db, BusinessRulesService brService)
    {
        _db = db;
        _brService = brService;
    }

    // ── Dashboard ────────────────────────────────────────────────
    public async Task<IActionResult> Dashboard()
    {
        var allDetails = await _db.OrderDetails.ToListAsync();
        var totalRevenueDec = (decimal)allDetails
            .Sum(od => (double)od.UnitPrice * od.Quantity * (1 - od.Discount));
        var totalOrders   = await _db.Orders.CountAsync();
        var totalProducts = await _db.Products.CountAsync();
        var totalUsers    = await _db.AppUsers.CountAsync();

        // Revenue by Month
        var revenueByMonth = await _db.Orders
            .Include(o => o.OrderDetails)
            .Where(o => o.OrderDate != null && o.Status == "Completed")
            .ToListAsync();

        var revenueGrouped = revenueByMonth
            .GroupBy(o => new { o.OrderDate!.Value.Year, o.OrderDate!.Value.Month })
            .Select(g => new {
                g.Key.Year, g.Key.Month,
                Revenue = (decimal)g.SelectMany(o => o.OrderDetails)
                           .Sum(od => (double)od.UnitPrice * od.Quantity * (1 - od.Discount))
            })
            .OrderByDescending(x => x.Year).ThenByDescending(x => x.Month)
            .Take(12).ToList();

        ViewBag.TotalRevenue  = totalRevenueDec;
        ViewBag.TotalOrders   = totalOrders;
        ViewBag.TotalProducts = totalProducts;
        ViewBag.TotalUsers    = totalUsers;
        ViewBag.RevenueByMonth = revenueGrouped.OrderBy(x => x.Year).ThenBy(x => x.Month).ToList();
        return View();
    }

    // ── Products ─────────────────────────────────────────────────
    public async Task<IActionResult> Products(string? search, int? categoryId, int page = 1)
    {
        const int pageSize = 15;
        var query = _db.Products.Include(p => p.Category).AsQueryable();
        if (!string.IsNullOrEmpty(search))
            query = query.Where(p => p.ProductName.Contains(search));
        if (categoryId.HasValue)
            query = query.Where(p => p.CategoryId == categoryId);

        var total = await query.CountAsync();
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        ViewBag.Search     = search;
        ViewBag.CategoryId = categoryId;
        ViewBag.Page       = page;
        ViewBag.TotalPages = (int)Math.Ceiling(total / (double)pageSize);
        ViewBag.Total      = total;
        ViewBag.Categories = await _db.Categories.ToListAsync();
        return View(items);
    }

    [HttpPost]
    public async Task<IActionResult> CreateProduct(string productName, int categoryId, decimal unitPrice, short unitsInStock, string? quantityPerUnit)
    {
        _db.Products.Add(new Product
        {
            ProductName     = productName,
            CategoryId      = categoryId,
            UnitPrice       = unitPrice,
            UnitsInStock    = unitsInStock,
            QuantityPerUnit = quantityPerUnit,
            Discontinued    = false
        });
        await _db.SaveChangesAsync();
        TempData["Success"] = "Thêm sản phẩm thành công!";
        return RedirectToAction(nameof(Products));
    }

    [HttpPost]
    public async Task<IActionResult> EditProduct(int id, string productName, int categoryId, decimal unitPrice, short unitsInStock, string? quantityPerUnit)
    {
        var p = await _db.Products.FindAsync(id);
        if (p == null) return NotFound();
        p.ProductName     = productName;
        p.CategoryId      = categoryId;
        p.UnitPrice       = unitPrice;
        p.UnitsInStock    = unitsInStock;
        p.QuantityPerUnit = quantityPerUnit;
        await _db.SaveChangesAsync();
        TempData["Success"] = "Cập nhật sản phẩm thành công!";
        return RedirectToAction(nameof(Products));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteProduct(int id)
    {
        var p = await _db.Products.FindAsync(id);
        if (p != null) { _db.Products.Remove(p); await _db.SaveChangesAsync(); }
        TempData["Success"] = "Xóa sản phẩm thành công!";
        return RedirectToAction(nameof(Products));
    }

    // ── Orders ───────────────────────────────────────────────────
    public async Task<IActionResult> Orders(string? search, int page = 1)
    {
        const int pageSize = 15;
        var query = _db.Orders.Include(o => o.Customer).Include(o => o.ShipperUser).AsQueryable();
        if (!string.IsNullOrEmpty(search))
            query = query.Where(o => o.RecipientName!.Contains(search) || o.RecipientPhone!.Contains(search));

        var total = await query.CountAsync();
        var items = await query.OrderByDescending(o => o.OrderDate)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        ViewBag.Search     = search;
        ViewBag.Page       = page;
        ViewBag.TotalPages = (int)Math.Ceiling(total / (double)pageSize);
        ViewBag.Total      = total;
        return View(items);
    }

    public async Task<IActionResult> OrderDetail(int id)
    {
        var order = await _db.Orders
            .Include(o => o.Customer)
            .Include(o => o.ShipperUser)
            .Include(o => o.OrderDetails).ThenInclude(od => od.Product)
            .Include(o => o.StatusLogs)
            .FirstOrDefaultAsync(o => o.OrderId == id);
        if (order == null) return NotFound();
        return View(order);
    }

    // ── Users & Staff Account Management (UC-33) ─────────────────
    public async Task<IActionResult> Users(string? search, string? role, int page = 1)
    {
        const int pageSize = 15;
        var query = _db.AppUsers.AsQueryable();
        if (!string.IsNullOrEmpty(search))
            query = query.Where(u => u.Username.Contains(search) || u.Email.Contains(search) || u.FullName!.Contains(search));
        if (!string.IsNullOrEmpty(role))
            query = query.Where(u => u.Role == role);

        var total = await query.CountAsync();
        var items = await query.OrderBy(u => u.Id)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        ViewBag.Search     = search;
        ViewBag.Role       = role;
        ViewBag.Page       = page;
        ViewBag.TotalPages = (int)Math.Ceiling(total / (double)pageSize);
        ViewBag.Total      = total;
        return View(items);
    }

    [HttpPost]
    public async Task<IActionResult> CreateStaff(string username, string email, string fullName, string phoneNumber, string role, string password)
    {
        if (await _db.AppUsers.AnyAsync(u => u.Username == username))
        {
            TempData["Error"] = "Tên đăng nhập đã tồn tại.";
            return RedirectToAction(nameof(Users));
        }

        var passCheck = _brService.ValidatePasswordComplexity(password);
        if (!passCheck.IsValid)
        {
            TempData["Error"] = passCheck.Message;
            return RedirectToAction(nameof(Users));
        }

        _db.AppUsers.Add(new AppUser
        {
            Username = username,
            Email = email,
            FullName = fullName,
            PhoneNumber = phoneNumber,
            Role = role, // StoreManager | Kitchen | Shipper | Admin
            PasswordHash = BC.HashPassword(password),
            IsActive = true,
            IsOnline = role == "Shipper",
            CreatedAt = DateTime.Now
        });

        await _db.SaveChangesAsync();
        TempData["Success"] = $"Đã tạo tài khoản nhân viên '{username}' (Vai trò: {role}) thành công!";
        return RedirectToAction(nameof(Users));
    }

    [HttpPost]
    public async Task<IActionResult> LockUser(int id)
    {
        var user = await _db.AppUsers.FindAsync(id);
        if (user == null) return NotFound();
        if (user.Username == "admin")
        { TempData["Error"] = "Không thể khóa tài khoản admin mặc định."; return RedirectToAction(nameof(Users)); }
        user.IsActive = false;
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Đã khóa tài khoản '{user.Username}'.";
        return RedirectToAction(nameof(Users));
    }

    [HttpPost]
    public async Task<IActionResult> UnlockUser(int id)
    {
        var user = await _db.AppUsers.FindAsync(id);
        if (user == null) return NotFound();
        user.IsActive = true;
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Đã mở khóa tài khoản '{user.Username}'.";
        return RedirectToAction(nameof(Users));
    }

    // ── Penalty Logs View (BR-007) ───────────────────────────────
    public async Task<IActionResult> PenaltyLogs()
    {
        var logs = await _db.UserPenaltyLogs
            .OrderByDescending(l => l.CreatedAt)
            .ToListAsync();
        return View(logs);
    }
}
