using CamDoQQP.Models;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Printing;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using ZXing;
using ZXing.Common;
using ZXing.Rendering;
using ZXing.Windows.Compatibility;

namespace CamDoQQP.Views
{
    public partial class PawnView : UserControl
    {
        private string previousSoTienCamText = "";
        private string previousLaiSuatText = "";
        private static readonly string connStr;
        private List<BitmapSource> capturedImages = new List<BitmapSource>(); // Danh sách ảnh tạm thời
        private bool isEditMode = false;
        private int _currentDonId = 0;
        private int _currentChiTietId = 0;
        private List<string> _oldImagePaths = new List<string>();
        private static readonly CultureInfo viCulture = new CultureInfo("vi-VN");
        enum PawnFormMode
        {
            Create,     // Đang tạo đơn mới
            ViewOnly,   // Đã thêm xong, chỉ xem – in – hủy
            Edit        // Đang sửa đơn cũ
        }
        private PawnFormMode _mode = PawnFormMode.Create;
        static PawnView()
        {
            var config = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .Build();
            connStr = config.GetConnectionString("CamDoQQPConnection") ?? throw new InvalidOperationException("Connection string 'CamDoQQPConnection' not found.");
        }
        public PawnView()
        {
            InitializeComponent();
            dpNgayCam.SelectedDate = DateTime.Today;
            txtBarcodeID.Text = GenerateBarcodeID();
            LoadPawnList();
            SetButtonStates(false);
            previousLaiSuatText = txtLaiSuatThang.Text;
            txtCCCD.LostFocus += CustomerField_LostFocus;
            txtSoDienThoai.LostFocus += CustomerField_LostFocus;
        }
        private void SetButtonStates(bool isEdit)
        {
            btnAdd.IsEnabled = !isEdit;
            btnSave.IsEnabled = isEdit;
            btnPrint.IsEnabled = isEdit;
            btnCancel.IsEnabled = isEdit;
            btnReset.IsEnabled = true; // Luôn enable
        }
        private void ScanQR_Click(object sender, RoutedEventArgs e)
        {
            CameraWindow cam = new CameraWindow(CamDoQQP.Models.CameraMode.ScanQR);
            if (cam.ShowDialog() == true && !string.IsNullOrEmpty(cam.QRResult))
            {
                ParseCCCD(cam.QRResult);
            }
        }
        private void AddImage_Click(object sender, RoutedEventArgs e)
        {
            CameraWindow cam = new CameraWindow(CameraMode.CaptureImage);
            if (cam.ShowDialog() == true && cam.CapturedImage != null)
            {
                capturedImages.Add(cam.CapturedImage);
                UpdateImageDisplay();
            }
        }
        private void UpdateImageDisplay()
        {
            wrapImages.Children.Clear();
            for (int i = 0; i < capturedImages.Count; i++)
            {
                var image = capturedImages[i];
                var border = new Border
                {
                    Width = 80,
                    Height = 80,
                    Margin = new Thickness(5),
                    BorderBrush = Brushes.Gray,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(4)
                };
                var img = new Image
                {
                    Source = image,
                    Stretch = Stretch.Uniform
                };
                var deleteButton = new Button
                {
                    Content = "X",
                    Width = 20,
                    Height = 20,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Top,
                    Margin = new Thickness(0, -10, -10, 0),
                    Background = Brushes.Red,
                    Foreground = Brushes.White,
                    Cursor = Cursors.Hand,
                    Tag = i // Lưu index để xóa
                };
                deleteButton.Click += DeleteImage_Click;
                var grid = new Grid();
                grid.Children.Add(img);
                grid.Children.Add(deleteButton);
                border.Child = grid;
                wrapImages.Children.Add(border);
            }
        }
        private void DeleteImage_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is int index)
            {
                capturedImages.RemoveAt(index);
                UpdateImageDisplay();
            }
        }
        private void ParseCCCD(string qrText)
        {
            try
            {
                string[] parts = qrText.Split('|');
                if (parts.Length < 6 || parts.Length > 7)
                {
                    MessageBox.Show("QR CCCD không hợp lệ (số trường không đúng)");
                    return;
                }
                txtCCCD.Text = parts[0].Trim();
                int startIndex = 1;
                if (parts.Length == 7)
                {
                    startIndex = 2;
                }
                txtHoTen.Text = parts[startIndex].Trim();
                if (DateTime.TryParseExact(
                        parts[startIndex + 1].Trim(),
                        "ddMMyyyy",
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.None,
                        out DateTime dob))
                {
                    dpNgaySinh.SelectedDate = dob;
                }
                string gioiTinh = parts[startIndex + 2].Trim();
                if (gioiTinh == "Nam" || gioiTinh == "Nữ" || gioiTinh == "Khác")
                {
                    cbGioiTinh.Text = gioiTinh;
                }
                else
                {
                    cbGioiTinh.Text = "";
                }
                txtNoiThuongTru.Text = parts[startIndex + 3].Trim();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không đọc được dữ liệu CCCD: " + ex.Message);
            }
        }

        private void txtSoDienThoai_TextChanged(object sender, EventArgs e)
        {
            if (sender is not TextBox tb) return;
            string raw = tb.Text.Replace(".", "").Replace(",", "");
            if (string.IsNullOrEmpty(raw)) return;
            if (!decimal.TryParse(raw, out decimal value))
            {
                tb.Text = previousSoTienCamText;
                tb.SelectionStart = tb.Text.Length;
                return;
            }
            if (value > 999_999_999)
            {
                tb.Text = previousSoTienCamText;
                tb.SelectionStart = tb.Text.Length;
                return;
            }
        }
        private void txtSoTienCam_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (sender is not TextBox tb) return;
            string raw = tb.Text.Replace(".", "").Replace(",", "");
            if (string.IsNullOrEmpty(raw)) return;
            if (!decimal.TryParse(raw, out decimal value))
            {
                tb.Text = previousSoTienCamText;
                tb.SelectionStart = tb.Text.Length;
                return;
            }
            if (value > 10_000_000_000)
            {
                tb.Text = previousSoTienCamText;
                tb.SelectionStart = tb.Text.Length;
                return;
            }
            string formatted = value.ToString("N0", viCulture);
            tb.Text = formatted;
            tb.SelectionStart = tb.Text.Length;
            txtSoTienBangChu.Text = NumberToVietnameseWords(value);
            previousSoTienCamText = formatted;
        }
        private void txtLaiSuatThang_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            string input = e.Text;
            if (!char.IsDigit(input[0]) && input != "," && input != ".")
            {
                e.Handled = true;
            }
        }
        private void txtLaiSuatThang_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (sender is not TextBox tb) return;
            string text = tb.Text.Replace(".", ",");
            int commaCount = text.Count(c => c == ',');
            if (commaCount > 1 || (!string.IsNullOrEmpty(text) && !decimal.TryParse(text, NumberStyles.Any, viCulture, out _)))
            {
                tb.Text = previousLaiSuatText;
                tb.SelectionStart = tb.Text.Length;
                return;
            }
            previousLaiSuatText = text;
            tb.Text = text;
            tb.SelectionStart = tb.Text.Length;
        }
        private void NumericOnly_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !char.IsDigit(e.Text[0]);
        }
        private string NumberToVietnameseWords(decimal number)
        {
            if (number == 0) return "Không đồng";
            string[] units = { "", "nghìn", "triệu", "tỷ" };
            int unitIndex = 0;
            string result = "";
            while (number > 0)
            {
                decimal part = number % 1000;
                if (part > 0)
                {
                    result = part.ToString("N0") + " " + units[unitIndex] + " " + result;
                }
                number = Math.Floor(number / 1000);
                unitIndex++;
            }
            return result.Trim() + " đồng";
        }
        private string GenerateBarcodeID()
        {
            string datePart = DateTime.Today.ToString("ddMMyy");

            int nextNumber = GetMaxPawnNumberToday() + 1;

            // Giới hạn tối đa 99 đơn/ngày (nếu vượt thì cần xử lý khác, nhưng hiếm xảy ra)
            if (nextNumber > 99)
            {
                throw new Exception("Hôm nay đã đạt giới hạn 99 đơn! Vui lòng liên hệ quản trị viên.");
                // Hoặc bạn có thể mở rộng thành 3 chữ số: "D3" thay vì "D2"
            }

            string numPart = nextNumber.ToString("D2"); // Đảm bảo 2 chữ số: 01, 02, ..., 99

            return datePart + numPart;
        }

        private int GetMaxPawnNumberToday()
        {
            using var conn = new SqlConnection(connStr);
            conn.Open();

            // Lấy 2 ký tự cuối của BarcodeID lớn nhất trong ngày hôm nay
            string query = @"
                    SELECT ISNULL(MAX(CAST(RIGHT(BarcodeID, 2) AS INT)), 0)
                    FROM DonCamDo 
                    WHERE BarcodeID LIKE @DatePattern 
                      AND LEN(BarcodeID) = 8";  // Đảm bảo đúng định dạng ddMMyy + 2 số

            using var cmd = new SqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@DatePattern", DateTime.Today.ToString("ddMMyy") + "%");

            return (int)cmd.ExecuteScalar();
        }
        private void dgPawnList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgPawnList.SelectedItem is not DonCamDo selectedDon)
                return;
            // === Load thông tin khách hàng và đơn ===
            txtCCCD.Text = selectedDon.KhachHang?.CCCD ?? "";
            txtHoTen.Text = selectedDon.KhachHang?.HoTen ?? "";
            dpNgaySinh.SelectedDate = selectedDon.KhachHang?.NgaySinh;
            cbGioiTinh.Text = selectedDon.KhachHang?.GioiTinh ?? "";
            txtNoiThuongTru.Text = selectedDon.KhachHang?.NoiThuongTru ?? "";
            txtSoDienThoai.Text = selectedDon.KhachHang?.SoDienThoai ?? "";
            txtBarcodeID.Text = selectedDon.BarcodeID ?? "";
            dpNgayCam.SelectedDate = selectedDon.NgayCam;
            txtSoTienCam.Text = selectedDon.SoTienCam.ToString("N0", viCulture);
            previousSoTienCamText = txtSoTienCam.Text;
            txtLaiSuatThang.Text = selectedDon.LaiSuatThang?.ToString("N2", viCulture) ?? "2,50";
            previousLaiSuatText = txtLaiSuatThang.Text;
            txtGhiChuMonDo.Text = selectedDon.GhiChu ?? "";
            // === QUAN TRỌNG: Luôn xóa ảnh cũ trước khi load đơn mới ===
            capturedImages.Clear();
            _oldImagePaths.Clear();
            wrapImages.Children.Clear(); // Xóa hiển thị ảnh ngay lập tức
            txtTenMonDo.Text = "";
            _currentChiTietId = 0;
            // === Chỉ load ảnh nếu có chi tiết món đồ và có đường dẫn ảnh ===
            var chi = selectedDon.ChiTietMonDos?.FirstOrDefault();
            if (chi != null)
            {
                txtTenMonDo.Text = chi.TenMonDo ?? "";
                _currentChiTietId = chi.ChiTietID;
                if (!string.IsNullOrWhiteSpace(chi.DuongDanAnh))
                {
                    var paths = chi.DuongDanAnh.Split(',')
                                              .Select(p => p.Trim())
                                              .Where(p => !string.IsNullOrEmpty(p));
                    foreach (var path in paths)
                    {
                        try
                        {
                            var bitmap = new BitmapImage();
                            bitmap.BeginInit();
                            bitmap.UriSource = new Uri(path, UriKind.Absolute);
                            bitmap.CacheOption = BitmapCacheOption.OnLoad;
                            bitmap.EndInit();
                            bitmap.Freeze(); // Đề phòng lỗi cross-thread
                            capturedImages.Add(bitmap);
                            _oldImagePaths.Add(path);
                        }
                        catch (Exception ex)
                        {
                            // Bỏ qua ảnh lỗi, không làm gián đoạn
                            System.Diagnostics.Debug.WriteLine($"Không load được ảnh: {path} - {ex.Message}");
                        }
                    }
                    UpdateImageDisplay(); // Hiển thị lại ảnh mới
                }
                // Nếu không có ảnh → đã clear ở trên, không cần làm gì thêm
            }
            // Nếu không có chi → đã clear ở trên
            _currentDonId = selectedDon.DonID;
            _mode = PawnFormMode.Edit;
            UpdateUIByMode();
            isEditMode = true;
            SetButtonStates(true);
        }
        private bool ValidateInputs()
        {
            // Kiểm tra bắt buộc: Họ tên khách hàng
            if (string.IsNullOrWhiteSpace(txtHoTen.Text))
            {
                MessageBox.Show("Vui lòng nhập họ tên khách hàng.");
                return false;
            }

            // Kiểm tra CCCD: nếu có nhập thì phải là số
            if (!string.IsNullOrWhiteSpace(txtCCCD.Text))
            {
                if (!long.TryParse(txtCCCD.Text.Trim(), out _))
                {
                    MessageBox.Show("CCCD phải là số (nếu có nhập).");
                    return false;
                }
            }

            // Kiểm tra Số điện thoại: nếu có nhập thì phải là số
            if (!string.IsNullOrWhiteSpace(txtSoDienThoai.Text))
            {
                if (!long.TryParse(txtSoDienThoai.Text.Trim(), out _))
                {
                    MessageBox.Show("Số điện thoại phải là số (nếu có nhập).");
                    return false;
                }
            }

            // Kiểm tra bắt buộc thông tin cầm đồ
            if (string.IsNullOrWhiteSpace(txtBarcodeID.Text))
            {
                MessageBox.Show("Barcode không được để trống.");
                return false;
            }

            if (dpNgayCam.SelectedDate == null)
            {
                MessageBox.Show("Vui lòng chọn ngày cầm đồ.");
                return false;
            }

            if (string.IsNullOrWhiteSpace(txtTenMonDo.Text))
            {
                MessageBox.Show("Vui lòng nhập tên món đồ.");
                return false;
            }

            string rawSoTien = txtSoTienCam.Text.Replace(".", "").Replace(",", "");
            if (!decimal.TryParse(rawSoTien, out decimal soTienCam) || soTienCam <= 0)
            {
                MessageBox.Show("Số tiền cầm phải là số lớn hơn 0.");
                return false;
            }

            if (!decimal.TryParse(txtLaiSuatThang.Text, NumberStyles.Any, viCulture, out decimal laiSuat) || laiSuat < 0)
            {
                MessageBox.Show("Lãi suất phải là số không âm.");
                return false;
            }

            return true;
        }
        private void AddPawn_Click(object sender, RoutedEventArgs e)
        {
            if (isEditMode) return;
            if (string.IsNullOrWhiteSpace(txtTenMonDo.Text))
            {
                MessageBox.Show("Vui lòng nhập tên món đồ");
                return;
            }
            if (!ValidateInputs()) return;
            string rawSoTien = txtSoTienCam.Text.Replace(".", "").Replace(",", "");
            decimal soTienCam = decimal.Parse(rawSoTien);
            decimal laiSuat = decimal.Parse(txtLaiSuatThang.Text, NumberStyles.Any, viCulture);
            // --- Tạo khách hàng mới cho mỗi đơn ---
            KhachHang kh = new KhachHang
            {
                CCCD = txtCCCD.Text.Trim(),
                HoTen = txtHoTen.Text.Trim(),
                NgaySinh = dpNgaySinh.SelectedDate,
                GioiTinh = cbGioiTinh.Text,
                NoiThuongTru = txtNoiThuongTru.Text.Trim(),
                SoDienThoai = txtSoDienThoai.Text.Trim(),
            };
            int khId = InsertCustomer(kh);
            // --- Tạo đơn cầm đồ ---
            string barcode = txtBarcodeID.Text;
            DateTime ngayCam = dpNgayCam.SelectedDate ?? DateTime.Today;
            DonCamDo don = new DonCamDo
            {
                BarcodeID = barcode,
                KhachHangID = khId,
                NgayCam = ngayCam,
                SoTienCam = soTienCam,
                LaiSuatThang = laiSuat,
                GhiChu = txtGhiChuMonDo.Text,
                TrangThai = "DangCam"
            };
            int donId = InsertDonCamDo(don);
            // --- Lưu ảnh và chi tiết món đồ ---
            string? imagePaths = SaveImages(barcode);
            ChiTietMonDo chiTiet = new ChiTietMonDo
            {
                DonID = donId,
                TenMonDo = txtTenMonDo.Text.Trim(),
                DuongDanAnh = imagePaths
            };
            InsertChiTietMonDo(chiTiet);
            // --- THÊM GIAO DỊCH MỚI VỚI CẤU TRÚC DENORMALIZED ---
            GiaoDich gd = new GiaoDich
            {
                DonID = donId,
                BarcodeID = barcode,
                HoTenKH = kh.HoTen ?? "",
                SoDienThoai = kh.SoDienThoai,
                CCCD = kh.CCCD,
                TenMonDo = chiTiet.TenMonDo,
                LoaiGiaoDich = "CamDo",
                NgayGiaoDich = DateTime.Now,
                SoTienGiaoDich = soTienCam,
                TienLai = 0, // Cầm đồ không có lãi lúc tạo
                GhiChu = txtGhiChuMonDo.Text
            };
            InsertGiaoDich(gd);
            // --- Lưu log với chi tiết đầy đủ ---
            string chiTietLog = $"Khách hàng: {kh.HoTen}, CCCD: {kh.CCCD}, SDT: {kh.SoDienThoai}, Món đồ: {chiTiet.TenMonDo}, Số tiền cầm: {soTienCam:N0}, Lãi suất: {laiSuat:N2}%";
            InsertLog("Thêm mới đơn cầm đồ", chiTietLog);
            // --- Hoàn tất ---
            LoadPawnList();

            /* 👉 KHÔNG ClearFields() */
            _currentDonId = donId;
            isEditMode = false;

            /* 👉 CHUYỂN SANG VIEW ONLY */
            _mode = PawnFormMode.ViewOnly;
            UpdateUIByMode();

            MessageBox.Show("Đơn cầm đồ đã được thêm thành công!");
        }

        private void SetInputsEnabled(bool enabled)
        {
            txtCCCD.IsReadOnly = !enabled;
            txtHoTen.IsReadOnly = !enabled;
            txtNoiThuongTru.IsReadOnly = !enabled;
            txtSoDienThoai.IsReadOnly = !enabled;
            txtTenMonDo.IsReadOnly = !enabled;
            txtSoTienCam.IsReadOnly = !enabled;
            txtLaiSuatThang.IsReadOnly = !enabled;
            txtGhiChuMonDo.IsReadOnly = !enabled;

            dpNgaySinh.IsEnabled = enabled;
            dpNgayCam.IsEnabled = enabled;
            cbGioiTinh.IsEnabled = enabled;

            btnAddImage.IsEnabled = enabled;
            btnScanQR.IsEnabled = enabled;
        }

        private void UpdateUIByMode()
        {
            switch (_mode)
            {
                case PawnFormMode.Create:
                    SetInputsEnabled(true);
                    btnAdd.IsEnabled = true;
                    btnSave.IsEnabled = false;
                    btnPrint.IsEnabled = false;
                    btnCancel.IsEnabled = false;
                    btnReset.IsEnabled = true;
                    break;

                case PawnFormMode.ViewOnly:
                    SetInputsEnabled(false);
                    btnAdd.IsEnabled = false;
                    btnSave.IsEnabled = false;
                    btnPrint.IsEnabled = true;
                    btnCancel.IsEnabled = true;
                    btnReset.IsEnabled = true;
                    break;

                case PawnFormMode.Edit:
                    SetInputsEnabled(true);
                    btnAdd.IsEnabled = false;
                    btnSave.IsEnabled = true;
                    btnPrint.IsEnabled = true;
                    btnCancel.IsEnabled = true;
                    btnReset.IsEnabled = true;
                    break;
            }
        }


        private void SavePawn_Click(object sender, RoutedEventArgs e)
        {
            if (!isEditMode) return;
            var confirmResult = MessageBox.Show(
                "Bạn có chắc chắn chỉnh sửa đơn cầm đồ này không?",
                "Xác nhận chỉnh sửa",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (confirmResult != MessageBoxResult.Yes)
            {
                // Người dùng chọn No → hủy thao tác lưu
                return;
            }
            if (string.IsNullOrWhiteSpace(txtTenMonDo.Text))
            {
                MessageBox.Show("Vui lòng nhập tên món đồ");
                return;
            }
            if (!ValidateInputs()) return;
            string rawSoTien = txtSoTienCam.Text.Replace(".", "").Replace(",", "");
            decimal soTienCam = decimal.Parse(rawSoTien);
            decimal laiSuat = decimal.Parse(txtLaiSuatThang.Text, NumberStyles.Any, viCulture);
            int khId = GetKhachHangIdFromDon(_currentDonId);
            KhachHang kh = new KhachHang
            {
                KhachHangID = khId,
                CCCD = txtCCCD.Text,
                HoTen = txtHoTen.Text,
                NgaySinh = dpNgaySinh.SelectedDate,
                GioiTinh = cbGioiTinh.Text,
                NoiThuongTru = txtNoiThuongTru.Text,
                SoDienThoai = txtSoDienThoai.Text,
            };
            UpdateCustomer(kh);
            DateTime ngayCam = dpNgayCam.SelectedDate ?? DateTime.Today;
            DonCamDo don = new DonCamDo
            {
                DonID = _currentDonId,
                BarcodeID = txtBarcodeID.Text,
                KhachHangID = khId,
                NgayCam = ngayCam,
                SoTienCam = soTienCam,
                LaiSuatThang = laiSuat,
                GhiChu = txtGhiChuMonDo.Text,
                TrangThai = "DangCam"
            };
            UpdateDonCamDo(don);
            string barcode = txtBarcodeID.Text;
            string? newImagePaths = SaveImages(barcode);
            string[] newPathsArray = newImagePaths?.Split(',').Select(p => p.Trim()).ToArray() ?? new string[0];
            foreach (var oldPath in _oldImagePaths)
            {
                if (!newPathsArray.Contains(oldPath))
                {
                    try
                    {
                        File.Delete(oldPath);
                    }
                    catch { }
                }
            }
            ChiTietMonDo chi = new ChiTietMonDo
            {
                ChiTietID = _currentChiTietId,
                DonID = _currentDonId,
                TenMonDo = txtTenMonDo.Text,
                DuongDanAnh = newImagePaths
            };
            UpdateChiTietMonDo(chi);
            // --- Lưu log với chi tiết đầy đủ ---
            string chiTietLog = $"Khách hàng: {kh.HoTen}, CCCD: {kh.CCCD}, SDT: {kh.SoDienThoai}, Món đồ: {chi.TenMonDo}, Số tiền cầm: {soTienCam:N0}, Lãi suất: {laiSuat:N2}%";
            InsertLog("Chỉnh sửa đơn cầm đồ", chiTietLog);
            LoadPawnList();
            ClearFields();
            isEditMode = false;
            SetButtonStates(false);
            txtBarcodeID.Text = GenerateBarcodeID();
            dgPawnList.SelectedItem = null;
            MessageBox.Show("Đã lưu chỉnh sửa!");
        }
        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            if (!isEditMode) return;
            var confirm = MessageBox.Show("Bạn có chắc chắn muốn hủy (xóa) đơn cầm đồ này?", "Xác nhận hủy", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (confirm == MessageBoxResult.Yes)
            {
                // --- Lấy chi tiết để log trước khi xóa ---
                string chiTietLog = $"Khách hàng: {txtHoTen.Text}, CCCD: {txtCCCD.Text}, SDT: {txtSoDienThoai.Text}, Món đồ: {txtTenMonDo.Text}, Số tiền cầm: {txtSoTienCam.Text}, Lãi suất: {txtLaiSuatThang.Text}%";
                DeleteDonCamDo(_currentDonId);
                InsertLog("Hủy đơn cầm đồ", chiTietLog);
                LoadPawnList();
                ClearFields();
                isEditMode = false;
                SetButtonStates(false);
                txtBarcodeID.Text = GenerateBarcodeID();
                dgPawnList.SelectedItem = null;
                MessageBox.Show("Đã hủy đơn cầm đồ thành công!", "Thông báo");
            }
            _mode = PawnFormMode.Create;
            UpdateUIByMode();
        }
        private void Reset_Click(object sender, RoutedEventArgs e)
        {
            ClearFields();
            txtBarcodeID.Text = GenerateBarcodeID();

            _currentDonId = 0;
            _currentChiTietId = 0;
            isEditMode = false;

            _mode = PawnFormMode.Create;
            UpdateUIByMode();

            dgPawnList.SelectedItem = null;
        }

        private Image GenerateBarcodeImage(string barcodeText, double desiredWidth = 250, double desiredHeight = 70)
        {
            if (string.IsNullOrWhiteSpace(barcodeText))
            {
                return new Image { Visibility = Visibility.Collapsed };
            }

            // Tạo barcode với độ phân giải cao
            var writer = new BarcodeWriterPixelData
            {
                Format = BarcodeFormat.CODE_128,
                Options = new EncodingOptions
                {
                    Width = 600,
                    Height = 150,
                    Margin = 10,
                    PureBarcode = false
                }
            };

            var pixelData = writer.Write(barcodeText);

            // Tạo WriteableBitmap từ PixelData (đen trắng rõ nét)
            var bitmap = new WriteableBitmap(
                pixelData.Width,
                pixelData.Height,
                96, 96,
                PixelFormats.Bgr32,
                null);

            bitmap.WritePixels(
                new Int32Rect(0, 0, pixelData.Width, pixelData.Height),
                pixelData.Pixels,
                pixelData.Width * 4,
                0);

            // Chuyển sang đen trắng 1-bit để tối ưu cho máy quét
            var blackWhite = new FormatConvertedBitmap();
            blackWhite.BeginInit();
            blackWhite.Source = bitmap;
            blackWhite.DestinationFormat = PixelFormats.BlackWhite;
            blackWhite.EndInit();

            // Tạo bản DPI cao 300 để in sắc nét
            int dpi = 300;
            int stride = (blackWhite.PixelWidth + 7) / 8;
            byte[] pixels = new byte[blackWhite.PixelHeight * stride];
            blackWhite.CopyPixels(pixels, stride, 0);

            var highDpiBitmap = BitmapSource.Create(
                blackWhite.PixelWidth,
                blackWhite.PixelHeight,
                dpi,
                dpi,
                PixelFormats.BlackWhite,
                null,
                pixels,
                stride);

            highDpiBitmap.Freeze();

            var image = new Image
            {
                Source = highDpiBitmap,
                Width = desiredWidth,
                Height = desiredHeight,
                Stretch = Stretch.Uniform,
                StretchDirection = StretchDirection.DownOnly
            };

            RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.NearestNeighbor);
            RenderOptions.SetEdgeMode(image, EdgeMode.Aliased);

            return image;
        }
        private void PrintReceipt_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateInputs()) return;

            double width = 559;  // A5 tại 96 DPI
            double height = 793;

            // Load ảnh nền 
            var backgroundUri = new Uri(
                "pack://application:,,,/CamDoQQP;component/Resources/NenTrang.png",
                UriKind.Absolute);
            var backgroundImageSource = new BitmapImage(backgroundUri);
            ImageBrush backgroundBrush = new ImageBrush
            {
                ImageSource = backgroundImageSource,
                Stretch = Stretch.Fill
            };

            // === TẠO DOCUMENT CHO PREVIEW (có nền) ===
            FixedDocument previewDoc = CreateReceiptDocument(width, height, backgroundBrush);

            // === TẠO DOCUMENT CHO IN THỰC TẾ (không có nền) ===
            FixedDocument printDoc = CreateReceiptDocument(width, height, null); // null = không có background

            // Hiển thị preview với document có nền, nhưng khi bấm in thì dùng document không nền
            ShowPrintPreview(previewDoc, printDoc);
        }

        private FixedDocument CreateReceiptDocument(double width, double height, ImageBrush? backgroundBrush)
        {
            FixedDocument fixedDoc = new FixedDocument();
            PageContent pageContent = new PageContent();
            FixedPage fixedPage = new FixedPage
            {
                Width = width,
                Height = height
            };

            Grid mainGrid = new Grid
            {
                Width = width,
                Height = height
            };

            // Chỉ đặt background nếu có (null thì không đặt)
            if (backgroundBrush != null)
            {
                mainGrid.Background = backgroundBrush;
            }

            Canvas contentCanvas = new Canvas
            {
                Width = width,
                Height = height
            };
            mainGrid.Children.Add(contentCanvas);

            double fontSize = 16;
            double fontSizeSmall = 11;

            // === NỘI DUNG CHUNG ===
            AddText(contentCanvas, txtHoTen.Text, 310, 278, fontSize, true, Brushes.Red);
            AddText(contentCanvas, txtCCCD.Text, 90, 298, fontSize, true, Brushes.Red);
            AddText(contentCanvas, txtSoDienThoai.Text, 335, 298, fontSize, true, Brushes.Red);
            AddText(contentCanvas, txtTenMonDo.Text, 175, 380, fontSize, true, Brushes.Red);
            AddText(contentCanvas, txtSoTienCam.Text, 135, 400, fontSize, true, Brushes.Red);
            AddText(contentCanvas, txtSoTienBangChu.Text, 145, 420, fontSize, true, Brushes.Red);

            DateTime ngayCam = dpNgayCam.SelectedDate ?? DateTime.Today;
            DateTime ngayHetHan = ngayCam.AddDays(30);
            string thoiGianCamDo = $"Từ {ngayCam:dd/MM/yyyy} đến {ngayHetHan:dd/MM/yyyy}";
            AddText(contentCanvas, thoiGianCamDo, 215, 570, fontSizeSmall, true, Brushes.Red);

            string barcodeValue = txtBarcodeID.Text.Trim();
            if (!string.IsNullOrWhiteSpace(barcodeValue))
            {
                // Barcode bên trái
                var barcodeImage1 = GenerateBarcodeImage(barcodeValue, desiredWidth: 140, desiredHeight: 50);
                Canvas.SetLeft(barcodeImage1, 15);
                Canvas.SetTop(barcodeImage1, 170);
                contentCanvas.Children.Add(barcodeImage1);
                AddText(contentCanvas, barcodeValue, 55, 215, fontSize, true, Brushes.Black);

                // Barcode dưới cùng
                var barcodeImage2 = GenerateBarcodeImage(barcodeValue, desiredWidth: 140, desiredHeight: 50);
                Canvas.SetLeft(barcodeImage2, 365);
                Canvas.SetTop(barcodeImage2, 700);
                contentCanvas.Children.Add(barcodeImage2);
                AddText(contentCanvas, barcodeValue, 405, 742, fontSize, true, Brushes.Black);
            }

            // Thông tin dưới cùng
            AddText(contentCanvas, "Tên KH: " + txtHoTen.Text, 20, 690, fontSizeSmall, true, Brushes.Red);
            AddText(contentCanvas, "CCCD: " + txtCCCD.Text, 170, 690, fontSizeSmall, true, Brushes.Red);
            AddText(contentCanvas, "Số điện thoại: " + txtSoDienThoai.Text, 20, 710, fontSizeSmall, true, Brushes.Red);
            AddText(contentCanvas, "Tên món hàng cầm: " + txtTenMonDo.Text, 20, 730, fontSizeSmall, true, Brushes.Red);
            AddText(contentCanvas, "Số tiền: " + txtSoTienCam.Text, 20, 750, fontSizeSmall, true, Brushes.Red);
            AddText(contentCanvas, txtSoTienBangChu.Text, 170, 750, fontSizeSmall, true, Brushes.Red);
            AddText(contentCanvas, "Thời gian " + thoiGianCamDo, 20, 770, fontSizeSmall, true, Brushes.Red);

            fixedPage.Children.Add(mainGrid);
            ((IAddChild)pageContent).AddChild(fixedPage);
            fixedDoc.Pages.Add(pageContent);

            return fixedDoc;
        }

        // Hàm hiển thị cửa sổ Preview
        private void ShowPrintPreview(FixedDocument previewDocument, FixedDocument printDocument)
        {
            Window previewWindow = new Window
            {
                Title = "Xem trước in hóa đơn cầm đồ",
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                WindowState = WindowState.Maximized,
                Background = Brushes.White,
                ResizeMode = ResizeMode.CanResize
            };

            // Tạo DocumentViewer để xem trước (có nền đẹp)
            DocumentViewer documentViewer = new DocumentViewer
            {
                Document = previewDocument,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(20, 20, 20, 10)
            };

            // Panel chứa các nút và lưu ý
            StackPanel bottomPanel = new StackPanel
            {
                Orientation = Orientation.Vertical,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(20, 10, 20, 30)
            };

            // Dòng lưu ý nổi bật
            TextBlock noteText = new TextBlock
            {
                Text = "Đặt giấy in vào sát lề trái của máy in để in.",
                FontSize = 16,
                FontWeight = FontWeights.SemiBold,
                Foreground = Brushes.DarkRed,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 20),
                TextWrapping = TextWrapping.Wrap
            };

            // Panel chứa 2 nút
            StackPanel buttonPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center
            };

            Button printButton = new Button
            {
                Content = "In ngay",
                Width = 140,
                Height = 45,
                FontSize = 16,
                FontWeight = FontWeights.Medium,
                Background = new SolidColorBrush(Color.FromRgb(0, 123, 255)),
                Foreground = Brushes.White,
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand,
                Margin = new Thickness(15, 0, 15, 0)
            };

            Button closeButton = new Button
            {
                Content = "Đóng",
                Width = 140,
                Height = 45,
                FontSize = 16,
                FontWeight = FontWeights.Medium,
                Background = Brushes.LightGray,
                Foreground = Brushes.Black,
                BorderThickness = new Thickness(1),
                BorderBrush = Brushes.Gray,
                Cursor = Cursors.Hand,
                Margin = new Thickness(15, 0, 15, 0)
            };

            // Hiệu ứng hover cho nút In
            printButton.MouseEnter += (s, e) => printButton.Background = new SolidColorBrush(Color.FromRgb(0, 105, 217));
            printButton.MouseLeave += (s, e) => printButton.Background = new SolidColorBrush(Color.FromRgb(0, 123, 255));

            // Sự kiện In
            printButton.Click += (s, e) =>
            {
                PrintDialog printDialog = new PrintDialog();
                printDialog.PrintTicket.PageMediaSize = new PageMediaSize(PageMediaSizeName.ISOA5);
                printDialog.PrintTicket.PageOrientation = PageOrientation.Portrait;

                if (printDialog.ShowDialog() == true)
                {
                    // In document KHÔNG có nền (để tiết kiệm mực)
                    printDialog.PrintDocument(printDocument.DocumentPaginator, "Biên nhận cầm đồ");
                    MessageBox.Show("Đã gửi lệnh in thành công!", "In hoàn tất", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                previewWindow.Close();
            };

            // Sự kiện Đóng
            closeButton.Click += (s, e) => previewWindow.Close();

            // Thêm các control vào panel
            buttonPanel.Children.Add(printButton);
            buttonPanel.Children.Add(closeButton);

            bottomPanel.Children.Add(noteText);
            bottomPanel.Children.Add(buttonPanel);

            // Grid chính chia layout
            Grid mainGrid = new Grid();
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            Grid.SetRow(documentViewer, 0);
            Grid.SetRow(bottomPanel, 1);

            mainGrid.Children.Add(documentViewer);
            mainGrid.Children.Add(bottomPanel);

            previewWindow.PreviewKeyDown += (s, e) =>
            {
                if (e.Key == Key.Enter)
                {
                    if (printButton.IsEnabled)
                    {
                        printButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        e.Handled = true;
                    }
                }
            };

            previewWindow.Content = mainGrid;
            previewWindow.ShowDialog();
        }

        private void AddText(Canvas canvas, string text, double x, double y, double size, bool bold, Brush color, double angle = 0)
        {
            if (string.IsNullOrWhiteSpace(text)) return;

            TextBlock tb = new TextBlock
            {
                Text = text,
                FontSize = size,
                FontFamily = new FontFamily("Times New Roman"),
                FontWeight = bold ? FontWeights.Bold : FontWeights.Normal,
                Foreground = color
            };

            // Nếu có góc xoay thì áp dụng RotateTransform
            if (angle != 0)
            {
                tb.RenderTransformOrigin = new Point(0.5, 0.5); // Xoay quanh tâm
                tb.RenderTransform = new RotateTransform(angle);
            }

            Canvas.SetLeft(tb, x);
            Canvas.SetTop(tb, y);
            canvas.Children.Add(tb);
        }

        private string? SaveImages(string barcode)
        {
            if (capturedImages.Count == 0) return null;
            string documentsPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            string baseFolder = System.IO.Path.Combine(documentsPath, "CamdoQQP_Images");
            string datePart = DateTime.Today.ToString("ddMMyy");
            string dayFolder = System.IO.Path.Combine(baseFolder, datePart);
            Directory.CreateDirectory(dayFolder);
            StringBuilder paths = new StringBuilder();
            for (int i = 0; i < capturedImages.Count; i++)
            {
                string fileName = $"{barcode}_{i + 1}.jpg";
                string imgPath = System.IO.Path.Combine(dayFolder, fileName);
                using (var fileStream = new FileStream(imgPath, FileMode.Create))
                {
                    BitmapEncoder encoder = new JpegBitmapEncoder();
                    encoder.Frames.Add(BitmapFrame.Create((BitmapSource)capturedImages[i]));
                    encoder.Save(fileStream);
                }
                if (paths.Length > 0) paths.Append(",");
                paths.Append(imgPath);
            }
            return paths.ToString();
        }
        private void InsertLog(string hanhDong, string chiTiet)
        {
            using var conn = new SqlConnection(connStr);
            conn.Open();
            using var cmd = new SqlCommand(
                "INSERT INTO Logs (HanhDong, ChiTiet) VALUES (@HanhDong, @ChiTiet)", conn);
            cmd.Parameters.AddWithValue("@HanhDong", hanhDong);
            cmd.Parameters.AddWithValue("@ChiTiet", chiTiet ?? (object)DBNull.Value);
            cmd.ExecuteNonQuery();
        }
        private int InsertCustomer(KhachHang kh)
        {
            using var conn = new SqlConnection(connStr);
            conn.Open();
            using var cmd = new SqlCommand(
                @"INSERT INTO KhachHang (CCCD, HoTen, NgaySinh, GioiTinh, NoiThuongTru, SoDienThoai, NgayTao)
                  OUTPUT INSERTED.KhachHangID
                  VALUES (@CCCD, @HoTen, @NgaySinh, @GioiTinh, @NoiThuongTru, @SoDienThoai, GETDATE())", conn);
            cmd.Parameters.AddWithValue("@CCCD", string.IsNullOrWhiteSpace(kh.CCCD) ? DBNull.Value : kh.CCCD);
            cmd.Parameters.AddWithValue("@HoTen", string.IsNullOrWhiteSpace(kh.HoTen) ? DBNull.Value : kh.HoTen);
            cmd.Parameters.AddWithValue("@NgaySinh", kh.NgaySinh.HasValue ? (object)kh.NgaySinh.Value : DBNull.Value);
            if (string.IsNullOrWhiteSpace(kh.GioiTinh) ||
                (kh.GioiTinh != "Nam" && kh.GioiTinh != "Nữ" && kh.GioiTinh != "Khác"))
            {
                cmd.Parameters.AddWithValue("@GioiTinh", DBNull.Value);
            }
            else
            {
                cmd.Parameters.AddWithValue("@GioiTinh", kh.GioiTinh);
            }
            cmd.Parameters.AddWithValue("@NoiThuongTru", string.IsNullOrWhiteSpace(kh.NoiThuongTru) ? DBNull.Value : kh.NoiThuongTru);
            cmd.Parameters.AddWithValue("@SoDienThoai", string.IsNullOrWhiteSpace(kh.SoDienThoai) ? DBNull.Value : kh.SoDienThoai);
            return (int)cmd.ExecuteScalar();
        }
        private int InsertDonCamDo(DonCamDo don)
        {
            using var conn = new SqlConnection(connStr);
            conn.Open();
            using var cmd = new SqlCommand(
                @"INSERT INTO DonCamDo (BarcodeID, KhachHangID, NgayCam, SoTienCam, LaiSuatThang, GhiChu, TrangThai, NgayChuoc, NgayThanhLy)
                  OUTPUT INSERTED.DonID
                  VALUES (@BarcodeID, @KhachHangID, @NgayCam, @SoTienCam, @LaiSuatThang, @GhiChu, @TrangThai, NULL, NULL)", conn);
            cmd.Parameters.AddWithValue("@BarcodeID", don.BarcodeID);
            cmd.Parameters.AddWithValue("@KhachHangID", don.KhachHangID);
            cmd.Parameters.AddWithValue("@NgayCam", don.NgayCam);
            cmd.Parameters.AddWithValue("@SoTienCam", don.SoTienCam);
            cmd.Parameters.AddWithValue("@LaiSuatThang", don.LaiSuatThang.HasValue ? (object)don.LaiSuatThang.Value : DBNull.Value);
            cmd.Parameters.AddWithValue("@GhiChu", string.IsNullOrWhiteSpace(don.GhiChu) ? DBNull.Value : don.GhiChu);
            cmd.Parameters.AddWithValue("@TrangThai", don.TrangThai);
            return (int)cmd.ExecuteScalar();
        }
        private void InsertChiTietMonDo(ChiTietMonDo chi)
        {
            using var conn = new SqlConnection(connStr);
            conn.Open();
            using var cmd = new SqlCommand(
                @"INSERT INTO ChiTietMonDo (DonID, TenMonDo, DuongDanAnh)
                  VALUES (@DonID, @TenMonDo, @DuongDanAnh)", conn);
            cmd.Parameters.AddWithValue("@DonID", chi.DonID);
            cmd.Parameters.AddWithValue("@TenMonDo", chi.TenMonDo);
            cmd.Parameters.AddWithValue("@DuongDanAnh", chi.DuongDanAnh ?? (object)DBNull.Value);
            cmd.ExecuteNonQuery();
        }
        private void InsertGiaoDich(GiaoDich gd)
        {
            using var conn = new SqlConnection(connStr);
            conn.Open();
            using var cmd = new SqlCommand(
                @"INSERT INTO GiaoDich
          (DonID, BarcodeID, HoTenKH, SoDienThoai, CCCD, TenMonDo,
           LoaiGiaoDich, NgayGiaoDich, SoTienGiaoDich, TienLai, GhiChu)
          VALUES
          (@DonID, @BarcodeID, @HoTenKH, @SoDienThoai, @CCCD, @TenMonDo,
           @LoaiGiaoDich, @NgayGiaoDich, @SoTienGiaoDich, @TienLai, @GhiChu)", conn);
            cmd.Parameters.AddWithValue("@DonID", gd.DonID);
            cmd.Parameters.AddWithValue("@BarcodeID", gd.BarcodeID ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@HoTenKH", string.IsNullOrWhiteSpace(gd.HoTenKH) ? DBNull.Value : gd.HoTenKH);
            cmd.Parameters.AddWithValue("@SoDienThoai", string.IsNullOrWhiteSpace(gd.SoDienThoai) ? DBNull.Value : gd.SoDienThoai);
            cmd.Parameters.AddWithValue("@CCCD", string.IsNullOrWhiteSpace(gd.CCCD) ? DBNull.Value : gd.CCCD);
            cmd.Parameters.AddWithValue("@TenMonDo", string.IsNullOrWhiteSpace(gd.TenMonDo) ? DBNull.Value : gd.TenMonDo);
            cmd.Parameters.AddWithValue("@LoaiGiaoDich", gd.LoaiGiaoDich);
            cmd.Parameters.AddWithValue("@NgayGiaoDich", gd.NgayGiaoDich);
            cmd.Parameters.AddWithValue("@SoTienGiaoDich", gd.SoTienGiaoDich);
            cmd.Parameters.AddWithValue("@TienLai", gd.TienLai ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@GhiChu", string.IsNullOrWhiteSpace(gd.GhiChu) ? DBNull.Value : gd.GhiChu);
            cmd.ExecuteNonQuery();
        }
        private void LoadPawnList()
        {
            var list = new List<DonCamDo>();
            using var conn = new SqlConnection(connStr);
            int currentYear = DateTime.Today.Year;
            DateTime startOfYear = new DateTime(currentYear, 1, 1);
            DateTime endOfYear = startOfYear.AddYears(1);
            conn.Open();
            string query = @"
                SELECT d.DonID, d.BarcodeID, d.KhachHangID, d.NgayCam,
                       d.SoTienCam, d.LaiSuatThang, d.GhiChu, d.TrangThai,
                       k.KhachHangID, k.CCCD, k.HoTen, k.NgaySinh, k.GioiTinh,
                       k.NoiThuongTru, k.SoDienThoai,
                       c.ChiTietID, c.TenMonDo, c.DuongDanAnh
                FROM DonCamDo d
                INNER JOIN KhachHang k ON d.KhachHangID = k.KhachHangID
                LEFT JOIN ChiTietMonDo c ON d.DonID = c.DonID
                WHERE d.NgayCam >= @StartOfYear AND d.NgayCam < @EndOfYear
                ORDER BY d.NgayCam DESC, d.DonID DESC";

            using var cmd = new SqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@StartOfYear", startOfYear);
            cmd.Parameters.AddWithValue("@EndOfYear", endOfYear);
            using var reader = cmd.ExecuteReader();

            // Lấy tất cả ordinal một lần duy nhất
            int ordDonID = reader.GetOrdinal("DonID");
            int ordBarcodeID = reader.GetOrdinal("BarcodeID");
            int ordKhachHangID = reader.GetOrdinal("KhachHangID");
            int ordNgayCam = reader.GetOrdinal("NgayCam");
            int ordSoTienCam = reader.GetOrdinal("SoTienCam");
            int ordLaiSuatThang = reader.GetOrdinal("LaiSuatThang");
            int ordGhiChuDon = reader.GetOrdinal("GhiChu");
            int ordTrangThai = reader.GetOrdinal("TrangThai");
            int ordK_KhachHangID = reader.GetOrdinal("KhachHangID");
            int ordCCCD = reader.GetOrdinal("CCCD");
            int ordHoTen = reader.GetOrdinal("HoTen");
            int ordNgaySinh = reader.GetOrdinal("NgaySinh");
            int ordGioiTinh = reader.GetOrdinal("GioiTinh");
            int ordNoiThuongTru = reader.GetOrdinal("NoiThuongTru");
            int ordSoDienThoai = reader.GetOrdinal("SoDienThoai");
            int ordChiTietID = reader.GetOrdinal("ChiTietID");
            int ordTenMonDo = reader.GetOrdinal("TenMonDo");
            int ordDuongDanAnh = reader.GetOrdinal("DuongDanAnh");
            var dict = new Dictionary<int, DonCamDo>();
            while (reader.Read())
            {
                int donId = reader.GetInt32(ordDonID);
                if (!dict.TryGetValue(donId, out var don))
                {
                    don = new DonCamDo
                    {
                        DonID = donId,
                        BarcodeID = reader.GetString(ordBarcodeID),
                        KhachHangID = reader.GetInt32(ordKhachHangID),
                        NgayCam = reader.GetDateTime(ordNgayCam),
                        SoTienCam = reader.GetDecimal(ordSoTienCam),
                        LaiSuatThang = reader.IsDBNull(ordLaiSuatThang) ? null : reader.GetDecimal(ordLaiSuatThang),
                        GhiChu = reader.IsDBNull(ordGhiChuDon) ? null : reader.GetString(ordGhiChuDon),
                        TrangThai = reader.GetString(ordTrangThai),
                        KhachHang = new KhachHang
                        {
                            KhachHangID = reader.GetInt32(ordK_KhachHangID),
                            CCCD = reader.IsDBNull(ordCCCD) ? "" : reader.GetString(ordCCCD),
                            HoTen = reader.IsDBNull(ordHoTen) ? "" : reader.GetString(ordHoTen),
                            NgaySinh = reader.IsDBNull(ordNgaySinh) ? null : (DateTime?)reader.GetDateTime(ordNgaySinh),
                            GioiTinh = reader.IsDBNull(ordGioiTinh) ? "" : reader.GetString(ordGioiTinh),
                            NoiThuongTru = reader.IsDBNull(ordNoiThuongTru) ? "" : reader.GetString(ordNoiThuongTru),
                            SoDienThoai = reader.IsDBNull(ordSoDienThoai) ? "" : reader.GetString(ordSoDienThoai),
                        },
                        ChiTietMonDos = new List<ChiTietMonDo>()
                    };
                    dict.Add(donId, don);
                    list.Add(don);
                }
                // Thêm chi tiết món đồ nếu có
                if (!reader.IsDBNull(ordChiTietID))
                {
                    var chi = new ChiTietMonDo
                    {
                        ChiTietID = reader.GetInt32(ordChiTietID),
                        DonID = donId,
                        TenMonDo = reader.IsDBNull(ordTenMonDo) ? "" : reader.GetString(ordTenMonDo),
                        DuongDanAnh = reader.IsDBNull(ordDuongDanAnh) ? null : reader.GetString(ordDuongDanAnh)
                    };
                    don.ChiTietMonDos.Add(chi);
                }
            }
            dgPawnList.ItemsSource = list;
        }
        private void ClearFields()
        {
            txtCCCD.Text = "";
            txtHoTen.Text = "";
            dpNgaySinh.SelectedDate = null;
            cbGioiTinh.SelectedIndex = -1;
            txtNoiThuongTru.Text = "";
            txtSoDienThoai.Text = "";
            txtTenMonDo.Text = "";
            previousSoTienCamText = "";
            txtSoTienCam.Text = "";
            txtGhiChuMonDo.Text = "";
            txtSoTienBangChu.Text = "";
            previousLaiSuatText = "2,50";
            txtLaiSuatThang.Text = "2,50";
            dpNgayCam.SelectedDate = DateTime.Today;
            capturedImages.Clear();
            wrapImages.Children.Clear();
            _oldImagePaths.Clear();
        }

        private int GetKhachHangIdFromDon(int donId)
        {
            using var conn = new SqlConnection(connStr);
            conn.Open();
            using var cmd = new SqlCommand("SELECT KhachHangID FROM DonCamDo WHERE DonID = @DonID", conn);
            cmd.Parameters.AddWithValue("@DonID", donId);
            return (int)cmd.ExecuteScalar();
        }
        private void UpdateCustomer(KhachHang kh)
        {
            using var conn = new SqlConnection(connStr);
            conn.Open();
            using var cmd = new SqlCommand(
                @"UPDATE KhachHang
                  SET CCCD = @CCCD, HoTen = @HoTen, NgaySinh = @NgaySinh, GioiTinh = @GioiTinh,
                      NoiThuongTru = @NoiThuongTru, SoDienThoai = @SoDienThoai
                  WHERE KhachHangID = @KhachHangID", conn);
            cmd.Parameters.AddWithValue("@KhachHangID", kh.KhachHangID);
            cmd.Parameters.AddWithValue("@CCCD", string.IsNullOrWhiteSpace(kh.CCCD) ? DBNull.Value : kh.CCCD);
            cmd.Parameters.AddWithValue("@HoTen", string.IsNullOrWhiteSpace(kh.HoTen) ? DBNull.Value : kh.HoTen);
            cmd.Parameters.AddWithValue("@NgaySinh", kh.NgaySinh.HasValue ? (object)kh.NgaySinh.Value : DBNull.Value);
            cmd.Parameters.AddWithValue("@GioiTinh", string.IsNullOrWhiteSpace(kh.GioiTinh) ? DBNull.Value : kh.GioiTinh);
            cmd.Parameters.AddWithValue("@NoiThuongTru", string.IsNullOrWhiteSpace(kh.NoiThuongTru) ? DBNull.Value : kh.NoiThuongTru);
            cmd.Parameters.AddWithValue("@SoDienThoai", string.IsNullOrWhiteSpace(kh.SoDienThoai) ? DBNull.Value : kh.SoDienThoai);
            cmd.ExecuteNonQuery();
        }
        private void UpdateDonCamDo(DonCamDo don)
        {
            using var conn = new SqlConnection(connStr);
            conn.Open();
            using var cmd = new SqlCommand(
                @"UPDATE DonCamDo
                  SET BarcodeID = @BarcodeID, KhachHangID = @KhachHangID, NgayCam = @NgayCam,
                      SoTienCam = @SoTienCam, LaiSuatThang = @LaiSuatThang, TrangThai = @TrangThai
                  WHERE DonID = @DonID", conn);
            cmd.Parameters.AddWithValue("@DonID", don.DonID);
            cmd.Parameters.AddWithValue("@BarcodeID", don.BarcodeID);
            cmd.Parameters.AddWithValue("@KhachHangID", don.KhachHangID);
            cmd.Parameters.AddWithValue("@NgayCam", don.NgayCam);
            cmd.Parameters.AddWithValue("@SoTienCam", don.SoTienCam);
            cmd.Parameters.AddWithValue("@LaiSuatThang", don.LaiSuatThang.HasValue ? (object)don.LaiSuatThang.Value : DBNull.Value);
            cmd.Parameters.AddWithValue("@TrangThai", don.TrangThai);
            cmd.ExecuteNonQuery();
        }
        private void UpdateChiTietMonDo(ChiTietMonDo chi)
        {
            using var conn = new SqlConnection(connStr);
            conn.Open();
            using var cmd = new SqlCommand(
                @"UPDATE ChiTietMonDo
                  SET TenMonDo = @TenMonDo, DuongDanAnh = @DuongDanAnh
                  WHERE ChiTietID = @ChiTietID", conn);
            cmd.Parameters.AddWithValue("@ChiTietID", chi.ChiTietID);
            cmd.Parameters.AddWithValue("@TenMonDo", chi.TenMonDo);
            cmd.Parameters.AddWithValue("@DuongDanAnh", string.IsNullOrWhiteSpace(chi.DuongDanAnh) ? DBNull.Value : chi.DuongDanAnh);
            cmd.ExecuteNonQuery();
        }
        private void DeleteDonCamDo(int donId)
        {
            using var conn = new SqlConnection(connStr);
            conn.Open();
            // Xóa ảnh
            string getPathsQuery = @"SELECT DuongDanAnh FROM ChiTietMonDo WHERE DonID = @DonID";
            using (var cmd = new SqlCommand(getPathsQuery, conn))
            {
                cmd.Parameters.AddWithValue("@DonID", donId);
                var pathsObj = cmd.ExecuteScalar();
                if (pathsObj != null && pathsObj != DBNull.Value)
                {
                    string paths = (string)pathsObj;
                    var filePaths = paths.Split(',').Select(p => p.Trim());
                    foreach (var filePath in filePaths)
                    {
                        try
                        {
                            if (File.Exists(filePath)) File.Delete(filePath);
                        }
                        catch { }
                    }
                }
            }
            // Xóa GiaoDich liên quan
            string deleteGiaoDichQuery = @"DELETE FROM GiaoDich WHERE DonID = @DonID";
            using (var cmd = new SqlCommand(deleteGiaoDichQuery, conn))
            {
                cmd.Parameters.AddWithValue("@DonID", donId);
                cmd.ExecuteNonQuery();
            }
            // Xóa đơn (cascade chi tiết)
            string deleteQuery = @"DELETE FROM DonCamDo WHERE DonID = @DonID";
            using (var cmd = new SqlCommand(deleteQuery, conn))
            {
                cmd.Parameters.AddWithValue("@DonID", donId);
                cmd.ExecuteNonQuery();
            }
        }
        // Tìm khách hàng theo CCCD hoặc SĐT (ưu tiên CCCD nếu cả 2 đều có)
        private KhachHang? FindExistingCustomer(string cccd, string soDienThoai)
        {
            string query = @"
        SELECT TOP 1 KhachHangID, CCCD, HoTen, NgaySinh, GioiTinh, NoiThuongTru, SoDienThoai
        FROM KhachHang
        WHERE 1=1";

            var parameters = new List<SqlParameter>();

            if (!string.IsNullOrWhiteSpace(cccd))
            {
                query += " AND CCCD = @CCCD";
                parameters.Add(new SqlParameter("@CCCD", cccd.Trim()));
            }

            if (!string.IsNullOrWhiteSpace(soDienThoai))
            {
                query += " AND SoDienThoai = @SoDienThoai";
                parameters.Add(new SqlParameter("@SoDienThoai", soDienThoai.Trim()));
            }

            // Nếu cả 2 đều trống thì không tìm
            if (parameters.Count == 0) return null;

            query += " ORDER BY NgayTao DESC"; // Lấy bản ghi mới nhất

            using var conn = new SqlConnection(connStr);
            conn.Open();
            using var cmd = new SqlCommand(query, conn);
            foreach (var p in parameters)
                cmd.Parameters.Add(p);

            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                return new KhachHang
                {
                    KhachHangID = reader.GetInt32("KhachHangID"),
                    CCCD = reader.IsDBNull("CCCD") ? "" : reader.GetString("CCCD"),
                    HoTen = reader.IsDBNull("HoTen") ? "" : reader.GetString("HoTen"),
                    NgaySinh = reader.IsDBNull("NgaySinh") ? null : (DateTime?)reader.GetDateTime("NgaySinh"),
                    GioiTinh = reader.IsDBNull("GioiTinh") ? "" : reader.GetString("GioiTinh"),
                    NoiThuongTru = reader.IsDBNull("NoiThuongTru") ? "" : reader.GetString("NoiThuongTru"),
                    SoDienThoai = reader.IsDBNull("SoDienThoai") ? "" : reader.GetString("SoDienThoai")
                };
            }

            return null;
        }

        // Điền dữ liệu khách hàng vào form
        private void FillCustomerData(KhachHang kh)
        {
            txtHoTen.Text = kh.HoTen ?? "";
            dpNgaySinh.SelectedDate = kh.NgaySinh;
            cbGioiTinh.Text = kh.GioiTinh ?? "";
            txtNoiThuongTru.Text = kh.NoiThuongTru ?? "";
            txtSoDienThoai.Text = kh.SoDienThoai ?? "";
            txtCCCD.Text = kh.CCCD ?? "";
        }
        private async void CustomerField_LostFocus(object sender, RoutedEventArgs e)
        {
            // Chỉ kiểm tra khi đang ở chế độ thêm mới (không phải edit đơn cũ)
            if (isEditMode) return;

            // Chỉ kiểm tra khi ít nhất một trong hai trường có dữ liệu
            string cccd = txtCCCD.Text.Trim();
            string sdt = txtSoDienThoai.Text.Trim();

            if (string.IsNullOrEmpty(cccd) && string.IsNullOrEmpty(sdt)) return;

            // Tránh kiểm tra liên tục nếu người dùng đang gõ (chỉ khi rời khỏi ô)
            var customer = FindExistingCustomer(cccd, sdt);
            if (customer == null) return;

            // Nếu đã có dữ liệu hiện tại trùng hoàn toàn thì không hỏi lại
            if (txtHoTen.Text.Trim() == (customer.HoTen ?? "") &&
                txtNoiThuongTru.Text.Trim() == (customer.NoiThuongTru ?? "") &&
                dpNgaySinh.SelectedDate == customer.NgaySinh &&
                cbGioiTinh.Text == (customer.GioiTinh ?? ""))
            {
                return; // Đã đúng dữ liệu cũ rồi, không cần hỏi
            }

            // Hỏi người dùng
            string info = !string.IsNullOrEmpty(cccd) ? $"CCCD: {cccd}" : $"SĐT: {sdt}";
            var result = MessageBox.Show(
                $"{info} đã có trong hệ thống.\n\n" +
                $"Họ tên: {customer.HoTen}\n" +
                $"Ngày sinh: {(customer.NgaySinh.HasValue ? customer.NgaySinh.Value.ToString("dd/MM/yyyy") : "Không có")}\n" +
                $"Bạn có muốn lấy dữ liệu khách hàng cũ này không?",
                "Khách hàng đã tồn tại",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                FillCustomerData(customer);
            }
        }
        private void UserControl_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                // Tránh Enter trong TextBox nhiều dòng
                if (Keyboard.FocusedElement is TextBox tb && tb.AcceptsReturn)
                    return;

                // Chỉ in khi nút In đang enable
                if (btnPrint.IsEnabled)
                {
                    PrintReceipt_Click(btnPrint, new RoutedEventArgs());
                    e.Handled = true; // chặn Enter lan sang control khác
                }
            }
        }

    }
}

