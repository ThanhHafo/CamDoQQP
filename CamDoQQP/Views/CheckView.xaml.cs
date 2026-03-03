using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using CamDoQQP.Models;

namespace CamDoQQP.Views
{
    /// <summary>
    /// Interaction logic for CheckView.xaml
    /// </summary>
    public partial class CheckView : UserControl
    {
        private static readonly string connStr;

        static CheckView()
        {
            var config = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .Build();
            connStr = config.GetConnectionString("CamDoQQPConnection") ?? throw new InvalidOperationException("Connection string 'CamDoQQPConnection' not found.");
        }

        public CheckView()
        {
            InitializeComponent();
            dpTo.SelectedDate = DateTime.Today;
            LoadData();
        }

        private void Search_Click(object sender, RoutedEventArgs e)
        {
            LoadData();
        }

        private void LoadData()
        {
            DateTime? from = dpFrom.SelectedDate?.Date;
            DateTime? to = dpTo.SelectedDate?.Date.AddDays(1).AddSeconds(-1);
            string search = txtSearch.Text?.Trim() ?? string.Empty;
            var list = new List<InventoryItem>();
            using var conn = new SqlConnection(connStr);
            conn.Open();
            string query = @"
        SELECT
            d.BarcodeID,
            k.HoTen,
            c.TenMonDo,
            d.SoTienCam,
            d.NgayCam,
            d.LaiSuatThang
        FROM DonCamDo d
        INNER JOIN KhachHang k ON d.KhachHangID = k.KhachHangID
        LEFT JOIN ChiTietMonDo c ON d.DonID = c.DonID
        WHERE d.TrangThai = N'DangCam'";
            if (from.HasValue)
            {
                query += " AND d.NgayCam >= @from";
            }
            if (to.HasValue)
            {
                query += " AND d.NgayCam <= @to";
            }
            if (!string.IsNullOrEmpty(search))
            {
                query += " AND (k.HoTen LIKE @search OR c.TenMonDo LIKE @search OR d.BarcodeID LIKE @search)";
            }
            query += " ORDER BY d.NgayCam DESC";
            using var cmd = new SqlCommand(query, conn);
            if (from.HasValue) cmd.Parameters.AddWithValue("@from", from.Value);
            if (to.HasValue) cmd.Parameters.AddWithValue("@to", to.Value);
            if (!string.IsNullOrEmpty(search)) cmd.Parameters.AddWithValue("@search", $"%{search}%");
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                DateTime ngayCam = reader.GetDateTime(4);
                decimal laiSuat = reader.IsDBNull(5) ? 2.50m : reader.GetDecimal(5);
                DateTime today = DateTime.Today;
                int soNgayCam = (today - ngayCam).Days;
                decimal uocTinhTienLoi = soNgayCam * (laiSuat / 100 / 30) * reader.GetDecimal(3);
                var item = new InventoryItem
                {
                    BarcodeID = reader.GetString(0),
                    LoaiGiaoDich = "CamDo",
                    TenKhachHang = reader.IsDBNull(1) ? "" : reader.GetString(1),
                    TenMonHang = reader.IsDBNull(2) ? "" : reader.GetString(2),
                    TienCam = reader.GetDecimal(3),
                    NgayCam = ngayCam,
                    NgayToiHan = ngayCam.AddDays(30),
                    SoNgayCam = soNgayCam,
                    UocTinhTienLoi = uocTinhTienLoi
                };
                list.Add(item);
            }

            dgInventory.ItemsSource = list;

            // === TÍNH TỔNG KẾT (an toàn với trường hợp 1 đơn có nhiều món) ===
            if (list.Any())
            {
                var grouped = list.GroupBy(x => x.BarcodeID);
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
    }
}