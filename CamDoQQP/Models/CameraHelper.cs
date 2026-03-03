using System;
using DirectShowLib;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CamDoQQP.Models
{
    public static class CameraHelper
    {
        public static List<CameraInfo> GetCameras()
        {
            var list = new List<CameraInfo>();
            var devices = DsDevice.GetDevicesOfCat(FilterCategory.VideoInputDevice);

            for (int i = 0; i < devices.Length; i++)
            {
                list.Add(new CameraInfo
                {
                    Index = i,
                    Name = devices[i].Name,
                    Moniker = devices[i].DevicePath
                });
            }
            return list;
        }
    }
}
