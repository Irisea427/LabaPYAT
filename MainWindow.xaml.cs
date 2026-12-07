using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace LabaPYAT
{
    public partial class MainWindow : Window
    {
        private List<EnemyIcon> enemyIcons = new List<EnemyIcon>();
        private CEnemyTemplateList enemyList = new CEnemyTemplateList();
        private string selectedIconName = "";
        private CEnemyTemplate? editingEnemy = null;

        private CPlayer player = new CPlayer();
        private int stageLevel = 0;
        private int spheresCollected = 0;
        private Random random = new Random();

        private CController controller;
        private DispatcherTimer gameTimer;

        private List<MediaPlayer> activeSoundPlayers = new List<MediaPlayer>();
        private readonly ISaveList<CPlayerState> playerSaver = new PlayerSaver();

        // Мем-кнопка
        private DispatcherTimer memeTimer;
        private int memeGeneration = 0;
        private List<string> memeQueue = new List<string>();
        private const double MemeSoundMinRate = 0.65;
        private const double MemeSoundMaxRate = 1.55;
        private readonly List<System.Media.SoundPlayer> memeSoundPlayers = new List<System.Media.SoundPlayer>();
        private readonly List<MemoryStream> memeSoundStreams = new List<MemoryStream>();

        // Карусель мемов
        private DispatcherTimer? carouselTimer;
        private List<BitmapImage> carouselImages = new List<BitmapImage>();
        private int carouselNextIndex = 0;
        private const double CarouselTileSize = 100;
        private const double CarouselTileMargin = 5;
        private const double CarouselItemWidth = CarouselTileSize + 2 * CarouselTileMargin;

        // Видео
        private List<string> videoPlaylist = new List<string>();
        private int videoIndex = 0;

        // Дополнительные окна
        private SubwayWindow? subwayWindow;
        private WebGameWindow? fnaf1Window;

        public MainWindow()
        {
            InitializeComponent();

            gameTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
            gameTimer.Tick += GameTimer_Tick;

            memeTimer = new DispatcherTimer();
            memeTimer.Tick += MemeTimer_Tick;

            controller = new CController(new Size(220, 200));
            controller.addObject += AddObjectInScene;
            controller.removeObject += RemoveObjectFromScene;
            controller.removeObject += LogMessageHandler;
            controller.LogMessage += LogMessageHandler;
            controller.EnemySpawned += OnEnemySpawned;
            controller.EnemyDamaged += OnEnemyDamaged;

            Loaded += (_, _) =>
            {
                Dispatcher.BeginInvoke(new Action(InitMemeCarousel), DispatcherPriority.Loaded);
                Dispatcher.BeginInvoke(new Action(InitVideoPlaylist), DispatcherPriority.Loaded);
            };

            Closed += (_, _) =>
            {
                try { carouselTimer?.Stop(); } catch { }
                try { BgVideo.Stop(); BgVideo.Close(); } catch { }
                try { fnaf1Window?.Close(); } catch { }
            };
        }

        // ===================== FNAF 1 =====================

        private void Fnaf1Button_Click(object sender, RoutedEventArgs e)
        {
            if (fnaf1Window != null && fnaf1Window.IsVisible)
            {
                fnaf1Window.Activate();
                return;
            }
            fnaf1Window = new WebGameWindow("FNAF 1", "https://irv77.github.io/hd_fnaf/1/") { Owner = this };
            fnaf1Window.Closed += (_, _) => fnaf1Window = null;
            fnaf1Window.Show();
        }

        // ===================== ВИДЕО =====================

        private void InitVideoPlaylist()
        {
            try
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                string[] candidates =
                {
                    baseDir,
                    Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..")),
                    Directory.GetCurrentDirectory(),
                };

                var found = new List<(string path, int num)>();
                foreach (var dir in candidates.Distinct())
                {
                    if (!Directory.Exists(dir)) continue;
                    foreach (var f in Directory.GetFiles(dir))
                    {
                        string name = Path.GetFileNameWithoutExtension(f);
                        string ext = Path.GetExtension(f).ToLowerInvariant();
                        if (ext != ".mp4" && ext != ".wmv" && ext != ".avi" && ext != ".mkv") continue;
                        if (!name.StartsWith("video", StringComparison.OrdinalIgnoreCase)) continue;
                        string numPart = name.Substring(5);
                        if (int.TryParse(numPart, out int n))
                            found.Add((f, n));
                    }
                    if (found.Count > 0) break;
                }

                videoPlaylist = found.OrderBy(x => x.num).Select(x => x.path).ToList();

                if (videoPlaylist.Count > 0)
                {
                    videoIndex = 0;
                    PlayCurrentVideo();
                }
            }
            catch { }
        }

        private void PlayCurrentVideo()
        {
            if (videoPlaylist.Count == 0) return;
            try
            {
                BgVideo.Stop();
                BgVideo.Source = new Uri(videoPlaylist[videoIndex], UriKind.Absolute);
                BgVideo.IsMuted = MuteBtn.Content?.ToString() == "🔇";
                BgVideo.Play();
            }
            catch { }
        }

        private void BgVideo_MediaEnded(object sender, RoutedEventArgs e)
        {
            if (videoPlaylist.Count == 0) return;
            videoIndex = (videoIndex + 1) % videoPlaylist.Count;
            PlayCurrentVideo();
        }

        private void MuteBtn_Click(object sender, RoutedEventArgs e)
        {
            BgVideo.IsMuted = !BgVideo.IsMuted;
            MuteBtn.Content = BgVideo.IsMuted ? "🔇" : "🔊";
        }

        private void NextVideoBtn_Click(object sender, RoutedEventArgs e)
        {
            if (videoPlaylist.Count == 0) return;
            videoIndex = (videoIndex + 1) % videoPlaylist.Count;
            PlayCurrentVideo();
        }

        // ===================== САБВЕЙ =====================

        private void SubwayButton_Click(object sender, RoutedEventArgs e)
        {
            if (subwayWindow != null && subwayWindow.IsVisible)
            {
                subwayWindow.Activate();
                return;
            }
            subwayWindow = new SubwayWindow { Owner = this };
            subwayWindow.Closed += (_, _) => subwayWindow = null;
            subwayWindow.Show();
        }

        // ===================== ЛУДКА (НЕМОДАЛЬНАЯ) =====================

        private void RouletteButton_Click(object sender, RoutedEventArgs e)
        {
            var memes = FindMemeFiles();
            var roulette = new RouletteWindow(memes) { Owner = this };

            roulette.Closed += (s, args) =>
            {
                if (roulette.IsWin && File.Exists(roulette.ResultImagePath))
                {
                    string winPath = roulette.ResultImagePath;
                    var bmp = TryLoadThumbnail(winPath, 100);
                    if (bmp != null)
                    {
                        carouselImages.Add(bmp);
                        EnsureCarouselFilled();
                    }

                    MemeImage.Source = LoadBitmap(winPath);
                    MemeOverlay.Visibility = Visibility.Visible;
                    MemeOverlay.Opacity = 1.0;

                    double stayMs = 300 + random.NextDouble() * 200;
                    memeTimer.Interval = TimeSpan.FromMilliseconds(stayMs);
                    memeTimer.Start();

                    memeQueue.Insert(0, winPath);
                }
            };

            roulette.Show();
        }

        // ===================== Обработчики событий (Лаба 5) =====================

        public void AddObjectInScene(object sender, CControllerEventArgs e)
        {
            if (e.Sprite != null) BonusCanvas.Children.Add(e.Sprite);
        }

        public void RemoveObjectFromScene(object sender, CControllerEventArgs e)
        {
            if (e.Sprite != null) BonusCanvas.Children.Remove(e.Sprite);
        }

        public void LogMessageHandler(object sender, CControllerEventArgs e)
        {
            if (string.IsNullOrEmpty(e.Msg)) return;
            MessageLog.Items.Insert(0, e.Msg);
            while (MessageLog.Items.Count > 20) MessageLog.Items.RemoveAt(20);
        }

        public void OnEnemySpawned(object sender, CEnemyEventArgs e)
        {
            if (e.Enemy == null)
            {
                EnemyImage.Source = null;
                EnemyNameAboveIcon.Text = "Нажми «Начать игру»";
            }
            else
            {
                var icon = enemyIcons.FirstOrDefault(i => i.Name == e.Enemy.IconName);
                EnemyImage.Source = icon != null ? new BitmapImage(new Uri(icon.ImagePath)) : null;
                EnemyNameAboveIcon.Text = e.Enemy.Name + " (" + e.Enemy.TypeLabel + ")";
            }
            UpdateGameUI();
        }

        public void OnEnemyDamaged(object sender, CEnemyEventArgs e)
        {
            UpdateGameUI();
        }

        // ===================== Игра =====================

        private void StartGameButton_Click(object sender, RoutedEventArgs e)
        {
            if (enemyList.Count == 0)
            {
                MessageBox.Show("Сначала добавь хотя бы одного противника!");
                return;
            }

            PlaySoundFile("begin.wav");

            player = new CPlayer();
            stageLevel = 0;
            spheresCollected = 0;

            controller.ClearAll();
            BonusCanvas.Children.Clear();

            controller.SetSceneSize(new Size(BonusCanvas.ActualWidth, BonusCanvas.ActualHeight));
            controller.StageLevel = 0;

            controller.SpawnNextEnemy(enemyList, random);

            UpdateGameUI();
            gameTimer.Start();
        }

        private void GameTimer_Tick(object? sender, EventArgs e)
        {
            controller.Update(0.1);
            player.Cooldown.Update(0.1);
            UpdateGameUI();
        }

        private void EnemyClickButton_Click(object sender, RoutedEventArgs e)
        {
            if (controller.CurrentEnemy == null) return;
            if (!player.Cooldown.IsReady) return;

            PlayHitAnimation();
            PlayHitSound();

            BigNumber damage = player.Damage;
            double mul = controller.GetDamageMultiplier();
            if (mul > 1.0)
                damage = damage.MultiplyValue((long)Math.Round(mul * 100)).DivideValue(100);

            bool dead = controller.AttackCurrentEnemy(damage, out var prize);

            player.Cooldown.Trigger();

            if (dead)
            {
                player.AddGold(prize);
                stageLevel++;
                controller.StageLevel = stageLevel;
                controller.SpawnNextEnemy(enemyList, random);
            }

            UpdateGameUI();
        }

        private void BonusCanvas_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            Point pos = e.GetPosition(BonusCanvas);
            var sound = controller.TryHandleClick(player, pos);
            if (sound != null)
            {
                PlaySphereSound(sound);
                spheresCollected++;
                e.Handled = true;
            }
            UpdateGameUI();
        }

        private void PlayHitAnimation()
        {
            var scale = EnemyClickButton.RenderTransform as ScaleTransform;
            if (scale == null)
            {
                scale = new ScaleTransform(1, 1);
                EnemyClickButton.RenderTransform = scale;
            }
            var shrink = new DoubleAnimation
            {
                From = 1.0,
                To = 0.85,
                Duration = TimeSpan.FromMilliseconds(60),
                AutoReverse = true
            };
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, shrink);
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, shrink);
        }

        private void PlayHitSound()
        {
            string soundName = controller.CurrentEnemy switch
            {
                CShrinkingEnemy => "uvor.wav",
                CArmoredEnemy => "bron.wav",
                CHealingEnemy => "lech.wav",
                _ => "hit.wav",
            };
            PlaySoundFile(soundName);
        }

        private void PlaySphereSound(string soundName) => PlaySoundFile(soundName);

        private void PlaySoundFile(string soundName)
        {
            try
            {
                string? full = FindSoundPath(soundName) ?? FindSoundPath("hit.wav");
                if (full != null)
                {
                    var mp = new MediaPlayer();
                    mp.Open(new Uri(full, UriKind.Absolute));
                    mp.Play();
                    activeSoundPlayers.Add(mp);
                    mp.MediaEnded += SoundEnded;
                    mp.MediaFailed += SoundEnded;
                }
            }
            catch { }
        }

        private void SoundEnded(object? sender, EventArgs e)
        {
            if (sender is not MediaPlayer mp) return;
            mp.MediaEnded -= SoundEnded;
            mp.MediaFailed -= SoundEnded;
            mp.Close();
            activeSoundPlayers.Remove(mp);
        }

        // ===================== МЕМ-КНОПКА =====================

        private void MemeButton_Click(object sender, RoutedEventArgs e)
        {
            PlayMemeSound();

            BitmapImage? bmp = null;
            while (bmp == null)
            {
                string? path = GetNextMemePath();
                if (path == null) break;
                bmp = TryLoadBitmap(path);
            }

            if (bmp == null)
            {
                MessageBox.Show("В папке Meme не найдено рабочих картинок!");
                return;
            }

            memeGeneration++;
            memeTimer.Stop();
            MemeOverlay.BeginAnimation(UIElement.OpacityProperty, null);
            MemeOverlay.Opacity = 1.0;

            MemeImage.Source = bmp;
            MemeOverlay.Visibility = Visibility.Visible;

            double stayMs = 300 + random.NextDouble() * 200;
            memeTimer.Interval = TimeSpan.FromMilliseconds(stayMs);
            memeTimer.Start();
        }

        private void MemeTimer_Tick(object? sender, EventArgs e)
        {
            memeTimer.Stop();
            int gen = memeGeneration;
            double fadeSec = 0.6 + random.NextDouble() * 0.6;
            var fade = new DoubleAnimation
            {
                From = 1.0,
                To = 0.0,
                Duration = TimeSpan.FromSeconds(fadeSec),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn }
            };
            fade.Completed += (_, _) =>
            {
                if (gen != memeGeneration) return;
                try
                {
                    MemeOverlay.Visibility = Visibility.Collapsed;
                    MemeOverlay.Opacity = 1.0;
                    MemeImage.Source = null;
                }
                catch { }
            };
            MemeOverlay.BeginAnimation(UIElement.OpacityProperty, fade);
        }

        private void PlayMemeSound()
        {
            foreach (var sp in memeSoundPlayers) { try { sp.Stop(); sp.Dispose(); } catch { } }
            memeSoundPlayers.Clear();
            foreach (var ms in memeSoundStreams) { try { ms.Dispose(); } catch { } }
            memeSoundStreams.Clear();

            string? memSoundsDir = FindSoundPath("memSounds");
            string? full = null;

            if (memSoundsDir != null && Directory.Exists(memSoundsDir))
            {
                var files = Directory.GetFiles(memSoundsDir, "*.wav");
                if (files.Length > 0) full = files[random.Next(files.Length)];
            }

            if (full == null) full = FindSoundPath("Mem.wav") ?? FindSoundPath("hit.wav");
            if (full == null) return;

            try
            {
                byte[] data = File.ReadAllBytes(full);
                bool isWav = data.Length > 44
                    && data[0] == 'R' && data[1] == 'I' && data[2] == 'F' && data[3] == 'F';

                if (!isWav)
                {
                    PlaySoundFile(Path.GetFileName(full));
                    return;
                }

                int origRate = BitConverter.ToInt32(data, 24);
                short blockAlign = BitConverter.ToInt16(data, 32);
                if (origRate <= 0 || blockAlign <= 0)
                {
                    PlaySoundFile(Path.GetFileName(full));
                    return;
                }

                double ratio = MemeSoundMinRate + random.NextDouble() * (MemeSoundMaxRate - MemeSoundMinRate);
                int newRate = Math.Max(1000, (int)Math.Round(origRate * ratio));
                int newByteRate = newRate * blockAlign;

                byte[] patched = (byte[])data.Clone();
                BitConverter.GetBytes(newRate).CopyTo(patched, 24);
                BitConverter.GetBytes(newByteRate).CopyTo(patched, 28);

                var ms = new MemoryStream(patched);
                ms.Position = 0;
                var sp = new System.Media.SoundPlayer(ms);
                sp.Load();
                sp.Play();

                memeSoundPlayers.Add(sp);
                memeSoundStreams.Add(ms);
            }
            catch
            {
                try { PlaySoundFile(Path.GetFileName(full)); } catch { }
            }
        }

        private string? FindSoundPath(string fileName)
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string[] candidates =
            {
                Path.Combine(baseDir, "Sounds", fileName),
                Path.Combine(baseDir, "..", "..", "..", "Sounds", fileName),
                Path.Combine(Directory.GetCurrentDirectory(), "Sounds", fileName),
                Path.Combine(baseDir, fileName),
                Path.Combine(baseDir, "..", "..", "..", fileName),
            };
            foreach (var c in candidates)
            {
                string full = Path.GetFullPath(c);
                if (File.Exists(full) || Directory.Exists(full)) return full;
            }
            return null;
        }

        // ===================== Карусель мемов =====================

        private void CarouselHostGrid_SizeChanged(object sender, SizeChangedEventArgs e) => EnsureCarouselFilled();

        private void EnsureCarouselFilled()
        {
            if (carouselImages.Count <= 1) return;
            double availableWidth = 600;
            if (CarouselHostGrid != null && CarouselHostGrid.ActualWidth > 0)
                availableWidth = CarouselHostGrid.ActualWidth;

            int neededCount = (int)Math.Ceiling(availableWidth / CarouselItemWidth) + 2;
            while (CarouselStrip.Children.Count < neededCount) AddNextCarouselItem();
        }

        private void InitMemeCarousel()
        {
            try
            {
                CarouselStrip.Children.Clear();
                carouselImages.Clear();
                carouselNextIndex = 0;

                var files = FindMemeFiles();
                if (files.Count == 0)
                {
                    CarouselStatus.Text = "Папка Meme не найдена или в ней нет картинок";
                    CarouselStatus.Visibility = Visibility.Visible;
                    return;
                }

                CarouselStatus.Text = $"Загрузка мемов ({files.Count})…";
                CarouselStatus.Visibility = Visibility.Visible;

                double dpiScale = 1.0;
                try
                {
                    var src = PresentationSource.FromVisual(this);
                    if (src?.CompositionTarget != null)
                        dpiScale = src.CompositionTarget.TransformToDevice.M11;
                }
                catch { }
                int decodeWidth = (int)Math.Ceiling(CarouselTileSize * dpiScale) + 16;
                if (decodeWidth < 112) decodeWidth = 112;

                var thumbs = new BitmapImage?[files.Count];
                Parallel.For(0, files.Count,
                    new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount }, i =>
                    {
                        thumbs[i] = TryLoadThumbnail(files[i], decodeWidth);
                    });

                foreach (var bmp in thumbs) if (bmp != null) carouselImages.Add(bmp);
                if (carouselImages.Count == 0)
                {
                    CarouselStatus.Text = "Не удалось загрузить ни одной картинки из Meme";
                    CarouselStatus.Visibility = Visibility.Visible;
                    return;
                }

                CarouselStatus.Visibility = Visibility.Collapsed;
                EnsureCarouselFilled();

                if (carouselImages.Count <= 1) return;
                carouselTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1500) };
                carouselTimer.Tick += (_, _) => SlideCarousel();
                carouselTimer.Start();
            }
            catch
            {
                try
                {
                    CarouselStatus.Text = "Карусель не смогла загрузиться";
                    CarouselStatus.Visibility = Visibility.Visible;
                }
                catch { }
            }
        }

        private void AddNextCarouselItem()
        {
            if (carouselImages.Count == 0) return;
            var bmp = carouselImages[carouselNextIndex % carouselImages.Count];
            carouselNextIndex++;

            var img = new Image
            {
                Source = bmp,
                Width = CarouselTileSize,
                Height = CarouselTileSize,
                Stretch = Stretch.Uniform,
                StretchDirection = StretchDirection.DownOnly,
                SnapsToDevicePixels = true
            };
            RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);

            var border = new Border
            {
                Child = img,
                Width = CarouselTileSize,
                Height = CarouselTileSize,
                Margin = new Thickness(CarouselTileMargin, 0, CarouselTileMargin, 0),
                ClipToBounds = true,
                Background = Brushes.Black,
                CornerRadius = new CornerRadius(4)
            };
            CarouselStrip.Children.Add(border);
        }

        private void SlideCarousel()
        {
            if (CarouselStrip.Children.Count == 0 || carouselImages.Count <= 1) return;

            var anim = new DoubleAnimation
            {
                From = 0,
                To = -CarouselItemWidth,
                Duration = TimeSpan.FromMilliseconds(400),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseInOut }
            };
            anim.Completed += (_, _) =>
            {
                try
                {
                    if (CarouselStrip.Children.Count > 0) CarouselStrip.Children.RemoveAt(0);
                    AddNextCarouselItem();
                    EnsureCarouselFilled();
                    CarouselTransform.BeginAnimation(TranslateTransform.XProperty, null);
                    CarouselTransform.X = 0;
                }
                catch { }
            };
            CarouselTransform.BeginAnimation(TranslateTransform.XProperty, anim);
        }

        // ===================== Поиск мемов =====================

        private List<string> FindMemeFiles()
        {
            try
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                string[] folders =
                {
                    Path.Combine(baseDir, "Meme"),
                    Path.Combine(baseDir, "..", "..", "..", "Meme"),
                    Path.Combine(Directory.GetCurrentDirectory(), "Meme")
                };
                foreach (var folder in folders)
                {
                    string full;
                    try { full = Path.GetFullPath(folder); } catch { continue; }
                    if (!Directory.Exists(full)) continue;

                    var files = Directory.GetFiles(full)
                        .Where(IsImageFile)
                        .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
                        .ToList();
                    if (files.Count > 0) return files;
                }

                string[] roots = { Path.Combine(baseDir, "..", "..", ".."), baseDir };
                foreach (var root in roots)
                {
                    string full;
                    try { full = Path.GetFullPath(root); } catch { continue; }
                    if (!Directory.Exists(full)) continue;

                    var files = Directory.GetFiles(full)
                        .Where(IsImageFile)
                        .Where(f => Path.GetFileName(f).ToLowerInvariant().StartsWith("mem"))
                        .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
                        .ToList();
                    if (files.Count > 0) return files;
                }
            }
            catch { }
            return new List<string>();
        }

        private string? GetNextMemePath()
        {
            if (memeQueue.Count == 0)
            {
                var files = FindMemeFiles();
                if (files.Count == 0) return null;
                Shuffle(files);
                memeQueue = files;
            }
            string next = memeQueue[0];
            memeQueue.RemoveAt(0);
            return next;
        }

        private void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        private static bool IsImageFile(string path)
        {
            string ext = Path.GetExtension(path).ToLowerInvariant();
            return ext == ".png" || ext == ".jpg" || ext == ".jpeg"
                || ext == ".bmp" || ext == ".gif";
        }

        private static BitmapImage LoadBitmap(string path)
        {
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.UriSource = new Uri(path, UriKind.Absolute);
            bmp.EndInit();
            bmp.Freeze();
            return bmp;
        }

        private static BitmapImage? TryLoadBitmap(string path)
        {
            try { return LoadBitmap(path); } catch { return null; }
        }

        private static BitmapImage? TryLoadThumbnail(string path, int decodePixelWidth)
        {
            try
            {
                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.DecodePixelWidth = decodePixelWidth;
                bmp.UriSource = new Uri(path, UriKind.Absolute);
                bmp.EndInit();
                bmp.Freeze();
                return bmp;
            }
            catch { }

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

        // ===================== Апгрейды и сохранение =====================

        private void UpgradeButton_Click(object sender, RoutedEventArgs e)
        {
            if (!player.TryUpgrade()) MessageBox.Show("Не хватает золота!");
            UpdateGameUI();
        }

        private void CooldownUpgradeButton_Click(object sender, RoutedEventArgs e)
        {
            if (!player.TryUpgradeCooldown()) MessageBox.Show("Не хватает золота!");
            UpdateGameUI();
        }

        private void SaveProgressButton_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog
            {
                DefaultExt = ".json",
                Filter = "JSON files (.json)|*.json",
                FileName = "player_progress.json"
            };
            if (dlg.ShowDialog() == true)
            {
                var state = player.Snapshot();
                state.StageLevel = stageLevel;
                state.SpheresCollected = spheresCollected;
                playerSaver.Save(state, dlg.FileName);
                MessageBox.Show("Прогресс сохранён!");
            }
        }

        private void LoadProgressButton_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                DefaultExt = ".json",
                Filter = "JSON files (*.json)|*.json"
            };
            if (dlg.ShowDialog() == true)
            {
                player = new CPlayer();
                var state = playerSaver.Load(dlg.FileName);
                player.Restore(state);
                stageLevel = state.StageLevel;
                spheresCollected = state.SpheresCollected;
                controller.StageLevel = stageLevel;
                if (enemyList.Count > 0)
                    controller.SpawnNextEnemy(enemyList, random);
                UpdateGameUI();
                MessageBox.Show("Прогресс загружен!");
            }
        }

        private void UpdateGameUI()
        {
            GoldText.Text = "Золото: " + player.Gold;
            DamageText.Text = "Урон: " + player.Damage;
            LevelText.Text = "Уровень: " + player.Level;
            UpgradeCostText.Text = "Улучшить урон: " + player.UpgradeCost;
            CooldownUpgradeCostText.Text = "Улучшить перезарядку: " + player.CooldownUpgradeCost;
            CooldownText.Text = player.Cooldown.IsReady
                ? "готово"
                : player.Cooldown.Remaining.ToString("F2") + " / "
                  + player.Cooldown.Duration.ToString("F2");
            SpheresText.Text = spheresCollected.ToString();

            if (controller.CurrentEnemy != null)
            {
                EnemyHealthText.Text = "HP: " + controller.CurrentEnemy.CurrentLife;
                EnemyRewardText.Text = "Награда: " + controller.CurrentEnemy.Gold;
            }
            else
            {
                EnemyHealthText.Text = "HP: -";
                EnemyRewardText.Text = "Награда: -";
            }
        }

        // ===================== Редактор противников =====================

        private void TypeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ArmorGroup == null) return;
            int idx = TypeComboBox.SelectedIndex;
            ArmorGroup.Visibility = idx == 1 ? Visibility.Visible : Visibility.Collapsed;
            ShrinkGroup.Visibility = idx == 2 ? Visibility.Visible : Visibility.Collapsed;
            HealGroup.Visibility = idx == 3 ? Visibility.Visible : Visibility.Collapsed;
        }

        private CEnemyTemplate? ReadTemplateFromForm()
        {
            var ci = CultureInfo.InvariantCulture;
            int baseLife = 0, baseGold = 0;
            double lifeMod = 1, goldMod = 1, spawn = 1;

            bool ok =
                int.TryParse(BaseLifeBox.Text, NumberStyles.Integer, ci, out baseLife) &&
                int.TryParse(BaseGoldBox.Text, NumberStyles.Integer, ci, out baseGold) &&
                double.TryParse((LifeModBox.Text ?? "").Replace(',', '.'), NumberStyles.Float, ci, out lifeMod) &&
                double.TryParse((GoldModBox.Text ?? "").Replace(',', '.'), NumberStyles.Float, ci, out goldMod) &&
                double.TryParse((SpawnBox.Text ?? "").Replace(',', '.'), NumberStyles.Float, ci, out spawn);

            if (!ok) { MessageBox.Show("Проверь числа!"); return null; }
            if (baseLife < 0 || baseGold < 0 || lifeMod < 0 || goldMod < 0 || spawn < 0)
            { MessageBox.Show("Отрицательные значения недопустимы!"); return null; }

            CEnemyTemplate template;
            switch (TypeComboBox.SelectedIndex)
            {
                case 1:
                    {
                        double armor = 25;
                        double.TryParse((ArmorBox.Text ?? "").Replace(',', '.'),
                            NumberStyles.Float, ci, out armor);
                        if (armor < 0 || armor > 100)
                        { MessageBox.Show("Броня должна быть 0–100!"); return null; }
                        template = new CArmoredEnemyTemplate { Armor = armor };
                        break;
                    }
                case 2:
                    {
                        double shrink = 5;
                        double.TryParse((ShrinkRateBox.Text ?? "").Replace(',', '.'),
                            NumberStyles.Float, ci, out shrink);
                        if (shrink < 0)
                        { MessageBox.Show("Усадка не может быть отрицательной!"); return null; }
                        template = new CShrinkingEnemyTemplate { ShrinkRate = shrink };
                        break;
                    }
                case 3:
                    {
                        double healChance = 0.25, healPct = 0.5;
                        double.TryParse((HealChanceBox.Text ?? "").Replace(',', '.'),
                            NumberStyles.Float, ci, out healChance);
                        double.TryParse((HealPercentBox.Text ?? "").Replace(',', '.'),
                            NumberStyles.Float, ci, out healPct);
                        if (healChance < 0 || healChance > 1 || healPct < 0 || healPct > 1)
                        { MessageBox.Show("Шанс и процент лечения должны быть 0–1!"); return null; }
                        template = new CHealingEnemyTemplate { HealChance = healChance, HealPercent = healPct };
                        break;
                    }
                default:
                    template = new CNormalEnemyTemplate();
                    break;
            }

            template.Name = NameBox.Text;
            template.IconName = selectedIconName;
            template.BaseLife = baseLife;
            template.LifeModifier = lifeMod;
            template.BaseGold = baseGold;
            template.GoldModifier = goldMod;
            template.SpawnChance = spawn;

            return template;
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(NameBox.Text)) { MessageBox.Show("Введи имя!"); return; }
            if (string.IsNullOrWhiteSpace(selectedIconName)) { MessageBox.Show("Выбери иконку!"); return; }

            var template = ReadTemplateFromForm();
            if (template == null) return;

            enemyList.Add(template);
            RefreshEnemiesListBox();
            ClearFields();
        }

        private void EditButton_Click(object sender, RoutedEventArgs e)
        {
            if (editingEnemy == null) { MessageBox.Show("Сначала выбери противника слева!"); return; }
            var template = ReadTemplateFromForm();
            if (template == null) return;

            enemyList.Replace(editingEnemy, template);
            RefreshEnemiesListBox();
            ClearFields();
            MessageBox.Show("Изменено!");
        }

        private void RemoveButton_Click(object sender, RoutedEventArgs e)
        {
            if (EnemiesListBox.SelectedItem is not CEnemyTemplate template)
            { MessageBox.Show("Выбери противника!"); return; }

            enemyList.Delete(template);
            RefreshEnemiesListBox();
            ClearFields();
        }

        private void EnemiesListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (EnemiesListBox.SelectedItem is not CEnemyTemplate template) return;
            editingEnemy = template;

            NameBox.Text = template.Name;
            IconNameBox.Text = template.IconName;
            BaseLifeBox.Text = template.BaseLife.ToString();
            BaseGoldBox.Text = template.BaseGold.ToString();
            LifeModBox.Text = template.LifeModifier.ToString(CultureInfo.InvariantCulture);
            GoldModBox.Text = template.GoldModifier.ToString(CultureInfo.InvariantCulture);
            SpawnBox.Text = template.SpawnChance.ToString(CultureInfo.InvariantCulture);

            selectedIconName = template.IconName;

            TypeComboBox.SelectedIndex = template switch
            {
                CArmoredEnemyTemplate => 1,
                CShrinkingEnemyTemplate => 2,
                CHealingEnemyTemplate => 3,
                _ => 0,
            };

            if (template is CArmoredEnemyTemplate armored)
                ArmorBox.Text = armored.Armor.ToString(CultureInfo.InvariantCulture);
            if (template is CShrinkingEnemyTemplate shrinking)
                ShrinkRateBox.Text = shrinking.ShrinkRate.ToString(CultureInfo.InvariantCulture);
            if (template is CHealingEnemyTemplate healing)
            {
                HealChanceBox.Text = healing.HealChance.ToString(CultureInfo.InvariantCulture);
                HealPercentBox.Text = healing.HealPercent.ToString(CultureInfo.InvariantCulture);
            }

            var icon = enemyIcons.FirstOrDefault(i => i.Name == template.IconName);
            if (icon != null)
                MainEnemyIcon.Source = new BitmapImage(new Uri(icon.ImagePath));
        }

        private void RefreshEnemiesListBox()
        {
            EnemiesListBox.Items.Clear();
            foreach (var enemy in enemyList.All)
                EnemiesListBox.Items.Add(enemy);
        }

        private void ClearFields()
        {
            NameBox.Text = "";
            IconNameBox.Text = "";
            BaseLifeBox.Text = "";
            BaseGoldBox.Text = "";
            LifeModBox.Text = "";
            GoldModBox.Text = "";
            SpawnBox.Text = "";
            ArmorBox.Text = "";
            ShrinkRateBox.Text = "";
            HealChanceBox.Text = "";
            HealPercentBox.Text = "";
            selectedIconName = "";
            editingEnemy = null;
            MainEnemyIcon.Source = null;
            if (TypeComboBox != null) TypeComboBox.SelectedIndex = 0;
        }

        // ===================== Иконки =====================

        private void LoadIconsButton_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFolderDialog { Title = "Выбери папку со спрайтами" };

            string[] candidates =
            {
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Sprites"),
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "Sprites"),
                Path.Combine(Directory.GetCurrentDirectory(), "Sprites")
            };
            foreach (var c in candidates)
            {
                var full = Path.GetFullPath(c);
                if (Directory.Exists(full)) { dlg.InitialDirectory = full; break; }
            }

            if (dlg.ShowDialog() == true)
            {
                enemyIcons.Clear();
                IconsListBox.Items.Clear();
                LoadIconsFromFolder(dlg.FolderName);
                RefreshIconsListBox();
                if (enemyIcons.Count == 0)
                    MessageBox.Show("В папке не найдено PNG-файлов!");
            }
        }

        private void LoadIconsFromFolder(string path)
        {
            foreach (var file in Directory.GetFiles(path)
                .Where(f => f.EndsWith(".png", StringComparison.OrdinalIgnoreCase)))
            {
                enemyIcons.Add(new EnemyIcon { Name = Path.GetFileName(file), ImagePath = file });
            }
        }

        private void RefreshIconsListBox()
        {
            IconsListBox.Items.Clear();
            foreach (var icon in enemyIcons)
            {
                IconsListBox.Items.Add(new Image
                {
                    Source = new BitmapImage(new Uri(icon.ImagePath)),
                    Width = 64,
                    Height = 64,
                    Margin = new Thickness(4),
                    Tag = icon.Name,
                    Stretch = Stretch.Uniform
                });
            }
        }

        private void IconsListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (IconsListBox.SelectedItem is Image img)
            {
                selectedIconName = img.Tag as string ?? "";
                IconNameBox.Text = selectedIconName;
                MainEnemyIcon.Source = img.Source;
            }
        }

        // ===================== JSON =====================

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog
            {
                DefaultExt = ".json",
                Filter = "JSON files (.json)|*.json",
                FileName = "enemies.json"
            };
            if (dlg.ShowDialog() == true)
            {
                enemyList.SaveToJson(dlg.FileName);
                MessageBox.Show("Сохранено!");
            }
        }

        private void LoadButton_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                DefaultExt = ".json",
                Filter = "JSON files (.json)|*.json"
            };
            if (dlg.ShowDialog() == true)
            {
                try
                {
                    enemyList.LoadFromJson(dlg.FileName);
                    RefreshEnemiesListBox();
                    MessageBox.Show("Загружено!");
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка загрузки: " + ex.Message);
                }
            }
        }
    }
}