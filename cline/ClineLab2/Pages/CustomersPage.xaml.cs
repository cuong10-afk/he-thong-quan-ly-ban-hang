using ClineLab2.Services;
using System.Windows;
using System.Windows.Controls;

namespace ClineLab2.Pages
{
    public partial class CustomersPage : Page
    {
        private int _page = 1;
        private const int PageSize = 20;
        private int _totalPages = 1;

        public CustomersPage()
        {
            InitializeComponent();
            TxtSearch.Text = "Tìm tên công ty hoặc liên hệ...";
            TxtSearch.Foreground = System.Windows.Media.Brushes.Gray;
            Loaded += async (_, _) => await LoadCustomers();
        }

        private async System.Threading.Tasks.Task LoadCustomers()
        {
            try
            {
                var search = TxtSearch.Text.StartsWith("Tìm") ? "" : TxtSearch.Text.Trim();
                var result = await ApiService.Get<PagedCustomers>(
                    $"api/manage/customers?page={_page}&pageSize={PageSize}&search={search}");
                if (result == null) return;

                _totalPages = result.TotalPages < 1 ? 1 : result.TotalPages;
                TxtPage.Text = $"Trang {_page}/{_totalPages}  ({result.Total} khách hàng)";
                BtnPrev.IsEnabled = _page > 1;
                BtnNext.IsEnabled = _page < _totalPages;
                DgCustomers.ItemsSource = result.Items;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi: " + ex.Message, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void BtnSearch_Click(object sender, RoutedEventArgs e) { _page = 1; await LoadCustomers(); }
        private async void BtnPrev_Click(object sender, RoutedEventArgs e) { if (_page > 1) { _page--; await LoadCustomers(); } }
        private async void BtnNext_Click(object sender, RoutedEventArgs e) { if (_page < _totalPages) { _page++; await LoadCustomers(); } }

        private void TxtSearch_GotFocus(object sender, RoutedEventArgs e)
        { if (TxtSearch.Text.StartsWith("Tìm")) { TxtSearch.Text = ""; TxtSearch.Foreground = System.Windows.Media.Brushes.Black; } }
        private void TxtSearch_LostFocus(object sender, RoutedEventArgs e)
        { if (string.IsNullOrWhiteSpace(TxtSearch.Text)) { TxtSearch.Text = "Tìm tên công ty hoặc liên hệ..."; TxtSearch.Foreground = System.Windows.Media.Brushes.Gray; } }

        private class PagedCustomers { public List<CustomerItem> Items { get; set; } = new(); public int Total { get; set; } public int TotalPages { get; set; } }
        private class CustomerItem { public string CustomerId { get; set; } = ""; public string CompanyName { get; set; } = ""; public string? ContactName { get; set; } public string? ContactTitle { get; set; } public string? City { get; set; } public string? Country { get; set; } public string? Phone { get; set; } public int TotalOrders { get; set; } }
    }
}
