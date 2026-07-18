using ClineLab2.Services;
using ClineLab2.Windows;
using System.Windows;
using System.Windows.Controls;

namespace ClineLab2.Pages
{
    public partial class UserCartPage : Page
    {
        public UserCartPage()
        {
            InitializeComponent();
            CartService.CartChanged += RefreshCart;
            Loaded += (_, _) => RefreshCart();
            Unloaded += (_, _) => CartService.CartChanged -= RefreshCart;
        }

        private void RefreshCart()
        {
            DgCart.ItemsSource = null;
            DgCart.ItemsSource = CartService.Items.ToList();
            TxtTotal.Text = $"Tổng: {CartService.TotalPrice:C2}";
            bool isEmpty = CartService.Items.Count == 0;
            TxtEmpty.Visibility = isEmpty ? Visibility.Visible : Visibility.Collapsed;
            BtnOrder.IsEnabled = !isEmpty;
        }

        private void BtnRemove_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn) return;
            CartService.Remove((int)btn.Tag);
            if (Window.GetWindow(this) is UserMainWindow mainWin)
                mainWin.UpdateCartBadge(CartService.TotalItems);
        }

        private void BtnClearCart_Click(object sender, RoutedEventArgs e)
        {
            if (CartService.Items.Count == 0) return;
            var r = MessageBox.Show("Bạn có muốn xóa toàn bộ giỏ hàng?", "Xác nhận",
                MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (r == MessageBoxResult.Yes)
            {
                CartService.Clear();
                if (Window.GetWindow(this) is UserMainWindow mainWin)
                    mainWin.UpdateCartBadge(0);
            }
        }

        private void BtnOrder_Click(object sender, RoutedEventArgs e)
        {
            if (CartService.Items.Count == 0)
            {
                MessageBox.Show("Giỏ hàng trống!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            var win = new CheckoutWindow { Owner = Window.GetWindow(this) };
            win.ShowDialog();
            // Sau khi đặt hàng thành công, cập nhật badge rồi chuyển sang Orders
            if (win.OrderPlaced && Window.GetWindow(this) is UserMainWindow mainWin)
            {
                mainWin.UpdateCartBadge(CartService.TotalItems);
                mainWin.Navigate_Orders();
            }
        }
    }
}
