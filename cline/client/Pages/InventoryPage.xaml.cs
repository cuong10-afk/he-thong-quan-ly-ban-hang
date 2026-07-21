using ClineLab2.Services;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ClineLab2.Pages
{
    public partial class InventoryPage : Page
    {
        private int _currentPage = 1;
        private int _pageSize = 50;

        public InventoryPage()
        {
            InitializeComponent();
            dgLowStock.SelectionChanged += DgLowStock_SelectionChanged;

            Loaded += async (_, _) => await LoadInventoryProducts();
        }

        private void DgLowStock_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            BtnUpdateStock.IsEnabled = dgLowStock.SelectedItem != null;
        }

        private void TxtSearch_GotFocus(object sender, RoutedEventArgs e)
        {
            if (TxtSearch.Text == "Tìm tên sản phẩm...")
            {
                TxtSearch.Text = "";
                TxtSearch.Foreground = new SolidColorBrush(Color.FromRgb(26, 32, 44));
            }
        }

        private void TxtSearch_LostFocus(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtSearch.Text))
            {
                TxtSearch.Text = "Tìm tên sản phẩm...";
                TxtSearch.Foreground = new SolidColorBrush(Color.FromRgb(160, 174, 192));
            }
        }

        private async void BtnSearch_Click(object sender, RoutedEventArgs e)
        {
            _currentPage = 1;
            await LoadInventoryProducts();
        }

        private async void ChkLowStock_Changed(object sender, RoutedEventArgs e)
        {
            if (IsLoaded)
            {
                _currentPage = 1; 
                await LoadInventoryProducts();
            }
        }

        private async Task LoadInventoryProducts()
        {
            try
            {
                string searchObj = TxtSearch.Text == "Tìm tên sản phẩm..." ? "" : TxtSearch.Text.Trim();
                bool isLowStockOnly = ChkLowStock.IsChecked == true;


                string url = $"api/manage/inventory?page={_currentPage}&pageSize={_pageSize}&search={searchObj}&lowStockOnly={isLowStockOnly}";

                var response = await ApiService.Get<InventoryResponse>(url);
                if (response != null && response.Items != null)
                {
                    dgLowStock.ItemsSource = response.Items;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi tải dữ liệu: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void BtnUpdateStock_Click(object sender, RoutedEventArgs e)
        {
            if (dgLowStock.SelectedItem is InventoryItem selectedProduct)
            {
                string input = Microsoft.VisualBasic.Interaction.InputBox(
                    $"Nhập số lượng tồn kho mới cho sản phẩm:\n{selectedProduct.ProductName}",
                    "Cập nhật Tồn kho",
                    selectedProduct.UnitsInStock.ToString());

                if (!string.IsNullOrWhiteSpace(input) && short.TryParse(input, out short newStock))
                {
                    try
                    {
                        string updateUrl = $"api/manage/inventory/update-stock/{selectedProduct.ProductId}";

                        var success = await ApiService.Put(updateUrl, newStock);
                        if (success)
                        {
                            MessageBox.Show("Cập nhật thành công!", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
                            await LoadInventoryProducts();
                        }
                        else
                        {
                            MessageBox.Show("Cập nhật thất bại.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Lỗi kết nối: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
                else if (!string.IsNullOrWhiteSpace(input))
                {
                    MessageBox.Show("Vui lòng nhập một con số hợp lệ.", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
        }
        private class InventoryResponse
        {
            public int Total { get; set; }
            public int TotalPages { get; set; }
            public List<InventoryItem> Items { get; set; } = new List<InventoryItem>();
        }

        private class InventoryItem
        {
            public int ProductId { get; set; }
            public string ProductName { get; set; } = "";
            public string SupplierName { get; set; } = "";
            public short UnitsInStock { get; set; }
            public short ReorderLevel { get; set; }
        }
    }
}