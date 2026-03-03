using System;
using System.Collections.Generic;
using Microsoft.Data.SqlClient;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.Configuration;

namespace CamDoQQP.Views
{
    /// <summary>
    /// Interaction logic for HistoryView.xaml
    /// </summary>
    public partial class HistoryView : UserControl
    {
        private string connStr;

        public HistoryView()
        {
            InitializeComponent();

            // Lấy connection string
            var config = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .Build();

            connStr = config.GetConnectionString("CamDoQQPConnection")
                      ?? throw new InvalidOperationException("Connection string 'CamDoQQPConnection' not found.");

            // Thiết lập giá trị mặc định cho DatePicker: hôm nay
            DateTime today = DateTime.Today;
            dpFrom.SelectedDate = today;
            dpTo.SelectedDate = today;

            LoadActions();

            // === SỬA TẠI ĐÂY: Load logs của ngày hôm nay ngay khi mở form ===
            LoadLogs(from: today, to: today);
        }

        private void LoadActions()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connStr))
                {
                    conn.Open();
                    SqlCommand cmd = new SqlCommand("SELECT DISTINCT HanhDong FROM Logs ORDER BY HanhDong", conn);
                    SqlDataReader reader = cmd.ExecuteReader();

                    cbAction.Items.Clear(); // Đảm bảo sạch trước khi add
                    cbAction.Items.Add("Tất cả");
                    while (reader.Read())
                    {
                        string hanhDong = reader["HanhDong"]?.ToString() ?? string.Empty;
                        if (!string.IsNullOrEmpty(hanhDong) && !cbAction.Items.Contains(hanhDong))
                        {
                            cbAction.Items.Add(hanhDong);
                        }
                    }
                    cbAction.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tải loại hành động: {ex.Message}");
            }
        }

        private void LoadLogs(string search = "", DateTime? from = null, DateTime? to = null, string? action = null)
        {
            List<CamDoQQP.Models.Logs> logs = new List<CamDoQQP.Models.Logs>();

            try
            {
                using (SqlConnection conn = new SqlConnection(connStr))
                {
                    conn.Open();

                    string query = @"SELECT LogID, HanhDong, ThoiGian, ChiTiet 
                                     FROM Logs 
                                     WHERE 1=1";

                    if (!string.IsNullOrEmpty(search))
                        query += " AND (HanhDong LIKE @search OR ChiTiet LIKE @search)";

                    if (from.HasValue)
                        query += " AND ThoiGian >= @from";

                    if (to.HasValue)
                        query += " AND ThoiGian <= @to";

                    if (!string.IsNullOrEmpty(action) && action != "Tất cả")
                        query += " AND HanhDong = @action";

                    query += " ORDER BY ThoiGian DESC";

                    SqlCommand cmd = new SqlCommand(query, conn);

                    if (!string.IsNullOrEmpty(search))
                        cmd.Parameters.AddWithValue("@search", "%" + search + "%");

                    if (from.HasValue)
                        cmd.Parameters.AddWithValue("@from", from.Value.Date);

                    if (to.HasValue)
                        cmd.Parameters.AddWithValue("@to", to.Value.Date.AddDays(1).AddSeconds(-1));

                    if (!string.IsNullOrEmpty(action) && action != "Tất cả")
                        cmd.Parameters.AddWithValue("@action", action);

                    SqlDataReader reader = cmd.ExecuteReader();

                    while (reader.Read())
                    {
                        logs.Add(new CamDoQQP.Models.Logs
                        {
                            LogID = (int)reader["LogID"],
                            HanhDong = reader["HanhDong"]?.ToString() ?? string.Empty,
                            ThoiGian = (DateTime)reader["ThoiGian"],
                            ChiTiet = reader["ChiTiet"] is DBNull ? null : reader["ChiTiet"].ToString()
                        });
                    }
                }

                dgLogs.ItemsSource = logs;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tải lịch sử: {ex.Message}");
            }
        }

        private void btnSearch_Click(object sender, RoutedEventArgs e)
        {
            string search = txtSearch.Text.Trim();
            DateTime? from = dpFrom.SelectedDate;
            DateTime? to = dpTo.SelectedDate;
            string? action = cbAction.SelectedItem?.ToString();

            LoadLogs(search, from, to, action);
        }
    }
}