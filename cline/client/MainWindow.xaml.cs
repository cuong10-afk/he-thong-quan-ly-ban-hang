using ClineLab2.Pages;
using ClineLab2.Services;
using ClineLab2.Windows;
using System.Windows;
using System.Windows.Controls;

namespace ClineLab2
{
    public partial class MainWindow : Window
    {
        private Button? _activeNavBtn;

        public MainWindow()
        {
            InitializeComponent();
            TxtUserInfo.Text = $"{ApiService.CurrentRole}: {ApiService.CurrentUser}";
            _activeNavBtn = BtnDashboard;
            Navigate(new DashboardPage());
        }

        private void NavBtn_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn) return;

            // Reset style của nút cũ
            if (_activeNavBtn != null)
                _activeNavBtn.Style = (Style)Resources["NavBtn"];

            // Active style cho nút mới
            btn.Style = (Style)Resources["NavBtnActive"];
            _activeNavBtn = btn;

            var tag = btn.Tag?.ToString();
            switch (tag)
            {
                case "Dashboard":  Navigate(new DashboardPage()); break;
                case "Orders":     Navigate(new OrdersPage()); break;
                case "Products":   Navigate(new ProductsPage()); break;
                case "Customers":  Navigate(new CustomersPage()); break;
                case "Suppliers": Navigate(new SuppliersPage()); break;
                case "Inventory": Navigate(new InventoryPage()); break;
                case "Employees":  Navigate(new EmployeesPage()); break;
                case "Users":      Navigate(new UsersPage()); break;
                
            }
        }

        private void Navigate(Page page)
        {
            MainFrame.Navigate(page);
        }

        private void BtnLogout_Click(object sender, RoutedEventArgs e)
        {
            ApiService.Logout();
            var login = new LoginWindow();
            login.Show();
            this.Close();
        }
    }
}