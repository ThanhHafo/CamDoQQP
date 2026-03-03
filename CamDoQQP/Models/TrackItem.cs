using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CamDoQQP.Models
{
    public class TrackItem
    {
        public string BarcodeID { get; set; } = string.Empty;
        public string LoaiGiaoDich { get; set; } = string.Empty;
        public string TenMonHang { get; set; } = string.Empty;

        public decimal TienCam { get; set; }

        public string TenKhachHang { get; set; } = string.Empty;
        public string SoDienThoai { get; set; } = string.Empty;
        public string CCCD { get; set; } = string.Empty;

        public DateTime NgayCam { get; set; }
        public DateTime NgayToiHan { get; set; }
        public int SoNgayCam { get; set; }
        public decimal UocTinhTienLoi { get; set; }

        // Property để lưu số ngày tối đa (dùng cho việc kiểm tra tô màu)
        public int SoNgayToiDa { get; set; } = 30;

        // Property để kiểm tra xem có quá hạn không
        public bool IsQuaHan => SoNgayCam > SoNgayToiDa;
    }
}
