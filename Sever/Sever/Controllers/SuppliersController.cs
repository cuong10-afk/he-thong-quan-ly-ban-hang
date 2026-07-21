using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sever.Models;

namespace Sever.Controllers
{
    [Route("api/manage/[controller]")]
    [ApiController]
    public class SuppliersController : ControllerBase
    {
        private readonly NorthwindContext _context;

        public SuppliersController(NorthwindContext context)
        {
            _context = context;
        }

        // GET: api/manage/suppliers 
        [HttpGet]
        public async Task<ActionResult<object>> GetSuppliers([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string search = "")
        {
            var query = _context.Suppliers.AsQueryable();
            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(s => s.CompanyName.Contains(search) || s.ContactName.Contains(search));

            var total = await query.CountAsync();
            var items = await query.OrderBy(s => s.SupplierId)
                                   .Skip((page - 1) * pageSize).Take(pageSize)
                                   .Select(s => new {
                                       s.SupplierId,
                                       s.CompanyName,
                                       s.ContactName,
                                       s.ContactTitle,
                                       s.City,
                                       s.Phone
                                   }).ToListAsync();

            return Ok(new { Total = total, TotalPages = (int)Math.Ceiling(total / (double)pageSize), Items = items });
        }

        // GET: api/manage/suppliers/lookups
        // Lấy danh sách Thành phố và Chức danh cho ComboBox
        [HttpGet("lookups")]
        public async Task<ActionResult> GetLookups()
        {
            var cities = await _context.Suppliers
                .Where(s => !string.IsNullOrEmpty(s.City))
                .Select(s => s.City)
                .Distinct()
                .OrderBy(c => c)
                .ToListAsync();

            var titles = await _context.Suppliers
                .Where(s => !string.IsNullOrEmpty(s.ContactTitle))
                .Select(s => s.ContactTitle)
                .Distinct()
                .OrderBy(t => t)
                .ToListAsync();

            return Ok(new { Cities = cities, ContactTitles = titles });
        }
        // GET: api/manage/suppliers/{id} 
        [HttpGet("{id}")]
        public async Task<ActionResult<Supplier>> GetSupplier(int id)
        {
            var supplier = await _context.Suppliers.FindAsync(id);
            if (supplier == null) return NotFound();
            return Ok(supplier);
        }

        // POST: api/manage/suppliers 
        [HttpPost]
        public async Task<ActionResult<Supplier>> CreateSupplier(Supplier supplier)
        {
            _context.Suppliers.Add(supplier);
            await _context.SaveChangesAsync();
            return Ok(supplier);
        }

        // PUT: api/manage/suppliers/{id} 
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateSupplier(int id, Supplier supplier)
        {
            if (id != supplier.SupplierId) return BadRequest("ID không khớp.");

            _context.Entry(supplier).State = EntityState.Modified;
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!_context.Suppliers.Any(e => e.SupplierId == id)) return NotFound();
                else throw;
            }
            return Ok(new { Message = "Cập nhật thành công!" });
        }

        // DELETE: api/manage/suppliers/{id} 
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteSupplier(int id)
        {
            var supplier = await _context.Suppliers.FindAsync(id);
            if (supplier == null) return NotFound();

            var hasProducts = await _context.Products.AnyAsync(p => p.SupplierId == id);
            if (hasProducts)
                return BadRequest("Không thể xóa nhà cung cấp đang cung cấp sản phẩm.");

            _context.Suppliers.Remove(supplier);
            await _context.SaveChangesAsync();
            return Ok(new { Message = "Xóa thành công!" });
        }
    }
}