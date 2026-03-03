using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CamDoQQP.Models
{
    public class CameraInfo
    {
        public int Index { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Moniker { get; set; }

        public override string ToString() => Name;
    }
}
