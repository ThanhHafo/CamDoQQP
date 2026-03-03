using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;

namespace CamDoQQP.Views
{
    /// <summary>
    /// Interaction logic for FolderView.xaml
    /// </summary>
    public partial class FolderView : UserControl
    {
        private List<string> allFolders = new List<string>();
        private string? currentFolder = null;
        private string[] imageExtensions = { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".tiff" };

        public FolderView()
        {
            InitializeComponent();
            Loaded += async (s, e) => await LoadFoldersAsync();
        }

        private async Task LoadFoldersAsync()
        {
            string documentsPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            string camdoRootPath = Path.Combine(documentsPath, "CamdoQQP_Images");

            var result = await Task.Run(() =>
            {
                var folders = new List<string>();

                // Load from documents except CamdoQQP_Images
                if (Directory.Exists(documentsPath))
                {
                    foreach (var dir in Directory.GetDirectories(documentsPath))
                    {
                        string folderName = Path.GetFileName(dir);
                        if (folderName.Equals("CamdoQQP_Images", StringComparison.OrdinalIgnoreCase)) continue;
                        try
                        {
                            if (Directory.EnumerateFiles(dir).Any(f => imageExtensions.Contains(Path.GetExtension(f).ToLower())))
                            {
                                folders.Add(dir);
                            }
                        }
                        catch { }
                    }
                }

                // Load from CamdoQQP_Images subdirs
                if (Directory.Exists(camdoRootPath))
                {
                    foreach (var dir in Directory.GetDirectories(camdoRootPath))
                    {
                        try
                        {
                            if (Directory.EnumerateFiles(dir).Any(f => imageExtensions.Contains(Path.GetExtension(f).ToLower())))
                            {
                                folders.Add(dir);
                            }
                        }
                        catch { }
                    }
                }

                return folders.OrderByDescending(f => Path.GetFileName(f)).ToList();
            });

            allFolders = result;
            FolderList.ItemsSource = allFolders.Select(Path.GetFileName).ToList();
        }

        private async void FolderList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (FolderList.SelectedItem is string folderName)
            {
                currentFolder = allFolders.FirstOrDefault(f => Path.GetFileName(f) == folderName);
                if (currentFolder != null)
                {
                    await LoadImagesAsync(currentFolder, string.Empty);
                }
                else
                {
                    ImagePanel.Children.Clear();
                }
            }
            else
            {
                currentFolder = null;
                ImagePanel.Children.Clear();
            }
        }

        private void SearchButton_Click(object sender, RoutedEventArgs e)
        {
            PerformFolderSearch();
        }

        private void PerformFolderSearch()
        {
            string searchText = SearchBox.Text.Trim().ToLowerInvariant();
            var filtered = allFolders
                .Where(f => Path.GetFileName(f).ToLowerInvariant().Contains(searchText))
                .Select(Path.GetFileName)
                .ToList();
            FolderList.ItemsSource = filtered;
            // Reset selection and images when searching folders
            FolderList.SelectedItem = null;
            currentFolder = null;
            ImagePanel.Children.Clear();
        }

        private async void ImageSearchButton_Click(object sender, RoutedEventArgs e)
        {
            if (currentFolder != null)
            {
                string searchText = ImageSearchBox.Text.Trim().ToLowerInvariant();
                await LoadImagesAsync(currentFolder, searchText);
            }
        }

        private async Task LoadImagesAsync(string folderPath, string searchText)
        {
            ImagePanel.Children.Clear();

            var images = await Task.Run(() =>
                Directory.EnumerateFiles(folderPath, "*.*", SearchOption.TopDirectoryOnly)
                    .Where(file => imageExtensions.Contains(Path.GetExtension(file).ToLowerInvariant()))
                    .Where(file => string.IsNullOrEmpty(searchText) || Path.GetFileName(file).ToLowerInvariant().Contains(searchText))
                    .ToArray());

            await Task.Run(async () =>
            {
                foreach (string imgPath in images)
                {
                    try
                    {
                        var thumb = LoadThumbnail(imgPath);

                        await Dispatcher.InvokeAsync(() =>
                        {
                            StackPanel imageWrapper = new StackPanel
                            {
                                Orientation = Orientation.Vertical,
                                Margin = new Thickness(5),
                                Cursor = Cursors.Hand
                            };

                            Image image = new Image
                            {
                                Source = thumb,
                                Width = 150,
                                Height = 150
                            };

                            TextBlock fileNameText = new TextBlock
                            {
                                Text = Path.GetFileName(imgPath),
                                TextAlignment = TextAlignment.Center,
                                TextWrapping = TextWrapping.Wrap,
                                MaxWidth = 150,
                                Margin = new Thickness(0, 5, 0, 0)
                            };

                            imageWrapper.Children.Add(image);
                            imageWrapper.Children.Add(fileNameText);

                            // Thêm sự kiện click để mở file
                            imageWrapper.MouseLeftButtonUp += (s, e) =>
                            {
                                try
                                {
                                    ProcessStartInfo startInfo = new ProcessStartInfo
                                    {
                                        FileName = imgPath,
                                        UseShellExecute = true
                                    };
                                    Process.Start(startInfo);
                                }
                                catch (Exception ex)
                                {
                                    MessageBox.Show($"Lỗi khi mở file: {ex.Message}");
                                }
                            };

                            ImagePanel.Children.Add(imageWrapper);
                        });
                    }
                    catch { }
                }
            });
        }

        private BitmapImage LoadThumbnail(string path)
        {
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.UriSource = new Uri(path);
            bmp.DecodePixelWidth = 300; // QUAN TRỌNG
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.EndInit();
            bmp.Freeze();
            return bmp;
        }
    }
}