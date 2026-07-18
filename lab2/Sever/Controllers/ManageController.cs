using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sever.DTOs;
using Sever.Models;

namespace Sever.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class ManageController : ControllerBase
{
    private readonly NorthwindContext _db;
    public ManageController(NorthwindContext db) => _db = db;

    // ─── ORDERS ──────────────────────────────────────────────────────────────

    // GET /api/manage/orders?page=1&pageSize=20&status=Processing&search=
    [HttpGet("orders")]
    public async Task<ActionResult<PagedResult<OrderDto>>> GetAllOrders(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        [FromQuery] string? status = null, [FromQuery] string? search = null)
    {
        var query = _db.Orders
            .Include(o => o.Customer)
            .Include(o => o.OrderDetails).ThenInclude(d => d.Product)
            .AsQueryable();

        if (!string.IsNullOrEmpty(search))
            query = query.Where(o =>
                o.CustomerId!.Contains(search) ||
                (o.Customer != null && o.Customer.CompanyName.Contains(search)) ||
                o.OrderId.ToString().Contains(search));

        if (status == "Shipped")
            query = query.Where(o => o.ShippedDate.HasValue);
        else if (status == "Processing")
            query = query.Where(o => !o.ShippedDate.HasValue);

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(o => o.OrderDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(o => new OrderDto
            {
                OrderId = o.OrderId,
                CustomerId = o.CustomerId,
                CustomerName = o.Customer != null ? o.Customer.CompanyName : o.CustomerId,
                OrderDate = o.OrderDate,
                RequiredDate = o.RequiredDate,
                ShippedDate = o.ShippedDate,
                Freight = o.Freight,
                ShipName = o.ShipName,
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
            }).ToListAsync();

        return Ok(new PagedResult<OrderDto> { Items = items, Total = total, Page = page, PageSize = pageSize });
    }

    // PUT /api/manage/orders/{id}/ship — Đánh dấu đơn đã giao
    [HttpPut("orders/{id}/ship")]
    public async Task<IActionResult> ShipOrder(int id)
    {
        var order = await _db.Orders.FindAsync(id);
        if (order == null) return NotFound();
        if (order.ShippedDate.HasValue)
            return BadRequest(new { message = "Đơn hàng đã được đánh dấu giao rồi." });

        order.ShippedDate = DateTime.Now;
        await _db.SaveChangesAsync();
        return Ok(new { message = "Đã cập nhật trạng thái giao hàng." });
    }

    // ─── PRODUCTS (CRUD) ─────────────────────────────────────────────────────

    // GET /api/manage/products?page=1&pageSize=20&search=&categoryId=
    [HttpGet("products")]
    public async Task<ActionResult<PagedResult<ProductDto>>> GetProducts(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null, [FromQuery] int? categoryId = null,
        [FromQuery] bool includeDiscontinued = true)
    {
        var query = _db.Products.Include(p => p.Category).Include(p => p.Supplier).AsQueryable();
        if (!includeDiscontinued) query = query.Where(p => !p.Discontinued);
        if (categoryId.HasValue) query = query.Where(p => p.CategoryId == categoryId);
        if (!string.IsNullOrEmpty(search)) query = query.Where(p => p.ProductName.Contains(search));

        var total = await query.CountAsync();
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize)
            .Select(p => new ProductDto
            {
                ProductId = p.ProductId, ProductName = p.ProductName,
                CategoryId = p.CategoryId, CategoryName = p.Category != null ? p.Category.CategoryName : null,
                SupplierId = p.SupplierId, SupplierName = p.Supplier != null ? p.Supplier.CompanyName : null,
                QuantityPerUnit = p.QuantityPerUnit, UnitPrice = p.UnitPrice,
                UnitsInStock = p.UnitsInStock, Discontinued = p.Discontinued
            }).ToListAsync();

        return Ok(new PagedResult<ProductDto> { Items = items, Total = total, Page = page, PageSize = pageSize });
    }

