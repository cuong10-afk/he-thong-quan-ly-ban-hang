using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NorthwindMVC.Models;
using NorthwindMVC.Services;
using BC = BCrypt.Net.BCrypt;

namespace NorthwindMVC.Controllers;

public class AccountController : Controller
{
    private readonly NorthwindContext _db;
    private readonly BusinessRulesService _brService;

    public AccountController(NorthwindContext db, BusinessRulesService brService)
    {
        _db = db;
        _brService = brService;
    }

    // ── GET Login (User Flow: Customer | Kitchen | Shipper) ──────
    [HttpGet]
    public IActionResult Login()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectByRole();
        return View();
    }

    // ── POST Login ───────────────────────────────────────────────
    [HttpPost]
    public async Task<IActionResult> Login(string username, string password, string? selectedRole)
    {
        return await ProcessLogin(username, password, selectedRole, isManagementFlow: false);
    }

    // ── GET LoginAdmin (Management Flow: Admin | StoreManager) ───
    [HttpGet]
    public IActionResult LoginAdmin()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectByRole();
        return View();
    }

    // ── POST LoginAdmin ──────────────────────────────────────────
    [HttpPost]
    public async Task<IActionResult> LoginAdmin(string username, string password, string? selectedRole)
    {
        return await ProcessLogin(username, password, selectedRole, isManagementFlow: true);
    }

    private async Task<IActionResult> ProcessLogin(string username, string password, string? selectedRole, bool isManagementFlow)
    {
        var user = await _db.AppUsers.FirstOrDefaultAsync(u => u.Username == username);

        if (user == null)
        {
            ViewBag.Error = "Tên đăng nhập hoặc mật khẩu không chính xác.";
            ViewBag.SelectedRole = selectedRole;
            return isManagementFlow ? View("LoginAdmin") : View("Login");
        }

        // BR-015: Account Lockout Check (15 minutes after 5 failed attempts)
        if (user.LockoutEnd.HasValue && user.LockoutEnd.Value > DateTime.Now)
        {
            var remainingMinutes = (int)Math.Ceiling((user.LockoutEnd.Value - DateTime.Now).TotalMinutes);
            ViewBag.Error = $"Tài khoản tạm thời bị khóa do nhập sai mật khẩu quá 5 lần. Vui lòng thử lại sau {remainingMinutes} phút.";
            ViewBag.SelectedRole = selectedRole;
            return isManagementFlow ? View("LoginAdmin") : View("Login");
        }

        if (!BC.Verify(password, user.PasswordHash))
        {
            user.FailedLoginCount++;
            if (user.FailedLoginCount >= 5)
            {
                user.LockoutEnd = DateTime.Now.AddMinutes(15);
                user.FailedLoginCount = 0; // reset counter after locking
                ViewBag.Error = "Tài khoản đã bị tạm khóa 15 phút do nhập sai quá 5 lần.";
            }
            else
            {
                ViewBag.Error = $"Sai mật khẩu. Số lần nhập sai: {user.FailedLoginCount}/5.";
            }
            await _db.SaveChangesAsync();
            ViewBag.SelectedRole = selectedRole;
            return isManagementFlow ? View("LoginAdmin") : View("Login");
        }

        if (!user.IsActive)
        {
            ViewBag.Error = "Tài khoản của bạn đã bị vô hiệu hóa. Vui lòng liên hệ quản trị viên.";
            ViewBag.SelectedRole = selectedRole;
            return isManagementFlow ? View("LoginAdmin") : View("Login");
        }

        // Validate Role restrictions based on flow
        if (isManagementFlow)
        {
            if (user.Role != "Admin" && user.Role != "StoreManager")
            {
                ViewBag.Error = "Trang này chỉ dành riêng cho Admin và Store Manager đăng nhập.";
                ViewBag.SelectedRole = selectedRole;
                return View("LoginAdmin");
            }
        }

        // If selectedRole is supplied, verify role matches
        if (!string.IsNullOrEmpty(selectedRole) && !user.Role.Equals(selectedRole, StringComparison.OrdinalIgnoreCase))
        {
            ViewBag.Error = $"Tài khoản '{username}' thuộc vai trò {user.Role}, không phải {selectedRole}.";
            ViewBag.SelectedRole = selectedRole;
            return isManagementFlow ? View("LoginAdmin") : View("Login");
        }

        // Successful Login - Reset failed counters
        user.FailedLoginCount = 0;
        user.LockoutEnd = null;
        await _db.SaveChangesAsync();

        // Create Claims & Cookie Session
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name,           user.Username),
            new(ClaimTypes.Role,           user.Role),
            new(ClaimTypes.Email,          user.Email),
            new("FullName",                user.FullName ?? user.Username)
        };

        var identity  = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

        return RedirectByRole(user.Role);
    }

    // ── GET Register ─────────────────────────────────────────────
    [HttpGet]
    public IActionResult Register() => View();

    // ── POST Register ────────────────────────────────────────────
    [HttpPost]
    public async Task<IActionResult> Register(string username, string email, string fullName, string phoneNumber, string address, string password, string confirmPassword)
    {
        if (string.IsNullOrWhiteSpace(username) || username.Length < 4)
        { ViewBag.Error = "Tên đăng nhập phải có ít nhất 4 ký tự."; return View(); }

        if (string.IsNullOrWhiteSpace(email) || !email.Contains("@"))
        { ViewBag.Error = "Email không hợp lệ."; return View(); }

        // BR-014: Password Complexity Validation
        var passCheck = _brService.ValidatePasswordComplexity(password);
        if (!passCheck.IsValid)
        { ViewBag.Error = passCheck.Message; return View(); }

        if (password != confirmPassword)
        { ViewBag.Error = "Mật khẩu xác nhận không khớp."; return View(); }

        if (await _db.AppUsers.AnyAsync(u => u.Username == username || u.Email == email))
        { ViewBag.Error = "Tên đăng nhập hoặc Email đã tồn tại trong hệ thống."; return View(); }

        _db.AppUsers.Add(new AppUser
        {
            Username     = username,
            Email        = email,
            FullName     = fullName,
            PhoneNumber  = phoneNumber,
            Address      = address,
            PasswordHash = BC.HashPassword(password),
            Role         = "Customer",
            IsActive     = true,
            CreatedAt    = DateTime.Now
        });
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Tạo tài khoản '{username}' thành công! Vui lòng đăng nhập.";
        return RedirectToAction(nameof(Login));
    }

    // ── Profile View & Edit ──────────────────────────────────────
    [Authorize]
    public async Task<IActionResult> Profile()
    {
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var user = await _db.AppUsers.FindAsync(userId);
        if (user == null) return NotFound();
        return View(user);
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> UpdateProfile(string fullName, string phoneNumber, string address)
    {
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var user = await _db.AppUsers.FindAsync(userId);
        if (user == null) return NotFound();

        user.FullName = fullName;
        user.PhoneNumber = phoneNumber;
        user.Address = address;
        await _db.SaveChangesAsync();

        TempData["Success"] = "Cập nhật thông tin cá nhân thành công!";
        return RedirectToAction(nameof(Profile));
    }

    // ── POST Logout ──────────────────────────────────────────────
    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    // ── GET ChangePassword ───────────────────────────────────────
    [Authorize]
    [HttpGet]
    public IActionResult ChangePassword() => View();

    // ── POST ChangePassword ──────────────────────────────────────
    [Authorize]
    [HttpPost]
    public async Task<IActionResult> ChangePassword(string oldPassword, string newPassword, string confirmPassword)
    {
        if (newPassword != confirmPassword)
        { ViewBag.Error = "Mật khẩu mới không khớp."; return View(); }

        // BR-014 Check
        var passCheck = _brService.ValidatePasswordComplexity(newPassword);
        if (!passCheck.IsValid)
        { ViewBag.Error = passCheck.Message; return View(); }

        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var user   = await _db.AppUsers.FindAsync(userId);
        if (user == null) return Unauthorized();

        if (!BC.Verify(oldPassword, user.PasswordHash))
        { ViewBag.Error = "Mật khẩu cũ không chính xác."; return View(); }

        user.PasswordHash = BC.HashPassword(newPassword);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Đổi mật khẩu thành công!";
        return RedirectByRole();
    }

    public IActionResult AccessDenied() => View();

    // Helper: Redirect according to role
    private IActionResult RedirectByRole(string? role = null)
    {
        role ??= User.FindFirst(ClaimTypes.Role)?.Value;
        return role switch
        {
            "Admin" => RedirectToAction("Dashboard", "Admin"),
            "StoreManager" => RedirectToAction("PendingOrders", "StoreManager"),
            "Kitchen" => RedirectToAction("Queue", "Kitchen"),
            "Shipper" => RedirectToAction("Tasks", "Shipper"),
            _ => RedirectToAction("Products", "User")
        };
    }
}
