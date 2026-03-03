using System;

namespace CamDoQQP.Models
{
    public class GiaoDich
    {
        public int GiaoDichID { get; set; }
        public int DonID { get; set; }
        public string BarcodeID { get; set; } = null!;
        public string HoTenKH { get; set; } = null!;
        public string? SoDienThoai { get; set; }
        public string? CCCD { get; set; }
        public string? TenMonDo { get; set; }
        public string LoaiGiaoDich { get; set; } = null!; // CamDo, ChuocDo, ThanhLy
        public DateTime NgayGiaoDich { get; set; } = DateTime.Now;
        public decimal SoTienGiaoDich { get; set; }
        public decimal? TienLai { get; set; }
        public string? GhiChu { get; set; }

        // Navigation property (giữ lại nếu bạn dùng EF Core sau này)
        public virtual DonCamDo? DonCamDo { get; set; }
    }
}