using ClineLab2.Services;
using System.Text.Json;
using System.Windows;

namespace ClineLab2.Windows
{
    public partial class ProductEditWindow : Window
    {
        private readonly int? _productId;

        public ProductEditWindow(int? productId)
        {
            InitializeComponent();
            _productId = productId;
            TxtTitle.Text = productId.HasValue ? "Sửa sản phẩm" : "Thêm sản phẩm";
            Loaded += async (_, _) => await Init();
        }

        private async System.Threading.Tasks.Task Init()
        {
            // Load categories
            try
            {
                var cats = await ApiService.Get<List<CatItem>>("api/categories");
                CmbCategory.ItemsSource = cats;
            }
            catch { }

            // Load current data if editing
            if (_productId.HasValue)
            {
                try
                {
                    var p = await ApiService.Get<ProdItem>($"api/manage/products?page=1&pageSize=1");
                    // Tìm product cụ thể
                    var prod = await ApiService.Get<ProdItem>($"api/products/{_productId}");
                    if (prod != null)
                    {
                        TxtName.Text = prod.ProductName;
                        TxtPrice.Text = prod.UnitPrice?.ToString("F2") ?? "";
                        TxtStock.Text = prod.UnitsInStock?.ToString() ?? "0";
                        TxtQtyPerUnit.Text = prod.QuantityPerUnit ?? "";
                        ChkDiscontinued.IsChecked = prod.Discontinued;
                        // Set category
                        if (prod.CategoryId.HasValue)
                            CmbCategory.SelectedValue = prod.CategoryId.Value;
                    }
                }
                catch { }
            }
        }

        private async void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtName.Text))
            { MessageBox.Show("Vui lòng nhập tên sản phẩm.", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning); return; }

            if (!decimal.TryParse(TxtPrice.Text.Replace(",", "."),
                System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out decimal price))
            { MessageBox.Show("Đơn giá không hợp lệ.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning); return; }

            short.TryParse(TxtStock.Text, out short stock);

            var body = new
            {
                productName = TxtName.Text.Trim(),
                categoryId = (CmbCategory.SelectedItem as CatItem)?.CategoryId,
                unitPrice = price,
                unitsInStock = stock,
                quantityPerUnit = TxtQtyPerUnit.Text.Trim(),
                discontinued = ChkDiscontinued.IsChecked == true
            };

            try
            {
                bool ok;
                if (_productId.HasValue)
                    ok = await ApiService.Put($"api/manage/products/{_productId}", body);
                else
                {
                    var result = await ApiService.Post<object>("api/manage/products", body);
                    ok = result != null;
                }

                if (ok)
                {
                    MessageBox.Show("Lưu thành công!", "OK", MessageBoxButton.OK, MessageBoxImage.Information);
                    DialogResult = true;
                }
                else
                    MessageBox.Show("Lưu thất bại.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi: " + ex.Message, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;

        private class CatItem { public int CategoryId { get; set; } public string CategoryName { get; set; } = ""; }
        private class ProdItem { public int ProductId { get; set; } public string ProductName { get; set; } = ""; public int? CategoryId { get; set; } public decimal? UnitPrice { get; set; } public short? UnitsInStock { get; set; } public string? QuantityPerUnit { get; set; } public bool Discontinued { get; set; } }
    }
}
