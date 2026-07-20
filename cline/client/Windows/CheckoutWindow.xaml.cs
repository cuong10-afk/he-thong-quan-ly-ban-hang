using ClineLab2.Services;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

namespace ClineLab2.Windows
{
    public partial class CheckoutWindow : Window
    {
        public bool OrderPlaced { get; private set; } = false;

        public CheckoutWindow()
        {
            InitializeComponent();
            var selectedItems = CartService.Items.Where(i => i.IsSelected).ToList();
            OrderSummaryList.ItemsSource = selectedItems.Select(i => new TextBlock
            {
                Text = $"{i.ProductName}  ×{i.Quantity}  →  {i.LineTotalFormatted}",
                Foreground = System.Windows.Media.Brushes.SlateGray,
                FontSize = 12, Margin = new Thickness(0, 2, 0, 2)
            }).ToList();
            decimal selectedTotal = selectedItems.Sum(i => i.UnitPrice * i.Quantity);
            TxtTotalAmount.Text = selectedTotal.ToString("C2",
                System.Globalization.CultureInfo.GetCultureInfo("en-US"));
        }

        private async void BtnConfirm_Click(object sender, RoutedEventArgs e)
        {
            var shipName    = TxtShipName.Text.Trim();
            var shipAddress = TxtShipAddress.Text.Trim();
            var shipCity    = TxtShipCity.Text.Trim();
            var shipCountry = TxtShipCountry.Text.Trim();

            if (string.IsNullOrEmpty(shipName) || string.IsNullOrEmpty(shipAddress) || string.IsNullOrEmpty(shipCity))
            {
                ShowError("Vui lòng điền đầy đủ thông tin bắt buộc (*)");
                return;
            }

            BtnConfirm.IsEnabled = false;
            BtnConfirm.Content = "Đang xử lý...";
            ErrorBorder.Visibility = Visibility.Collapsed;

            try
            {
                var payload = new
                {
                    shipName, shipAddress, shipCity,
                    shipCountry = string.IsNullOrEmpty(shipCountry) ? "Vietnam" : shipCountry,
                    freight = 0, shipVia = 1,
                    items = CartService.Items.Where(i => i.IsSelected).Select(i => new
                    {
                        productId = i.ProductId,
                        quantity  = i.Quantity,
                        discount  = 0f
                    }).ToList()
                };

                using var http = new HttpClient();
                http.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", ApiService.Token);

                var resp = await http.PostAsJsonAsync("http://localhost:5000/api/orders", payload);
                var body = await resp.Content.ReadAsStringAsync();

                if (resp.IsSuccessStatusCode)
                {
                    var data = JsonDocument.Parse(body).RootElement;
                    var orderId = data.TryGetProperty("orderId", out var oid) ? oid.GetInt32() : 0;
                    
                    // Remove only purchased items from Cart
                    var purchased = CartService.Items.Where(i => i.IsSelected).ToList();
                    foreach (var item in purchased)
                    {
                        CartService.Remove(item.ProductId);
                    }

                    OrderPlaced = true;
                    DialogResult = true;
                    MessageBox.Show($"🎉 Đặt hàng thành công!\nMã đơn: #{orderId}",
                        "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
                    Close();
                }
                else
                {
                    var err = JsonDocument.Parse(body).RootElement;
                    var msg = err.TryGetProperty("message", out var m) ? m.GetString() : body;
                    ShowError("Lỗi: " + msg);
                    BtnConfirm.IsEnabled = true;
                    BtnConfirm.Content = "✅  Xác nhận đặt hàng";
                }
            }
            catch (Exception ex)
            {
                ShowError("Không kết nối được server: " + ex.Message);
                BtnConfirm.IsEnabled = true;
                BtnConfirm.Content = "✅  Xác nhận đặt hàng";
            }
        }

        private void ShowError(string msg)
        {
            TxtError.Text = msg;
            ErrorBorder.Visibility = Visibility.Visible;
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
