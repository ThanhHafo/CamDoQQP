using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using CamDoQQP.Models;

namespace CamDoQQP.Views
{
    /// <summary>
    /// Interaction logic for TrackView.xaml
    /// </summary>
    public partial class TrackView : UserControl
    {
        private static readonly string connStr;
        private int soNgayToiDa = 30;

        static TrackView()
        {
            var config = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .Build();
            connStr = config.GetConnectionString("CamDoQQPConnection")
                ?? throw new InvalidOperationException("Connection string 'CamDoQQPConnection' not found.");
        }

        public TrackView()
        {
            InitializeComponent();
            dpQuaHan.SelectedDate = DateTime.Today;

            // Đăng ký event để tô màu dòng
            dgTrack.LoadingRow += DgTrack_LoadingRow;

            LoadData();
        }

        private void Search_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(txtSoNgayToiDa.Text, out soNgayToiDa) || soNgayToiDa <= 0)
            {
                MessageBox.Show("Số ngày cầm tối đa không hợp lệ.", "Thông báo",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            LoadData();
        }

        private void LoadData()
        {
            DateTime quaHan = dpQuaHan.SelectedDate?.Date ?? DateTime.Today;
            var list = new List<TrackItem>();
            try
            {
                using var conn = new SqlConnection(connStr);
                conn.Open();
                string query = @"
            SELECT
                d.BarcodeID,
                k.HoTen,
                k.SoDienThoai,
                k.CCCD,
                c.TenMonDo,
                d.SoTienCam,
                d.NgayCam,
                d.LaiSuatThang
            FROM DonCamDo d
            INNER JOIN KhachHang k ON d.KhachHangID = k.KhachHangID
            LEFT JOIN ChiTietMonDo c ON d.DonID = c.DonID
            WHERE d.TrangThai = N'DangCam'
            ORDER BY d.NgayCam DESC";
                using var cmd = new SqlCommand(query, conn);
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    DateTime ngayCam = reader.GetDateTime(6);
                    decimal laiSuat = reader.IsDBNull(7) ? 2.50m : reader.GetDecimal(7);
                    int soNgayCam = (quaHan - ngayCam.Date).Days;
                    decimal tienCam = reader.GetDecimal(5);
                    decimal uocTinhTienLoi = soNgayCam * (laiSuat / 100 / 30) * tienCam;
                    DateTime ngayToiHan = ngayCam.AddDays(30);
                    var item = new TrackItem
                    {
                        BarcodeID = reader.GetString(0),
                        LoaiGiaoDich = "Cầm đồ",
                        TenKhachHang = reader.IsDBNull(1) ? "" : reader.GetString(1),
                        SoDienThoai = reader.IsDBNull(2) ? "" : reader.GetString(2),
                        CCCD = reader.IsDBNull(3) ? "" : reader.GetString(3),
                        TenMonHang = reader.IsDBNull(4) ? "" : reader.GetString(4),
                        TienCam = tienCam,
                        NgayCam = ngayCam,
                        NgayToiHan = ngayToiHan,
                        SoNgayCam = soNgayCam,
                        UocTinhTienLoi = uocTinhTienLoi,
                        SoNgayToiDa = soNgayToiDa
                    };
                    list.Add(item);
                }
                // Sắp xếp theo số ngày giảm dần
                var sortedList = list.OrderByDescending(x => x.SoNgayCam).ToList();
                dgTrack.ItemsSource = sortedList;

                // === TÍNH TỔNG KẾT (đúng với trường hợp 1 đơn nhiều món) ===
                if (sortedList.Any())
                {
                    var grouped = sortedList.GroupBy(x => x.BarcodeID);
                    int totalDon = grouped.Count();
                    decimal totalTienCam = grouped.Sum(g => g.First().TienCam);
                    decimal totalLoi = grouped.Sum(g => g.First().UocTinhTienLoi);

                    txtTotalSummary.Text = $"Tổng cộng: {totalDon:N0} đơn cầm đồ";
                    txtTotalTienCam.Text = totalTienCam.ToString("N0");
                    txtTotalLoi.Text = totalLoi.ToString("N0");
                }
                else
                {
                    txtTotalSummary.Text = "Tổng cộng: 0 đơn cầm đồ";
                    txtTotalTienCam.Text = "0";
                    txtTotalLoi.Text = "0";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tải dữ liệu: {ex.Message}", "Lỗi",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DgTrack_LoadingRow(object? sender, DataGridRowEventArgs e)
        {
            if (e.Row.Item is TrackItem item)
            {
                if (item.SoNgayCam > soNgayToiDa)
                {
                    e.Row.Background = new SolidColorBrush(Color.FromRgb(255, 224, 224));
                    e.Row.Foreground = new SolidColorBrush(Color.FromRgb(211, 47, 47));
                    e.Row.FontWeight = FontWeights.SemiBold;
                }
                else
                {
                    e.Row.Background = Brushes.Transparent;
                    e.Row.Foreground = Brushes.Black;
                    e.Row.FontWeight = FontWeights.Normal;
                }
            }
        }
    }
}