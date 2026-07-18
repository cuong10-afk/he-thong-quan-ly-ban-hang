using ClineLab2.Services;
using System.Windows;
using System.Windows.Controls;

namespace ClineLab2.Pages
{
    public partial class EmployeesPage : Page
    {
        public EmployeesPage()
        {
            InitializeComponent();
            Loaded += async (_, _) => await LoadEmployees();
        }

        private async System.Threading.Tasks.Task LoadEmployees()
        {
            try
            {
                var emps = await ApiService.Get<List<EmpItem>>("api/manage/employees");
                if (emps == null) return;
                DgEmployees.ItemsSource = emps.Select(e => new
                {
                    e.EmployeeId, e.FullName, e.Title,
                    e.City, e.Country, e.HomePhone,
                    HireDateStr = e.HireDate.HasValue ? e.HireDate.Value.ToString("dd/MM/yyyy") : "—"
                }).ToList();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi: " + ex.Message, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private class EmpItem { public int EmployeeId { get; set; } public string FullName { get; set; } = ""; public string? Title { get; set; } public string? City { get; set; } public string? Country { get; set; } public string? HomePhone { get; set; } public DateTime? HireDate { get; set; } }
    }
}
