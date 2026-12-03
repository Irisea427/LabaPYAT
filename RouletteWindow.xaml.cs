using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;

namespace LabaPYAT
{
    public partial class RouletteWindow : Window
    {
        private string droppedFilePath = "";
        private List<string> allMemeFiles;
        private Random rng = new Random();
        private bool isSpinning = false;

        public bool IsWin { get; private set; } = false;
        public string ResultImagePath { get; private set; } = "";

        private List<MediaPlayer> activePlayers = new List<MediaPlayer>();

        public RouletteWindow(List<string> memes)
        {
            InitializeComponent();
            allMemeFiles = memes ?? new List<string>();
        }

        // --- Drag & Drop ---
        private void DropZone_DragOver(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effects = DragDropEffects.Copy;
            else e.Effects = DragDropEffects.None;
            e.Handled = true;
        }

        private void DropZone_Drop(object sender, DragEventArgs e)
        {
            if (isSpinning) return;

            string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
            if (files != null && files.Length > 0)
            {
                string file = files[0];
                string ext = Path.GetExtension(file).ToLowerInvariant();
                if (ext == ".png" || ext == ".jpg" || ext == ".jpeg" || ext == ".bmp" || ext == ".gif")
                {
                    droppedFilePath = file;
                    DroppedImagePreview.Source = new BitmapImage(new Uri(file));
                    DropZoneText.Visibility = Visibility.Collapsed;
                    SpinButton.IsEnabled = true;
                }
            }
        }

        // --- Кручение рулетки ---
        private void SpinButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(droppedFilePath) || isSpinning) return;

            isSpinning = true;
            SpinButton.IsEnabled = false;
            DropZone.IsEnabled = false;

            // Шансы (как в твоей версии)
            int[] chances = { 42, 52, 67, 34, 69, 1, 0 };
            int winChance = chances[rng.Next(chances.Length)];
            ChanceText.Text = $"Шанс выигрыша: {winChance}%";

            int totalItems = 100;
            int playerCount = (int)Math.Round(totalItems * winChance / 100.0);

            var sequence = new List<string>();

            for (int i = 0; i < playerCount; i++)
                sequence.Add(droppedFilePath);

            for (int i = 0; i < totalItems - playerCount; i++)
            {
                if (allMemeFiles.Count > 0)
                    sequence.Add(allMemeFiles[rng.Next(allMemeFiles.Count)]);
                else
                    sequence.Add(droppedFilePath);
            }

            // Перемешиваем барабан (Фишер-Йетс)
            for (int i = sequence.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                var temp = sequence[i];
                sequence[i] = sequence[j];
                sequence[j] = temp;
            }

            // Выбираем точку остановки
            int stopIndex = rng.Next(totalItems - 20, totalItems - 2);
            string finalImage = sequence[stopIndex];

            IsWin = (finalImage == droppedFilePath);

            // Заполняем визуальную ленту
            RouletteStrip.Children.Clear();
            foreach (var imgPath in sequence)
            {
                var bmp = TryLoad(imgPath);
                var border = new Border
                {
                    Width = 120,
                    Height = 120,
                    Margin = new Thickness(5),
                    Background = Brushes.Black,
                    CornerRadius = new CornerRadius(6),
                    BorderThickness = new Thickness(2),
                    BorderBrush = (imgPath == droppedFilePath) ? Brushes.Gold : Brushes.Gray
                };
                if (bmp != null)
                {
                    border.Child = new Image { Source = bmp, Stretch = Stretch.UniformToFill };
                }
                RouletteStrip.Children.Add(border);
            }

            // Вычисляем точку остановки
            double itemWidth = 130;
            double centerX = RouletteCanvas.ActualWidth / 2;
            if (centerX <= 0) centerX = 400;

            double targetX = -(stopIndex * itemWidth) + centerX - (itemWidth / 2);
            targetX += rng.Next(-30, 30);

            var anim = new DoubleAnimation
            {
                To = targetX,
                Duration = TimeSpan.FromSeconds(5),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };

            anim.Completed += (s, ev) => FinishSpin();
            RouletteTransform.BeginAnimation(TranslateTransform.XProperty, anim);
        }

        private void FinishSpin()
        {
            if (IsWin)
            {
                PlaySound("URA.wav");

                var winTimer = new System.Windows.Threading.DispatcherTimer
                {
                    Interval = TimeSpan.FromSeconds(1.2)
                };
                winTimer.Tick += (s, e) =>
                {
                    winTimer.Stop();
                    ResultImagePath = droppedFilePath;
                    DialogResult = true;
                    Close();
                };
                winTimer.Start();
            }
            else
            {
                LoseOverlay.Visibility = Visibility.Visible;

                string firePath = FindFile("agon.gif") ?? FindFile("agon.png");
                if (firePath != null)
                {
                    FireImage.Source = new BitmapImage(new Uri(firePath));
                    var pulse = new DoubleAnimation
                    {
                        From = 1.0,
                        To = 1.1,
                        Duration = TimeSpan.FromMilliseconds(300),
                        AutoReverse = true,
                        RepeatBehavior = RepeatBehavior.Forever
                    };
                    var scale = FireImage.RenderTransform as ScaleTransform;
                    if (scale != null)
                    {
                        scale.BeginAnimation(ScaleTransform.ScaleXProperty, pulse);
                        scale.BeginAnimation(ScaleTransform.ScaleYProperty, pulse);
                    }
                }

                PlaySound("vzriv.wav");
                System.Threading.Tasks.Task.Delay(200).ContinueWith(_ =>
                {
                    Dispatcher.Invoke(() => PlaySound("loh.wav"));
                });

                var timer = new System.Windows.Threading.DispatcherTimer
                {
                    Interval = TimeSpan.FromSeconds(3.5)
                };
                timer.Tick += (s, e) =>
                {
                    timer.Stop();
                    DialogResult = false;
                    Close();
                };
                timer.Start();
            }
        }

        // --- Вспомогательные методы ---
        private static BitmapImage? TryLoad(string path)
        {
            try
            {
                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.UriSource = new Uri(path, UriKind.Absolute);
                bmp.EndInit();
                bmp.Freeze();
                return bmp;
            }
            catch { return null; }
        }

        private void PlaySound(string name)
        {
            string? path = FindFile(Path.Combine("Sounds", name));
            if (path != null)
            {
                var mp = new MediaPlayer();
                mp.Open(new Uri(path, UriKind.Absolute));
                mp.Play();
                activePlayers.Add(mp);
                mp.MediaEnded += (s, e) =>
                {
                    mp.Close();
                    activePlayers.Remove(mp);
                };
                mp.MediaFailed += (s, e) =>
                {
                    mp.Close();
                    activePlayers.Remove(mp);
                };
            }
        }

        private string? FindFile(string name)
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string[] candidates =
            {
                Path.Combine(baseDir, name),
                Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..", name)),
                Path.Combine(Directory.GetCurrentDirectory(), name),
            };
            foreach (var c in candidates)
            {
                try
                {
                    string full = Path.GetFullPath(c);
                    if (File.Exists(full)) return full;
                }
                catch { }
            }
            return null;
        }

        protected override void OnClosed(EventArgs e)
        {
            foreach (var mp in activePlayers.ToArray())
            {
                try { mp.Close(); } catch { }
            }
            activePlayers.Clear();
            base.OnClosed(e);
        }
    }
}