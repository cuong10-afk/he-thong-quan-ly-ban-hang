using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sever.DTOs;
using Sever.Models;
using System.Security.Claims;
using BC = BCrypt.Net.BCrypt;

namespace Sever.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly NorthwindContext _db;
    public UsersController(NorthwindContext db) => _db = db;

    private int GetCurrentUserId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");

    // ─── ADMIN: Danh sách tất cả người dùng ──────────────────────────────────
    // GET /api/users?page=1&pageSize=20&search=&role=
    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<PagedResult<AppUserDto>>> GetAllUsers(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null, [FromQuery] string? role = null)
    {
        var query = _db.AppUsers.AsQueryable();

        if (!string.IsNullOrEmpty(search))
            query = query.Where(u =>
                u.Username.Contains(search) || u.Email.Contains(search));

        if (!string.IsNullOrEmpty(role))
            query = query.Where(u => u.Role == role);

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(u => u.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(u => new AppUserDto
            {
                Id = u.Id,
                Username = u.Username,
                Email = u.Email,
                Role = u.Role,
                IsActive = u.IsActive,
                CustomerId = u.CustomerId,
                CreatedAt = u.CreatedAt
            }).ToListAsync();

        return Ok(new PagedResult<AppUserDto>
        {
            Items = items, Total = total, Page = page, PageSize = pageSize
        });
    }

    // ─── ADMIN: Khóa tài khoản ───────────────────────────────────────────────
    // PUT /api/users/{id}/lock
    [HttpPut("{id}/lock")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> LockUser(int id)
    {
        var user = await _db.AppUsers.FindAsync(id);
        if (user == null) return NotFound(new { message = "Không tìm thấy user." });

        if (user.Username == "admin")
            return BadRequest(new { message = "Không thể khóa tài khoản admin mặc định." });

        user.IsActive = false;
        await _db.SaveChangesAsync();
        return Ok(new { message = $"Đã khóa tài khoản '{user.Username}'." });
    }

    // ─── ADMIN: Mở khóa tài khoản ───────────────────────────────────────────
    // PUT /api/users/{id}/unlock
    [HttpPut("{id}/unlock")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UnlockUser(int id)
    {
        var user = await _db.AppUsers.FindAsync(id);
        if (user == null) return NotFound(new { message = "Không tìm thấy user." });

        user.IsActive = true;
        await _db.SaveChangesAsync();
        return Ok(new { message = $"Đã mở khóa tài khoản '{user.Username}'." });
    }

    // ─── ADMIN: Đổi Role ────────────────────────────────────────────────────
    // PUT /api/users/{id}/role
    [HttpPut("{id}/role")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> ChangeRole(int id, [FromBody] ChangeRoleRequest req)
    {
        if (req.NewRole != "User" && req.NewRole != "Admin")
            return BadRequest(new { message = "Role không hợp lệ. Chỉ chấp nhận 'User' hoặc 'Admin'." });

        var user = await _db.AppUsers.FindAsync(id);
        if (user == null) return NotFound(new { message = "Không tìm thấy user." });

        if (user.Username == "admin" && req.NewRole == "User")
            return BadRequest(new { message = "Không thể hạ quyền tài khoản admin mặc định." });

        var oldRole = user.Role;
        user.Role = req.NewRole;
        await _db.SaveChangesAsync();

        return Ok(new { message = $"Đã đổi Role của '{user.Username}' từ '{oldRole}' → '{req.NewRole}'." });
    }

    // ─── USER: Đổi mật khẩu (tự đổi) ───────────────────────────────────────
    // PUT /api/users/change-password
    [HttpPut("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.NewPassword) || req.NewPassword.Length < 6)
            return BadRequest(new { message = "Mật khẩu mới phải có ít nhất 6 ký tự." });

        var userId = GetCurrentUserId();
        var user = await _db.AppUsers.FindAsync(userId);
        if (user == null) return NotFound(new { message = "Không tìm thấy tài khoản." });

        if (!BC.Verify(req.OldPassword, user.PasswordHash))
            return BadRequest(new { message = "Mật khẩu cũ không đúng." });

        user.PasswordHash = BC.HashPassword(req.NewPassword);
        await _db.SaveChangesAsync();

        return Ok(new { message = "Đổi mật khẩu thành công!" });
    }
}