    // POST /api/manage/products
    [HttpPost("products")]
    public async Task<ActionResult<ProductDto>> CreateProduct([FromBody] ProductUpsertDto dto)
    {
        var product = new Product
        {
            ProductName = dto.ProductName, CategoryId = dto.CategoryId,
            SupplierId = dto.SupplierId, QuantityPerUnit = dto.QuantityPerUnit,
            UnitPrice = dto.UnitPrice, UnitsInStock = dto.UnitsInStock,
            ReorderLevel = dto.ReorderLevel, Discontinued = dto.Discontinued
        };
        _db.Products.Add(product);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetProducts), new { }, new { productId = product.ProductId });
    }

    // PUT /api/manage/products/{id}
    [HttpPut("products/{id}")]
    public async Task<IActionResult> UpdateProduct(int id, [FromBody] ProductUpsertDto dto)
    {
        var product = await _db.Products.FindAsync(id);
        if (product == null) return NotFound();

        product.ProductName = dto.ProductName;
        product.CategoryId = dto.CategoryId;
        product.SupplierId = dto.SupplierId;
        product.QuantityPerUnit = dto.QuantityPerUnit;
        product.UnitPrice = dto.UnitPrice;
        product.UnitsInStock = dto.UnitsInStock;
        product.ReorderLevel = dto.ReorderLevel;
        product.Discontinued = dto.Discontinued;

        await _db.SaveChangesAsync();
        return Ok(new { message = "Cập nhật sản phẩm thành công." });
    }

    // DELETE /api/manage/products/{id} — Admin only
    [HttpDelete("products/{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteProduct(int id)
    {
        var product = await _db.Products.FindAsync(id);
        if (product == null) return NotFound();

        // Soft delete: đánh dấu discontinued thay vì xóa thực sự
        product.Discontinued = true;
        await _db.SaveChangesAsync();
        return Ok(new { message = "Đã ngừng kinh doanh sản phẩm." });
    }

    // ─── CUSTOMERS ───────────────────────────────────────────────────────────

    [HttpGet("customers")]
    public async Task<ActionResult<PagedResult<CustomerDto>>> GetCustomers(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null)
    {
        var query = _db.Customers.Include(c => c.Orders).AsQueryable();
        if (!string.IsNullOrEmpty(search))
            query = query.Where(c => c.CompanyName.Contains(search) || (c.ContactName != null && c.ContactName.Contains(search)));

        var total = await query.CountAsync();
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize)
            .Select(c => new CustomerDto
            {
                CustomerId = c.CustomerId, CompanyName = c.CompanyName,
                ContactName = c.ContactName, ContactTitle = c.ContactTitle,
                Address = c.Address, City = c.City, Country = c.Country,
                Phone = c.Phone, TotalOrders = c.Orders.Count
            }).ToListAsync();

        return Ok(new PagedResult<CustomerDto> { Items = items, Total = total, Page = page, PageSize = pageSize });
    }

    // ─── EMPLOYEES ───────────────────────────────────────────────────────────

    [HttpGet("employees")]
    public async Task<ActionResult<List<EmployeeDto>>> GetEmployees()
    {
        var emps = await _db.Employees
            .Select(e => new EmployeeDto
            {
                EmployeeId = e.EmployeeId,
                FullName = e.FirstName + " " + e.LastName,
                Title = e.Title, City = e.City, Country = e.Country,
                HomePhone = e.HomePhone, HireDate = e.HireDate
            }).ToListAsync();
        return Ok(emps);
    }

    // ─── STATISTICS ──────────────────────────────────────────────────────────

    [HttpGet("statistics")]
    public async Task<ActionResult<StatisticsDto>> GetStatistics()
    {
        var totalRevenue = await _db.OrderDetails
            .SumAsync(d => d.UnitPrice * d.Quantity * (decimal)(1 - d.Discount));

        var totalOrders = await _db.Orders.CountAsync();
        var totalCustomers = await _db.Customers.CountAsync();
        var totalProducts = await _db.Products.CountAsync(p => !p.Discontinued);

        var topProducts = await _db.OrderDetails
            .Include(d => d.Product)
            .GroupBy(d => new { d.ProductId, d.Product.ProductName })
            .Select(g => new TopProductDto
            {
                ProductId = g.Key.ProductId,
                ProductName = g.Key.ProductName,
                TotalSold = g.Sum(d => (int)d.Quantity),
                Revenue = g.Sum(d => d.UnitPrice * d.Quantity * (decimal)(1 - d.Discount))
            })
            .OrderByDescending(x => x.Revenue)
            .Take(5)
            .ToListAsync();

        var monthlySales = await _db.Orders
            .Where(o => o.OrderDate.HasValue)
            .GroupBy(o => new { o.OrderDate!.Value.Year, o.OrderDate.Value.Month })
            .Select(g => new MonthlySalesDto
            {
                Year = g.Key.Year, Month = g.Key.Month,
                OrderCount = g.Count(),
                Revenue = g.SelectMany(o => o.OrderDetails)
                           .Sum(d => d.UnitPrice * d.Quantity * (decimal)(1 - d.Discount))
            })
            .OrderByDescending(x => x.Year).ThenByDescending(x => x.Month)
            .Take(12)
            .ToListAsync();

        return Ok(new StatisticsDto
        {
            TotalRevenue = totalRevenue,
            TotalOrders = totalOrders,
            TotalCustomers = totalCustomers,
            TotalProducts = totalProducts,
            TopProducts = topProducts,
            MonthlySales = monthlySales
        });
    }
}
