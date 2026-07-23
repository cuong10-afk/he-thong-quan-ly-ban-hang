using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using NorthwindMVC.Models;
using NorthwindMVC.Services;

var builder = WebApplication.CreateBuilder(args);

// ── Database ────────────────────────────────────────────────
builder.Services.AddDbContext<NorthwindContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DB")));

// ── Fast Food Online Custom Services ────────────────────────
builder.Services.AddScoped<BusinessRulesService>();
builder.Services.AddScoped<VnPayService>();

// ── Cookie Authentication ───────────────────────────────────
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.None; // dev only
    });

builder.Services.AddAuthorization();

// ── Session ─────────────────────────────────────────────────
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(2);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// ── MVC ──────────────────────────────────────────────────────
builder.Services.AddControllersWithViews();

var app = builder.Build();

// ── Middleware Pipeline ──────────────────────────────────────
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

// Route cho đường dẫn gõ trực tiếp localhost:XXXX/loginAdmin
app.MapControllerRoute(
    name: "loginAdmin",
    pattern: "loginAdmin",
    defaults: new { controller = "Account", action = "LoginAdmin" });

// Mặc định chuyển hướng tới trang Đăng nhập / Trang chủ
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Account}/{action=Login}/{id?}");

// Seed dữ liệu mẫu cho các Vai trò (Admin, StoreManager, Kitchen, Shipper, Customer)
await DataSeeder.SeedAsync(app.Services);

app.Run();
