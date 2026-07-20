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
        private List<OrderItem> _orders = new();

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
                _orders = result.Items;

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
            if (item == null) return;

            _selectedOrderId = item.OrderId;
        }

        private void DgOrders_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            dynamic? item = DgOrders.SelectedItem;
            if (item == null) return;
            ShowDetail((int)item.OrderId);
        }

        private void BtnDetail_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn) return;
            var orderId = (int)btn.Tag;
            ShowDetail(orderId);
        }

        private void ShowDetail(int orderId)
        {
            var order = _orders.FirstOrDefault(o => o.OrderId == orderId);
            if (order == null) return;

            var win = new Window
            {
                Title = $"Chi tiết đơn hàng #{orderId}",
                Width = 560, Height = 480,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = Window.GetWindow(this),
                Background = System.Windows.Media.Brushes.White,
                ResizeMode = ResizeMode.NoResize
            };

            var grid = new Grid { Margin = new Thickness(24) };
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // Title
            var title = new TextBlock
            {
                Text = $"Chi tiết đơn hàng #{orderId}", FontSize = 20, FontWeight = FontWeights.Bold,
                Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x1E, 0x29, 0x3B)),
                Margin = new Thickness(0, 0, 0, 12)
            };
            Grid.SetRow(title, 0);

            // Info
            var info = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
            void AddInfo(string label, string val)
            {
                var sp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
                sp.Children.Add(new TextBlock { Text = label, Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x64, 0x74, 0x8B)), Width = 120, FontSize = 12 });
                sp.Children.Add(new TextBlock { Text = val, Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x1E, 0x29, 0x3B)), FontSize = 12, FontWeight = FontWeights.Medium });
                info.Children.Add(sp);
            }
            AddInfo("Khách hàng:", order.CustomerName ?? order.CustomerId ?? "—");
            AddInfo("Ngày đặt:", order.OrderDate.HasValue ? order.OrderDate.Value.ToString("dd/MM/yyyy HH:mm") : "—");
            AddInfo("Ngày giao:", order.ShippedDate.HasValue ? order.ShippedDate.Value.ToString("dd/MM/yyyy HH:mm") : "Chưa giao");
            AddInfo("Giao đến:", $"{order.ShipAddress ?? "—"}, {order.ShipCity ?? "—"}");
            AddInfo("Người nhận:", order.ShipName ?? "—");
            Grid.SetRow(info, 1);

            // DataGrid chi tiết
            var dg = new DataGrid
            {
                AutoGenerateColumns = false,
                Background = System.Windows.Media.Brushes.Transparent,
                Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x1E, 0x29, 0x3B)),
                BorderThickness = new Thickness(0, 1, 0, 1),
                BorderBrush = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0xE2, 0xE8, 0xF0)),
                GridLinesVisibility = DataGridGridLinesVisibility.Horizontal,
                HorizontalGridLinesBrush = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0xF1, 0xF5, 0xF9)),
                IsReadOnly = true,
                HeadersVisibility = DataGridHeadersVisibility.Column,
                RowHeight = 36
            };

            var headerStyle = new Style(typeof(System.Windows.Controls.Primitives.DataGridColumnHeader));
            headerStyle.Setters.Add(new Setter(Control.BackgroundProperty, new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0xF8, 0xFA, 0xFC))));
            headerStyle.Setters.Add(new Setter(Control.ForegroundProperty, new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x47, 0x55, 0x69))));
            headerStyle.Setters.Add(new Setter(Control.FontWeightProperty, FontWeights.SemiBold));
            headerStyle.Setters.Add(new Setter(Control.FontSizeProperty, 11.0));
            dg.ColumnHeaderStyle = headerStyle;

            dg.Columns.Add(new DataGridTextColumn { Header = "Sản phẩm", Binding = new System.Windows.Data.Binding("ProductName"), Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
            dg.Columns.Add(new DataGridTextColumn { Header = "Đơn giá", Binding = new System.Windows.Data.Binding("UnitPriceFormatted"), Width = new DataGridLength(90) });
            dg.Columns.Add(new DataGridTextColumn { Header = "SL", Binding = new System.Windows.Data.Binding("Quantity"), Width = new DataGridLength(50) });
            dg.Columns.Add(new DataGridTextColumn { Header = "Thành tiền", Binding = new System.Windows.Data.Binding("LineTotalFormatted"), Width = new DataGridLength(110) });

            dg.ItemsSource = (order.OrderDetails ?? new()).Select(d => new
            {
                d.ProductName,
                UnitPriceFormatted = d.UnitPrice.ToString("C0", new System.Globalization.CultureInfo("en-US")),
                d.Quantity,
                LineTotalFormatted = d.LineTotal.ToString("C0", new System.Globalization.CultureInfo("en-US"))
            }).ToList();
            Grid.SetRow(dg, 2);

            // Total
            var total = new TextBlock
            {
                Text = $"Tổng tiền: {order.Total.ToString("C0", new System.Globalization.CultureInfo("en-US"))}",
                FontSize = 16, FontWeight = FontWeights.Bold,
                Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x63, 0x66, 0xF1)),
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 12, 0, 0)
            };
            Grid.SetRow(total, 3);

            grid.Children.Add(title);
            grid.Children.Add(info);
            grid.Children.Add(dg);
            grid.Children.Add(total);
            win.Content = grid;
            win.ShowDialog();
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
            public string? ShipName { get; set; }
            public string? ShipAddress { get; set; }
            public string? ShipCity { get; set; }
            public List<OrderDetailItem> OrderDetails { get; set; } = new();
        }
        private class OrderDetailItem
        {
            public int ProductId { get; set; }
            public string? ProductName { get; set; }
            public decimal UnitPrice { get; set; }
            public short Quantity { get; set; }
            public float Discount { get; set; }
            public decimal LineTotal { get; set; }
        }
    }
}
