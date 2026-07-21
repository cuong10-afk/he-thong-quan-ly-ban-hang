using ClineLab2.Services;
using System.Windows;
using System.Collections.Generic;

namespace ClineLab2.Windows
{
    public partial class SupplierEditWindow : Window
    {
        private int? _supplierId;

        public SupplierEditWindow(int? supplierId)
        {
            InitializeComponent();
            _supplierId = supplierId;
            Loaded += async (_, _) =>
            {
                await LoadLookups();

                if (_supplierId.HasValue)
                    await LoadData();
            };
        }

        // Tải danh sách City & Title từ DB ---
        private async Task LoadLookups()
        {
            try
            {
                var lookups = await ApiService.Get<LookupDTO>("api/manage/suppliers/lookups");
                if (lookups != null)
                {
                    CmbCity.ItemsSource = lookups.Cities;
                    CmbContactTitle.ItemsSource = lookups.ContactTitles;
                }
            }
            catch
            {
            }
        }

        private async Task LoadData()
        {
            try
            {
                var supplier = await ApiService.Get<SupplierDTO>($"api/manage/suppliers/{_supplierId}");
                if (supplier != null)
                {
                    TxtCompanyName.Text = supplier.CompanyName;
                    TxtContactName.Text = supplier.ContactName;
                    CmbContactTitle.Text = supplier.ContactTitle;
                    CmbCity.Text = supplier.City;
                    TxtPhone.Text = supplier.Phone;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi tải dữ liệu: " + ex.Message);
            }
        }

        private async void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtCompanyName.Text))
            {
                MessageBox.Show("Tên công ty không được để trống!");
                return;
            }

            var dto = new SupplierDTO
            {
                SupplierId = _supplierId ?? 0,
                CompanyName = TxtCompanyName.Text.Trim(),
                ContactName = TxtContactName.Text.Trim(),
                ContactTitle = CmbContactTitle.Text.Trim(),
                City = CmbCity.Text.Trim(),
                Phone = TxtPhone.Text.Trim()
            };

            try
            {
                bool success = false;
                if (_supplierId.HasValue)
                {
                    success = await ApiService.Put($"api/manage/suppliers/{_supplierId}", dto);
                }
                else
                {
                    var result = await ApiService.Post<SupplierDTO>("api/manage/suppliers", dto);
                    success = result != null;
                }

                if (success)
                {
                    MessageBox.Show("Lưu thành công!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                    this.DialogResult = true;
                    this.Close();
                }
                else
                {
                    MessageBox.Show("Lưu thất bại. Vui lòng thử lại.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi kết nối: " + ex.Message, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }

        // DTO hứng dữ liệu danh sách trả về từ API
        private class LookupDTO
        {
            public List<string>? Cities { get; set; }
            public List<string>? ContactTitles { get; set; }
        }

        private class SupplierDTO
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