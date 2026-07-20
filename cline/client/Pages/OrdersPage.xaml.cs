using ClineLab2.Services;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

namespace ClineLab2.Pages
{
    public partial class OrdersPage : Page
    {
        private int _page = 1;
        private const int PageSize = 15;
        private int _totalPages = 1;
        private int? _selectedOrderId;

        public OrdersPage()
        {
            InitializeComponent();
            TxtSearch.Text = "Tìm theo OrderId, khách hàng...";
            TxtSearch.Foreground = System.Windows.Media.Brushes.Gray;
            Loaded += async (_, _) => await LoadOrders();
        }

        private async System.Threading.Tasks.Task LoadOrders()
        {
            try
            {
                var search = TxtSearch.Text == "Tìm theo OrderId, khách hàng..." ? "" : TxtSearch.Text.Trim();
                var status = (CmbStatus.SelectedItem as ComboBoxItem)?.Content?.ToString();
                if (status == "Tất cả") status = "";

                var url = $"api/manage/orders?page={_page}&pageSize={PageSize}&search={search}&status={status}";
                var result = await ApiService.Get<PagedOrders>(url);
                if (result == null) return;

                _totalPages = result.TotalPages < 1 ? 1 : result.TotalPages;
                TxtPage.Text = $"Trang {_page}/{_totalPages}  ({result.Total} đơn)";
                BtnPrev.IsEnabled = _page > 1;
                BtnNext.IsEnabled = _page < _totalPages;

                DgOrders.ItemsSource = result.Items.Select(o => new
                {
                    o.OrderId,
                    CustomerName = o.CustomerName ?? o.CustomerId ?? "—",
                    OrderDateStr = o.OrderDate.HasValue ? o.OrderDate.Value.ToString("dd/MM/yyyy") : "—",
                    ShippedDateStr = o.ShippedDate.HasValue ? o.ShippedDate.Value.ToString("dd/MM/yyyy") : "Chưa giao",
                    TotalFormatted = o.Total.ToString("C0", new System.Globalization.CultureInfo("en-US")),
                    Status = o.Status == "Shipped" ? "✓ Đã giao" : "⏳ Xử lý",
                    StatusBg = o.Status == "Shipped" ? "#DCFCE7" : "#FEF9C3",
                    StatusFg = o.Status == "Shipped" ? "#16A34A" : "#CA8A04",
                    Raw = o
                }).ToList();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi tải đơn hàng: " + ex.Message, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DgOrders_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            dynamic? item = DgOrders.SelectedItem;
            if (item == null) { BtnShip.IsEnabled = false; return; }

            _selectedOrderId = item.OrderId;
            // Chỉ cho ship nếu đang Processing
            BtnShip.IsEnabled = item.Raw.Status == "Processing";
        }

        private async void BtnShip_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedOrderId == null) return;
            var r = MessageBox.Show($"Xác nhận đánh dấu đơn #{_selectedOrderId} đã giao?",
                "Xác nhận", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (r != MessageBoxResult.Yes) return;

            var ok = await ApiService.Put($"api/manage/orders/{_selectedOrderId}/ship", new { });
            if (ok)
            {
                MessageBox.Show("Đã cập nhật trạng thái giao hàng!", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
                BtnShip.IsEnabled = false;
                await LoadOrders();
            }
            else
                MessageBox.Show("Cập nhật thất bại!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
        }

        private async void BtnSearch_Click(object sender, RoutedEventArgs e)
        { _page = 1; await LoadOrders(); }

        private async void Filter_Changed(object sender, SelectionChangedEventArgs e)
        { _page = 1; await LoadOrders(); }

        private async void BtnPrev_Click(object sender, RoutedEventArgs e)
        { if (_page > 1) { _page--; await LoadOrders(); } }

        private async void BtnNext_Click(object sender, RoutedEventArgs e)
        { if (_page < _totalPages) { _page++; await LoadOrders(); } }

        private void TxtSearch_GotFocus(object sender, RoutedEventArgs e)
        {
            if (TxtSearch.Text == "Tìm theo OrderId, khách hàng...")
            { TxtSearch.Text = ""; TxtSearch.Foreground = System.Windows.Media.Brushes.Black; }
        }
        private void TxtSearch_LostFocus(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtSearch.Text))
            { TxtSearch.Text = "Tìm theo OrderId, khách hàng..."; TxtSearch.Foreground = System.Windows.Media.Brushes.Gray; }
        }

        // DTOs
        private class PagedOrders { public List<OrderItem> Items { get; set; } = new(); public int Total { get; set; } public int TotalPages { get; set; } }
        private class OrderItem
        {
            public int OrderId { get; set; }
            public string? CustomerId { get; set; }
            public string? CustomerName { get; set; }
            public DateTime? OrderDate { get; set; }
            public DateTime? ShippedDate { get; set; }
            public decimal Total { get; set; }
            public string Status { get; set; } = "";
        }
    }
}
