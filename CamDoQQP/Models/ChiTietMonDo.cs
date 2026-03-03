using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CamDoQQP.Models
{
    public class ChiTietMonDo
    {
        public int ChiTietID { get; set; }
        public int DonID { get; set; }
        public string TenMonDo { get; set; } = null!;
        public string? DuongDanAnh { get; set; }

        // Navigation property
        public virtual DonCamDo DonCamDo { get; set; } = null!;
    }
}
