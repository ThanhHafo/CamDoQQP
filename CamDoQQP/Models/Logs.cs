using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CamDoQQP.Models
{
    public class Logs
    {
        public int LogID { get; set; }
        public string HanhDong { get; set; } = null!;
        public DateTime ThoiGian { get; set; } = DateTime.Now;
        public string? ChiTiet { get; set; }
    }
}
