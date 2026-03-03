using OpenCvSharp;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ZXing;
using ZXing.Common;
using ZXing.Windows.Compatibility;
using WpfWindow = System.Windows.Window;
using CamDoQQP.Models;
namespace CamDoQQP.Views
{
    public partial class CameraWindow : WpfWindow
    {
        private readonly CameraMode mode;
        private VideoCapture? capture;
        private Thread? cameraThread;
        private bool running;
        // Cấu hình ZXing để đọc QR khó tốt hơn
        private readonly BarcodeReaderGeneric barcodeReader;


        public string? QRResult { get; private set; }
        public BitmapSource? CapturedImage { get; private set; }
        public CameraWindow(CameraMode mode)
        {
            InitializeComponent();
            this.mode = mode;
            btnCapture.Visibility =
                mode == CameraMode.CaptureImage
                ? System.Windows.Visibility.Visible
                : System.Windows.Visibility.Collapsed;
            // 🔧 Cấu hình ZXing tối ưu cho QR CCCD nhỏ và khó đọc
            barcodeReader = new BarcodeReaderGeneric
            {
                AutoRotate = true,
                Options = new DecodingOptions
                {
                    TryHarder = true,
                    TryInverted = true, // ✅ ĐÚNG CHỖ
                    PossibleFormats = new[] { BarcodeFormat.QR_CODE }
                }
            };



            LoadCameras();
        }
        private void LoadCameras()
        {
            var cameras = CameraHelper.GetCameras();

            cbCamera.ItemsSource = cameras;
            if (cameras.Count > 0)
                cbCamera.SelectedIndex = 0;
        }

        private void cbCamera_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (cbCamera.SelectedItem is CameraInfo cam)
            {
                RestartCamera(cam.Index);
            }
        }
        private void RestartCamera(int index)
        {
            running = false;

            if (cameraThread != null && cameraThread.IsAlive)
                cameraThread.Join();

            capture?.Release();
            capture?.Dispose();
            capture = null;

            StartCamera(index);
        }



        private void StartCamera(int index)
        {
            capture = new VideoCapture(index, VideoCaptureAPIs.DSHOW);
            var resolutions = new (int width, int height)[]
            {
                (3840, 2160), // 4K
                (1920, 1080), // Full HD
                (1280, 720), // HD
                (640, 480) // VGA fallback
            };
            foreach (var res in resolutions)
            {
                capture.Set(VideoCaptureProperties.FrameWidth, res.width);
                capture.Set(VideoCaptureProperties.FrameHeight, res.height);
                if (capture.Get(VideoCaptureProperties.FrameWidth) >= res.width &&
                    capture.Get(VideoCaptureProperties.FrameHeight) >= res.height)
                {
                    break;
                }
            }
            running = true;
            cameraThread = new Thread(CameraLoop)
            {
                IsBackground = true
            };
            cameraThread.Start();
        }

        private Rect GetCenterRoi(Mat mat, double ratio)
        {
            int size = (int)(Math.Min(mat.Width, mat.Height) * ratio);
            int x = (mat.Width - size) / 2;
            int y = (mat.Height - size) / 2;
            return new Rect(x, y, size, size);
        }

        private void CameraLoop()
        {
            using Mat frame = new();
            using Mat gray = new();
            using Mat enhanced = new();

            while (running && capture != null && capture.IsOpened())
            {
                capture.Read(frame);
                if (frame.Empty()) continue;

                // =========================
                // 🔍 CHẾ ĐỘ SCAN QR
                // =========================
                if (mode == CameraMode.ScanQR)
                {
                    Rect roi = GetCenterRoi(frame, 0.35);
                    using Mat roiMat = new Mat(frame, roi);

                    Cv2.CvtColor(roiMat, gray, ColorConversionCodes.BGR2GRAY);
                    Cv2.EqualizeHist(gray, enhanced);
                    Cv2.GaussianBlur(enhanced, enhanced, new Size(3, 3), 0);

                    var source = new ZXing.OpenCV.MatLuminanceSource(enhanced);
                    var result = barcodeReader.Decode(source);

                    if (result != null)
                    {
                        running = false;

                        Dispatcher.BeginInvoke(new Action(() =>
                        {
                            QRResult = result.Text;
                            DialogResult = true;
                            Close();
                        }));
                        return;
                    }

                    // ✅ CHỈ VẼ KHUNG KHI SCAN QR
                    Cv2.Rectangle(frame, roi, Scalar.Lime, 3);
                }

                // =========================
                // 📷 HIỂN THỊ CAMERA (CHUNG)
                // =========================
                var bmp = ConvertMatToBitmapSource(frame);
                Dispatcher.BeginInvoke(() =>
                {
                    imgPreview.Source = bmp;
                });

                Thread.Sleep(25);
            }
        }
        private BitmapSource ConvertMatToBitmapSource(Mat mat)
        {
            int width = mat.Width;
            int height = mat.Height;
            int stride = width * 3;

            var wb = new WriteableBitmap(width, height, 96, 96, PixelFormats.Bgr24, null);

            wb.Lock();
            Mat pixelMat = Mat.FromPixelData(height, width, MatType.CV_8UC3, wb.BackBuffer, stride);
            mat.CopyTo(pixelMat);
            wb.AddDirtyRect(new System.Windows.Int32Rect(0, 0, width, height));
            wb.Unlock();

            wb.Freeze(); // RẤT QUAN TRỌNG cho multi-thread
            return wb;
        }

        private void Capture_Click(object? sender, System.Windows.RoutedEventArgs? e)
        {
            CapturedImage = imgPreview.Source as BitmapSource;
            DialogResult = true;
            Close();
        }
        private void Close_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            Close();
        }
        private void Window_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (mode == CameraMode.CaptureImage && e.Key == System.Windows.Input.Key.Enter)
            {
                Capture_Click(null, null);
                e.Handled = true;
            }
        }
        protected override void OnClosed(EventArgs e)
        {
            running = false;

            capture?.Release();
            capture?.Dispose();

            base.OnClosed(e);
        }


    }
}