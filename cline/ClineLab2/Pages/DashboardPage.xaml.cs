using ClineLab2.Services;
using System.Windows.Controls;

namespace ClineLab2.Pages
{
    public partial class DashboardPage : Page
    {
        public DashboardPage()
        {
            InitializeComponent();
            Loaded += async (_, _) => await LoadData();
        }

        private async System.Threading.Tasks.Task LoadData()
        {
            try
            {
                var stats = await ApiService.Get<StatsResponse>("api/manage/statistics");
                if (stats == null) return;

                TxtRevenue.Text = stats.TotalRevenue.ToString("C0", new System.Globalization.CultureInfo("en-US"));
                TxtOrders.Text = stats.TotalOrders.ToString("N0");
                TxtCustomers.Text = stats.TotalCustomers.ToString("N0");
                TxtProducts.Text = stats.TotalProducts.ToString("N0");

                DgTopProducts.ItemsSource = stats.TopProducts.Select(p => new
                {
                    p.ProductName,
                    p.TotalSold,
                    RevenueFormatted = p.Revenue.ToString("C0", new System.Globalization.CultureInfo("en-US"))
                }).ToList();

                DgMonthlySales.ItemsSource = stats.MonthlySales.Select(m => new
                {
                    MonthYear = $"{m.Month:D2}/{m.Year}",
                    m.OrderCount,
                    RevenueFormatted = m.Revenue.ToString("C0", new System.Globalization.CultureInfo("en-US"))
                }).ToList();
            }
            catch (Exception ex)
            {
                TxtRevenue.Text = "Lỗi kết nối";
                TxtOrders.Text = ex.Message.Length > 20 ? ex.Message[..20] : ex.Message;
            }
        }

        // DTO nội bộ cho Dashboard
        private class StatsResponse
        {
            public decimal TotalRevenue { get; set; }
            public int TotalOrders { get; set; }
            public int TotalCustomers { get; set; }
            public int TotalProducts { get; set; }
            public List<TopProduct> TopProducts { get; set; } = new();
            public List<MonthlySale> MonthlySales { get; set; } = new();
        }
        private class TopProduct { public int ProductId { get; set; } public string ProductName { get; set; } = ""; public int TotalSold { get; set; } public decimal Revenue { get; set; } }
        private class MonthlySale { public int Year { get; set; } public int Month { get; set; } public decimal Revenue { get; set; } public int OrderCount { get; set; } }
    }
}
