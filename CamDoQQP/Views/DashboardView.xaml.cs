using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using LiveChartsCore.SkiaSharpView.WPF;
using Microsoft.Extensions.Configuration;
using SkiaSharp;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Microsoft.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
namespace CamDoQQP.Views
{
    public partial class DashboardView : UserControl
    {
        private readonly string connStr;
        // 4 Series riêng biệt cho 4 biểu đồ
        private readonly ObservableCollection<ISeries> _heldSeries;
        private readonly ObservableCollection<ISeries> _redeemedSeries;
        private readonly ObservableCollection<ISeries> _liquidatedSeries;
        private readonly ObservableCollection<ISeries> _interestSeries;
        private readonly ObservableCollection<ISeries> _pieSeries;
        private readonly ObservableCollection<Axis> _xAxes;
        // 4 Chart riêng biệt
        private CartesianChart? _heldChart;
        private CartesianChart? _redeemedChart;
        private CartesianChart? _liquidatedChart;
        private CartesianChart? _interestChart;
        private PieChart? _pieChart;
        public ObservableCollection<ISeries> HeldSeries => _heldSeries;
        public ObservableCollection<ISeries> RedeemedSeries => _redeemedSeries;
        public ObservableCollection<ISeries> LiquidatedSeries => _liquidatedSeries;
        public ObservableCollection<ISeries> InterestSeries => _interestSeries;
        public ObservableCollection<ISeries> PieSeries => _pieSeries;
        public ObservableCollection<Axis> XAxes => _xAxes;
        private readonly ObservableCollection<Axis> _yMoneyAxes;

        public DashboardView()
        {
            Thread.CurrentThread.CurrentCulture = new CultureInfo("vi-VN");
            Thread.CurrentThread.CurrentUICulture = new CultureInfo("vi-VN");
            var config = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .Build();
            connStr = config.GetConnectionString("CamDoQQPConnection")
                ?? throw new InvalidOperationException("Connection string 'CamDoQQPConnection' not found.");
            InitializeComponent();
            DataContext = this;
            _heldSeries = new ObservableCollection<ISeries>();
            _redeemedSeries = new ObservableCollection<ISeries>();
            _liquidatedSeries = new ObservableCollection<ISeries>();
            _interestSeries = new ObservableCollection<ISeries>();
            _pieSeries = new ObservableCollection<ISeries>();
            _xAxes = new ObservableCollection<Axis>
            {
                new Axis
                {
                    Labels = new[] { "1", "2", "3", "4", "5", "6", "7", "8", "9", "10",
                                     "11", "12", "13", "14", "15", "16", "17", "18", "19", "20",
                                     "21", "22", "23", "24", "25", "26", "27", "28", "29", "30", "31" },
                    IsVisible = true,
                    SeparatorsPaint = new SolidColorPaint(SKColors.LightGray) { StrokeThickness = 1 },
                    TextSize = 10,
                    LabelsPaint = new SolidColorPaint(SKColors.Gray)
                }
            };
            _yMoneyAxes = new ObservableCollection<Axis>
            {
                new Axis
                {
                    Labeler = value => FormatChartMoney(value),
                    TextSize = 11,
                    LabelsPaint = new SolidColorPaint(SKColors.Gray),
                    SeparatorsPaint = new SolidColorPaint(SKColors.LightGray)
                    {
                        StrokeThickness = 1
                    }
                }
            };

            InitializeCharts();
            InitializeFilters();
            LoadDashboardData();
        }
        private void InitializeCharts()
        {
            // Tạo 4 biểu đồ riêng biệt
            _heldChart = new CartesianChart
            {
                Series = _heldSeries,
                XAxes = _xAxes,
                YAxes = _yMoneyAxes,
                LegendPosition = LiveChartsCore.Measure.LegendPosition.Hidden
            };
            if (heldChartContainer != null)
            {
                heldChartContainer.Child = _heldChart;
            }
            _redeemedChart = new CartesianChart
            {
                Series = _redeemedSeries,
                XAxes = _xAxes,
                YAxes = _yMoneyAxes,
                LegendPosition = LiveChartsCore.Measure.LegendPosition.Hidden
            };
            if (redeemedChartContainer != null)
            {
                redeemedChartContainer.Child = _redeemedChart;
            }
            _liquidatedChart = new CartesianChart
            {
                Series = _liquidatedSeries,
                XAxes = _xAxes,
                YAxes = _yMoneyAxes,
                LegendPosition = LiveChartsCore.Measure.LegendPosition.Hidden
            };
            if (liquidatedChartContainer != null)
            {
                liquidatedChartContainer.Child = _liquidatedChart;
            }
            _interestChart = new CartesianChart
            {
                Series = _interestSeries,
                XAxes = _xAxes,
                YAxes = _yMoneyAxes,
                LegendPosition = LiveChartsCore.Measure.LegendPosition.Hidden
            };
            if (interestChartContainer != null)
            {
                interestChartContainer.Child = _interestChart;
            }
            _pieChart = new PieChart
            {
                Series = _pieSeries
            };
            if (pieChartContainer != null)
            {
                pieChartContainer.Child = _pieChart;
            }
        }

