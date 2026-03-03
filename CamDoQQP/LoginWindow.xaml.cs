using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System.Configuration;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using CamDoQQP.Properties; // Thêm nếu cần, tùy theo namespace

namespace CamDoQQP
{
    public partial class LoginWindow : Window
    {
        public static string? ConnectionString { get; private set; }
        private IConfiguration? _configuration;
        public LoginWindow()
        {
            InitializeComponent();

            // Load ghi nhớ đăng nhập nếu có
            if (Settings.Default.RememberChecked)
            {
                txtUsername.Text = Settings.Default.RememberUsername;
                txtPassword.Password = Settings.Default.RememberPassword;
                chkRememberMe.IsChecked = true;
            }

            _configuration = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
                .Build();
            LoadConnectionString();
            CheckDatabaseConnection();
        }
        private void LoadConnectionString()
        {
            ConnectionString = _configuration?.GetConnectionString("CamDoQQPConnection");
            if (string.IsNullOrWhiteSpace(ConnectionString))
            {
                ConnectionString = "Server=.;Database=CamDoQQP;Integrated Security=true;TrustServerCertificate=true;";
                UpdateDatabaseStatus("Chưa cấu hình", Brushes.OrangeRed);
            }
            else
            {
                UpdateDatabaseStatus("Đang kiểm tra...", Brushes.Gray);
            }
        }
        private async void CheckDatabaseConnection()
        {
            UpdateDatabaseStatus("Đang kiểm tra...", Brushes.Gray);
            bool success = await Task.Run(() => TestConnection(ConnectionString));
            UpdateDatabaseStatus(success ? "Thành công" : "Thất bại", success ? Brushes.Green : Brushes.Red);
        }
        private bool TestConnection(string? connString)
        {
            if (string.IsNullOrWhiteSpace(connString)) return false;
            try
            {
                using var conn = new SqlConnection(connString);
                conn.Open();
                return true;
            }
            catch
            {
                return false;
            }
        }
        private void UpdateDatabaseStatus(string status, Brush color)
        {
            txtDatabaseStatus.Text = $"Kết nối CSDL: {status}";
            txtDatabaseStatus.Foreground = color;
        }
        private void TxtDatabaseStatus_MouseDown(object sender, MouseButtonEventArgs e)
        {
            bool isCtrlPressed = (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control;
            bool isShiftPressed = (Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift;

            if (!isCtrlPressed || !isShiftPressed)
            {
                return;
            }

            // ✅ Đúng Ctrl + Shift + Click
            OpenConnectionDialog();
        }

        private void OpenConnectionDialog()
        {
            var dialog = new ConnectionStringDialog(ConnectionString ?? "");
            if (dialog.ShowDialog() == true)
            {
                ConnectionString = dialog.ConnectionString;
                SaveToAppsettingsJson(ConnectionString);
                CheckDatabaseConnection();
            }
        }


        private void SaveToAppsettingsJson(string connString)
        {
            try
            {
                string path = Path.Combine(Directory.GetCurrentDirectory(), "appsettings.json");
                string jsonContent = $$"""
                {
                  "ConnectionStrings": {
                    "CamDoQQPConnection": "{{connString.Replace("\\", "\\\\")}}"
                  }
                }
                """;
                File.WriteAllText(path, jsonContent);
            }
            catch (System.Exception ex)
            {
                MessageBox.Show($"Lỗi lưu file: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        // === Các phương thức xử lý sự kiện bị thiếu ===
        private void PasswordBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
                BtnLogin_Click(sender, e);
        }
        private async void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            string user = txtUsername.Text.Trim();
            string pass = txtPassword.Password;
            if (string.IsNullOrEmpty(user) || string.IsNullOrEmpty(pass))
            {
                MessageBox.Show("Vui lòng nhập đầy đủ thông tin!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (!await Task.Run(() => TestConnection(ConnectionString)))
            {
                MessageBox.Show("Không thể kết nối CSDL!!!",
                                "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            // Kiểm tra đăng nhập từ cơ sở dữ liệu
            bool loginSuccess = await CheckLoginAsync(user, pass);
            if (loginSuccess)
            {
                // Lưu ghi nhớ đăng nhập nếu checkbox được check
                if (chkRememberMe.IsChecked == true)
                {
                    Settings.Default.RememberUsername = user;
                    Settings.Default.RememberPassword = pass;
                    Settings.Default.RememberChecked = true;
                }
                else
                {
                    Settings.Default.RememberUsername = string.Empty;
                    Settings.Default.RememberPassword = string.Empty;
                    Settings.Default.RememberChecked = false;
                }
                Settings.Default.Save();

                new MainWindow().Show();
                this.Close();
            }
            else
            {
                MessageBox.Show("Sai tên đăng nhập hoặc mật khẩu!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        private async Task<bool> CheckLoginAsync(string username, string password)
        {
            return await Task.Run(() =>
            {
                try
                {
                    using var conn = new SqlConnection(ConnectionString);
                    conn.Open();
                    string query = "SELECT COUNT(*) FROM NhanVien WHERE TenDangNhap = @TenDangNhap AND MatKhau = @MatKhau";
                    using var cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@TenDangNhap", username);
                    cmd.Parameters.AddWithValue("@MatKhau", password);
                    int count = (int)cmd.ExecuteScalar();
                    return count > 0;
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Lỗi kiểm tra đăng nhập: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }
            });
        }
    }
}