using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sever.Models;

namespace Sever.Controllers
{
    [Route("api/manage/[controller]")]
    [ApiController]
    public class InventoryController : ControllerBase
    {
        private readonly NorthwindContext _context;

        public InventoryController(NorthwindContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<object>> GetInventory(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] string search = "",
            [FromQuery] bool lowStockOnly = true) 
        {
            var query = _context.Products.Include(p => p.Supplier).AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(p => p.ProductName.Contains(search));

            if (lowStockOnly)
                query = query.Where(p => p.UnitsInStock < p.ReorderLevel);

            var total = await query.CountAsync();
            var items = await query.OrderBy(p => p.ProductId)
                                   .Skip((page - 1) * pageSize)
                                   .Take(pageSize)
                                   .Select(p => new {
                                       p.ProductId,
                                       p.ProductName,
                                       SupplierName = p.Supplier != null ? p.Supplier.CompanyName : "",
                                       p.UnitsInStock,
                                       p.ReorderLevel
                                   }).ToListAsync();

            return Ok(new { Total = total, TotalPages = (int)Math.Ceiling(total / (double)pageSize), Items = items });
        }

            // PUT: api/Inventory/update-stock/{productId}
            [HttpPut("update-stock/{productId}")]
                    public async Task<IActionResult> UpdateStock(int productId, [FromBody] short newStockAmount)
                    {
                        var product = await _context.Products.FindAsync(productId);
                        if (product == null) return NotFound("Sản phẩm không tồn tại.");

                        product.UnitsInStock = newStockAmount;
                        await _context.SaveChangesAsync();

                        return Ok(new { Message = "Cập nhật tồn kho thành công" });
        }
    }
}