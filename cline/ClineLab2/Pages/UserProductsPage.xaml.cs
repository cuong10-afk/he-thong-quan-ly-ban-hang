using ClineLab2.Services;
using ClineLab2.Windows;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ClineLab2.Pages
{
    public partial class UserProductsPage : Page
    {
        private int _page = 1;
        private const int PageSize = 15;
        private int _totalPages = 1;
        private int? _selectedCategoryId;
        private List<ProductItem> _allProducts = new();

        public UserProductsPage()
        {
            InitializeComponent();
            TxtSearch.Text = "Tìm tên sản phẩm...";
            TxtSearch.Foreground = System.Windows.Media.Brushes.Gray;
            Loaded += async (_, _) =>
            {
                await LoadCategories();
                await LoadProducts();
            };
        }

        private async Task LoadCategories()
        {
            try
            {
                var cats = await ApiService.Get<List<CategoryItem>>("api/categories");
                if (cats == null) return;
                CmbCategory.Items.Clear();
                CmbCategory.Items.Add(new ComboBoxItem { Content = "Tất cả danh mục", Tag = (int?)null });
                foreach (var c in cats)
                    CmbCategory.Items.Add(new ComboBoxItem { Content = c.CategoryName, Tag = c.CategoryId });
                CmbCategory.SelectedIndex = 0;
            }
            catch { }
        }

        private async Task LoadProducts()
        {
            try
            {
                var search = TxtSearch.Text == "Tìm tên sản phẩm..." ? "" : TxtSearch.Text.Trim();
                var url = $"api/products?page={_page}&pageSize={PageSize}&search={search}";
                if (_selectedCategoryId.HasValue)
                    url += $"&categoryId={_selectedCategoryId.Value}";

                var result = await ApiService.Get<PagedProducts>(url);
                if (result == null) return;

                _totalPages = (int)Math.Ceiling((double)result.Total / PageSize);
                if (_totalPages < 1) _totalPages = 1;
                TxtPage.Text = $"Trang {_page}/{_totalPages}  ({result.Total} sản phẩm)";
                BtnPrev.IsEnabled = _page > 1;
                BtnNext.IsEnabled = _page < _totalPages;

                _allProducts = result.Items;
                DgProducts.ItemsSource = result.Items.Select(p => new
                {
                    p.ProductId, p.ProductName,
                    CategoryName = p.CategoryName ?? "—",
                    PriceFormatted = p.UnitPrice.HasValue
                        ? p.UnitPrice.Value.ToString("C2", System.Globalization.CultureInfo.GetCultureInfo("en-US")) : "—",
                    p.UnitsInStock,
                    p.UnitPrice
                }).ToList();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi tải sản phẩm: " + ex.Message);
            }
        }

        private void BtnDetail_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn) return;
            var productId = (int)btn.Tag;
            var product = _allProducts.FirstOrDefault(p => p.ProductId == productId);
            if (product == null) return;
            ShowDetail(product);
        }

        private void DgProducts_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            dynamic? item = DgProducts.SelectedItem;
            if (item == null) return;
            var product = _allProducts.FirstOrDefault(p => p.ProductId == (int)item.ProductId);
            if (product != null) ShowDetail(product);
        }

        private void ShowDetail(ProductItem p)
        {
            var win = new Window
            {
                Title = $"Chi tiết — {p.ProductName}",
                Width = 440, Height = 380,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = Window.GetWindow(this),
                Background = System.Windows.Media.Color.FromRgb(0x1A, 0x1A, 0x2E)
                    .Let(c => new System.Windows.Media.SolidColorBrush(c)),
                ResizeMode = ResizeMode.NoResize
            };

            var grid = new Grid { Margin = new Thickness(30) };
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var title = new TextBlock
            {
                Text = p.ProductName, FontSize = 20, FontWeight = FontWeights.Bold,
                Foreground = System.Windows.Media.Brushes.White,
                TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 16)
            };
            Grid.SetRow(title, 0);

            var info = new StackPanel();
            void AddRow(string label, string val)
            {
                var sp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
                sp.Children.Add(new TextBlock { Text = label, Foreground = System.Windows.Media.Brushes.Gray, Width = 140, FontSize = 13 });
                sp.Children.Add(new TextBlock { Text = val, Foreground = System.Windows.Media.Brushes.White, FontSize = 13 });
                info.Children.Add(sp);
            }
            AddRow("Danh mục:", p.CategoryName ?? "—");
            AddRow("Nhà cung cấp:", p.SupplierName ?? "—");
            AddRow("Đóng gói:", p.QuantityPerUnit ?? "—");
            AddRow("Đơn giá:", p.UnitPrice.HasValue ? p.UnitPrice.Value.ToString("C2", System.Globalization.CultureInfo.GetCultureInfo("en-US")) : "—");
            AddRow("Tồn kho:", p.UnitsInStock?.ToString() ?? "—");
            AddRow("Trạng thái:", p.Discontinued ? "Ngừng kinh doanh" : "Đang bán");
            Grid.SetRow(info, 1);

            var btnPanel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) };
            var btnAdd = new Button
            {
                Content = "🛒 Thêm vào giỏ hàng",
                Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x63, 0x66, 0xF1)),
                Foreground = System.Windows.Media.Brushes.White,
                BorderThickness = new Thickness(0),
                Padding = new Thickness(16, 10, 16, 10),
                Cursor = Cursors.Hand,
                FontSize = 14
            };
            btnAdd.Click += (_, _) =>
            {
                if (p.UnitPrice.HasValue)
                {
                    CartService.Add(p.ProductId, p.ProductName, p.UnitPrice.Value);
                    if (Window.GetWindow(this) is UserMainWindow mainWin)
                        mainWin.UpdateCartBadge(CartService.TotalItems);
                    MessageBox.Show($"Đã thêm \"{p.ProductName}\" vào giỏ hàng!", "Thành công",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                win.Close();
            };
            btnPanel.Children.Add(btnAdd);
            Grid.SetRow(btnPanel, 2);

            grid.Children.Add(title);
            grid.Children.Add(info);
            grid.Children.Add(btnPanel);
            win.Content = grid;
            win.ShowDialog();
        }

        private void BtnAddToCart_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn) return;
            var productId = (int)btn.Tag;
            var product = _allProducts.FirstOrDefault(p => p.ProductId == productId);
            if (product == null || !product.UnitPrice.HasValue) return;
            CartService.Add(product.ProductId, product.ProductName, product.UnitPrice.Value);
            if (Window.GetWindow(this) is UserMainWindow mainWin)
                mainWin.UpdateCartBadge(CartService.TotalItems);
            MessageBox.Show($"Đã thêm \"{product.ProductName}\" vào giỏ hàng!", "Thành công",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private async void CmbCategory_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (CmbCategory.SelectedItem is ComboBoxItem item)
            {
                _selectedCategoryId = item.Tag as int?;
                _page = 1;
                await LoadProducts();
            }
        }

        private async void BtnSearch_Click(object sender, RoutedEventArgs e) { _page = 1; await LoadProducts(); }
        private async void BtnPrev_Click(object sender, RoutedEventArgs e) { if (_page > 1) { _page--; await LoadProducts(); } }
        private async void BtnNext_Click(object sender, RoutedEventArgs e) { if (_page < _totalPages) { _page++; await LoadProducts(); } }

        private void TxtSearch_GotFocus(object sender, RoutedEventArgs e)
        { if (TxtSearch.Text == "Tìm tên sản phẩm...") { TxtSearch.Text = ""; TxtSearch.Foreground = System.Windows.Media.Brushes.Black; } }
        private void TxtSearch_LostFocus(object sender, RoutedEventArgs e)
        { if (string.IsNullOrWhiteSpace(TxtSearch.Text)) { TxtSearch.Text = "Tìm tên sản phẩm..."; TxtSearch.Foreground = System.Windows.Media.Brushes.Gray; } }

        private class PagedProducts { public List<ProductItem> Items { get; set; } = new(); public int Total { get; set; } }
        private class CategoryItem { public int CategoryId { get; set; } public string CategoryName { get; set; } = ""; }
    }

    internal class ProductItem
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = "";
        public string? CategoryName { get; set; }
        public string? SupplierName { get; set; }
        public string? QuantityPerUnit { get; set; }
        public decimal? UnitPrice { get; set; }
        public short? UnitsInStock { get; set; }
        public bool Discontinued { get; set; }
    }
}

// Extension để dùng .Let() cho SolidColorBrush
internal static class ObjectExtensions
{
    public static TResult Let<T, TResult>(this T self, Func<T, TResult> func) => func(self);
}
