using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Sever.DTOs;
using Sever.Models;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using BC = BCrypt.Net.BCrypt;

namespace Sever.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly NorthwindContext _db;
    private readonly IConfiguration _config;

    public AuthController(NorthwindContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    // POST /api/auth/register — Đăng ký tài khoản (role = User)
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest req)
    {
        Console.WriteLine("cline done conneted - Register request");
        try
        {
            if (string.IsNullOrWhiteSpace(req.Username) || string.IsNullOrWhiteSpace(req.Password) || string.IsNullOrWhiteSpace(req.Email))
                return BadRequest(new { message = "Username, Email và Password không được để trống." });

            if (await _db.AppUsers.AnyAsync(u => u.Username == req.Username || u.Email == req.Email))
                return BadRequest(new { message = "Username hoặc Email đã tồn tại." });

            var hash = BC.HashPassword(req.Password);
            var appUser = new AppUser
            {
                Username = req.Username,
                Email = req.Email,
                PasswordHash = hash,
                Role = "User"
            };

            _db.AppUsers.Add(appUser);
            await _db.SaveChangesAsync();

            var token = GenerateToken(appUser.Id, appUser.Username, "User");
            return Ok(new AuthResponse(token, "User", req.Username, appUser.Id));
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Lỗi Register: {ex.Message}");
            if (ex.InnerException != null)
                Console.WriteLine($"Chi tiết: {ex.InnerException.Message}");
            return StatusCode(500, new { message = "Lỗi server khi tạo tài khoản.", error = ex.Message });
        }
    }

    // POST /api/auth/login — Đăng nhập chung cho User và Admin
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest req)
    {
        Console.WriteLine("cline done conneted - Login request");
        try
        {
            var user = await _db.AppUsers.FirstOrDefaultAsync(u => u.Username == req.Username);

            if (user == null || !BC.Verify(req.Password, user.PasswordHash))
                return Unauthorized(new { message = "Sai tên đăng nhập hoặc mật khẩu." });

            if (!user.IsActive)
                return Unauthorized(new { message = "Tài khoản của bạn đã bị khóa. Vui lòng liên hệ quản trị viên." });

            var token = GenerateToken(user.Id, user.Username, user.Role);
            return Ok(new AuthResponse(token, user.Role, user.Username, user.Id));
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Lỗi Login: {ex.Message}");
            return StatusCode(500, new { message = "Lỗi server khi đăng nhập.", error = ex.Message });
        }
    }

    // POST /api/auth/admin/create-user — Admin tạo tài khoản User hoặc Admin khác
    [HttpPost("admin/create-user")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> AdminCreateUser([FromBody] RegisterRequest req)
    {
        Console.WriteLine("cline done conneted - AdminCreateUser request");
        try
        {
            if (string.IsNullOrWhiteSpace(req.Username) || string.IsNullOrWhiteSpace(req.Password))
                return BadRequest(new { message = "Username và Password không được để trống." });

            if (await _db.AppUsers.AnyAsync(u => u.Username == req.Username || u.Email == req.Email))
                return BadRequest(new { message = "Username hoặc Email đã tồn tại." });

            var hash = BC.HashPassword(req.Password);
            var appUser = new AppUser
            {
                Username = req.Username,
                Email = req.Email,
                PasswordHash = hash,
                Role = "User"
            };

            _db.AppUsers.Add(appUser);
            await _db.SaveChangesAsync();

            return Ok(new { message = "Tạo tài khoản User thành công!", userId = appUser.Id });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Lỗi AdminCreateUser: {ex.Message}");
            return StatusCode(500, new { message = "Lỗi server.", error = ex.Message });
        }
    }

    private string GenerateToken(int userId, string username, string role)
    {
        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(_config["JwtSettings:SecretKey"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expiry = int.Parse(_config["JwtSettings:ExpiryMinutes"] ?? "480");

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new Claim(JwtRegisteredClaimNames.UniqueName, username),
            new Claim(ClaimTypes.Role, role),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
        };

        var token = new JwtSecurityToken(
            issuer: _config["JwtSettings:Issuer"],
            audience: _config["JwtSettings:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(expiry),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
