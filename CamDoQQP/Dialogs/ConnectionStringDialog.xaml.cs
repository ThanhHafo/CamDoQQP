using Microsoft.Data.SqlClient;
using System.Windows;

namespace CamDoQQP
{
    public partial class ConnectionStringDialog : Window
    {
        public string ConnectionString { get; set; } = string.Empty;

        public ConnectionStringDialog(string current)
        {
            InitializeComponent();
            Owner = Application.Current.MainWindow;
            txtConnectionString.Text = current; // Đây là dòng fix lỗi "txtConnectionString không tồn tại"
        }

        private void TestConnection_Click(object sender, RoutedEventArgs e)
        {
            string conn = txtConnectionString.Text.Trim();
            bool ok = Test(conn);
            MessageBox.Show(ok ? "Kết nối thành công!" : "Kết nối thất bại!",
                            ok ? "Thành công" : "Lỗi",
                            MessageBoxButton.OK,
                            ok ? MessageBoxImage.Information : MessageBoxImage.Error);
        }

        private bool Test(string conn)
        {
            try
            {
                using var c = new SqlConnection(conn);
                c.Open();
                return true;
            }
            catch { return false; }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            ConnectionString = txtConnectionString.Text.Trim();
            if (string.IsNullOrWhiteSpace(ConnectionString))
            {
                MessageBox.Show("Không được để trống!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            DialogResult = true;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}