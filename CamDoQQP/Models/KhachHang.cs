using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CamDoQQP.Models
{
    public class KhachHang
    {
        public int KhachHangID { get; set; }
        public string CCCD { get; set; } = "";
        public string HoTen { get; set; } = "";
        public DateTime? NgaySinh { get; set; }
        public string GioiTinh { get; set; } = ""; // Nam, Nữ, Khác
        public string NoiThuongTru { get; set; } = "";
        public string SoDienThoai { get; set; } = "";
        public DateTime NgayTao { get; set; } = DateTime.Now;
        public virtual ICollection<DonCamDo> DonCamDos { get; set; } = new List<DonCamDo>();
    }
}