using Microsoft.EntityFrameworkCore;
using NorthwindMVC.Models;
using BC = BCrypt.Net.BCrypt;

public static class DataSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<NorthwindContext>();

        // Ensure database schema is migrated / altered for new columns and tables
        await EnsureDatabaseSchemaUpToDateAsync(db);

        // Seed Admin
        if (!await db.AppUsers.AnyAsync(u => u.Username == "admin"))
        {
            db.AppUsers.Add(new AppUser
            {
                Username     = "admin",
                Email        = "admin@northwind.com",
                PasswordHash = BC.HashPassword("Admin@123"),
                Role         = "Admin",
                FullName     = "Administrator",
                IsActive     = true,
                CreatedAt    = DateTime.Now
            });
        }

        // Seed Store Manager
        if (!await db.AppUsers.AnyAsync(u => u.Username == "manager"))
        {
            db.AppUsers.Add(new AppUser
            {
                Username     = "manager",
                Email        = "manager@fastfood.com",
                PasswordHash = BC.HashPassword("Manager@123"),
                Role         = "StoreManager",
                FullName     = "Store Manager Vũ Hồng Hải",
                IsActive     = true,
                CreatedAt    = DateTime.Now
            });
        }

        // Seed Kitchen Staff
        if (!await db.AppUsers.AnyAsync(u => u.Username == "kitchen"))
        {
            db.AppUsers.Add(new AppUser
            {
                Username     = "kitchen",
                Email        = "kitchen@fastfood.com",
                PasswordHash = BC.HashPassword("Kitchen@123"),
                Role         = "Kitchen",
                FullName     = "Bếp Trưởng Nguyễn Mạnh Cường",
                IsActive     = true,
                CreatedAt    = DateTime.Now
            });
        }

        // Seed In-House Shippers
        if (!await db.AppUsers.AnyAsync(u => u.Username == "shipper1"))
        {
            db.AppUsers.Add(new AppUser
            {
                Username     = "shipper1",
                Email        = "shipper1@fastfood.com",
                PasswordHash = BC.HashPassword("Shipper@123"),
                Role         = "Shipper",
                FullName     = "Shipper Nguyễn Trường An",
                PhoneNumber  = "0919169211",
                IsActive     = true,
                IsOnline     = true,
                CurrentLoad  = 0,
                CreatedAt    = DateTime.Now
            });
        }

        if (!await db.AppUsers.AnyAsync(u => u.Username == "shipper2"))
        {
            db.AppUsers.Add(new AppUser
            {
                Username     = "shipper2",
                Email        = "shipper2@fastfood.com",
                PasswordHash = BC.HashPassword("Shipper@123"),
                Role         = "Shipper",
                FullName     = "Shipper Nguyễn Bá Sơn",
                PhoneNumber  = "0961934104",
                IsActive     = true,
                IsOnline     = true,
                CurrentLoad  = 0,
                CreatedAt    = DateTime.Now
            });
        }

        // Seed Customer
        if (!await db.AppUsers.AnyAsync(u => u.Username == "customer1"))
        {
            db.AppUsers.Add(new AppUser
            {
                Username     = "customer1",
                Email        = "customer1@gmail.com",
                PasswordHash = BC.HashPassword("Customer@123"),
                Role         = "Customer",
                FullName     = "Khách Hàng Trịnh Văn Nam",
                PhoneNumber  = "0987654321",
                Address      = "123 Đường Cầu Giấy, Hà Nội",
                IsActive     = true,
                CreatedAt    = DateTime.Now
            });
        }

        await db.SaveChangesAsync();
        Console.WriteLine("✅ Seeded default accounts for Admin, StoreManager, Kitchen, Shipper, Customer.");
    }

    private static async Task EnsureDatabaseSchemaUpToDateAsync(NorthwindContext db)
    {
        try
        {
            // 1. Create AppUsers table if it doesn't exist
            await db.Database.ExecuteSqlRawAsync(@"
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'AppUsers')
                BEGIN
                    CREATE TABLE AppUsers (
                        Id INT IDENTITY(1,1) PRIMARY KEY,
                        Username NVARCHAR(100) NOT NULL,
                        Email NVARCHAR(100) NOT NULL,
                        PasswordHash NVARCHAR(MAX) NOT NULL,
                        Role NVARCHAR(50) NOT NULL DEFAULT 'Customer',
                        CustomerId NVARCHAR(10) NULL,
                        FullName NVARCHAR(MAX) NULL,
                        PhoneNumber NVARCHAR(50) NULL,
                        Address NVARCHAR(MAX) NULL,
                        CreatedAt DATETIME2 NOT NULL DEFAULT GETDATE(),
                        IsActive BIT NOT NULL DEFAULT 1,
                        FailedLoginCount INT NOT NULL DEFAULT 0,
                        LockoutEnd DATETIME2 NULL,
                        IsOnline BIT NOT NULL DEFAULT 0,
                        CurrentLoad INT NOT NULL DEFAULT 0
                    );
                END
            ");

            // 2. Add missing columns to AppUsers if table existed previously
            await db.Database.ExecuteSqlRawAsync(@"
                IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('AppUsers') AND name = 'FullName')
                    ALTER TABLE AppUsers ADD FullName NVARCHAR(MAX) NULL;

                IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('AppUsers') AND name = 'PhoneNumber')
                    ALTER TABLE AppUsers ADD PhoneNumber NVARCHAR(50) NULL;

                IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('AppUsers') AND name = 'Address')
                    ALTER TABLE AppUsers ADD Address NVARCHAR(MAX) NULL;

                IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('AppUsers') AND name = 'FailedLoginCount')
                    ALTER TABLE AppUsers ADD FailedLoginCount INT NOT NULL DEFAULT 0;

                IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('AppUsers') AND name = 'LockoutEnd')
                    ALTER TABLE AppUsers ADD LockoutEnd DATETIME2 NULL;

                IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('AppUsers') AND name = 'IsOnline')
                    ALTER TABLE AppUsers ADD IsOnline BIT NOT NULL DEFAULT 0;

                IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('AppUsers') AND name = 'CurrentLoad')
                    ALTER TABLE AppUsers ADD CurrentLoad INT NOT NULL DEFAULT 0;
            ");

            // 3. Add missing columns to Orders table
            await db.Database.ExecuteSqlRawAsync(@"
                IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Orders') AND name = 'Status')
                    ALTER TABLE Orders ADD Status NVARCHAR(50) NOT NULL DEFAULT 'Pending';

                IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Orders') AND name = 'PaymentMethod')
                    ALTER TABLE Orders ADD PaymentMethod NVARCHAR(50) NOT NULL DEFAULT 'COD';

                IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Orders') AND name = 'PaymentStatus')
                    ALTER TABLE Orders ADD PaymentStatus NVARCHAR(50) NOT NULL DEFAULT 'PENDING';

                IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Orders') AND name = 'RecipientName')
                    ALTER TABLE Orders ADD RecipientName NVARCHAR(MAX) NULL;

                IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Orders') AND name = 'RecipientPhone')
                    ALTER TABLE Orders ADD RecipientPhone NVARCHAR(50) NULL;

                IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Orders') AND name = 'DeliveryAddress')
                    ALTER TABLE Orders ADD DeliveryAddress NVARCHAR(MAX) NULL;

                IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Orders') AND name = 'ShippingFee')
                    ALTER TABLE Orders ADD ShippingFee DECIMAL(18,2) NOT NULL DEFAULT 15000;

                IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Orders') AND name = 'ShipperId')
                    ALTER TABLE Orders ADD ShipperId INT NULL;

                IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Orders') AND name = 'DeliveryType')
                    ALTER TABLE Orders ADD DeliveryType NVARCHAR(50) NULL;

                IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Orders') AND name = 'ExternalCourierInfo')
                    ALTER TABLE Orders ADD ExternalCourierInfo NVARCHAR(MAX) NULL;

                IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Orders') AND name = 'RejectReason')
                    ALTER TABLE Orders ADD RejectReason NVARCHAR(MAX) NULL;

                IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Orders') AND name = 'DeliveryIssueReason')
                    ALTER TABLE Orders ADD DeliveryIssueReason NVARCHAR(MAX) NULL;
            ");

            // 4. Create OrderStatusLogs table
            await db.Database.ExecuteSqlRawAsync(@"
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'OrderStatusLogs')
                BEGIN
                    CREATE TABLE OrderStatusLogs (
                        LogId INT IDENTITY(1,1) PRIMARY KEY,
                        OrderId INT NOT NULL,
                        PreviousStatus NVARCHAR(50) NOT NULL,
                        NewStatus NVARCHAR(50) NOT NULL,
                        ChangedBy NVARCHAR(100) NOT NULL,
                        Reason NVARCHAR(MAX) NULL,
                        CreatedAt DATETIME2 NOT NULL DEFAULT GETDATE()
                    );
                END
            ");

            // 5. Create UserStatistics table
            await db.Database.ExecuteSqlRawAsync(@"
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'UserStatistics')
                BEGIN
                    CREATE TABLE UserStatistics (
                        Id INT IDENTITY(1,1) PRIMARY KEY,
                        UserId INT NULL,
                        PhoneNumber NVARCHAR(50) NULL,
                        TotalOrders INT NOT NULL DEFAULT 0,
                        CancelledOrders INT NOT NULL DEFAULT 0,
                        FailedCodCount INT NOT NULL DEFAULT 0,
                        CodBlockedUntil DATETIME2 NULL,
                        UpdatedAt DATETIME2 NOT NULL DEFAULT GETDATE()
                    );
                END
            ");

            // 6. Create UserPenaltyLogs table
            await db.Database.ExecuteSqlRawAsync(@"
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'UserPenaltyLogs')
                BEGIN
                    CREATE TABLE UserPenaltyLogs (
                        LogId INT IDENTITY(1,1) PRIMARY KEY,
                        UserId INT NULL,
                        PhoneNumber NVARCHAR(50) NULL,
                        OrderId INT NOT NULL,
                        Reason NVARCHAR(MAX) NOT NULL,
                        CreatedAt DATETIME2 NOT NULL DEFAULT GETDATE()
                    );
                END
            ");

            // 7. Create Payments table
            await db.Database.ExecuteSqlRawAsync(@"
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Payments')
                BEGIN
                    CREATE TABLE Payments (
                        PaymentId INT IDENTITY(1,1) PRIMARY KEY,
                        OrderId INT NOT NULL,
                        PaymentMethod NVARCHAR(50) NOT NULL,
                        TransactionRef NVARCHAR(100) NOT NULL,
                        Amount DECIMAL(18,2) NOT NULL,
                        PaymentStatus NVARCHAR(50) NOT NULL,
                        CreatedAt DATETIME2 NOT NULL DEFAULT GETDATE(),
                        UpdatedAt DATETIME2 NULL
                    );
                END
            ");

            // 8. Create ProductReviews table
            await db.Database.ExecuteSqlRawAsync(@"
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'ProductReviews')
                BEGIN
                    CREATE TABLE ProductReviews (
                        ReviewId INT IDENTITY(1,1) PRIMARY KEY,
                        UserId INT NOT NULL,
                        ProductId INT NOT NULL,
                        OrderId INT NOT NULL,
                        Rating INT NOT NULL,
                        Comment NVARCHAR(MAX) NULL,
                        CreatedAt DATETIME2 NOT NULL DEFAULT GETDATE()
                    );
                END
            ");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"⚠️ Schema Migration Notice: {ex.Message}");
        }
    }
}
