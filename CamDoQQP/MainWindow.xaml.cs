using CamDoQQP.Views;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace CamDoQQP
{
    public partial class MainWindow : Window
    {
        private readonly List<Button> menuButtons;

        public MainWindow()
        {
            InitializeComponent();

            // Danh sách các button menu
            menuButtons = new List<Button>
            {
                btnDashboard,
                btnPawn,
                btnPawnManagement,
                btnTransaction,
                btnSearch,
                btnCheck,
                btnTrack,
                btnFolder,
                btnHistory
            };

            // Mặc định load DashboardView
            MainContent.Content = new DashboardView();
            HighlightButton(btnDashboard);

            // Attach events
            btnDashboard.Click += Dashboard_Click;
            btnPawn.Click += Pawn_Click;
            btnPawnManagement.Click += PawnManagement_Click;
            btnTransaction.Click += Transaction_Click;
            btnSearch.Click += Search_Click;
            btnCheck.Click += Check_Click;
            btnTrack.Click += Track_Click;
            btnFolder.Click += Folder_Click;
            btnHistory.Click += History_Click;
            btnLogout.Click += Logout_Click;
        }

        private void HighlightButton(Button clickedButton)
        {
            // Reset tất cả về style mặc định
            var menuButtonStyle = (Style)FindResource("MenuButtonStyle");
            var activeMenuButtonStyle = (Style)FindResource("ActiveMenuButtonStyle");

            foreach (var btn in menuButtons)
            {
                btn.Style = menuButtonStyle;
            }

            // Set style active cho nút được click
            clickedButton.Style = activeMenuButtonStyle;
        }

        private void Dashboard_Click(object sender, RoutedEventArgs e)
        {
            MainContent.Content = new DashboardView();
            HighlightButton((Button)sender);
        }

        private void Pawn_Click(object sender, RoutedEventArgs e)
        {
            MainContent.Content = new PawnView();
            HighlightButton((Button)sender);
        }

        private void PawnManagement_Click(object sender, RoutedEventArgs e)
        {
            MainContent.Content = new PawnManagementView();
            HighlightButton((Button)sender);
        }

        private void Transaction_Click(object sender, RoutedEventArgs e)
        {
            MainContent.Content = new TransactionView();
            HighlightButton((Button)sender);
        }

        private void Search_Click(object sender, RoutedEventArgs e)
        {
            MainContent.Content = new SearchView();
            HighlightButton((Button)sender);
        }

        private void Check_Click(object sender, RoutedEventArgs e)
        {
            MainContent.Content = new CheckView();
            HighlightButton((Button)sender);
        }

        private void Track_Click(object sender, RoutedEventArgs e)
        {
            MainContent.Content = new TrackView();
            HighlightButton((Button)sender);
        }

        private void Folder_Click(object sender, RoutedEventArgs e)
        {
            MainContent.Content = new FolderView();
            HighlightButton((Button)sender);
        }

        private void History_Click(object sender, RoutedEventArgs e)
        {
            MainContent.Content = new HistoryView();
            HighlightButton((Button)sender);
        }

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show(
                "Bạn có chắc chắn muốn đăng xuất?",
                "Xác nhận đăng xuất",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                new LoginWindow().Show();
                this.Close();
            }
        }
    }
}