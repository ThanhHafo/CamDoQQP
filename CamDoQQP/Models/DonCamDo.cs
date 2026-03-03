using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CamDoQQP.Models
{
    public class DonCamDo
    {
        public int DonID { get; set; }
        public string BarcodeID { get; set; } = null!;
        public int KhachHangID { get; set; }
        public DateTime NgayCam { get; set; }
        public decimal SoTienCam { get; set; }
        public decimal? LaiSuatThang { get; set; } = 2.50m;
        public string? GhiChu { get; set; }
        public string TrangThai { get; set; } = "DangCam"; // DangCam, DaChuoc, DaThanhLy
        public DateTime? NgayChuoc { get; set; }
        public DateTime? NgayThanhLy { get; set; }

        // Navigation properties
        public virtual KhachHang KhachHang { get; set; } = null!;
        public virtual ICollection<ChiTietMonDo> ChiTietMonDos { get; set; } = new List<ChiTietMonDo>();
        public virtual ICollection<GiaoDich> GiaoDiches { get; set; } = new List<GiaoDich>();
    }
}
