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
    /// Interaction logic for TransactionView.xaml
    /// </summary>
    public partial class TransactionView : UserControl
    {
        private static readonly string connStr;
        private List<TransactionItem> currentList = new List<TransactionItem>();

        static TransactionView()
        {
            var config = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .Build();
            connStr = config.GetConnectionString("CamDoQQPConnection") ?? throw new InvalidOperationException("Connection string 'CamDoQQPConnection' not found.");
        }

        public TransactionView()
        {
            InitializeComponent();
            dpFrom.SelectedDate = DateTime.Today;
            dpTo.SelectedDate = DateTime.Today;
            dpFrom.SelectedDateChanged += (s, e) => LoadData();
            dpTo.SelectedDateChanged += (s, e) => LoadData();
            cbLoai.SelectionChanged += (s, e) => LoadData();
            LoadData();
        }

        private void LoadData()
        {
            if (!dpFrom.SelectedDate.HasValue || !dpTo.SelectedDate.HasValue)
            {
                MessageBox.Show("Vui lòng chọn ngày bắt đầu và kết thúc.");
                return;
            }

            DateTime from = dpFrom.SelectedDate.Value.Date;
            DateTime to = dpTo.SelectedDate.Value.Date.AddDays(1).AddSeconds(-1);

            string? selectedLoai = (cbLoai.SelectedItem as ComboBoxItem)?.Content?.ToString();
            string? loai = null;
            if (selectedLoai != "Tất cả")
            {
                loai = selectedLoai switch
                {
                    "Cầm đồ" => "CamDo",
                    "Chuộc đồ" => "ChuocDo",
                    "Thanh lý" => "ThanhLy",
                    _ => null
                };
            }

            currentList.Clear();

            using var conn = new SqlConnection(connStr);
            conn.Open();

            string query = @"
                SELECT g.BarcodeID, g.NgayGiaoDich, g.LoaiGiaoDich, g.HoTenKH, g.SoDienThoai, g.CCCD, g.TenMonDo, g.SoTienGiaoDich, g.TienLai, d.SoTienCam
                FROM GiaoDich g
                INNER JOIN DonCamDo d ON g.DonID = d.DonID
                WHERE g.NgayGiaoDich BETWEEN @from AND @to";

            if (!string.IsNullOrEmpty(loai))
            {
                query += " AND g.LoaiGiaoDich = @loai";
            }

            query += " ORDER BY g.NgayGiaoDich DESC, g.BarcodeID DESC";

            using var cmd = new SqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@from", from);
            cmd.Parameters.AddWithValue("@to", to);
            if (!string.IsNullOrEmpty(loai))
            {
                cmd.Parameters.AddWithValue("@loai", loai);
            }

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
                    TienLai = reader.IsDBNull(8) ? null : reader.GetDecimal(8),
                    TienCam = reader.GetDecimal(9)
                };

                // Sửa logic tính TongTien: Đối với loại "ChuocDo", SoTienGiaoDich đã bao gồm lãi, nên không cộng thêm TienLai
                if (item.LoaiGiaoDich == "ChuocDo")
                {
                    item.TongTien = item.SoTienGiaoDich;
                }
                else
                {
                    item.TongTien = item.SoTienGiaoDich + (item.TienLai ?? 0);
                }

                currentList.Add(item);
            }

            dgTransactions.ItemsSource = null; // Để force refresh
            dgTransactions.ItemsSource = currentList;

            UpdateAggregates();
            UpdateFooterSummary();

            spDetails.Visibility = Visibility.Visible;
        }

        private void UpdateAggregates()
        {
            decimal totalCam = currentList.Where(i => i.LoaiGiaoDich == "CamDo").Sum(i => i.TienCam);
            decimal totalChuoc = currentList.Where(i => i.LoaiGiaoDich == "ChuocDo").Sum(i => i.TongTien);
            decimal totalThanhLy = currentList.Where(i => i.LoaiGiaoDich == "ThanhLy").Sum(i => i.SoTienGiaoDich);
            decimal totalLoi = currentList.Sum(i => i.TienLai ?? 0);
            decimal tienConLai = totalChuoc - totalCam - totalThanhLy;

            txtTotalCam.Text = totalCam.ToString("N0");
            txtTotalChuoc.Text = totalChuoc.ToString("N0");
            txtTotalThanhLy.Text = totalThanhLy.ToString("N0");
            txtTotalLoi.Text = totalLoi.ToString("N0");
            txtTienConLai.Text = tienConLai.ToString("N0");
        }

        private void UpdateFooterSummary()
        {
            int soDon = currentList.Count;
            decimal tongTienCam = currentList.Sum(i => i.TienCam);
            decimal tongTienLoi = currentList.Sum(i => i.TienLai ?? 0);
            decimal tongTatCa = currentList.Sum(i => i.TongTien);

            txtTongCongLabel.Text = $"Tổng cộng ({soDon} đơn):";
            txtTongCam.Text = tongTienCam.ToString("N0");
            txtTongLoi.Text = tongTienLoi.ToString("N0");
            txtTongTatCa.Text = tongTatCa.ToString("N0");
        }

        private void dgTransactions_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {

        }
    }
}