using ClineLab2.Pages;
using ClineLab2.Services;
using System.Windows;
using System.Windows.Controls;

namespace ClineLab2.Windows
{
    public partial class UserMainWindow : Window
    {
        private Button? _activeNavBtn;
        public static UserMainWindow? Instance { get; private set; }

        public UserMainWindow()
        {
            InitializeComponent();
            Instance = this;
            TxtUserInfo.Text = $"👤 {ApiService.CurrentUser}";
            _activeNavBtn = BtnProducts;
            GoTo(new UserProductsPage());
        }

        private void NavBtn_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn) return;
            SetActive(btn);
            switch (btn.Tag?.ToString())
            {
                case "Products": GoTo(new UserProductsPage()); break;
                case "Cart":     GoTo(new UserCartPage());     break;
                case "Orders":   GoTo(new UserOrdersPage());   break;
            }
        }

        private void SetActive(Button btn)
        {
            if (_activeNavBtn != null) _activeNavBtn.Style = (Style)Resources["NavBtn"];
            btn.Style = (Style)Resources["NavBtnActive"];
            _activeNavBtn = btn;
        }

        private void GoTo(Page page) => MainFrame.Navigate(page);

        // Cập nhật badge giỏ hàng
        public void UpdateCartBadge(int count)
        {
            CartBadge.Visibility = count > 0 ? Visibility.Visible : Visibility.Collapsed;
            CartBadgeText.Text = count.ToString();
        }

        // Điều hướng từ bên ngoài (dùng trong Pages)
        public void Navigate_Cart()   { SetActive(BtnCart);   GoTo(new UserCartPage()); }
        public void Navigate_Orders() { SetActive(BtnOrders); GoTo(new UserOrdersPage()); }

        private void BtnLogout_Click(object sender, RoutedEventArgs e)
        {
            CartService.Clear();
            ApiService.Logout();
            Instance = null;
            new LoginWindow().Show();
            Close();
        }
    }
}
