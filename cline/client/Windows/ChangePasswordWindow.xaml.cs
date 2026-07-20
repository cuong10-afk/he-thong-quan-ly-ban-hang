using System.Windows;

namespace ClineLab2.Windows
{
    public partial class ChangePasswordWindow : Window
    {
        public string OldPassword => TxtOld.Password;
        public string NewPassword => TxtNew.Password;

        public ChangePasswordWindow()
        {
            InitializeComponent();
        }

        private void BtnConfirm_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtOld.Password))
            {
                MessageBox.Show("Vui lòng nhập mật khẩu cũ.", "Thiếu thông tin",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (string.IsNullOrWhiteSpace(TxtNew.Password) || TxtNew.Password.Length < 6)
            {
                MessageBox.Show("Mật khẩu mới phải có ít nhất 6 ký tự.", "Không hợp lệ",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            DialogResult = true;
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
            => DialogResult = false;
    }
}
