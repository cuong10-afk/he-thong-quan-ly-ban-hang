using ClineLab2.Services;
using System.Windows;

namespace ClineLab2.Windows
{
    public partial class LoginWindow : Window
    {
        private string _selectedRole = "";

        public LoginWindow()
        {
            InitializeComponent();
            TxtUsername.Focus();
        }

        private void BtnRoleUser_Click(object sender, RoutedEventArgs e)
        {
            _selectedRole = "User";
            BtnRoleUser.Style = (Style)Resources["RoleCardActive"];
            BtnRoleAdmin.Style = (Style)Resources["RoleCard"];
            TxtUsername.Text = "user1";
            PwdPassword.Password = "User@123";
            TxtHint.Text = "✅ Tài khoản mặc định: user1 / User@123";
            HintBorder.Visibility = Visibility.Visible;
            ErrorBorder.Visibility = Visibility.Collapsed;
        }

        private void BtnRoleAdmin_Click(object sender, RoutedEventArgs e)
        {
            _selectedRole = "Admin";
            BtnRoleAdmin.Style = (Style)Resources["RoleCardActive"];
            BtnRoleUser.Style = (Style)Resources["RoleCard"];
            TxtUsername.Text = "admin";
            PwdPassword.Password = "Admin@123";
            TxtHint.Text = "✅ Tài khoản mặc định: admin / Admin@123";
            HintBorder.Visibility = Visibility.Visible;
            ErrorBorder.Visibility = Visibility.Collapsed;
        }

        private async void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            ErrorBorder.Visibility = Visibility.Collapsed;
            BtnLogin.IsEnabled = false;
            BtnLogin.Content = "Đang đăng nhập...";

            var username = TxtUsername.Text.Trim();
            var password = PwdPassword.Password;

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                ShowError("Vui lòng nhập đầy đủ thông tin.");
                return;
            }

            var (ok, message, token, role, userId) = await ApiService.Login(username, password);

            if (ok && token != null && role != null)
            {
                ApiService.SetToken(token, username, role, userId);
                Window next = role == "Admin" ? new MainWindow() : new UserMainWindow();
                next.Show();
                Close();
            }
            else
            {
                ShowError(message);
            }
        }

        private void ShowError(string msg)
        {
            TxtError.Text = msg;
            ErrorBorder.Visibility = Visibility.Visible;
            BtnLogin.IsEnabled = true;
            BtnLogin.Content = "Đăng nhập →";
        }
    }
}
