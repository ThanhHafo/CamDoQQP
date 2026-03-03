using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CamDoQQP.Models
{
    public class InventoryItem
    {
        public string BarcodeID { get; set; } = string.Empty;
        public string LoaiGiaoDich { get; set; } = string.Empty;
        public string TenKhachHang { get; set; } = string.Empty;
        public string TenMonHang { get; set; } = string.Empty;

        public decimal TienCam { get; set; }
        public DateTime NgayCam { get; set; }
        public DateTime NgayToiHan { get; set; }
        public int SoNgayCam { get; set; }
        public decimal UocTinhTienLoi { get; set; }
    }

}
