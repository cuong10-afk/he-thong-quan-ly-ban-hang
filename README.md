# Hệ Thống Quản Lý Bán Hàng

Ứng dụng quản lý bán hàng online dựa trên cơ sở dữ liệu **Northwind**, xây dựng theo kiến trúc **Client-Server**.

## 🏗️ Kiến Trúc

```
[WPF Client] ──HTTP + JWT──▶ [ASP.NET Core API] ──EF Core──▶ [SQL Server / Northwind DB]
```

## 📂 Cấu Trúc Dự Án

```
project/
├── lab2/
│   └── Sever/              # ASP.NET Core Web API (Backend)
│       ├── Controllers/    # Auth, Orders, Products, Manage
│       ├── Models/         # Northwind EF Core models
│       ├── DTOs/           # Data Transfer Objects
│       └── Program.cs
└── cline/
    └── ClineLab2/          # WPF Desktop App (Client)
        ├── Pages/          # Dashboard, Orders, Products, Customers, Employees...
        ├── Services/       # ApiService, CartService
        └── MainWindow.xaml
```

## 🚀 Công Nghệ

| Thành phần | Công nghệ |
|---|---|
| Backend | ASP.NET Core Web API (.NET 8) |
| ORM | Entity Framework Core |
| Database | SQL Server (Northwind) |
| Authentication | JWT Bearer Token + BCrypt |
| Client | WPF (.NET), XAML |
| API Docs | Swagger / OpenAPI |

## 👥 Phân Quyền

- **User**: Xem sản phẩm, thêm vào giỏ, đặt hàng, xem / hủy đơn hàng
- **Admin**: Quản lý đơn hàng, sản phẩm (CRUD), khách hàng, nhân viên, xem thống kê doanh thu

## ⚙️ Cài Đặt & Chạy

### Backend (API Server)
```bash
cd lab2/Sever
# Cập nhật connection string trong appsettings.json
dotnet run
# Swagger UI: https://localhost:{port}/swagger
```

### Client (WPF)
```bash
cd cline/ClineLab2
dotnet run
```

## 🔑 Tài Khoản Mặc Định

Sau khi chạy server, tài khoản admin sẽ được seed tự động qua `DataSeeder.cs`.
