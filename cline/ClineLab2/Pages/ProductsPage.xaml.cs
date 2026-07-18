using ClineLab2.Services;
using ClineLab2.Windows;
using System.Windows;
using System.Windows.Controls;

namespace ClineLab2.Pages
{
    public partial class ProductsPage : Page
    {
        private int _page = 1;
        private const int PageSize = 20;
        private int _totalPages = 1;
        private int? _selectedProductId;
        private bool _selectedDiscontinued;

        public ProductsPage()
        {
            InitializeComponent();
            TxtSearch.Text = "Tìm tên sản phẩm...";
            TxtSearch.Foreground = System.Windows.Media.Brushes.Gray;
            Loaded += async (_, _) => await LoadProducts();
        }

        private async System.Threading.Tasks.Task LoadProducts()
        {
            try
            {
                var search = TxtSearch.Text == "Tìm tên sản phẩm..." ? "" : TxtSearch.Text.Trim();
                var result = await ApiService.Get<PagedProducts>(
                    $"api/manage/products?page={_page}&pageSize={PageSize}&search={search}&includeDiscontinued=true");
                if (result == null) return;

                _totalPages = result.TotalPages < 1 ? 1 : result.TotalPages;
                TxtPage.Text = $"Trang {_page}/{_totalPages}  ({result.Total} sản phẩm)";
                BtnPrev.IsEnabled = _page > 1;
                BtnNext.IsEnabled = _page < _totalPages;

                DgProducts.ItemsSource = result.Items.Select(p => new
                {
                    p.ProductId, p.ProductName,
                    CategoryName = p.CategoryName ?? "—",
                    SupplierName = p.SupplierName ?? "—",
                    PriceFormatted = p.UnitPrice.HasValue ? p.UnitPrice.Value.ToString("C0", new System.Globalization.CultureInfo("en-US")) : "—",
                    p.UnitsInStock,
                    StatusText = p.Discontinued ? "Ngừng" : "Đang bán",
                    StatusColor = p.Discontinued ? "#718096" : "#38A169",
                    p.Discontinued
                }).ToList();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi: " + ex.Message, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DgProducts_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            dynamic? item = DgProducts.SelectedItem;
            if (item == null) { _selectedProductId = null; BtnEdit.IsEnabled = false; return; }
            _selectedProductId = item.ProductId;
            _selectedDiscontinued = item.Discontinued;
            BtnEdit.IsEnabled = true;
        }

        private void BtnAdd_Click(object sender, RoutedEventArgs e)
        {
            var win = new ProductEditWindow(null);
            win.Owner = Window.GetWindow(this);
            if (win.ShowDialog() == true)
                _ = LoadProducts();
        }

        private void BtnEdit_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedProductId == null) return;
            dynamic? item = DgProducts.SelectedItem;
            var win = new ProductEditWindow(_selectedProductId);
            win.Owner = Window.GetWindow(this);
            if (win.ShowDialog() == true)
                _ = LoadProducts();
        }

        private async void BtnSearch_Click(object sender, RoutedEventArgs e) { _page = 1; await LoadProducts(); }
        private async void BtnPrev_Click(object sender, RoutedEventArgs e) { if (_page > 1) { _page--; await LoadProducts(); } }
        private async void BtnNext_Click(object sender, RoutedEventArgs e) { if (_page < _totalPages) { _page++; await LoadProducts(); } }

        private void TxtSearch_GotFocus(object sender, RoutedEventArgs e)
        { if (TxtSearch.Text == "Tìm tên sản phẩm...") { TxtSearch.Text = ""; TxtSearch.Foreground = System.Windows.Media.Brushes.Black; } }
        private void TxtSearch_LostFocus(object sender, RoutedEventArgs e)
        { if (string.IsNullOrWhiteSpace(TxtSearch.Text)) { TxtSearch.Text = "Tìm tên sản phẩm..."; TxtSearch.Foreground = System.Windows.Media.Brushes.Gray; } }

        private class PagedProducts { public List<ProductItem> Items { get; set; } = new(); public int Total { get; set; } public int TotalPages { get; set; } }
        private class ProductItem { public int ProductId { get; set; } public string ProductName { get; set; } = ""; public string? CategoryName { get; set; } public string? SupplierName { get; set; } public decimal? UnitPrice { get; set; } public short? UnitsInStock { get; set; } public bool Discontinued { get; set; } }
    }
}
