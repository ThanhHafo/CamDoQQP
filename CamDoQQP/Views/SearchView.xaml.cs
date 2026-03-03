using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using CamDoQQP.Models;

namespace CamDoQQP.Views
{
    /// <summary>
    /// Interaction logic for SearchView.xaml
    /// </summary>
    public partial class SearchView : UserControl
    {
        private static readonly string connStr;

        static SearchView()
        {
            var config = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .Build();
            connStr = config.GetConnectionString("CamDoQQPConnection")
                      ?? throw new InvalidOperationException("Connection string 'CamDoQQPConnection' not found.");
        }

        public SearchView()
        {
            InitializeComponent();
            // Mặc định tìm hôm nay
            dpFrom.SelectedDate = DateTime.Today;
            dpTo.SelectedDate = DateTime.Today;
            // Load dữ liệu lần đầu
            LoadData();
        }

        private void Search_Click(object sender, RoutedEventArgs e)
        {
            LoadData();
        }

        private async void LoadData()
        {
            // Lấy giá trị từ các control
            string tenKH = txtTenKH.Text?.Trim() ?? string.Empty;
            string barcode = txtBarcode.Text?.Trim() ?? string.Empty;
            string sdt = txtSDT.Text?.Trim() ?? string.Empty;
            string cccd = txtCCCD.Text?.Trim() ?? string.Empty;
            DateTime? fromDate = dpFrom.SelectedDate;
            DateTime? toDate = dpTo.SelectedDate;

            if (fromDate.HasValue && toDate.HasValue && fromDate > toDate)
            {
                MessageBox.Show("Ngày bắt đầu không được lớn hơn ngày kết thúc.", "Lỗi nhập liệu", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string? selectedLoai = (cbLoai.SelectedItem as ComboBoxItem)?.Content?.ToString();
            string? loai = null;
            if (selectedLoai != "Tất cả" && selectedLoai != null)
            {
                loai = selectedLoai switch
                {
                    "Cầm đồ" => "CamDo",
                    "Chuộc đồ" => "ChuocDo",
                    "Thanh lý" => "ThanhLy",
                    _ => null
                };
            }

            // Vô hiệu hóa giao diện khi đang tải
            this.IsEnabled = false;
            try
            {
                // Chạy truy vấn nặng trên background thread
                var results = await Task.Run(() => FetchData(tenKH, barcode, sdt, cccd, fromDate, toDate, loai));
                // Cập nhật UI trên thread chính
                dgTransactions.ItemsSource = null; // Force refresh
                dgTransactions.ItemsSource = results;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tải dữ liệu:\n{ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                // Kích hoạt lại giao diện
                this.IsEnabled = true;
            }
        }

        private List<TransactionItem> FetchData(
            string tenKH,
            string barcode,
            string sdt,
            string cccd,
            DateTime? fromDate,
            DateTime? toDate,
            string? loai)
        {
            var list = new List<TransactionItem>();
            using var conn = new SqlConnection(connStr);
            conn.Open();
            string query = @"
                SELECT
                    BarcodeID,
                    NgayGiaoDich,
                    LoaiGiaoDich,
                    HoTenKH,
                    SoDienThoai,
                    CCCD,
                    TenMonDo,
                    SoTienGiaoDich,
                    TienLai
                FROM GiaoDich
                WHERE 1 = 1";
            // Điều kiện tìm kiếm
            if (!string.IsNullOrEmpty(tenKH)) query += " AND HoTenKH LIKE @tenKH";
            if (!string.IsNullOrEmpty(barcode)) query += " AND BarcodeID LIKE @barcode";
            if (!string.IsNullOrEmpty(sdt)) query += " AND SoDienThoai LIKE @sdt";
            if (!string.IsNullOrEmpty(cccd)) query += " AND CCCD LIKE @cccd";
            if (fromDate.HasValue) query += " AND NgayGiaoDich >= @from";
            if (toDate.HasValue) query += " AND NgayGiaoDich <= @to";
            if (!string.IsNullOrEmpty(loai)) query += " AND LoaiGiaoDich = @loai";
            query += " ORDER BY NgayGiaoDich DESC";

            using var cmd = new SqlCommand(query, conn);
            // Thêm parameter an toàn chống SQL Injection
            if (!string.IsNullOrEmpty(tenKH)) cmd.Parameters.AddWithValue("@tenKH", $"%{tenKH}%");
            if (!string.IsNullOrEmpty(barcode)) cmd.Parameters.AddWithValue("@barcode", $"%{barcode}%");
            if (!string.IsNullOrEmpty(sdt)) cmd.Parameters.AddWithValue("@sdt", $"%{sdt}%");
            if (!string.IsNullOrEmpty(cccd)) cmd.Parameters.AddWithValue("@cccd", $"%{cccd}%");
            if (fromDate.HasValue) cmd.Parameters.AddWithValue("@from", fromDate.Value.Date);
            if (toDate.HasValue) cmd.Parameters.AddWithValue("@to", toDate.Value.Date.AddDays(1).AddSeconds(-1));
            if (!string.IsNullOrEmpty(loai)) cmd.Parameters.AddWithValue("@loai", loai);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                var item = new TransactionItem
                {
                    BarcodeID = reader.GetString(0),
                    NgayGiaoDich = reader.GetDateTime(1),
                    LoaiGiaoDich = reader.GetString(2),
                    TenKhachHang = reader.IsDBNull(3) ? "" : reader.GetString(3),
                    Sdt = reader.IsDBNull(4) ? "" : reader.GetString(4),
                    CCCD = reader.IsDBNull(5) ? "" : reader.GetString(5),
                    TenMonHang = reader.IsDBNull(6) ? "" : reader.GetString(6),
                    SoTienGiaoDich = reader.GetDecimal(7),
                    TienLai = reader.IsDBNull(8) ? null : reader.GetDecimal(8)
                };
                item.TongTien = item.SoTienGiaoDich;
                list.Add(item);
            }
            return list;
        }
    }
}