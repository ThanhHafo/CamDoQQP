using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;

namespace CamDoQQP.Views
{
    public partial class PawnManagementView : UserControl
    {
        private readonly string connectionString = LoginWindow.ConnectionString ??
            "Server=.;Database=CamDoQQP;Integrated Security=true;TrustServerCertificate=true;";
        private int _donID = 0;
        private decimal _soTienCam = 0;
        private decimal _laiSuat = 0;
        private DateTime _ngayCam;
        private string _barcodeID = "";
        private string _trangThai = "";

        public PawnManagementView()
        {
            InitializeComponent();
        }

        private void txtBarcode_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                string barcode = txtBarcode.Text.Trim();
                if (!string.IsNullOrEmpty(barcode))
                {
                    LoadPawnInfo(barcode);
                }
            }
        }

        private void LoadPawnInfo(string barcode)
        {
            // Reset các biến và xóa ảnh cũ để đảm bảo reload dữ liệu mới
            _donID = 0;
            _soTienCam = 0m;
            _laiSuat = 0m;
            _ngayCam = default;
            _barcodeID = "";
            _trangThai = "";
            imgPanel.Children.Clear();
            tblThongBao.Visibility = Visibility.Collapsed;

            try
            {
                using SqlConnection conn = new SqlConnection(connectionString);
                conn.Open();
                string query = @"
                    SELECT d.DonID, d.SoTienCam, d.LaiSuatThang, d.NgayCam, d.GhiChu AS GhiChuDon, d.TrangThai,
                           d.NgayChuoc, d.NgayThanhLy,
                           k.HoTen, k.SoDienThoai, k.CCCD, k.NgaySinh, k.GioiTinh, k.NoiThuongTru,
                           c.TenMonDo, c.DuongDanAnh
                    FROM DonCamDo d
                    JOIN KhachHang k ON d.KhachHangID = k.KhachHangID
                    JOIN ChiTietMonDo c ON d.DonID = c.DonID
                    WHERE d.BarcodeID = @BarcodeID
                    ORDER BY c.ChiTietID";
                using SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@BarcodeID", barcode);
                using SqlDataReader reader = cmd.ExecuteReader();
                var tenMonDos = new List<string>();
                var allImagePaths = new List<string>();
                bool hasData = false;
                string hoTen = "", sdt = "", cccd = "", ghiChu = "", gioiTinh = "", noiThuongTru = "";
                DateTime? ngaySinh = null;
                DateTime? ngayChuoc = null;
                DateTime? ngayThanhLy = null;

                while (reader.Read())
                {
                    hasData = true;
                    // Lấy thông tin chung (chỉ lấy lần đầu)
                    if (_donID == 0)
                    {
                        _donID = reader.GetInt32(reader.GetOrdinal("DonID"));
                        _soTienCam = reader.GetDecimal(reader.GetOrdinal("SoTienCam"));
                        int idxLai = reader.GetOrdinal("LaiSuatThang");
                        _laiSuat = reader.IsDBNull(idxLai) ? 0m : reader.GetDecimal(idxLai);
                        _ngayCam = reader.GetDateTime(reader.GetOrdinal("NgayCam"));
                        hoTen = reader.GetString(reader.GetOrdinal("HoTen"));
                        int idxSDT = reader.GetOrdinal("SoDienThoai");
                        sdt = reader.IsDBNull(idxSDT) ? "" : reader.GetString(idxSDT);
                        int idxCCCD = reader.GetOrdinal("CCCD");
                        cccd = reader.IsDBNull(idxCCCD) ? "" : reader.GetString(idxCCCD);
                        ghiChu = reader.IsDBNull(reader.GetOrdinal("GhiChuDon"))
                            ? "" : reader.GetString(reader.GetOrdinal("GhiChuDon"));
                        int idxNgaySinh = reader.GetOrdinal("NgaySinh");
                        ngaySinh = reader.IsDBNull(idxNgaySinh) ? null : reader.GetDateTime(idxNgaySinh);
                        int idxGioiTinh = reader.GetOrdinal("GioiTinh");
                        gioiTinh = reader.IsDBNull(idxGioiTinh) ? "" : reader.GetString(idxGioiTinh);
                        int idxNoiThuongTru = reader.GetOrdinal("NoiThuongTru");
                        noiThuongTru = reader.IsDBNull(idxNoiThuongTru) ? "" : reader.GetString(idxNoiThuongTru);
                        _trangThai = reader.GetString(reader.GetOrdinal("TrangThai"));
                        int idxNgayChuoc = reader.GetOrdinal("NgayChuoc");
                        ngayChuoc = reader.IsDBNull(idxNgayChuoc) ? null : reader.GetDateTime(idxNgayChuoc);
                        int idxNgayThanhLy = reader.GetOrdinal("NgayThanhLy");
                        ngayThanhLy = reader.IsDBNull(idxNgayThanhLy) ? null : reader.GetDateTime(idxNgayThanhLy);
                    }
                    // Tên món đồ
                    tenMonDos.Add(reader.GetString(reader.GetOrdinal("TenMonDo")));
                    // Đường dẫn ảnh (có thể nhiều ảnh cách nhau bởi dấu phẩy)
                    string duongDanAnh = reader.IsDBNull(reader.GetOrdinal("DuongDanAnh"))
                        ? "" : reader.GetString(reader.GetOrdinal("DuongDanAnh")).Trim();
                    if (!string.IsNullOrWhiteSpace(duongDanAnh))
                    {
                        var paths = duongDanAnh.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                                               .Select(p => p.Trim());
                        allImagePaths.AddRange(paths);
                    }
                }

                if (!hasData)
                {
                    MessageBox.Show("Không tìm thấy đơn cầm đồ với barcode này.",
                                    "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                    ClearInfo();
                    return;
                }

                _barcodeID = barcode;

                // Tính toán số ngày cầm dựa trên trạng thái
                DateTime ngayKetThuc = DateTime.Today;
                if (_trangThai == "DaChuoc" && ngayChuoc.HasValue)
                {
                    ngayKetThuc = ngayChuoc.Value;
                }
                else if (_trangThai == "DaThanhLy" && ngayThanhLy.HasValue)
                {
                    ngayKetThuc = ngayThanhLy.Value;
                }
                int soNgayCam = (ngayKetThuc - _ngayCam).Days + 1;

                // Tính tiền lãi và tổng tiền
                decimal tienLai = 0m;
                if (_trangThai != "DaThanhLy")
                {
                    tienLai = _soTienCam * (_laiSuat / 100m) / 30m * soNgayCam;
                }
                decimal tongTien = _trangThai == "DangCam" ? _soTienCam + tienLai :
                                   _trangThai == "DaChuoc" ? _soTienCam + tienLai : 0m;

                // Hiển thị thông tin
                tblHoTen.Text = hoTen;
                tblSDT.Text = sdt;
                tblCCCD.Text = cccd;
                tblNgaySinh.Text = ngaySinh?.ToString("dd/MM/yyyy") ?? "";
                tblGioiTinh.Text = gioiTinh;
                tblNoiThuongTru.Text = noiThuongTru;
                tblNgayCam.Text = _ngayCam.ToString("dd/MM/yyyy");
                tblTongNgayCam.Text = $"{soNgayCam} ngày";
                tblTrangThai.Text = _trangThai;
                tblTenMonDo.Text = string.Join(", ", tenMonDos);
                tblGhiChu.Text = ghiChu;
                tblSoTienCam.Text = $"{_soTienCam:N0} VND";
                tblLaiSuat.Text = $"{_laiSuat:N2} %";
                tblSoNgayCam.Text = $"{soNgayCam} ngày";
                tblTienLai.Text = $"{tienLai:N0} VND";
                tblTongTien.Text = $"{tongTien:N0} VND";

                // Hiển thị ảnh
                foreach (string path in allImagePaths.Distinct())
                {
                    try
                    {
                        var bitmap = new BitmapImage();
                        bitmap.BeginInit();
                        bitmap.UriSource = new Uri(path, UriKind.Absolute);
                        bitmap.CacheOption = BitmapCacheOption.OnLoad;
                        bitmap.EndInit();
                        Image img = new Image
                        {
                            Source = bitmap,
                            Width = 180,
                            Height = 140,
                            Stretch = System.Windows.Media.Stretch.Uniform,
                            Margin = new Thickness(8),
                            Tag = path
                        };
                        img.MouseLeftButtonDown += Image_MouseLeftButtonDown;
                        imgPanel.Children.Add(img);
                    }
                    catch
                    {
                        // Bỏ qua nếu ảnh không load được
                    }
                }

                // Xử lý trạng thái: disable nút và hiển thị thông báo nếu không phải DangCam
                bool isDangCam = _trangThai == "DangCam";
                btnChuocDo.IsEnabled = isDangCam;
                btnThanhLy.IsEnabled = isDangCam;

                if (!isDangCam)
                {
                    string thongBao = _trangThai == "DaChuoc" ? "Đơn hàng này đã được chuộc đồ rồi." : "Đơn hàng này đã được thanh lý rồi.";
                    tblThongBao.Text = thongBao;
                    tblThongBao.Visibility = Visibility.Visible;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi kết nối hoặc truy vấn: " + ex.Message,
                                "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Image_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is Image img && img.Tag is string path && !string.IsNullOrEmpty(path))
            {
                try
                {
                    Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Không thể mở ảnh: " + ex.Message, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void ClearInfo()
        {
            _donID = 0;
            _barcodeID = "";
            _trangThai = "";
            tblHoTen.Text = "";
            tblSDT.Text = "";
            tblCCCD.Text = "";
            tblNgaySinh.Text = "";
            tblGioiTinh.Text = "";
            tblNoiThuongTru.Text = "";
            tblNgayCam.Text = "";
            tblTongNgayCam.Text = "";
            tblTrangThai.Text = "";
            tblTenMonDo.Text = "";
            tblGhiChu.Text = "";
            imgPanel.Children.Clear();
            tblSoTienCam.Text = "0 VND";
            tblLaiSuat.Text = "0 %";
            tblSoNgayCam.Text = "0 ngày";
            tblTienLai.Text = "0 VND";
            tblTongTien.Text = "0 VND";
            tblThongBao.Visibility = Visibility.Collapsed;
            txtBarcode.Text = "";
            txtBarcode.Focus();
            btnChuocDo.IsEnabled = false;
            btnThanhLy.IsEnabled = false;
        }

        private void InsertLog(string hanhDong, string chiTiet)
        {
            try
            {
                using SqlConnection conn = new SqlConnection(connectionString);
                conn.Open();
                string query = "INSERT INTO Logs (HanhDong, ChiTiet) VALUES (@HanhDong, @ChiTiet)";
                using SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@HanhDong", hanhDong);
                cmd.Parameters.AddWithValue("@ChiTiet", chiTiet);
                cmd.ExecuteNonQuery();
            }
            catch { /* Bỏ qua lỗi log */ }
        }

        private void ChuocDo_Click(object sender, RoutedEventArgs e)
        {
            if (_donID == 0)
            {
                MessageBox.Show("Vui lòng nhập barcode để tải thông tin đơn trước.", "Thông báo");
                return;
            }

            int soNgayCam = (DateTime.Today - _ngayCam).Days + 1;
            decimal tienLai = _soTienCam * (_laiSuat / 100m) / 30m * soNgayCam;
            decimal tongTien = _soTienCam + tienLai;

            var result = MessageBox.Show($"Khách hàng sẽ thanh toán: {tongTien:N0} VND\nBạn có chắc chắn chuộc đồ?",
                                         "Xác nhận chuộc đồ", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result != MessageBoxResult.Yes) return;

            try
            {
                using SqlConnection conn = new SqlConnection(connectionString);
                conn.Open();
                using var transaction = conn.BeginTransaction();
                // Cập nhật trạng thái đơn
                string updateDon = "UPDATE DonCamDo SET TrangThai = N'DaChuoc', NgayChuoc = GETDATE() WHERE DonID = @DonID";
                using (var cmd = new SqlCommand(updateDon, conn, transaction))
                {
                    cmd.Parameters.AddWithValue("@DonID", _donID);
                    cmd.ExecuteNonQuery();
                }
                // Thêm giao dịch
                string insertGD = @"INSERT INTO GiaoDich (DonID, BarcodeID, HoTenKH, SoDienThoai, CCCD, TenMonDo, LoaiGiaoDich, SoTienGiaoDich, TienLai)
                                    VALUES (@DonID, @BarcodeID, @HoTenKH, @SoDienThoai, @CCCD, @TenMonDo, N'ChuocDo', @SoTien, @TienLai)";
                using (var cmd = new SqlCommand(insertGD, conn, transaction))
                {
                    cmd.Parameters.AddWithValue("@DonID", _donID);
                    cmd.Parameters.AddWithValue("@BarcodeID", _barcodeID);
                    cmd.Parameters.AddWithValue("@HoTenKH", tblHoTen.Text);
                    cmd.Parameters.AddWithValue("@SoDienThoai", tblSDT.Text);
                    cmd.Parameters.AddWithValue("@CCCD", tblCCCD.Text);
                    cmd.Parameters.AddWithValue("@TenMonDo", tblTenMonDo.Text);
                    cmd.Parameters.AddWithValue("@SoTien", tongTien);
                    cmd.Parameters.AddWithValue("@TienLai", tienLai);
                    cmd.ExecuteNonQuery();
                }
                transaction.Commit();

                // Log chi tiết
                string chiTietLog = $"Chuộc đồ đơn ID: {_donID}, Khách hàng: {tblHoTen.Text}, CCCD: {tblCCCD.Text}, SDT: {tblSDT.Text}, Ngày sinh: {tblNgaySinh.Text}, Giới tính: {tblGioiTinh.Text}, Địa chỉ: {tblNoiThuongTru.Text}, Món đồ: {tblTenMonDo.Text}, Số tiền thanh toán: {tongTien:N0} VND, Tiền lãi: {tienLai:N0} VND, Trạng thái: DaChuoc";
                InsertLog("Chuộc đồ", chiTietLog);

                MessageBox.Show("Chuộc đồ thành công!", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
                ClearInfo();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi khi chuộc đồ: " + ex.Message, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ThanhLy_Click(object sender, RoutedEventArgs e)
        {
            if (_donID == 0)
            {
                MessageBox.Show("Vui lòng nhập barcode để tải thông tin đơn trước.", "Thông báo");
                return;
            }

            var result = MessageBox.Show("Bạn có chắc chắn muốn thanh lý món đồ này?\nHành động này không thể hoàn tác.",
                                         "Xác nhận thanh lý", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (result != MessageBoxResult.Yes) return;

            try
            {
                using SqlConnection conn = new SqlConnection(connectionString);
                conn.Open();
                using var transaction = conn.BeginTransaction();
                string updateDon = "UPDATE DonCamDo SET TrangThai = N'DaThanhLy', NgayThanhLy = GETDATE() WHERE DonID = @DonID";
                using (var cmd = new SqlCommand(updateDon, conn, transaction))
                {
                    cmd.Parameters.AddWithValue("@DonID", _donID);
                    cmd.ExecuteNonQuery();
                }
                string insertGD = @"INSERT INTO GiaoDich (DonID, BarcodeID, HoTenKH, SoDienThoai, CCCD, TenMonDo, LoaiGiaoDich, SoTienGiaoDich, TienLai)
                                    VALUES (@DonID, @BarcodeID, @HoTenKH, @SoDienThoai, @CCCD, @TenMonDo, N'ThanhLy', 0, 0)";
                using (var cmd = new SqlCommand(insertGD, conn, transaction))
                {
                    cmd.Parameters.AddWithValue("@DonID", _donID);
                    cmd.Parameters.AddWithValue("@BarcodeID", _barcodeID);
                    cmd.Parameters.AddWithValue("@HoTenKH", tblHoTen.Text);
                    cmd.Parameters.AddWithValue("@SoDienThoai", tblSDT.Text);
                    cmd.Parameters.AddWithValue("@CCCD", tblCCCD.Text);
                    cmd.Parameters.AddWithValue("@TenMonDo", tblTenMonDo.Text);
                    cmd.ExecuteNonQuery();
                }
                transaction.Commit();

                // Log chi tiết
                string chiTietLog = $"Thanh lý đơn ID: {_donID}, Khách hàng: {tblHoTen.Text}, CCCD: {tblCCCD.Text}, SDT: {tblSDT.Text}, Ngày sinh: {tblNgaySinh.Text}, Giới tính: {tblGioiTinh.Text}, Địa chỉ: {tblNoiThuongTru.Text}, Món đồ: {tblTenMonDo.Text}, Trạng thái: DaThanhLy";
                InsertLog("Thanh lý", chiTietLog);

                MessageBox.Show("Thanh lý thành công!", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
                ClearInfo();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi khi thanh lý: " + ex.Message, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}