namespace Sever.DTOs;

public class CustomerDto
{
    public string CustomerId { get; set; } = null!;
    public string CompanyName { get; set; } = null!;
    public string? ContactName { get; set; }
    public string? ContactTitle { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? Country { get; set; }
    public string? Phone { get; set; }
    public int TotalOrders { get; set; }
}

public class EmployeeDto
{
    public int EmployeeId { get; set; }
    public string FullName { get; set; } = null!;
    public string? Title { get; set; }
    public string? City { get; set; }
    public string? Country { get; set; }
    public string? HomePhone { get; set; }
    public DateTime? HireDate { get; set; }
}

public class StatisticsDto
{
    public decimal TotalRevenue { get; set; }
    public int TotalOrders { get; set; }
    public int TotalCustomers { get; set; }
    public int TotalProducts { get; set; }
    public List<TopProductDto> TopProducts { get; set; } = new();
    public List<MonthlySalesDto> MonthlySales { get; set; } = new();
}

public class TopProductDto
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = null!;
    public int TotalSold { get; set; }
    public decimal Revenue { get; set; }
}

public class MonthlySalesDto
{
    public int Year { get; set; }
    public int Month { get; set; }
    public decimal Revenue { get; set; }
    public int OrderCount { get; set; }
}