        private static string FormatChartMoney(double value)
        {
            if (value >= 1_000_000_000)
                return (value / 1_000_000_000d).ToString("0.#") + "T";

            if (value >= 1_000_000)
                return (value / 1_000_000d).ToString("0.#") + "M";

            if (value >= 1_000)
                return (value / 1_000d).ToString("0.#") + "K";

            return value.ToString("0");
        }


        private void InitializeFilters()
        {
            // Khởi tạo cbDay
            if (cbDay != null)
            {
                cbDay.Items.Add("Tất cả");
                for (int i = 1; i <= 31; i++)
                {
                    cbDay.Items.Add(i);
                }
                cbDay.SelectedItem = DateTime.Now.Day;
            }
            // Khởi tạo cbMonth
            if (cbMonth != null)
            {
                cbMonth.Items.Add("Tất cả");
                for (int i = 1; i <= 12; i++)
                {
                    cbMonth.Items.Add(i);
                }
                cbMonth.SelectedItem = DateTime.Now.Month;
            }
            // Khởi tạo cbYear từ dữ liệu cơ sở dữ liệu
            List<int> years = GetYearsFromDatabase();
            if (cbYear != null)
            {
                foreach (int year in years)
                {
                    cbYear.Items.Add(year);
                }
                if (years.Count > 0)
                {
                    cbYear.SelectedItem = years.Max();
                }
                else
                {
                    cbYear.SelectedItem = DateTime.Now.Year;
                }
            }
            // Khởi tạo bộ lọc biểu đồ
            if (cbChartDailyMonth != null)
            {
                for (int i = 1; i <= 12; i++)
                {
                    cbChartDailyMonth.Items.Add(i);
                }
                cbChartDailyMonth.SelectedItem = DateTime.Now.Month;
            }
            if (cbChartDailyYear != null)
            {
                foreach (int year in years)
                {
                    cbChartDailyYear.Items.Add(year);
                }
                if (years.Count > 0)
                {
                    cbChartDailyYear.SelectedItem = years.Max();
                }
                else
                {
                    cbChartDailyYear.SelectedItem = DateTime.Now.Year;
                }
            }
            if (cbChartMonthlyYear != null)
            {
                foreach (int year in years)
                {
                    cbChartMonthlyYear.Items.Add(year);
                }
                if (years.Count > 0)
                {
                    cbChartMonthlyYear.SelectedItem = years.Max();
                }
                else
                {
                    cbChartMonthlyYear.SelectedItem = DateTime.Now.Year;
                }
            }

            // Thiết lập trạng thái ban đầu cho các combo box
            UpdateChartFilterEnabledStates();
        }
        private List<int> GetYearsFromDatabase()
        {
            List<int> years = new List<int>();
            try
            {
                using (var conn = new SqlConnection(connStr))
                {
                    conn.Open();
                    var cmd = new SqlCommand("SELECT DISTINCT YEAR(NgayGiaoDich) FROM GiaoDich ORDER BY YEAR(NgayGiaoDich)", conn);
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            years.Add(reader.GetInt32(0));
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tải năm từ cơ sở dữ liệu: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            return years;
        }
        private void FilterChanged(object sender, RoutedEventArgs e)
        {
            LoadDashboardData();
        }
        private void ChartModeChanged(object sender, RoutedEventArgs e)
        {
            if (!this.IsLoaded) return;
            UpdateChartFilterEnabledStates();
            UpdateChartXAxis();
            LoadChartData();
            LoadPieChartData();
        }
        private void ChartFilterChanged(object sender, SelectionChangedEventArgs e)
        {
            LoadChartData();
            LoadPieChartData();
        }
        private void UpdateChartFilterEnabledStates()
        {
            bool isDaily = rbChartDaily.IsChecked == true;
            cbChartDailyMonth.IsEnabled = isDaily;
            cbChartDailyYear.IsEnabled = isDaily;
            cbChartMonthlyYear.IsEnabled = !isDaily;
        }
        private void UpdateChartXAxis()
        {
            if (XAxes == null || XAxes.Count == 0) return;
            if (rbChartDaily?.IsChecked == true)
            {
                XAxes[0].Labels = Enumerable.Range(1, 31).Select(d => d.ToString()).ToArray();
            }
            else
            {
                XAxes[0].Labels = new[] { "T1", "T2", "T3", "T4", "T5", "T6",
                                          "T7", "T8", "T9", "T10", "T11", "T12" };
            }
        }
        private (DateTime startDate, DateTime endDate) GetDateRange()
        {
            if (cbYear?.SelectedItem == null)
            {
                var today = DateTime.Today;
                return (today, today.AddDays(1).AddSeconds(-1));
            }
            int year = (int)cbYear.SelectedItem;
            object? monthObj = cbMonth?.SelectedItem;
            object? dayObj = cbDay?.SelectedItem;
            if (monthObj is string && (string)monthObj == "Tất cả")
            {
                // Tất cả trong năm
                var startDate = new DateTime(year, 1, 1);
                var endDate = new DateTime(year, 12, 31, 23, 59, 59);
                return (startDate, endDate);
            }
            else if (monthObj is int month)
            {
                if (dayObj is string && (string)dayObj == "Tất cả")
                {
                    // Tất cả ngày trong tháng
                    var startDate = new DateTime(year, month, 1);
                    var endDate = startDate.AddMonths(1).AddSeconds(-1);
                    return (startDate, endDate);
                }
                else if (dayObj is int day)
                {
                    // Ngày cụ thể
                    var date = new DateTime(year, month, day);
                    return (date, date.AddDays(1).AddSeconds(-1));
                }
            }
            // Default to today if invalid
            var today2 = DateTime.Today;
            return (today2, today2.AddDays(1).AddSeconds(-1));
        }
        private void LoadDashboardData()
        {
            try
            {
                var (startDate, endDate) = GetDateRange();
                using (var conn = new SqlConnection(connStr))
                {
                    conn.Open();
                    var cmdTotal = new SqlCommand(@"
                        SELECT COUNT(*)
                        FROM GiaoDich
                        WHERE LoaiGiaoDich = N'CamDo'
                        AND NgayGiaoDich >= @startDate AND NgayGiaoDich <= @endDate", conn);
                    cmdTotal.Parameters.AddWithValue("@startDate", startDate);
                    cmdTotal.Parameters.AddWithValue("@endDate", endDate);
                    if (txtTotalOrders != null) txtTotalOrders.Text = cmdTotal.ExecuteScalar()?.ToString() ?? "0";
                    var cmdRedeemed = new SqlCommand(@"
                        SELECT COUNT(*)
                        FROM GiaoDich
                        WHERE LoaiGiaoDich = N'ChuocDo'
                        AND NgayGiaoDich >= @startDate AND NgayGiaoDich <= @endDate", conn);
                    cmdRedeemed.Parameters.AddWithValue("@startDate", startDate);
                    cmdRedeemed.Parameters.AddWithValue("@endDate", endDate);
                    if (txtRedeemedOrders != null) txtRedeemedOrders.Text = cmdRedeemed.ExecuteScalar()?.ToString() ?? "0";
                    var cmdLiquidated = new SqlCommand(@"
                        SELECT COUNT(*)
                        FROM GiaoDich
                        WHERE LoaiGiaoDich = N'ThanhLy'
                        AND NgayGiaoDich >= @startDate AND NgayGiaoDich <= @endDate", conn);
                    cmdLiquidated.Parameters.AddWithValue("@startDate", startDate);
                    cmdLiquidated.Parameters.AddWithValue("@endDate", endDate);
                    if (txtLiquidatedOrders != null) txtLiquidatedOrders.Text = cmdLiquidated.ExecuteScalar()?.ToString() ?? "0";
                    var cmdHeldAmount = new SqlCommand(@"
                        SELECT ISNULL(SUM(SoTienGiaoDich), 0)
                        FROM GiaoDich
                        WHERE LoaiGiaoDich = N'CamDo'
                        AND NgayGiaoDich >= @startDate AND NgayGiaoDich <= @endDate", conn);
                    cmdHeldAmount.Parameters.AddWithValue("@startDate", startDate);
                    cmdHeldAmount.Parameters.AddWithValue("@endDate", endDate);
                    var heldAmount = cmdHeldAmount.ExecuteScalar();
                    if (txtActiveAmount != null) txtActiveAmount.Text = FormatCurrency(heldAmount == null || heldAmount == DBNull.Value ? 0 : (decimal)heldAmount);
                    var cmdRedeemedAmount = new SqlCommand(@"
                        SELECT ISNULL(SUM(SoTienGiaoDich), 0)
                        FROM GiaoDich
                        WHERE LoaiGiaoDich = N'ChuocDo'
                        AND NgayGiaoDich >= @startDate AND NgayGiaoDich <= @endDate", conn);
                    cmdRedeemedAmount.Parameters.AddWithValue("@startDate", startDate);
                    cmdRedeemedAmount.Parameters.AddWithValue("@endDate", endDate);
                    var redeemedAmount = cmdRedeemedAmount.ExecuteScalar();
                    if (txtRedeemedAmount != null) txtRedeemedAmount.Text = FormatCurrency(redeemedAmount == null || redeemedAmount == DBNull.Value ? 0 : (decimal)redeemedAmount);
                    var cmdLiquidatedAmount = new SqlCommand(@"
                        SELECT ISNULL(SUM(SoTienGiaoDich), 0)
                        FROM GiaoDich
                        WHERE LoaiGiaoDich = N'ThanhLy'
                        AND NgayGiaoDich >= @startDate AND NgayGiaoDich <= @endDate", conn);
                    cmdLiquidatedAmount.Parameters.AddWithValue("@startDate", startDate);
                    cmdLiquidatedAmount.Parameters.AddWithValue("@endDate", endDate);
                    var liquidatedAmount = cmdLiquidatedAmount.ExecuteScalar();
                    if (txtLiquidatedAmount != null) txtLiquidatedAmount.Text = FormatCurrency(liquidatedAmount == null || liquidatedAmount == DBNull.Value ? 0 : (decimal)liquidatedAmount);
                    var cmdInterestAmount = new SqlCommand(@"
                        SELECT ISNULL(SUM(TienLai), 0)
                        FROM GiaoDich
                        WHERE TienLai IS NOT NULL
                        AND NgayGiaoDich >= @startDate AND NgayGiaoDich <= @endDate", conn);
                    cmdInterestAmount.Parameters.AddWithValue("@startDate", startDate);
                    cmdInterestAmount.Parameters.AddWithValue("@endDate", endDate);
                    var interestAmount = cmdInterestAmount.ExecuteScalar();
                    if (txtInterestAmount != null) txtInterestAmount.Text = FormatCurrency(interestAmount == null || interestAmount == DBNull.Value ? 0 : (decimal)interestAmount);
                }
                LoadChartData();
                LoadPieChartData();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tải dữ liệu: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        private void LoadChartData()
        {
            if (_heldSeries == null || _redeemedSeries == null ||
                _liquidatedSeries == null || _interestSeries == null) return;
            _heldSeries.Clear();
            _redeemedSeries.Clear();
            _liquidatedSeries.Clear();
            _interestSeries.Clear();
            try
            {
                int month = 0;
                int year = 0;
                bool isDaily = rbChartDaily?.IsChecked ?? true;
                if (isDaily)
                {
                    if (cbChartDailyMonth?.SelectedItem == null || cbChartDailyYear?.SelectedItem == null)
                    {
                        return;
                    }
                    month = (int)cbChartDailyMonth.SelectedItem;
                    year = (int)cbChartDailyYear.SelectedItem;
                }
                else
                {
                    if (cbChartMonthlyYear?.SelectedItem == null)
                    {
                        return;
                    }
                    year = (int)cbChartMonthlyYear.SelectedItem;
                }
                int dataPoints = isDaily ? 31 : 12;
                double[] heldData = new double[dataPoints];
                double[] redeemedData = new double[dataPoints];
                double[] liquidatedData = new double[dataPoints];
                double[] interestData = new double[dataPoints];
                using (var conn = new SqlConnection(connStr))
                {
                    conn.Open();
                    if (isDaily)
                    {
                        int daysInMonth = DateTime.DaysInMonth(year, month);
                        for (int day = 1; day <= daysInMonth; day++)
                        {
                            var date = new DateTime(year, month, day);
                            var nextDate = date.AddDays(1);
                            var cmdHeld = new SqlCommand(@"
                                SELECT ISNULL(SUM(SoTienGiaoDich), 0)
                                FROM GiaoDich
                                WHERE LoaiGiaoDich = N'CamDo'
                                AND NgayGiaoDich >= @startDate AND NgayGiaoDich < @endDate", conn);
                            cmdHeld.Parameters.AddWithValue("@startDate", date);
                            cmdHeld.Parameters.AddWithValue("@endDate", nextDate);
                            var heldVal = cmdHeld.ExecuteScalar();
                            heldData[day - 1] = Convert.ToDouble(heldVal ?? 0);
                            var cmdRedeemed = new SqlCommand(@"
                                SELECT ISNULL(SUM(SoTienGiaoDich), 0)
                                FROM GiaoDich
                                WHERE LoaiGiaoDich = N'ChuocDo'
                                AND NgayGiaoDich >= @startDate AND NgayGiaoDich < @endDate", conn);
                            cmdRedeemed.Parameters.AddWithValue("@startDate", date);
                            cmdRedeemed.Parameters.AddWithValue("@endDate", nextDate);
                            var redeemedVal = cmdRedeemed.ExecuteScalar();
                            redeemedData[day - 1] = Convert.ToDouble(redeemedVal ?? 0);
                            var cmdLiquidated = new SqlCommand(@"
                                SELECT ISNULL(SUM(SoTienGiaoDich), 0)
                                FROM GiaoDich
                                WHERE LoaiGiaoDich = N'ThanhLy'
                                AND NgayGiaoDich >= @startDate AND NgayGiaoDich < @endDate", conn);
                            cmdLiquidated.Parameters.AddWithValue("@startDate", date);
                            cmdLiquidated.Parameters.AddWithValue("@endDate", nextDate);
                            var liquidatedVal = cmdLiquidated.ExecuteScalar();
                            liquidatedData[day - 1] = Convert.ToDouble(liquidatedVal ?? 0);
                            var cmdInterest = new SqlCommand(@"
                                SELECT ISNULL(SUM(TienLai), 0)
                                FROM GiaoDich
                                WHERE TienLai IS NOT NULL
                                AND NgayGiaoDich >= @startDate AND NgayGiaoDich < @endDate", conn);
                            cmdInterest.Parameters.AddWithValue("@startDate", date);
                            cmdInterest.Parameters.AddWithValue("@endDate", nextDate);
                            var interestVal = cmdInterest.ExecuteScalar();
                            interestData[day - 1] = Convert.ToDouble(interestVal ?? 0);
                        }
                    }
                    else
                    {
                        for (int m = 1; m <= 12; m++)
                        {
                            var startDate = new DateTime(year, m, 1);
                            var endDate = startDate.AddMonths(1);
                            var cmdHeld = new SqlCommand(@"
                                SELECT ISNULL(SUM(SoTienGiaoDich), 0)
                                FROM GiaoDich
                                WHERE LoaiGiaoDich = N'CamDo'
                                AND NgayGiaoDich >= @startDate AND NgayGiaoDich < @endDate", conn);
                            cmdHeld.Parameters.AddWithValue("@startDate", startDate);
                            cmdHeld.Parameters.AddWithValue("@endDate", endDate);
                            var heldVal = cmdHeld.ExecuteScalar();
                            heldData[m - 1] = Convert.ToDouble(heldVal ?? 0);
                            var cmdRedeemed = new SqlCommand(@"
                                SELECT ISNULL(SUM(SoTienGiaoDich), 0)
                                FROM GiaoDich
                                WHERE LoaiGiaoDich = N'ChuocDo'
                                AND NgayGiaoDich >= @startDate AND NgayGiaoDich < @endDate", conn);
                            cmdRedeemed.Parameters.AddWithValue("@startDate", startDate);
                            cmdRedeemed.Parameters.AddWithValue("@endDate", endDate);
                            var redeemedVal = cmdRedeemed.ExecuteScalar();
                            redeemedData[m - 1] = Convert.ToDouble(redeemedVal ?? 0);
                            var cmdLiquidated = new SqlCommand(@"
                                SELECT ISNULL(SUM(SoTienGiaoDich), 0)
                                FROM GiaoDich
                                WHERE LoaiGiaoDich = N'ThanhLy'
                                AND NgayGiaoDich >= @startDate AND NgayGiaoDich < @endDate", conn);
                            cmdLiquidated.Parameters.AddWithValue("@startDate", startDate);
                            cmdLiquidated.Parameters.AddWithValue("@endDate", endDate);
                            var liquidatedVal = cmdLiquidated.ExecuteScalar();
                            liquidatedData[m - 1] = Convert.ToDouble(liquidatedVal ?? 0);
                            var cmdInterest = new SqlCommand(@"
                                SELECT ISNULL(SUM(TienLai), 0)
                                FROM GiaoDich
                                WHERE TienLai IS NOT NULL
                                AND NgayGiaoDich >= @startDate AND NgayGiaoDich < @endDate", conn);
                            cmdInterest.Parameters.AddWithValue("@startDate", startDate);
                            cmdInterest.Parameters.AddWithValue("@endDate", endDate);
                            var interestVal = cmdInterest.ExecuteScalar();
                            interestData[m - 1] = Convert.ToDouble(interestVal ?? 0);
                        }
                    }
                }
                // Thêm series vào từng biểu đồ riêng
                _heldSeries.Add(new LineSeries<double>
                {
                    Name = "Tiền đã cầm",
                    Values = heldData,
                    Stroke = new SolidColorPaint(new SKColor(243, 156, 18)) { StrokeThickness = 3 },
                    Fill = null,
                    GeometrySize = 6,
                    GeometryFill = new SolidColorPaint(SKColors.White),
                    GeometryStroke = new SolidColorPaint(new SKColor(243, 156, 18)) { StrokeThickness = 2 },
                    LineSmoothness = 0.5
                });
                _redeemedSeries.Add(new LineSeries<double>
                {
                    Name = "Tiền đã chuộc",
                    Values = redeemedData,
                    Stroke = new SolidColorPaint(new SKColor(39, 174, 96)) { StrokeThickness = 3 },
                    Fill = null,
                    GeometrySize = 6,
                    GeometryFill = new SolidColorPaint(SKColors.White),
                    GeometryStroke = new SolidColorPaint(new SKColor(39, 174, 96)) { StrokeThickness = 2 },
                    LineSmoothness = 0.5
                });
                _liquidatedSeries.Add(new LineSeries<double>
                {
                    Name = "Tiền đã thanh lý",
                    Values = liquidatedData,
                    Stroke = new SolidColorPaint(new SKColor(231, 76, 60)) { StrokeThickness = 3 },
                    Fill = null,
                    GeometrySize = 6,
                    GeometryFill = new SolidColorPaint(SKColors.White),
                    GeometryStroke = new SolidColorPaint(new SKColor(231, 76, 60)) { StrokeThickness = 2 },
                    LineSmoothness = 0.5
                });
                _interestSeries.Add(new LineSeries<double>
                {
                    Name = "Tiền lãi",
                    Values = interestData,
                    Stroke = new SolidColorPaint(new SKColor(22, 160, 133)) { StrokeThickness = 3 },
                    Fill = null,
                    GeometrySize = 6,
                    GeometryFill = new SolidColorPaint(SKColors.White),
                    GeometryStroke = new SolidColorPaint(new SKColor(22, 160, 133)) { StrokeThickness = 2 },
                    LineSmoothness = 0.5
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tải biểu đồ: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        private void LoadPieChartData()
        {
            if (_pieSeries == null) return;
            _pieSeries.Clear();
            try
            {
                int month = 0;
                int year = 0;
                bool isDaily = rbChartDaily?.IsChecked ?? true;
                if (isDaily)
                {
                    if (cbChartDailyMonth?.SelectedItem == null || cbChartDailyYear?.SelectedItem == null)
                    {
                        return;
                    }
                    month = (int)cbChartDailyMonth.SelectedItem;
                    year = (int)cbChartDailyYear.SelectedItem;
                }
                else
                {
                    if (cbChartMonthlyYear?.SelectedItem == null)
                    {
                        return;
                    }
                    year = (int)cbChartMonthlyYear.SelectedItem;
                }
                DateTime startDate, endDate;
                if (isDaily)
                {
                    startDate = new DateTime(year, month, 1);
                    endDate = startDate.AddMonths(1).AddSeconds(-1);
                }
                else
                {
                    startDate = new DateTime(year, 1, 1);
                    endDate = new DateTime(year, 12, 31, 23, 59, 59);
                }
                using (var conn = new SqlConnection(connStr))
                {
                    conn.Open();
                    var cmdCamDo = new SqlCommand(@"
                        SELECT COUNT(*)
                        FROM GiaoDich
                        WHERE LoaiGiaoDich = N'CamDo'
                        AND NgayGiaoDich >= @startDate AND NgayGiaoDich <= @endDate", conn);
                    cmdCamDo.Parameters.AddWithValue("@startDate", startDate);
                    cmdCamDo.Parameters.AddWithValue("@endDate", endDate);
                    int camDoCount = Convert.ToInt32(cmdCamDo.ExecuteScalar() ?? 0);
                    var cmdChuocDo = new SqlCommand(@"
                        SELECT COUNT(*)
                        FROM GiaoDich
                        WHERE LoaiGiaoDich = N'ChuocDo'
                        AND NgayGiaoDich >= @startDate AND NgayGiaoDich <= @endDate", conn);
                    cmdChuocDo.Parameters.AddWithValue("@startDate", startDate);
                    cmdChuocDo.Parameters.AddWithValue("@endDate", endDate);
                    int chuocDoCount = Convert.ToInt32(cmdChuocDo.ExecuteScalar() ?? 0);
                    var cmdThanhLy = new SqlCommand(@"
                        SELECT COUNT(*)
                        FROM GiaoDich
                        WHERE LoaiGiaoDich = N'ThanhLy'
                        AND NgayGiaoDich >= @startDate AND NgayGiaoDich <= @endDate", conn);
                    cmdThanhLy.Parameters.AddWithValue("@startDate", startDate);
                    cmdThanhLy.Parameters.AddWithValue("@endDate", endDate);
                    int thanhLyCount = Convert.ToInt32(cmdThanhLy.ExecuteScalar() ?? 0);
                    if (camDoCount > 0)
                    {
                        _pieSeries.Add(new PieSeries<double>
                        {
                            Name = "Cầm đồ",
                            Values = new[] { (double)camDoCount },
                            Fill = new SolidColorPaint(new SKColor(52, 152, 219))
                        });
                    }
                    if (chuocDoCount > 0)
                    {
                        _pieSeries.Add(new PieSeries<double>
                        {
                            Name = "Chuộc đồ",
                            Values = new[] { (double)chuocDoCount },
                            Fill = new SolidColorPaint(new SKColor(39, 174, 96))
                        });
                    }
                    if (thanhLyCount > 0)
                    {
                        _pieSeries.Add(new PieSeries<double>
                        {
                            Name = "Thanh lý",
                            Values = new[] { (double)thanhLyCount },
                            Fill = new SolidColorPaint(new SKColor(231, 76, 60))
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tải biểu đồ tròn: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        private string FormatCurrency(decimal value)
        {
            return value.ToString("#,##0") + " VNĐ";
        }
    }
}