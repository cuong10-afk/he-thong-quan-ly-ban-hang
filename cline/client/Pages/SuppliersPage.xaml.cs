using ClineLab2.Services;
using System.Windows;
using System.Windows.Controls;

namespace ClineLab2.Pages
{
    public partial class SuppliersPage : Page
    {
        private int _page = 1;
        private const int PageSize = 20;
        private int _totalPages = 1;
        private int? _selectedSupplierId;
        public SuppliersPage()
        {
            InitializeComponent();
            TxtSearch.Text = "Tìm tên công ty hoặc liên hệ...";
            TxtSearch.Foreground = System.Windows.Media.Brushes.Gray;
            Loaded += async (_, _) => await LoadSuppliers();
        }

        private async Task LoadSuppliers()
        {
            try
            {
                var search = TxtSearch.Text.StartsWith("Tìm") ? "" : TxtSearch.Text.Trim();
                var result = await ApiService.Get<PagedSuppliers>(
                    $"api/manage/suppliers?page={_page}&pageSize={PageSize}&search={search}");

                if (result == null) return;

                _totalPages = result.TotalPages < 1 ? 1 : result.TotalPages;
                TxtPage.Text = $"Trang {_page}/{_totalPages}  ({result.Total} NCC)";
                BtnPrev.IsEnabled = _page > 1;
                BtnNext.IsEnabled = _page < _totalPages;
                DgSuppliers.ItemsSource = result.Items;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi: " + ex.Message, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DgSuppliers_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            dynamic? item = DgSuppliers.SelectedItem;
            if (item == null)
            {
                _selectedSupplierId = null;
                BtnEdit.IsEnabled = false;
                BtnDelete.IsEnabled = false;
                return;
            }
            _selectedSupplierId = item.SupplierId;
            BtnEdit.IsEnabled = true;
            BtnDelete.IsEnabled = true;
        }

        // Bổ sung các nút chức năng CRUD
        private void BtnAdd_Click(object sender, RoutedEventArgs e)
        {
            var win = new ClineLab2.Windows.SupplierEditWindow(null);
            win.Owner = Window.GetWindow(this);
            if (win.ShowDialog() == true)
                _ = LoadSuppliers();
        }

        private void BtnEdit_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedSupplierId == null) return;
            var win = new ClineLab2.Windows.SupplierEditWindow(_selectedSupplierId);
            win.Owner = Window.GetWindow(this);
            if (win.ShowDialog() == true)
                _ = LoadSuppliers();
        }

        private async void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedSupplierId == null) return;

            var r = MessageBox.Show("Bạn có chắc chắn muốn xóa nhà cung cấp này?", "Xác nhận", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (r != MessageBoxResult.Yes) return;

            try
            {
                var success = await ApiService.Delete($"api/manage/suppliers/{_selectedSupplierId}");
                if (success)
                {
                    MessageBox.Show("Đã xóa nhà cung cấp thành công!");
                    await LoadSuppliers();
                }
                else
                {
                    MessageBox.Show("Không thể xóa. Nhà cung cấp có thể đang có sản phẩm.");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi kết nối: {ex.Message}");
            }
        }
        private async void BtnSearch_Click(object sender, RoutedEventArgs e) { _page = 1; await LoadSuppliers(); }
        private async void BtnPrev_Click(object sender, RoutedEventArgs e) { if (_page > 1) { _page--; await LoadSuppliers(); } }
        private async void BtnNext_Click(object sender, RoutedEventArgs e) { if (_page < _totalPages) { _page++; await LoadSuppliers(); } }

        private void TxtSearch_GotFocus(object sender, RoutedEventArgs e)
        {
            if (TxtSearch.Text.StartsWith("Tìm"))
            {
                TxtSearch.Text = "";
                TxtSearch.Foreground = System.Windows.Media.Brushes.Black;
            }
        }

        private void TxtSearch_LostFocus(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtSearch.Text))
            {
                TxtSearch.Text = "Tìm tên công ty hoặc liên hệ...";
                TxtSearch.Foreground = System.Windows.Media.Brushes.Gray;
            }
        }

        private class PagedSuppliers
        {
            public List<SupplierItem> Items { get; set; } = new();
            public int Total { get; set; }
            public int TotalPages { get; set; }
        }

        private class SupplierItem
        {
            public int SupplierId { get; set; }
            public string CompanyName { get; set; } = "";
            public string? ContactName { get; set; }
            public string? ContactTitle { get; set; }
            public string? City { get; set; }
            public string? Phone { get; set; }
        }
    }
}