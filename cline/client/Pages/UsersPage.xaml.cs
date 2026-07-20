using ClineLab2.Services;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

namespace ClineLab2.Pages
{
    public partial class UsersPage : Page
    {
        private int _page = 1;
        private const int PageSize = 15;
        private int _total = 0;
        private string _search = "";
        private string _role = "";
        private System.Threading.Timer? _searchTimer;

        public UsersPage()
        {
            InitializeComponent();
            _ = LoadUsersAsync();
        }

        private async Task LoadUsersAsync()
        {
            if (PnlLoading == null || DgUsers == null) return;
            try
            {
                PnlLoading.Visibility = Visibility.Visible;
                DgUsers.Visibility = Visibility.Collapsed;

                var roleFilter = _role == "Tất cả role" ? "" : _role;
                var url = $"api/users?page={_page}&pageSize={PageSize}" +
                          $"&search={Uri.EscapeDataString(_search)}" +
                          $"&role={Uri.EscapeDataString(roleFilter)}";

                var result = await ApiService.Get<JsonElement>(url);
                if (result is JsonElement json)
                {
                    _total = json.GetProperty("total").GetInt32();
                    var items = json.GetProperty("items");
                    var list = new List<UserItem>();
                    foreach (var u in items.EnumerateArray())
                    {
                        list.Add(new UserItem
                        {
                            Id = u.GetProperty("id").GetInt32(),
                            Username = u.GetProperty("username").GetString() ?? "",
                            Email = u.GetProperty("email").GetString() ?? "",
                            Role = u.GetProperty("role").GetString() ?? "",
                            IsActive = u.GetProperty("isActive").GetBoolean(),
                            CustomerId = u.TryGetProperty("customerId", out var cid) ? cid.GetString() : null,
                            CreatedAt = u.GetProperty("createdAt").GetDateTime()
                        });
                    }
                    DgUsers.ItemsSource = list;
                    UpdatePagination();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi tải danh sách user: {ex.Message}", "Lỗi",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            finally
            {
                PnlLoading.Visibility = Visibility.Collapsed;
                DgUsers.Visibility = Visibility.Visible;
            }
        }

        private void UpdatePagination()
        {
            var totalPages = Math.Max(1, (int)Math.Ceiling(_total / (double)PageSize));
            TxtTotal.Text = $"Tổng: {_total} tài khoản";
            TxtPage.Text = $"Trang {_page} / {totalPages}";
            BtnPrev.IsEnabled = _page > 1;
            BtnNext.IsEnabled = _page < totalPages;
        }

        // ── Lock / Unlock ────────────────────────────────────────────────────
        private async void BtnLockToggle_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn || btn.Tag is not UserItem user) return;

            var action = user.IsActive ? "khóa" : "mở khóa";
            var confirm = MessageBox.Show(
                $"Bạn có chắc muốn {action} tài khoản '{user.Username}'?",
                "Xác nhận", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (confirm != MessageBoxResult.Yes) return;

            try
            {
                string result;
                if (user.IsActive)
                    result = await ApiService.LockUser(user.Id);
                else
                    result = await ApiService.UnlockUser(user.Id);

                var msg = ParseMessage(result);
                MessageBox.Show(msg, "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
                await LoadUsersAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Change Role ──────────────────────────────────────────────────────
        private async void BtnChangeRole_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn || btn.Tag is not UserItem user) return;

            var newRole = user.Role == "User" ? "Admin" : "User";
            var confirm = MessageBox.Show(
                $"Đổi role của '{user.Username}' từ '{user.Role}' → '{newRole}'?",
                "Xác nhận đổi role", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (confirm != MessageBoxResult.Yes) return;

            try
            {
                var result = await ApiService.ChangeUserRole(user.Id, newRole);
                var msg = ParseMessage(result);
                MessageBox.Show(msg, "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
                await LoadUsersAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Change Password ──────────────────────────────────────────────────
        private async void BtnChangePassword_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new Windows.ChangePasswordWindow();
            if (dialog.ShowDialog() != true) return;

            var (ok, message) = await ApiService.ChangePassword(
                dialog.OldPassword, dialog.NewPassword);

            if (ok)
                MessageBox.Show(message, "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
            else
                MessageBox.Show(message, "Thất bại", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        // ── Search ───────────────────────────────────────────────────────────
        private void TxtSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            _searchTimer?.Dispose();
            _searchTimer = new System.Threading.Timer(async _ =>
            {
                await Dispatcher.InvokeAsync(async () =>
                {
                    _search = TxtSearch.Text;
                    _page = 1;
                    await LoadUsersAsync();
                });
            }, null, 400, System.Threading.Timeout.Infinite);
        }

        private async void CmbRole_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _role = (CmbRole.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "";
            _page = 1;
            await LoadUsersAsync();
        }

        private async void BtnRefresh_Click(object sender, RoutedEventArgs e)
            => await LoadUsersAsync();

        private async void BtnPrev_Click(object sender, RoutedEventArgs e)
        {
            if (_page > 1) { _page--; await LoadUsersAsync(); }
        }

        private async void BtnNext_Click(object sender, RoutedEventArgs e)
        {
            _page++; await LoadUsersAsync();
        }

        private static string ParseMessage(string json)
        {
            try
            {
                var doc = JsonDocument.Parse(json).RootElement;
                return doc.TryGetProperty("message", out var m) ? m.GetString() ?? json : json;
            }
            catch { return json; }
        }
    }

    // ── Model ────────────────────────────────────────────────────────────────
    public class UserItem
    {
        public int Id { get; set; }
        public string Username { get; set; } = "";
        public string Email { get; set; } = "";
        public string Role { get; set; } = "";
        public bool IsActive { get; set; }
        public string? CustomerId { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
