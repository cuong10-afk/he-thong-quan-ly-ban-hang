using ClineLab2.Services;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ClineLab2.Pages
{
    public partial class UserOrdersPage : Page
    {
        private List<OrderItem> _orders = new();

        public UserOrdersPage()
        {
            InitializeComponent();
            Loaded += async (_, _) => await LoadOrders();
        }

        private async Task LoadOrders()
        {
            try
            {
                var result = await ApiService.Get<PagedOrders>("api/orders?pageSize=50");
                if (result == null) return;
                _orders = result.Items;
                DgOrders.ItemsSource = result.Items.Select(o => new
                {
                    o.OrderId,
                    OrderDateFormatted = o.OrderDate.HasValue
                        ? o.OrderDate.Value.ToString("dd/MM/yyyy HH:mm") : "—",
                    ShipAddress = o.ShipAddress ?? "—",
                    ShipCity = o.ShipCity ?? "—",
                    TotalFormatted = (o.Total ?? 0).ToString("C2", System.Globalization.CultureInfo.GetCultureInfo("en-US")),
                    Status = o.Status == "Shipped" ? "✓ Đã giao" : "⏳ Đang xử lý",
                    StatusBg = o.Status == "Shipped" ? "#DCFCE7" : "#FEF9C3",
                    StatusFg = o.Status == "Shipped" ? "#16A34A" : "#CA8A04",
                    ReceiveBtnVisibility = o.Status == "Processing" ? Visibility.Visible : Visibility.Collapsed,
                    o.OrderDetails
                }).ToList();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi tải đơn hàng: " + ex.Message);
            }
        }

        private void BtnDetail_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn) return;
            var orderId = (int)btn.Tag;
            ShowDetail(orderId);
        }

        private void DgOrders_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            dynamic? item = DgOrders.SelectedItem;
            if (item == null) return;
            ShowDetail((int)item.OrderId);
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
                Background = new System.Windows.Media.SolidColorBrush(
                    System.Windows.Media.Color.FromRgb(0x1A, 0x1A, 0x2E)),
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
                Text = $"Đơn hàng #{orderId}", FontSize = 20, FontWeight = FontWeights.Bold,
                Foreground = System.Windows.Media.Brushes.White, Margin = new Thickness(0, 0, 0, 12)
            };
            Grid.SetRow(title, 0);

            // Info
            var info = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
            void AddInfo(string label, string val)
            {
                var sp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
                sp.Children.Add(new TextBlock { Text = label, Foreground = System.Windows.Media.Brushes.Gray, Width = 120, FontSize = 12 });
                sp.Children.Add(new TextBlock { Text = val, Foreground = System.Windows.Media.Brushes.White, FontSize = 12 });
                info.Children.Add(sp);
            }
            AddInfo("Ngày đặt:", order.OrderDate.HasValue ? order.OrderDate.Value.ToString("dd/MM/yyyy HH:mm") : "—");
            AddInfo("Giao đến:", $"{order.ShipAddress}, {order.ShipCity}");
            AddInfo("Người nhận:", order.ShipName ?? "—");
            AddInfo("Trạng thái:", order.Status == "Shipped" ? "✅ Đã giao" : "⏳ Đang xử lý");
            Grid.SetRow(info, 1);

            // DataGrid chi tiết
            var dg = new DataGrid
            {
                AutoGenerateColumns = false,
                Background = System.Windows.Media.Brushes.Transparent,
                Foreground = System.Windows.Media.Brushes.White,
                BorderThickness = new Thickness(0),
                GridLinesVisibility = DataGridGridLinesVisibility.None,
                IsReadOnly = true,
                RowBackground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x13, 0x13, 0x1F)),
                AlternatingRowBackground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x1A, 0x1A, 0x2E))
            };
            dg.Columns.Add(new DataGridTextColumn { Header = "Sản phẩm", Binding = new System.Windows.Data.Binding("ProductName"), Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
            dg.Columns.Add(new DataGridTextColumn { Header = "Đơn giá", Binding = new System.Windows.Data.Binding("UnitPriceFormatted"), Width = new DataGridLength(100) });
            dg.Columns.Add(new DataGridTextColumn { Header = "SL", Binding = new System.Windows.Data.Binding("Quantity"), Width = new DataGridLength(60) });
            dg.Columns.Add(new DataGridTextColumn { Header = "Thành tiền", Binding = new System.Windows.Data.Binding("LineTotalFormatted"), Width = new DataGridLength(110) });
            dg.ItemsSource = (order.OrderDetails ?? new()).Select(d => new
            {
                d.ProductName,
                UnitPriceFormatted = d.UnitPrice.ToString("C2", System.Globalization.CultureInfo.GetCultureInfo("en-US")),
                d.Quantity,
                LineTotalFormatted = d.LineTotal.ToString("C2", System.Globalization.CultureInfo.GetCultureInfo("en-US"))
            }).ToList();
            Grid.SetRow(dg, 2);

            // Total
            var total = new TextBlock
            {
                Text = $"Tổng: {(order.Total ?? 0):C2}",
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

        private async void BtnReceive_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn) return;
            var orderId = (int)btn.Tag;

            var r = MessageBox.Show($"Xác nhận bạn đã nhận được đơn hàng #{orderId}?",
                "Xác nhận nhận hàng", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (r != MessageBoxResult.Yes) return;

            try
            {
                var ok = await ApiService.Put($"api/orders/{orderId}/receive", new { });
                if (ok)
                {
                    MessageBox.Show("Xác nhận đã nhận hàng thành công!", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
                    await LoadOrders();
                }
                else
                {
                    MessageBox.Show("Có lỗi xảy ra khi xác nhận.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi kết nối: " + ex.Message, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private class PagedOrders { public List<OrderItem> Items { get; set; } = new(); }
        private class OrderItem
        {
            public int OrderId { get; set; }
            public DateTime? OrderDate { get; set; }
            public string? ShipName { get; set; }
            public string? ShipAddress { get; set; }
            public string? ShipCity { get; set; }
            public string? Status { get; set; }
            public decimal? Total { get; set; }
            public List<OrderDetailItem>? OrderDetails { get; set; }
        }
        private class OrderDetailItem
        {
            public string ProductName { get; set; } = "";
            public decimal UnitPrice { get; set; }
            public int Quantity { get; set; }
            public decimal LineTotal { get; set; }
        }
    }
}
