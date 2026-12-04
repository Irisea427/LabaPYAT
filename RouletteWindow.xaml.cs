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

            for (int i = sequence.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                var temp = sequence[i];
                sequence[i] = sequence[j];
                sequence[j] = temp;
            }

            int stopIndex = rng.Next(totalItems - 20, totalItems - 2);
            string finalImage = sequence[stopIndex];

            IsWin = (finalImage == droppedFilePath);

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
                PlaySound("Sounds/ura.wav");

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

                // === ОГОНЬ (без изменений) ===
                string? firePath = FindFile("agon.png") ?? FindFile("agon.gif");
                System.Diagnostics.Debug.WriteLine($"[Fire] Ищу agon.png/gif, найден: {firePath ?? "НЕТ"}");

                if (firePath != null)
                {
                    try
                    {
                        var bmp = new BitmapImage();
                        bmp.BeginInit();
                        bmp.CacheOption = BitmapCacheOption.OnLoad;
                        bmp.UriSource = new Uri(firePath, UriKind.Absolute);
                        bmp.EndInit();
                        bmp.Freeze();
                        FireImage.Source = bmp;

                        var scale = FireImage.RenderTransform as ScaleTransform;
                        if (scale != null)
                        {
                            var pulse = new DoubleAnimation
                            {
                                From = 1.0,
                                To = 1.15,
                                Duration = TimeSpan.FromMilliseconds(400),
                                AutoReverse = true,
                                RepeatBehavior = RepeatBehavior.Forever,
                                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
                            };
                            scale.BeginAnimation(ScaleTransform.ScaleXProperty, pulse);
                            scale.BeginAnimation(ScaleTransform.ScaleYProperty, pulse);
                        }

                        var flicker = new DoubleAnimation
                        {
                            From = 0.75,
                            To = 1.0,
                            Duration = TimeSpan.FromMilliseconds(120),
                            AutoReverse = true,
                            RepeatBehavior = RepeatBehavior.Forever
                        };
                        FireImage.BeginAnimation(OpacityProperty, flicker);
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"[Fire] Ошибка загрузки: {ex.Message}");
                    }
                }

                // === НОВОЕ: loh.jpg в левом нижнем углу ===
                string? lohPath = FindFile("loh.jpg") ?? FindFile("loh.png");
                System.Diagnostics.Debug.WriteLine($"[Loh] Ищу loh.jpg, найден: {lohPath ?? "НЕТ"}");

                if (lohPath != null)
                {
                    try
                    {
                        var bmp = new BitmapImage();
                        bmp.BeginInit();
                        bmp.CacheOption = BitmapCacheOption.OnLoad;
                        bmp.UriSource = new Uri(lohPath, UriKind.Absolute);
                        bmp.EndInit();
                        bmp.Freeze();
                        LohImage.Source = bmp;
                        LohImage.Visibility = Visibility.Visible;

                        // Скрыть через 4 секунды
                        var lohTimer = new System.Windows.Threading.DispatcherTimer
                        {
                            Interval = TimeSpan.FromSeconds(4)
                        };
                        lohTimer.Tick += (s, e) =>
                        {
                            lohTimer.Stop();
                            LohImage.Visibility = Visibility.Collapsed;
                        };
                        lohTimer.Start();
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"[Loh] Ошибка загрузки: {ex.Message}");
                    }
                }

                // === ЗВУК: loh.wav СРАЗУ ===
                PlaySound("Sounds/loh.wav");

                // Закрытие через 3.5 с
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
            string? path = FindFile(name);
            if (path == null)
            {
                System.Diagnostics.Debug.WriteLine($"[Sound] НЕ НАЙДЕН: {name}");
                return;
            }
            System.Diagnostics.Debug.WriteLine($"[Sound] Играю: {path}");

            try
            {
                var mp = new MediaPlayer();
                activePlayers.Add(mp);

                mp.MediaEnded += (s, e) => { try { mp.Close(); } catch { } activePlayers.Remove(mp); };
                mp.MediaFailed += (s, e) =>
                {
                    System.Diagnostics.Debug.WriteLine($"[Sound] FAIL: {name} — {e.ErrorException?.Message}");
                    try { mp.Close(); } catch { }
                    activePlayers.Remove(mp);
                };
                mp.MediaOpened += (s, e) => { mp.Position = TimeSpan.Zero; mp.Play(); };

                mp.Open(new Uri(path, UriKind.Absolute));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[Sound] EX: {ex.Message}");
            }
        }

        private string? FindFile(string name)
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string cwd = Directory.GetCurrentDirectory();

            var candidates = new List<string>
            {
                Path.Combine(baseDir, name),
                Path.Combine(cwd, name),
                Path.Combine(baseDir, "..", "..", "..", name),
                Path.Combine(baseDir, "..", "..", "..", "..", name),
                Path.Combine(baseDir, "..", "..", "..", "..", "..", name),
                Path.Combine(cwd, "..", "..", name),
                Path.Combine(cwd, "..", "..", "..", name),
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