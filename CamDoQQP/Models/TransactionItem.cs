using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CamDoQQP.Models
{
    public class TransactionItem
    {
        public string? BarcodeID { get; set; }
        public DateTime NgayGiaoDich { get; set; }
        public string? LoaiGiaoDich { get; set; }
        public string? TenKhachHang { get; set; }
        public string? Sdt { get; set; }
        public string? CCCD { get; set; }
        public string? TenMonHang { get; set; }
        public decimal SoTienGiaoDich { get; set; }
        public decimal TienCam { get; set; }
        public decimal? TienLai { get; set; }
        public decimal TongTien { get; set; }
    }
}
