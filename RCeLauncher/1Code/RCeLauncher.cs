// === ЧАСТЬ 1 из 20 (НАЧАЛО) ===
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;
using Path = System.IO.Path;

namespace RCeApp {
    public class BtnConfig {
        public string Name;
        public string Desc;
        public string Target;
        public string BaseBg;
        public List<string> CustomBgs = new List<string>();
        public int ActiveBgIdx;
        public int StyleIdx;
        public int WaveIdx;
        public double Height;
        public bool IsBuiltin;
        public bool AutoUpdate = true;
        public string DownloadUrl = "";
    }

    public class MainWindow : Window {
        string dir = AppDomain.CurrentDomain.BaseDirectory;
        string cfgPath, btnsPath;
        FontFamily gostFont = new FontFamily("GOST Type BU, GOST type B, Segoe UI");
        Color accentColor = Color.FromRgb(186, 134, 255);
        Image bgBack, bgFront; BitmapImage defBg; MediaElement bgVideo; TranslateTransform tr;
        Rectangle darkLayer;
        TextBlock st, launchTitle, launchSub, hintTitle, hintDesc; Border hintBox; TranslateTransform hintSlide;
        Ellipse launchRing;
        MediaPlayer mp; Grid splashOverlay, launchOverlay, settingsOverlay, btnEditOverlay, confirmOverlay, wingetOverlay;
        Canvas fxLayer; StackPanel menuPanel;
        double parallaxPower = 26, musicVol = 0.45, bgDim = 0.25;
        bool autoCheckOnStart = true, showSplash = true, musicEnabled = true, hideWingetPrompt = false;
        string customMusicPath = "";
        List<string> customMainBgs = new List<string>();
        int activeMainBgIdx = 0;

        List<BtnConfig> btnConfigs = new List<BtnConfig>();
        List<Border> waveCards = new List<Border>();
        List<Border> accentBars = new List<Border>();
        double waveOriginIdx = -1, waveRadius = 0;
        Color[] palettePresets = { Color.FromRgb(186, 134, 255), Color.FromRgb(0, 185, 255), Color.FromRgb(0, 230, 118), Color.FromRgb(255, 145, 0) };
        BtnConfig editingBtn = null;
        bool isNewBtnMode = false;

        [STAThread]
        public static void Main() {
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls12;
            new Application().Run(new MainWindow());
        }
// === ЧАСТЬ 1 из 20 (КОНЕЦ) ===
// === ЧАСТЬ 2 из 20 (НАЧАЛО) ===
        public MainWindow() {
            cfgPath = Path.Combine(dir, "config.ini");
            btnsPath = Path.Combine(dir, "buttons.ini");
            LoadConfig();
            LoadButtonsConfig();

            Title = "RCeLauncher"; Width = 960; Height = 580;
            FontFamily = gostFont; FontWeight = FontWeights.ExtraBold;
            WindowStartupLocation = WindowStartupLocation.CenterScreen; ResizeMode = ResizeMode.CanMinimize;
            Background = Brushes.Black;
            Grid root = new Grid { ClipToBounds = true }; Content = root;

            tr = new TranslateTransform();
            defBg = ResolveMainBg();
            bgBack = new Image { Source = defBg, Stretch = Stretch.UniformToFill, Width = 1000, Height = 620, Margin = new Thickness(-20), RenderTransform = tr };
            bgFront = new Image { Source = defBg, Stretch = Stretch.UniformToFill, Width = 1000, Height = 620, Margin = new Thickness(-20), RenderTransform = tr, Opacity = 1 };
            RenderOptions.SetBitmapScalingMode(bgBack, BitmapScalingMode.HighQuality);
            RenderOptions.SetBitmapScalingMode(bgFront, BitmapScalingMode.HighQuality);
            root.Children.Add(bgBack);
            root.Children.Add(bgFront);

            string vid = Path.Combine(dir, "bg.mp4");
            if (File.Exists(vid)) {
                File.SetAttributes(vid, FileAttributes.Hidden);
                bgVideo = new MediaElement { Source = new Uri(vid), LoadedBehavior = MediaState.Manual, UnloadedBehavior = MediaState.Manual, Stretch = Stretch.UniformToFill, Width = 1000, Height = 620, Margin = new Thickness(-20), RenderTransform = tr, IsMuted = true };
                bgVideo.MediaEnded += (s, e) => { bgVideo.Position = TimeSpan.Zero; bgVideo.Play(); };
                root.Children.Add(bgVideo);
                if (activeMainBgIdx == 0) bgVideo.Play(); else bgVideo.Opacity = 0;
            }

            darkLayer = new Rectangle { Fill = Brushes.Black, Opacity = bgDim, IsHitTestVisible = false };
            root.Children.Add(darkLayer);

            Rectangle vignette = new Rectangle {
                Width = 490, HorizontalAlignment = HorizontalAlignment.Right,
                Fill = new LinearGradientBrush(Color.FromArgb(0, 0, 0, 0), Color.FromArgb(220, 8, 6, 16), 0)
            };
            root.Children.Add(vignette);

            MouseMove += (s, e) => {
                Point p = e.GetPosition(this);
                double rawX = -((p.X / Width) - 0.5) * parallaxPower;
                double rawY = -((p.Y / Height) - 0.5) * parallaxPower;
                tr.X = Math.Max(-35, Math.Min(35, rawX));
                tr.Y = Math.Max(-35, Math.Min(35, rawY));
            };

            ScrollViewer menuScroll = new ScrollViewer {
                Width = 405, Height = 468,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 22, 26, 0),
                VerticalScrollBarVisibility = ScrollBarVisibility.Hidden
            };
            menuPanel = new StackPanel { Width = 385, HorizontalAlignment = HorizontalAlignment.Right };
            menuScroll.Content = menuPanel;
            RebuildMenuButtons();
            root.Children.Add(menuScroll);
// === ЧАСТЬ 2 из 20 (КОНЕЦ) ===
// === ЧАСТЬ 3 из 20 (НАЧАЛО) ===
            hintSlide = new TranslateTransform(-360, 0);
            hintBox = new Border { Width = 410, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 68), Padding = new Thickness(24, 12, 18, 12), CornerRadius = new CornerRadius(0, 10, 10, 0), Background = new SolidColorBrush(Color.FromArgb(210, 14, 12, 24)), BorderBrush = new SolidColorBrush(accentColor), BorderThickness = new Thickness(0, 1.5, 1.5, 1.5), Opacity = 0, RenderTransform = hintSlide, IsHitTestVisible = false };
            StackPanel hintStack = new StackPanel();
            hintTitle = new TextBlock { Text = "", FontFamily = gostFont, FontSize = 17, FontWeight = FontWeights.ExtraBold, Foreground = new SolidColorBrush(accentColor), Margin = new Thickness(0, 0, 0, 4) };
            hintDesc = new TextBlock { Text = "", FontFamily = gostFont, FontSize = 14.5, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(235, 230, 245)), TextWrapping = TextWrapping.Wrap };
            hintStack.Children.Add(hintTitle); hintStack.Children.Add(hintDesc); hintBox.Child = hintStack;
            root.Children.Add(hintBox);

            st = new TextBlock { Text = "", FontFamily = gostFont, FontSize = 18, FontWeight = FontWeights.ExtraBold, Foreground = new SolidColorBrush(accentColor), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(28, 0, 0, 24) };
            root.Children.Add(st);

            StackPanel bottomRight = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 36, 20) };
            bottomRight.Children.Add(CreateUnifiedBottomButton("СКАЧАТЬ", 92, async () => await UpdateAll(false)));
            bottomRight.Children.Add(new Border { Width = 6 });
            bottomRight.Children.Add(CreateUnifiedBottomButton("ОБНОВИТЬ", 98, async () => await UpdateAll(true)));
            bottomRight.Children.Add(new Border { Width = 6 });
            bottomRight.Children.Add(CreateUnifiedBottomButton("НАСТРОЙКИ", 104, () => { BuildSettingsOverlay(root); settingsOverlay.Visibility = Visibility.Visible; }));
            bottomRight.Children.Add(new Border { Width = 6 });
            bottomRight.Children.Add(CreateUnifiedBottomButton("ВЫХОД", 73, () => Application.Current.Shutdown()));
            root.Children.Add(bottomRight);

            BuildSettingsOverlay(root);
            BuildButtonEditorOverlay(root);
            BuildConfirmOverlay(root);
            BuildWingetOverlay(root);
            StartWaveTimer();

            launchOverlay = new Grid { Background = new SolidColorBrush(Color.FromArgb(238, 8, 6, 14)), Visibility = Visibility.Collapsed };
            StackPanel lBox = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            launchTitle = new TextBlock { Text = "Запуск", FontFamily = gostFont, FontSize = 34, FontWeight = FontWeights.ExtraBold, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 8) };
            launchSub = new TextBlock { Text = "Ожидание появления окна программы...", FontFamily = gostFont, FontSize = 15, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(185, 190, 210)), HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 24) };
            lBox.Children.Add(launchTitle);
            lBox.Children.Add(launchSub);
            launchRing = CreateSpinner(58, accentColor);
            lBox.Children.Add(launchRing);
            launchOverlay.Children.Add(lBox);
            root.Children.Add(launchOverlay);

            fxLayer = new Canvas { IsHitTestVisible = false, ClipToBounds = true };
            root.Children.Add(fxLayer);

            BuildHexSplashScreen(root);
            if (!showSplash) splashOverlay.Visibility = Visibility.Collapsed;

            InitMusicPlayer();

            Loaded += async (s, e) => {
                if (showSplash) {
                    await Task.Delay(4200);
                    DoubleAnimation fadeOut = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(700));
                    fadeOut.Completed += (s2, e2) => splashOverlay.Visibility = Visibility.Collapsed;
                    splashOverlay.BeginAnimation(OpacityProperty, fadeOut);
                }
                bool hasWinget = await Task.Run(() => IsWingetInstalled());
                if (!hasWinget && !hideWingetPrompt) {
                    wingetOverlay.Visibility = Visibility.Visible;
                } else if (autoCheckOnStart) {
                    await UpdateAll(false);
                }
            };
        }
// === ЧАСТЬ 3 из 20 (КОНЕЦ) ===
// === ЧАСТЬ 4 из 20 (НАЧАЛО) ===
        void InitMusicPlayer() {
            try {
                if (mp != null) { mp.Stop(); mp.Close(); mp = null; }
                string snd = (!string.IsNullOrEmpty(customMusicPath) && File.Exists(customMusicPath))
                    ? customMusicPath
                    : Directory.GetFiles(dir, "*.mp3").Concat(Directory.GetFiles(dir, "*.wav")).FirstOrDefault();
                if (snd != null) {
                    if (Path.GetDirectoryName(snd) == dir.TrimEnd('\\')) {
                        try { File.SetAttributes(snd, FileAttributes.Hidden); } catch { }
                    }
                    mp = new MediaPlayer();
                    mp.Open(new Uri(snd));
                    mp.Volume = musicVol;
                    mp.MediaEnded += (s, e) => { mp.Position = TimeSpan.Zero; if (musicEnabled) mp.Play(); };
                    if (musicEnabled) mp.Play();
                }
            } catch { }
        }

        BitmapImage ResolveMainBg() {
            if (activeMainBgIdx > 0 && activeMainBgIdx <= customMainBgs.Count) {
                BitmapImage custom = LoadImg(customMainBgs.ElementAt(activeMainBgIdx - 1));
                if (custom != null) return custom;
            }
            return LoadImg("bg.png") ?? LoadImg("bg.jpg");
        }

        void LoadConfig() {
            try {
                if (!File.Exists(cfgPath)) return;
                foreach (string line in File.ReadAllLines(cfgPath)) {
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = line.Substring(0, eq).Trim();
                    string v = line.Substring(eq + 1).Trim();
                    if (k == "auto") autoCheckOnStart = (v == "1");
                    else if (k == "splash") showSplash = (v == "1");
                    else if (k == "music") musicEnabled = (v == "1");
                    else if (k == "hide_winget") hideWingetPrompt = (v == "1");
                    else if (k == "vol") double.TryParse(v, out musicVol);
                    else if (k == "par") double.TryParse(v, out parallaxPower);
                    else if (k == "dim") double.TryParse(v, out bgDim);
                    else if (k == "color") accentColor = (Color)ColorConverter.ConvertFromString(v);
                    else if (k == "music_path") customMusicPath = v;
                    else if (k == "bg_idx") int.TryParse(v, out activeMainBgIdx);
                    else if (k == "bg_list" && !string.IsNullOrEmpty(v)) {
                        customMainBgs = v.Split(';').Where(x => !string.IsNullOrWhiteSpace(x)).Take(3).ToList();
                    }
                }
            } catch { }
        }

        void SaveConfig() {
            try {
                if (File.Exists(cfgPath)) File.SetAttributes(cfgPath, FileAttributes.Normal);
                string data = string.Join("\n", new[] {
                    "auto=" + (autoCheckOnStart ? "1" : "0"),
                    "splash=" + (showSplash ? "1" : "0"),
                    "music=" + (musicEnabled ? "1" : "0"),
                    "hide_winget=" + (hideWingetPrompt ? "1" : "0"),
                    "vol=" + musicVol.ToString("0.00"),
                    "par=" + ((int)parallaxPower),
                    "dim=" + bgDim.ToString("0.00"),
                    "color=" + accentColor.ToString(),
                    "music_path=" + (customMusicPath ?? ""),
                    "bg_idx=" + activeMainBgIdx,
                    "bg_list=" + string.Join(";", customMainBgs)
                });
                File.WriteAllText(cfgPath, data);
                File.SetAttributes(cfgPath, FileAttributes.Hidden);
            } catch { }
        }
// === ЧАСТЬ 4 из 20 (КОНЕЦ) ===
// === ЧАСТЬ 5 из 20 (НАЧАЛО) ===
        void ResetEverythingToDefault() {
            autoCheckOnStart = true; showSplash = true; musicEnabled = true; hideWingetPrompt = false;
            musicVol = 0.45; parallaxPower = 26; bgDim = 0.25;
            accentColor = Color.FromRgb(186, 134, 255);
            palettePresets = new[] { Color.FromRgb(186, 134, 255), Color.FromRgb(0, 185, 255), Color.FromRgb(0, 230, 118), Color.FromRgb(255, 145, 0) };
            customMusicPath = "";
            customMainBgs.Clear();
            activeMainBgIdx = 0;
            darkLayer.Opacity = bgDim;
            defBg = ResolveMainBg();
            SwitchBackgroundSmoothly(defBg, false);
            InitMusicPlayer();

            btnConfigs = GetDefaultButtons();
            SaveButtonsConfig();
            SaveConfig();
            RebuildMenuButtons();
            ApplyAccentTheme(accentColor);
            Status("Все настройки и кнопки сброшены по умолчанию!", Color.FromRgb(105, 240, 174), true);
        }

        List<BtnConfig> GetDefaultButtons() {
            return new List<BtnConfig> {
                new BtnConfig { Name = "OCCT", Desc = "Стресс-тестирование процессора, видеокарты и блока питания", Target = "OCCT*.exe", BaseBg = "bg_occt.png", ActiveBgIdx = 0, StyleIdx = 0, WaveIdx = 0, Height = 37, IsBuiltin = true, AutoUpdate = true, DownloadUrl = "" },
                new BtnConfig { Name = "CRYSTALDISKINFO", Desc = "Проверка здоровья, температуры и S.M.A.R.T. накопителей", Target = "DiskInfo*.exe", BaseBg = "bg_cdi.png", ActiveBgIdx = 0, StyleIdx = 0, WaveIdx = 0, Height = 37, IsBuiltin = true, AutoUpdate = true, DownloadUrl = "" },
                new BtnConfig { Name = "CRYSTALDISKMARK", Desc = "Тестирование скорости чтения и записи SSD и HDD накопителей", Target = "DiskMark*.exe", BaseBg = "bg_cdm.png", ActiveBgIdx = 0, StyleIdx = 0, WaveIdx = 0, Height = 37, IsBuiltin = true, AutoUpdate = true, DownloadUrl = "" },
                new BtnConfig { Name = "AIDA64", Desc = "Диагностика системы, датчики температур и тест стабильности", Target = "aida64*.exe", BaseBg = "bg_aida.png", ActiveBgIdx = 0, StyleIdx = 0, WaveIdx = 0, Height = 37, IsBuiltin = true, AutoUpdate = true, DownloadUrl = "" },
                new BtnConfig { Name = "CINEBENCH", Desc = "Бенчмарк производительности процессора на базе движка Cinema 4D", Target = "Cinebench*.exe", BaseBg = "bg_cb.png", ActiveBgIdx = 0, StyleIdx = 0, WaveIdx = 0, Height = 37, IsBuiltin = true, AutoUpdate = true, DownloadUrl = "" },
                new BtnConfig { Name = "FURMARK", Desc = "Экстремальный стресс-тест и прогрев видеокарты", Target = "FurMark*.exe", BaseBg = "bg_fm.png", ActiveBgIdx = 0, StyleIdx = 0, WaveIdx = 0, Height = 37, IsBuiltin = true, AutoUpdate = true, DownloadUrl = "" },
                new BtnConfig { Name = "SUPERPOSITION", Desc = "Тяжёлый графический бенчмарк на движке UNIGINE 2", Target = "*Superposition*.exe", BaseBg = "bg_sup.png", ActiveBgIdx = 0, StyleIdx = 0, WaveIdx = 0, Height = 37, IsBuiltin = true, AutoUpdate = true, DownloadUrl = "" },
                new BtnConfig { Name = "FANCONTROL", Desc = "Тонкая настройка кривых оборотов корпусных и процессорных кулеров", Target = "FanControl*.exe", BaseBg = "bg_fc.png", ActiveBgIdx = 0, StyleIdx = 0, WaveIdx = 0, Height = 37, IsBuiltin = true, AutoUpdate = true, DownloadUrl = "" },
                new BtnConfig { Name = "CPU-Z", Desc = "Подробная информация о процессоре, материнской плате и памяти", Target = "cpuz*.exe", BaseBg = "bg_cpuz.png", ActiveBgIdx = 0, StyleIdx = 0, WaveIdx = 0, Height = 37, IsBuiltin = true, AutoUpdate = true, DownloadUrl = "" },
                new BtnConfig { Name = "ANYVIEWER", Desc = "Быстрый удалённый доступ и управление рабочим столом", Target = "AnyViewer*.exe", BaseBg = "bg_av.png", ActiveBgIdx = 0, StyleIdx = 0, WaveIdx = 0, Height = 37, IsBuiltin = true, AutoUpdate = true, DownloadUrl = "" },
                new BtnConfig { Name = "DR.WEB CUREIT", Desc = "Портативный антивирусный сканер для быстрой проверки системы", Target = "*cureit*.exe", BaseBg = "bg_dwc.png", ActiveBgIdx = 0, StyleIdx = 0, WaveIdx = 0, Height = 37, IsBuiltin = true, AutoUpdate = true, DownloadUrl = "" },
                new BtnConfig { Name = "MCINFO", Desc = "Подробные сведения о системе, оборудовании и драйверах Windows", Target = "msinfo32.exe", BaseBg = "bg_msh.png", ActiveBgIdx = 0, StyleIdx = 0, WaveIdx = 0, Height = 37, IsBuiltin = true, AutoUpdate = false, DownloadUrl = "" },
                new BtnConfig { Name = "ZAPRET", Desc = "Открыть сервисное меню обхода сетевых ограничений", Target = "ZAPRET_BUILTIN", BaseBg = "bg_z.png", ActiveBgIdx = 0, StyleIdx = 0, WaveIdx = 0, Height = 37, IsBuiltin = true, AutoUpdate = true, DownloadUrl = "" }
            };
        }

        void LoadButtonsConfig() {
            try {
                if (!File.Exists(btnsPath)) {
                    btnConfigs = GetDefaultButtons();
                    SaveButtonsConfig();
                    return;
                }
                btnConfigs.Clear();
                bool migrated = false;
                foreach (string line in File.ReadAllLines(btnsPath)) {
                    string[] p = line.Split('|');
                    if (p.Length < 10) continue;
                    BtnConfig bc = new BtnConfig {
                        Name = p.ElementAt(0),
                        Desc = p.ElementAt(1),
                        Target = p.ElementAt(2),
                        BaseBg = p.ElementAt(3),
                        ActiveBgIdx = int.Parse(p.ElementAt(5)),
                        StyleIdx = int.Parse(p.ElementAt(6)),
                        WaveIdx = int.Parse(p.ElementAt(7)),
                        Height = double.Parse(p.ElementAt(8)),
                        IsBuiltin = (p.ElementAt(9) == "1"),
                        AutoUpdate = (p.Length > 10 ? p.ElementAt(10) == "1" : true),
                        DownloadUrl = (p.Length > 11 ? p.ElementAt(11) : "")
                    };
                    if (bc.Name.Equals("MSHELP", StringComparison.OrdinalIgnoreCase)) {
                        bc.Name = "MCINFO";
                        bc.Desc = "Подробные сведения о системе, оборудовании и драйверах Windows";
                        bc.Target = "msinfo32.exe";
                        migrated = true;
                    }
                    if (!string.IsNullOrEmpty(p.ElementAt(4))) {
                        bc.CustomBgs = p.ElementAt(4).Split(';').Where(x => !string.IsNullOrWhiteSpace(x)).Take(3).ToList();
                    }
                    btnConfigs.Add(bc);
                }
                if (btnConfigs.Count == 0) btnConfigs = GetDefaultButtons();
                else if (migrated) SaveButtonsConfig();
            } catch { btnConfigs = GetDefaultButtons(); }
        }

        void SaveButtonsConfig() {
            try {
                if (File.Exists(btnsPath)) File.SetAttributes(btnsPath, FileAttributes.Normal);
                List<string> lines = new List<string>();
                foreach (BtnConfig b in btnConfigs) {
                    string safeName = (b.Name ?? "").Replace("|", " ");
                    string safeDesc = (b.Desc ?? "").Replace("|", " ");
                    string safeTarget = (b.Target ?? "").Replace("|", " ");
                    string safeUrl = (b.DownloadUrl ?? "").Replace("|", "");
                    string cust = string.Join(";", b.CustomBgs);
                    lines.Add(string.Join("|", new[] {
                        safeName, safeDesc, safeTarget, b.BaseBg ?? "", cust,
                        b.ActiveBgIdx.ToString(), b.StyleIdx.ToString(), b.WaveIdx.ToString(),
                        ((int)b.Height).ToString(), b.IsBuiltin ? "1" : "0",
                        b.AutoUpdate ? "1" : "0", safeUrl
                    }));
                }
                File.WriteAllLines(btnsPath, lines);
                File.SetAttributes(btnsPath, FileAttributes.Hidden);
            } catch { }
        }

        string ResolveButtonBg(BtnConfig bc) {
            if (bc.ActiveBgIdx > 0 && bc.ActiveBgIdx <= bc.CustomBgs.Count) {
                return bc.CustomBgs.ElementAt(bc.ActiveBgIdx - 1);
            }
            return bc.BaseBg;
        }
// === ЧАСТЬ 5 из 20 (КОНЕЦ) ===
// === ЧАСТЬ 6 из 20 (НАЧАЛО) ===
        void ApplyAccentTheme(Color newCol) {
            accentColor = newCol;
            SolidColorBrush br = new SolidColorBrush(accentColor);
            hintBox.BorderBrush = br;
            hintTitle.Foreground = br;
            st.Foreground = br;
            launchRing.Stroke = br;
            foreach (Border b in accentBars) b.Background = br;
            foreach (Border c in waveCards) {
                c.BorderBrush = new SolidColorBrush(Color.FromArgb(85, accentColor.R, accentColor.G, accentColor.B));
                if (c.Effect is DropShadowEffect) ((DropShadowEffect)c.Effect).Color = accentColor;
            }
            RebuildMenuButtons();
            SaveConfig();
        }

        void StartWaveTimer() {
            DispatcherTimer wt = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(25) };
            wt.Tick += (s, e) => {
                if (waveOriginIdx < 0 || waveCards.Count == 0) return;
                waveRadius += 0.06875;
                int idx = 0;
                foreach (Border c in waveCards) {
                    if (!c.IsMouseOver) {
                        double dist = Math.Abs(Math.Abs(idx - waveOriginIdx) - waveRadius);
                        if (dist < 1.1) {
                            double k = 1.0 - (dist / 1.1);
                            byte r = (byte)(18 + (accentColor.R * 0.35) * k);
                            byte g = (byte)(16 + (accentColor.G * 0.35) * k);
                            byte b = (byte)(28 + (accentColor.B * 0.35) * k);
                            c.Background = new SolidColorBrush(Color.FromArgb((byte)(170 + 65 * k), r, g, b));
                            c.BorderBrush = new SolidColorBrush(Color.FromArgb((byte)(85 + 170 * k), accentColor.R, accentColor.G, accentColor.B));
                        } else {
                            c.Background = new SolidColorBrush(Color.FromArgb(170, 18, 16, 28));
                            c.BorderBrush = new SolidColorBrush(Color.FromArgb(85, accentColor.R, accentColor.G, accentColor.B));
                        }
                    }
                    idx++;
                }
                if (waveRadius > waveCards.Count + 2) waveOriginIdx = -1;
            };
            wt.Start();
        }

        UIElement CreateUnifiedBottomButton(string text, double width, Action onClick) {
            int myIdx = waveCards.Count;
            DropShadowEffect glow = new DropShadowEffect { Color = accentColor, BlurRadius = 0, ShadowDepth = 0, Opacity = 0 };
            Border card = new Border { Width = width, Height = 36, CornerRadius = new CornerRadius(6), Background = new SolidColorBrush(Color.FromArgb(170, 18, 16, 28)), BorderBrush = new SolidColorBrush(Color.FromArgb(85, accentColor.R, accentColor.G, accentColor.B)), BorderThickness = new Thickness(1), Effect = glow, Cursor = Cursors.Hand };
            TextBlock lbl = new TextBlock { Text = text, FontFamily = gostFont, FontSize = 14, FontWeight = FontWeights.ExtraBold, Foreground = new SolidColorBrush(Color.FromRgb(235, 232, 248)), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            card.Child = lbl;
            waveCards.Add(card);

            card.MouseEnter += (s, e) => {
                waveOriginIdx = myIdx; waveRadius = 0;
                card.Background = new SolidColorBrush(Color.FromArgb(230, (byte)(accentColor.R * 0.32), (byte)(accentColor.G * 0.32), (byte)(accentColor.B * 0.38)));
                card.BorderBrush = new SolidColorBrush(accentColor);
                lbl.Foreground = Brushes.White;
                glow.BeginAnimation(DropShadowEffect.BlurRadiusProperty, new DoubleAnimation(16, TimeSpan.FromMilliseconds(200)));
                glow.BeginAnimation(DropShadowEffect.OpacityProperty, new DoubleAnimation(0.85, TimeSpan.FromMilliseconds(200)));
            };
            card.MouseLeave += (s, e) => {
                card.Background = new SolidColorBrush(Color.FromArgb(170, 18, 16, 28));
                card.BorderBrush = new SolidColorBrush(Color.FromArgb(85, accentColor.R, accentColor.G, accentColor.B));
                lbl.Foreground = new SolidColorBrush(Color.FromRgb(235, 232, 248));
                glow.BeginAnimation(DropShadowEffect.BlurRadiusProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(200)));
                glow.BeginAnimation(DropShadowEffect.OpacityProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(200)));
            };
            card.MouseLeftButtonUp += (s, e) => onClick();
            return card;
        }
// === ЧАСТЬ 6 из 20 (КОНЕЦ) ===
// === ЧАСТЬ 7 из 20 (НАЧАЛО) ===
        void BuildSettingsOverlay(Grid root) {
            if (settingsOverlay != null) root.Children.Remove(settingsOverlay);
            settingsOverlay = new Grid { Background = new SolidColorBrush(Color.FromArgb(235, 10, 8, 18)), Visibility = Visibility.Collapsed };
            Border panel = new Border { Width = 540, MaxHeight = 530, Padding = new Thickness(24, 18, 24, 18), CornerRadius = new CornerRadius(12), Background = new SolidColorBrush(Color.FromArgb(245, 18, 15, 30)), BorderBrush = new SolidColorBrush(Color.FromArgb(120, 255, 255, 255)), BorderThickness = new Thickness(1), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            ScrollViewer sv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            StackPanel box = new StackPanel();
            sv.Content = box;
            panel.Child = sv;

            box.Children.Add(new TextBlock { Text = "НАСТРОЙКИ ЛАУНЧЕРА", FontFamily = gostFont, FontSize = 22, FontWeight = FontWeights.ExtraBold, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 12) });

            AddToggleRow(box, "Автообновление при старте", autoCheckOnStart, val => { autoCheckOnStart = val; SaveConfig(); });
            AddToggleRow(box, "Заставка при запуске", showSplash, val => { showSplash = val; SaveConfig(); });
            AddToggleRow(box, "Фоновая музыка", musicEnabled, val => {
                musicEnabled = val;
                if (mp != null) {
                    if (musicEnabled) { mp.Volume = musicVol; mp.Play(); }
                    else { mp.Pause(); }
                }
                SaveConfig();
            });

            DockPanel musicRow = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
            Button pickMusicBtn = new Button { Content = "ВЫБРАТЬ ТРЕК...", FontFamily = gostFont, FontSize = 13, FontWeight = FontWeights.ExtraBold, Padding = new Thickness(10, 4, 10, 4), Background = new SolidColorBrush(Color.FromRgb(35, 32, 54)), Foreground = Brushes.White, BorderBrush = new SolidColorBrush(accentColor), Cursor = Cursors.Hand };
            DockPanel.SetDock(pickMusicBtn, Dock.Right);
            string trackName = string.IsNullOrEmpty(customMusicPath) ? "Базовый трек из папки" : Path.GetFileName(customMusicPath);
            TextBlock trackLbl = new TextBlock { Text = "Трек: " + trackName, FontFamily = gostFont, FontSize = 14, Foreground = new SolidColorBrush(Color.FromRgb(200, 195, 220)), VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
            pickMusicBtn.Click += (s, e) => {
                OpenFileDialog dlg = new OpenFileDialog { Title = "Выберите аудиофайл (.mp3 или .wav)", Filter = "Аудио (*.mp3;*.wav)|*.mp3;*.wav|Все файлы (*.*)|*.*" };
                if (dlg.ShowDialog() == true) {
                    customMusicPath = dlg.FileName;
                    trackLbl.Text = "Трек: " + Path.GetFileName(customMusicPath);
                    InitMusicPlayer();
                    SaveConfig();
                }
            };
            musicRow.Children.Add(pickMusicBtn);
            musicRow.Children.Add(trackLbl);
            box.Children.Add(musicRow);

            TextBlock volLbl = new TextBlock { Text = "Громкость музыки: " + (int)(musicVol * 100) + "%", FontFamily = gostFont, FontSize = 14.5, FontWeight = FontWeights.ExtraBold, Foreground = Brushes.White, Margin = new Thickness(0, 2, 0, 4) };
            Slider volSlider = new Slider { Minimum = 0, Maximum = 100, Value = musicVol * 100, Margin = new Thickness(0, 0, 0, 10) };
            volSlider.ValueChanged += (s, e) => {
                musicVol = volSlider.Value / 100.0;
                volLbl.Text = "Громкость музыки: " + (int)volSlider.Value + "%";
                if (mp != null && musicEnabled) mp.Volume = musicVol;
                SaveConfig();
            };
            box.Children.Add(volLbl); box.Children.Add(volSlider);

            double parPct = Math.Min(100, Math.Round((parallaxPower / 35.0) * 100.0));
            TextBlock parLbl = new TextBlock { Text = "Движение фона за мышкой: " + (int)parPct + "%", FontFamily = gostFont, FontSize = 14.5, FontWeight = FontWeights.ExtraBold, Foreground = Brushes.White, Margin = new Thickness(0, 2, 0, 4) };
            Slider parSlider = new Slider { Minimum = 0, Maximum = 100, Value = parPct, Margin = new Thickness(0, 0, 0, 10) };
            parSlider.ValueChanged += (s, e) => {
                parallaxPower = (parSlider.Value / 100.0) * 35.0;
                parLbl.Text = "Движение фона за мышкой: " + (int)parSlider.Value + "%";
                SaveConfig();
            };
            box.Children.Add(parLbl); box.Children.Add(parSlider);

            TextBlock dimLbl = new TextBlock { Text = "Затемнение фона: " + (int)(bgDim * 100) + "%", FontFamily = gostFont, FontSize = 14.5, FontWeight = FontWeights.ExtraBold, Foreground = Brushes.White, Margin = new Thickness(0, 2, 0, 4) };
            Slider dimSlider = new Slider { Minimum = 0, Maximum = 85, Value = bgDim * 100, Margin = new Thickness(0, 0, 0, 10) };
            dimSlider.ValueChanged += (s, e) => {
                bgDim = dimSlider.Value / 100.0;
                darkLayer.Opacity = bgDim;
                dimLbl.Text = "Затемнение фона: " + (int)dimSlider.Value + "%";
                SaveConfig();
            };
            box.Children.Add(dimLbl); box.Children.Add(dimSlider);
// === ЧАСТЬ 7 из 20 (КОНЕЦ) ===
// === ЧАСТЬ 8 из 20 (НАЧАЛО) ===
            box.Children.Add(new TextBlock { Text = "Главный фон (1 базовый + до 3 своих):", FontFamily = gostFont, FontSize = 14.5, FontWeight = FontWeights.ExtraBold, Foreground = Brushes.White, Margin = new Thickness(0, 2, 0, 6) });
            StackPanel bgSlotsRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 12) };
            for (int i = 0; i < 4; i++) {
                int slotIdx = i;
                bool isBase = (slotIdx == 0);
                bool hasCustom = (!isBase && slotIdx <= customMainBgs.Count);
                string label = isBase ? "БАЗОВЫЙ" : (hasCustom ? "СВОЙ #" + slotIdx : "ПУСТО");
                bool isSelected = (activeMainBgIdx == slotIdx);
                Border slotBtn = new Border {
                    Width = 86, Height = 30, CornerRadius = new CornerRadius(6), Margin = new Thickness(3, 0, 3, 0),
                    Background = new SolidColorBrush(isSelected ? accentColor : Color.FromRgb(30, 27, 46)),
                    BorderBrush = Brushes.White, BorderThickness = new Thickness(isSelected ? 1.5 : 0.8), Cursor = Cursors.Hand
                };
                slotBtn.Child = new TextBlock { Text = label, FontFamily = gostFont, FontSize = 12, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
                slotBtn.MouseLeftButtonUp += (s, e) => {
                    if (isBase || hasCustom) {
                        activeMainBgIdx = slotIdx;
                        defBg = ResolveMainBg();
                        SwitchBackgroundSmoothly(defBg, slotIdx > 0);
                        SaveConfig();
                        BuildSettingsOverlay(root);
                        settingsOverlay.Visibility = Visibility.Visible;
                    }
                };
                bgSlotsRow.Children.Add(slotBtn);
            }
            Button addMainBgBtn = new Button { Content = "+ ФОН", FontFamily = gostFont, FontSize = 12.5, FontWeight = FontWeights.ExtraBold, Padding = new Thickness(10, 4, 10, 4), Margin = new Thickness(6, 0, 0, 0), Background = new SolidColorBrush(Color.FromRgb(42, 38, 65)), Foreground = Brushes.White, BorderBrush = new SolidColorBrush(accentColor), Cursor = Cursors.Hand };
            addMainBgBtn.Click += (s, e) => {
                OpenFileDialog dlg = new OpenFileDialog { Title = "Выберите изображение для главного фона", Filter = "Изображения (*.png;*.jpg;*.jpeg)|*.png;*.jpg;*.jpeg" };
                if (dlg.ShowDialog() == true) {
                    if (customMainBgs.Count >= 3) customMainBgs.RemoveAt(0);
                    customMainBgs.Add(dlg.FileName);
                    activeMainBgIdx = customMainBgs.Count;
                    defBg = ResolveMainBg();
                    SwitchBackgroundSmoothly(defBg, true);
                    SaveConfig();
                    BuildSettingsOverlay(root);
                    settingsOverlay.Visibility = Visibility.Visible;
                }
            };
            bgSlotsRow.Children.Add(addMainBgBtn);
            box.Children.Add(bgSlotsRow);

            box.Children.Add(new TextBlock { Text = "Цвет акцента (2 клика по квадрату — свой RGB):", FontFamily = gostFont, FontSize = 14.5, FontWeight = FontWeights.ExtraBold, Foreground = Brushes.White, Margin = new Thickness(0, 2, 0, 6) });
            StackPanel palette = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 8) };
            StackPanel rgbEditor = new StackPanel { Visibility = Visibility.Collapsed, Margin = new Thickness(12, 4, 12, 10), Background = new SolidColorBrush(Color.FromArgb(180, 12, 10, 22)) };

            for (int cIdx = 0; cIdx < palettePresets.Length; cIdx++) {
                int idxCopy = cIdx;
                Color col = palettePresets.ElementAt(idxCopy);
                Border swatch = new Border { Width = 48, Height = 26, CornerRadius = new CornerRadius(6), Background = new SolidColorBrush(col), BorderBrush = Brushes.White, BorderThickness = new Thickness(1.5), Margin = new Thickness(6, 0, 6, 0), Cursor = Cursors.Hand };
                swatch.MouseLeftButtonDown += (s, e) => {
                    if (e.ClickCount == 2) {
                        rgbEditor.Children.Clear();
                        rgbEditor.Visibility = Visibility.Visible;
                        Color cur = palettePresets.ElementAt(idxCopy);
                        Slider rSl = new Slider { Minimum = 0, Maximum = 255, Value = cur.R, Margin = new Thickness(8, 4, 8, 2) };
                        Slider gSl = new Slider { Minimum = 0, Maximum = 255, Value = cur.G, Margin = new Thickness(8, 2, 8, 2) };
                        Slider bSl = new Slider { Minimum = 0, Maximum = 255, Value = cur.B, Margin = new Thickness(8, 2, 8, 6) };
                        Action updateRgb = () => {
                            Color nc = Color.FromRgb((byte)rSl.Value, (byte)gSl.Value, (byte)bSl.Value);
                            palettePresets[idxCopy] = nc;
                            swatch.Background = new SolidColorBrush(nc);
                            ApplyAccentTheme(nc);
                        };
                        rSl.ValueChanged += (s2, e2) => updateRgb();
                        gSl.ValueChanged += (s2, e2) => updateRgb();
                        bSl.ValueChanged += (s2, e2) => updateRgb();
                        rgbEditor.Children.Add(new TextBlock { Text = "Настройка цвета слота #" + (idxCopy + 1) + " (R / G / B):", FontFamily = gostFont, FontSize = 13, Foreground = Brushes.White, Margin = new Thickness(8, 6, 8, 2) });
                        rgbEditor.Children.Add(rSl); rgbEditor.Children.Add(gSl); rgbEditor.Children.Add(bSl);
                    } else {
                        ApplyAccentTheme(palettePresets.ElementAt(idxCopy));
                    }
                };
                palette.Children.Add(swatch);
            }
            box.Children.Add(palette);
            box.Children.Add(rgbEditor);

            StackPanel rowBtns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 6, 0, 0) };
            rowBtns.Children.Add(CreateUnifiedBottomButton("ПАПКА ФАЙЛОВ", 145, () => Process.Start("explorer.exe", dir)));
            rowBtns.Children.Add(new Border { Width = 10 });
            rowBtns.Children.Add(CreateUnifiedBottomButton("ПО УМОЛЧАНИЮ", 155, () => { confirmOverlay.Visibility = Visibility.Visible; }));
            rowBtns.Children.Add(new Border { Width = 10 });
            rowBtns.Children.Add(CreateUnifiedBottomButton("ГОТОВО", 130, () => settingsOverlay.Visibility = Visibility.Collapsed));
            box.Children.Add(rowBtns);

            settingsOverlay.Children.Add(panel);
            root.Children.Add(settingsOverlay);
        }
// === ЧАСТЬ 8 из 20 (КОНЕЦ) ===
// === ЧАСТЬ 9 из 20 (НАЧАЛО) ===
        void BuildConfirmOverlay(Grid root) {
            confirmOverlay = new Grid { Background = new SolidColorBrush(Color.FromArgb(242, 8, 6, 15)), Visibility = Visibility.Collapsed };
            Border box = new Border { Width = 420, Padding = new Thickness(26, 22, 26, 22), CornerRadius = new CornerRadius(12), Background = new SolidColorBrush(Color.FromArgb(250, 20, 17, 34)), BorderBrush = new SolidColorBrush(accentColor), BorderThickness = new Thickness(1.5), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = "ВЫ УВЕРЕНЫ?", FontFamily = gostFont, FontSize = 24, FontWeight = FontWeights.ExtraBold, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 10) });
            sp.Children.Add(new TextBlock { Text = "Все настройки, цвета, фоны, музыка и добавленные кнопки вернутся к исходным значениям по умолчанию.", FontFamily = gostFont, FontSize = 14.5, Foreground = new SolidColorBrush(Color.FromRgb(215, 210, 235)), TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 0, 0, 20) });

            StackPanel btns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
            btns.Children.Add(CreateUnifiedBottomButton("ДА", 130, () => {
                confirmOverlay.Visibility = Visibility.Collapsed;
                settingsOverlay.Visibility = Visibility.Collapsed;
                ResetEverythingToDefault();
            }));
            btns.Children.Add(new Border { Width = 18 });
            btns.Children.Add(CreateUnifiedBottomButton("НЕТ", 130, () => { confirmOverlay.Visibility = Visibility.Collapsed; }));
            sp.Children.Add(btns);
            box.Child = sp;
            confirmOverlay.Children.Add(box);
            root.Children.Add(confirmOverlay);
        }

        void OpenButtonEditor(BtnConfig cfg, bool isNew) {
            editingBtn = cfg;
            isNewBtnMode = isNew;
            Grid root = (Grid)Content;
            BuildButtonEditorOverlay(root);
            btnEditOverlay.Visibility = Visibility.Visible;
        }

        void BuildButtonEditorOverlay(Grid root) {
            if (btnEditOverlay != null) root.Children.Remove(btnEditOverlay);
            btnEditOverlay = new Grid { Background = new SolidColorBrush(Color.FromArgb(238, 8, 6, 16)), Visibility = Visibility.Collapsed };
            if (editingBtn == null) { root.Children.Add(btnEditOverlay); return; }

            Border panel = new Border { Width = 520, MaxHeight = 535, Padding = new Thickness(24, 16, 24, 16), CornerRadius = new CornerRadius(12), Background = new SolidColorBrush(Color.FromArgb(246, 18, 15, 30)), BorderBrush = new SolidColorBrush(accentColor), BorderThickness = new Thickness(1.2), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            ScrollViewer sv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            StackPanel sp = new StackPanel();
            sv.Content = sp;
            panel.Child = sv;

            sp.Children.Add(new TextBlock { Text = isNewBtnMode ? "НОВАЯ ПРОГРАММА / ИГРА" : "НАСТРОЙКА КНОПКИ: " + editingBtn.Name, FontFamily = gostFont, FontSize = 20, FontWeight = FontWeights.ExtraBold, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 10) });

            sp.Children.Add(new TextBlock { Text = "Название кнопки:", FontFamily = gostFont, FontSize = 14, Foreground = Brushes.White, Margin = new Thickness(0, 0, 0, 3) });
            TextBox nameBox = new TextBox { Text = editingBtn.Name, FontFamily = gostFont, FontSize = 15, Padding = new Thickness(6, 4, 6, 4), Margin = new Thickness(0, 0, 0, 8) };
            sp.Children.Add(nameBox);

            sp.Children.Add(new TextBlock { Text = "Описание (подсказка слева):", FontFamily = gostFont, FontSize = 14, Foreground = Brushes.White, Margin = new Thickness(0, 0, 0, 3) });
            TextBox descBox = new TextBox { Text = editingBtn.Desc, FontFamily = gostFont, FontSize = 14, Padding = new Thickness(6, 4, 6, 4), Margin = new Thickness(0, 0, 0, 8) };
            sp.Children.Add(descBox);

            sp.Children.Add(new TextBlock { Text = "Путь к .exe / .bat / игре (или имя файла после скачивания):", FontFamily = gostFont, FontSize = 14, Foreground = Brushes.White, Margin = new Thickness(0, 0, 0, 3) });
            DockPanel pathRow = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            Button browseBtn = new Button { Content = "ОБЗОР...", FontFamily = gostFont, FontSize = 13, FontWeight = FontWeights.ExtraBold, Padding = new Thickness(10, 4, 10, 4), Margin = new Thickness(6, 0, 0, 0), Background = new SolidColorBrush(Color.FromRgb(42, 38, 65)), Foreground = Brushes.White, Cursor = Cursors.Hand };
            DockPanel.SetDock(browseBtn, Dock.Right);
            TextBox pathBox = new TextBox { Text = editingBtn.Target, FontFamily = gostFont, FontSize = 13.5, Padding = new Thickness(6, 4, 6, 4) };
            browseBtn.Click += (s, e) => {
                OpenFileDialog dlg = new OpenFileDialog { Title = "Выберите программу, игру или скрипт", Filter = "Запускаемые файлы (*.exe;*.bat;*.cmd;*.lnk)|*.exe;*.bat;*.cmd;*.lnk|Все файлы (*.*)|*.*" };
                if (dlg.ShowDialog() == true) {
                    pathBox.Text = dlg.FileName;
                    if (string.IsNullOrWhiteSpace(nameBox.Text) || nameBox.Text == "НОВАЯ ИГРА") {
                        nameBox.Text = Path.GetFileNameWithoutExtension(dlg.FileName).ToUpper();
                    }
                }
            };
            pathRow.Children.Add(browseBtn); pathRow.Children.Add(pathBox);
            sp.Children.Add(pathRow);

            AddToggleRow(sp, "Автообновление / Скачивание этой кнопки", editingBtn.AutoUpdate, val => { editingBtn.AutoUpdate = val; });

            sp.Children.Add(new TextBlock { Text = "Ссылка на скачивание .exe или .zip (необязательно):", FontFamily = gostFont, FontSize = 14, Foreground = Brushes.White, Margin = new Thickness(0, 0, 0, 3) });
            TextBox urlBox = new TextBox { Text = editingBtn.DownloadUrl ?? "", FontFamily = gostFont, FontSize = 13.5, Padding = new Thickness(6, 4, 6, 4), Margin = new Thickness(0, 0, 0, 8) };
            if (string.IsNullOrEmpty(urlBox.Text)) { urlBox.Text = "(необязательно)"; urlBox.Foreground = Brushes.Gray; }
            urlBox.GotFocus += (s, e) => { if (urlBox.Text == "(необязательно)") { urlBox.Text = ""; urlBox.Foreground = Brushes.Black; } };
            urlBox.LostFocus += (s, e) => { if (string.IsNullOrWhiteSpace(urlBox.Text)) { urlBox.Text = "(необязательно)"; urlBox.Foreground = Brushes.Gray; } };
            sp.Children.Add(urlBox);
// === ЧАСТЬ 9 из 20 (КОНЕЦ) ===
// === ЧАСТЬ 10 из 20 (НАЧАЛО) ===
            sp.Children.Add(new TextBlock { Text = "Вид (стиль) кнопки:", FontFamily = gostFont, FontSize = 14, Foreground = Brushes.White, Margin = new Thickness(0, 0, 0, 4) });
            StackPanel styleRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
            string[] styleNames = { "1. Классика", "2. Неон-рамка", "3. Градиент" };
            for (int stI = 0; stI < 3; stI++) {
                int sCopy = stI;
                bool active = (editingBtn.StyleIdx == sCopy);
                Border stBtn = new Border { Width = 145, Height = 28, CornerRadius = new CornerRadius(5), Margin = new Thickness(0, 0, 8, 0), Background = new SolidColorBrush(active ? accentColor : Color.FromRgb(32, 29, 48)), BorderBrush = Brushes.White, BorderThickness = new Thickness(1), Cursor = Cursors.Hand };
                stBtn.Child = new TextBlock { Text = styleNames.ElementAt(sCopy), FontFamily = gostFont, FontSize = 13, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
                stBtn.MouseLeftButtonUp += (s, e) => { editingBtn.StyleIdx = sCopy; OpenButtonEditor(editingBtn, isNewBtnMode); };
                styleRow.Children.Add(stBtn);
            }
            sp.Children.Add(styleRow);

            sp.Children.Add(new TextBlock { Text = "Траектория шестиугольника при запуске:", FontFamily = gostFont, FontSize = 14, Foreground = Brushes.White, Margin = new Thickness(0, 0, 0, 4) });
            StackPanel waveRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
            for (int wI = 0; wI <= 8; wI++) {
                int wCopy = wI;
                bool wAct = (editingBtn.WaveIdx == wCopy);
                Border wBtn = new Border { Width = (wCopy == 0 ? 58 : 42), Height = 26, CornerRadius = new CornerRadius(5), Margin = new Thickness(0, 0, 5, 0), Background = new SolidColorBrush(wAct ? accentColor : Color.FromRgb(32, 29, 48)), BorderBrush = Brushes.White, BorderThickness = new Thickness(0.8), Cursor = Cursors.Hand };
                wBtn.Child = new TextBlock { Text = (wCopy == 0 ? "АВТО" : "#" + wCopy), FontFamily = gostFont, FontSize = 12.5, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
                wBtn.MouseLeftButtonUp += (s, e) => { editingBtn.WaveIdx = wCopy; OpenButtonEditor(editingBtn, isNewBtnMode); };
                waveRow.Children.Add(wBtn);
            }
            sp.Children.Add(waveRow);

            TextBlock hLbl = new TextBlock { Text = "Размер (высота) кнопки: " + (int)editingBtn.Height + " px", FontFamily = gostFont, FontSize = 14, Foreground = Brushes.White, Margin = new Thickness(0, 0, 0, 4) };
            Slider hSlider = new Slider { Minimum = 30, Maximum = 65, Value = editingBtn.Height, Margin = new Thickness(0, 0, 0, 8) };
            hSlider.ValueChanged += (s, e) => { editingBtn.Height = Math.Round(hSlider.Value); hLbl.Text = "Размер (высота) кнопки: " + (int)editingBtn.Height + " px"; };
            sp.Children.Add(hLbl); sp.Children.Add(hSlider);

            sp.Children.Add(new TextBlock { Text = "Фон при наведении (1 базовый + до 3 своих):", FontFamily = gostFont, FontSize = 14, Foreground = Brushes.White, Margin = new Thickness(0, 0, 0, 4) });
            StackPanel btnBgRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
            for (int bI = 0; bI < 4; bI++) {
                int bCopy = bI;
                bool isBase = (bCopy == 0);
                bool hasC = (!isBase && bCopy <= editingBtn.CustomBgs.Count);
                bool sel = (editingBtn.ActiveBgIdx == bCopy);
                Border bSlot = new Border { Width = 84, Height = 28, CornerRadius = new CornerRadius(5), Margin = new Thickness(0, 0, 6, 0), Background = new SolidColorBrush(sel ? accentColor : Color.FromRgb(32, 29, 48)), BorderBrush = Brushes.White, BorderThickness = new Thickness(1), Cursor = Cursors.Hand };
                bSlot.Child = new TextBlock { Text = isBase ? "БАЗОВЫЙ" : (hasC ? "ФОТО #" + bCopy : "ПУСТО"), FontFamily = gostFont, FontSize = 12, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
                bSlot.MouseLeftButtonUp += (s, e) => { if (isBase || hasC) { editingBtn.ActiveBgIdx = bCopy; OpenButtonEditor(editingBtn, isNewBtnMode); } };
                btnBgRow.Children.Add(bSlot);
            }
            Button addBtnBg = new Button { Content = "+ ФОТО", FontFamily = gostFont, FontSize = 12.5, FontWeight = FontWeights.ExtraBold, Padding = new Thickness(8, 3, 8, 3), Background = new SolidColorBrush(Color.FromRgb(42, 38, 65)), Foreground = Brushes.White, Cursor = Cursors.Hand };
            addBtnBg.Click += (s, e) => {
                OpenFileDialog dlg = new OpenFileDialog { Title = "Выберите фон для этой кнопки", Filter = "Изображения (*.png;*.jpg;*.jpeg)|*.png;*.jpg;*.jpeg" };
                if (dlg.ShowDialog() == true) {
                    if (editingBtn.CustomBgs.Count >= 3) editingBtn.CustomBgs.RemoveAt(0);
                    editingBtn.CustomBgs.Add(dlg.FileName);
                    editingBtn.ActiveBgIdx = editingBtn.CustomBgs.Count;
                    OpenButtonEditor(editingBtn, isNewBtnMode);
                }
            };
            btnBgRow.Children.Add(addBtnBg);
            sp.Children.Add(btnBgRow);

            StackPanel actRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
            actRow.Children.Add(CreateUnifiedBottomButton("СОХРАНИТЬ", 115, () => {
                editingBtn.Name = string.IsNullOrWhiteSpace(nameBox.Text) ? "БЕЗ НАЗВАНИЯ" : nameBox.Text.Trim().ToUpper();
                editingBtn.Desc = descBox.Text.Trim();
                editingBtn.Target = pathBox.Text.Trim();
                string rawUrl = urlBox.Text.Trim();
                editingBtn.DownloadUrl = (rawUrl == "(необязательно)") ? "" : rawUrl;
                if (isNewBtnMode && !btnConfigs.Contains(editingBtn)) btnConfigs.Add(editingBtn);
                SaveButtonsConfig();
                RebuildMenuButtons();
                btnEditOverlay.Visibility = Visibility.Collapsed;
            }));
            if (!isNewBtnMode) {
                int idx = btnConfigs.IndexOf(editingBtn);
                actRow.Children.Add(new Border { Width = 6 });
                actRow.Children.Add(CreateUnifiedBottomButton("▲", 38, () => {
                    if (idx > 0) { var t = btnConfigs.ElementAt(idx); btnConfigs[idx] = btnConfigs.ElementAt(idx - 1); btnConfigs[idx - 1] = t; SaveButtonsConfig(); RebuildMenuButtons(); OpenButtonEditor(editingBtn, false); }
                }));
                actRow.Children.Add(new Border { Width = 6 });
                actRow.Children.Add(CreateUnifiedBottomButton("▼", 38, () => {
                    if (idx >= 0 && idx < btnConfigs.Count - 1) { var t = btnConfigs.ElementAt(idx); btnConfigs[idx] = btnConfigs.ElementAt(idx + 1); btnConfigs[idx + 1] = t; SaveButtonsConfig(); RebuildMenuButtons(); OpenButtonEditor(editingBtn, false); }
                }));
                actRow.Children.Add(new Border { Width = 6 });
                actRow.Children.Add(CreateUnifiedBottomButton("УДАЛИТЬ", 95, () => {
                    btnConfigs.Remove(editingBtn);
                    SaveButtonsConfig();
                    RebuildMenuButtons();
                    btnEditOverlay.Visibility = Visibility.Collapsed;
                }));
            }
            actRow.Children.Add(new Border { Width = 6 });
            actRow.Children.Add(CreateUnifiedBottomButton("ОТМЕНА", 90, () => { btnEditOverlay.Visibility = Visibility.Collapsed; }));
            sp.Children.Add(actRow);

            btnEditOverlay.Children.Add(panel);
            root.Children.Add(btnEditOverlay);
        }
// === ЧАСТЬ 10 из 20 (КОНЕЦ) ===
// === ЧАСТЬ 11 из 20 (НАЧАЛО) ===
        void AddToggleRow(StackPanel parent, string labelText, bool initialState, Action<bool> onChanged) {
            bool state = initialState;
            DockPanel row = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
            Border track = new Border { Width = 52, Height = 25, CornerRadius = new CornerRadius(12.5), Background = new SolidColorBrush(state ? accentColor : Color.FromRgb(65, 62, 80)), Cursor = Cursors.Hand };
            TranslateTransform knobTr = new TranslateTransform(state ? 13 : -13, 0);
            Ellipse knob = new Ellipse { Width = 19, Height = 19, Fill = Brushes.White, RenderTransform = knobTr, RenderTransformOrigin = new Point(0.5, 0.5) };
            track.Child = knob;
            DockPanel.SetDock(track, Dock.Right);
            row.Children.Add(track);

            TextBlock lbl = new TextBlock { Text = labelText + ": " + (state ? "ВКЛ" : "ВЫКЛ"), FontFamily = gostFont, FontSize = 15, FontWeight = FontWeights.ExtraBold, Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center };
            row.Children.Add(lbl);

            track.MouseLeftButtonUp += (s, e) => {
                state = !state;
                lbl.Text = labelText + ": " + (state ? "ВКЛ" : "ВЫКЛ");
                track.Background = new SolidColorBrush(state ? accentColor : Color.FromRgb(65, 62, 80));
                knobTr.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(state ? 13 : -13, TimeSpan.FromMilliseconds(180)));
                onChanged(state);
            };
            parent.Children.Add(row);
        }

        void SwitchBackgroundSmoothly(BitmapImage nextImg, bool hideVideo) {
            if (bgVideo != null) bgVideo.BeginAnimation(OpacityProperty, new DoubleAnimation(hideVideo ? 0 : 1, TimeSpan.FromMilliseconds(350)));
            if (nextImg == null || bgFront.Source == nextImg) return;
            bgBack.Source = bgFront.Source; bgFront.Opacity = 0; bgFront.Source = nextImg;
            bgFront.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(380)) { EasingFunction = new QuadraticEase() });
        }

        void RebuildMenuButtons() {
            if (menuPanel == null) return;
            menuPanel.Children.Clear();
            waveCards.Clear();
            accentBars.Clear();

            TextBlock logoTitle = new TextBlock { Text = "RCe LAUNCHER", FontFamily = gostFont, FontSize = 30, FontWeight = FontWeights.ExtraBold, Foreground = Brushes.White, Margin = new Thickness(0, 0, 0, 12) };
            menuPanel.Children.Add(logoTitle);

            for (int i = 0; i < btnConfigs.Count; i++) {
                AddStyledButton(btnConfigs.ElementAt(i), i);
            }

            BtnConfig plusCfg = new BtnConfig {
                Name = "+ ДОБАВИТЬ ПРОГРАММУ / ИГРУ",
                Desc = "Нажмите ЛКМ, чтобы добавить свою программу или игру. По любой кнопке можно нажать ПКМ для её настройки.",
                StyleIdx = 1, Height = 36
            };
            AddStyledButton(plusCfg, -1);
        }

        void AddStyledButton(BtnConfig bc, int orderIdx) {
            bool isPlus = (orderIdx < 0);
            int myIdx = waveCards.Count;
            TranslateTransform slide = new TranslateTransform(0, 0);
            DropShadowEffect glow = new DropShadowEffect { Color = accentColor, BlurRadius = 0, ShadowDepth = 0, Opacity = 0 };

            Brush baseBgBrush = new SolidColorBrush(Color.FromArgb(170, 18, 16, 28));
            Brush baseBorderBrush = new SolidColorBrush(Color.FromArgb(85, accentColor.R, accentColor.G, accentColor.B));
            Thickness borderThick = new Thickness(1);
            CornerRadius rad = new CornerRadius(6);

            if (bc.StyleIdx == 1) {
                baseBgBrush = new SolidColorBrush(Color.FromArgb(115, 12, 10, 22));
                baseBorderBrush = new SolidColorBrush(accentColor);
                borderThick = new Thickness(1.6);
                rad = new CornerRadius(10);
            } else if (bc.StyleIdx == 2) {
                baseBgBrush = new LinearGradientBrush(Color.FromArgb(200, (byte)(accentColor.R * 0.35), (byte)(accentColor.G * 0.35), (byte)(accentColor.B * 0.42)), Color.FromArgb(185, 18, 16, 28), 0);
                rad = new CornerRadius(8);
            }

            Border card = new Border { Height = bc.Height, Margin = new Thickness(0, 2.5, 0, 2.5), CornerRadius = rad, Background = baseBgBrush, BorderBrush = baseBorderBrush, BorderThickness = borderThick, RenderTransform = slide, Effect = glow, Cursor = Cursors.Hand, ClipToBounds = true };
            waveCards.Add(card);

            Grid inner = new Grid();
            Border bar = new Border { Width = (bc.StyleIdx == 0 ? 4 : 0), HorizontalAlignment = HorizontalAlignment.Left, Background = new SolidColorBrush(accentColor) };
            if (bc.StyleIdx == 0) accentBars.Add(bar);

            TranslateTransform shineTr = new TranslateTransform(-120, 0);
            Rectangle shine = new Rectangle { Width = 90, HorizontalAlignment = HorizontalAlignment.Left, RenderTransform = shineTr, IsHitTestVisible = false, Fill = new LinearGradientBrush(Color.FromArgb(0, 255, 255, 255), Color.FromArgb(65, 235, 210, 255), 20) };
            TextBlock tb = new TextBlock {
                Text = bc.Name, FontFamily = gostFont,
                FontSize = (bc.Height > 45 ? 18 : 16), FontWeight = FontWeights.ExtraBold,
                Foreground = new SolidColorBrush(Color.FromRgb(235, 232, 248)),
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = (bc.StyleIdx == 2 || isPlus ? HorizontalAlignment.Center : HorizontalAlignment.Left),
                Margin = new Thickness(bc.StyleIdx == 0 ? 16 : 12, 0, 12, 0)
            };
            inner.Children.Add(bar); inner.Children.Add(shine); inner.Children.Add(tb); card.Child = inner;

            string bgFile = ResolveButtonBg(bc);
            BitmapImage hb = !string.IsNullOrEmpty(bgFile) ? LoadImg(bgFile) : null;

            card.MouseEnter += (s, e) => {
                waveOriginIdx = myIdx; waveRadius = 0;
                slide.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(-12, TimeSpan.FromMilliseconds(200)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
                if (bc.StyleIdx == 0) bar.BeginAnimation(WidthProperty, new DoubleAnimation(10, TimeSpan.FromMilliseconds(200)));
                glow.BeginAnimation(DropShadowEffect.BlurRadiusProperty, new DoubleAnimation(18, TimeSpan.FromMilliseconds(220)));
                glow.BeginAnimation(DropShadowEffect.OpacityProperty, new DoubleAnimation(0.9, TimeSpan.FromMilliseconds(220)));
                card.Background = new SolidColorBrush(Color.FromArgb(230, (byte)(accentColor.R * 0.35), (byte)(accentColor.G * 0.35), (byte)(accentColor.B * 0.42)));
                card.BorderBrush = new SolidColorBrush(accentColor); tb.Foreground = Brushes.White;
                shineTr.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(-100, 420, TimeSpan.FromMilliseconds(480)));
                if (hb != null) SwitchBackgroundSmoothly(hb, true);

                hintTitle.Text = bc.Name;
                hintDesc.Text = bc.Desc + (isPlus ? "" : "\n[ПКМ по кнопке — настроить вид, размер, волну или фон]");
                hintSlide.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(600)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
                hintBox.BeginAnimation(OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(600)));
            };
            card.MouseLeave += (s, e) => {
                slide.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(220)));
                if (bc.StyleIdx == 0) bar.BeginAnimation(WidthProperty, new DoubleAnimation(4, TimeSpan.FromMilliseconds(220)));
                glow.BeginAnimation(DropShadowEffect.BlurRadiusProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(220)));
                glow.BeginAnimation(DropShadowEffect.OpacityProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(220)));
                card.Background = baseBgBrush;
                card.BorderBrush = baseBorderBrush;
                tb.Foreground = new SolidColorBrush(Color.FromRgb(235, 232, 248));
                SwitchBackgroundSmoothly(defBg, activeMainBgIdx > 0);

                hintSlide.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(-360, TimeSpan.FromMilliseconds(450)));
                hintBox.BeginAnimation(OpacityProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(450)));
            };

            card.MouseLeftButtonUp += (s, e) => {
                if (isPlus) {
                    BtnConfig fresh = new BtnConfig { Name = "НОВАЯ ИГРА", Desc = "Запуск пользовательской программы или игры", Target = "", StyleIdx = 0, WaveIdx = 0, Height = 37, IsBuiltin = false, AutoUpdate = false, DownloadUrl = "" };
                    OpenButtonEditor(fresh, true);
                } else {
                    ExecuteButtonAction(card, bc, orderIdx);
                }
            };

            if (!isPlus) {
                card.MouseRightButtonUp += (s, e) => OpenButtonEditor(bc, false);
            }

            menuPanel.Children.Add(card);
        }
// === ЧАСТЬ 11 из 20 (КОНЕЦ) ===
// === ЧАСТЬ 12 из 20 (НАЧАЛО) ===
        void ExecuteButtonAction(Border targetCard, BtnConfig bc, int orderIdx) {
            int waveToUse = (bc.WaveIdx >= 1 && bc.WaveIdx <= 8) ? (bc.WaveIdx - 1) : (orderIdx % 8);
            string t = bc.Target ?? "";

            if (t == "ZAPRET_BUILTIN") {
                string b = Find("service.bat") ?? Find("general*.bat");
                if (b == null) { Status("[ОШИБКА] ZAPRET НЕ НАЙДЕН! НАЖМИТЕ СКАЧАТЬ.", Color.FromRgb(255, 82, 82)); return; }
                RunHexUntilWindow(targetCard, bc.Name, "cmd.exe", "/c start \"\" \"" + b + "\"", waveToUse);
            } else if (t.Equals("mshelp.exe", StringComparison.OrdinalIgnoreCase) || t.Equals("msinfo32.exe", StringComparison.OrdinalIgnoreCase) || bc.Name.Equals("MCINFO", StringComparison.OrdinalIgnoreCase)) {
                RunHexUntilWindow(targetCard, bc.Name, "msinfo32.exe", null, waveToUse, 1500);
            } else if (t.Contains("*")) {
                string found = Find(t);
                if (found == null) { Status("[ОШИБКА] " + bc.Name + " НЕ НАЙДЕН! НАЖМИТЕ СКАЧАТЬ.", Color.FromRgb(255, 82, 82)); return; }
                RunHexUntilWindow(targetCard, bc.Name, found, null, waveToUse);
            } else {
                string resolved = File.Exists(t) ? t : Find(t);
                if (string.IsNullOrEmpty(resolved) || !File.Exists(resolved)) {
                    Status("[ОШИБКА] ФАЙЛ НЕ НАЙДЕН: " + bc.Name + " (ПКМ — указать путь)", Color.FromRgb(255, 82, 82));
                    return;
                }
                RunHexUntilWindow(targetCard, bc.Name, resolved, null, waveToUse);
            }
        }

        async void RunHexUntilWindow(Border targetCard, string appName, string fileName, string args, int waveIdx, int delayMs = 0) {
            if (fxLayer == null) return;
            Status("Запуск " + appName + "...", accentColor);

            Task launchTask = Task.Run(async () => {
                try {
                    if (delayMs > 0) await Task.Delay(delayMs);
                    ProcessStartInfo psi = new ProcessStartInfo(fileName) {
                        WorkingDirectory = Path.GetDirectoryName(fileName) ?? dir,
                        UseShellExecute = string.IsNullOrEmpty(args)
                    };
                    if (!string.IsNullOrEmpty(args)) {
                        psi.Arguments = args;
                    }
                    Process proc = Process.Start(psi);
                    if (proc != null) {
                        try { proc.WaitForInputIdle(12000); } catch { }
                        for (int i = 0; i < 100; i++) {
                            if (proc.HasExited) break;
                            proc.Refresh();
                            if (proc.MainWindowHandle != IntPtr.Zero) break;
                            System.Threading.Thread.Sleep(150);
                        }
                    }
                } catch (Exception ex) {
                    Status("Ошибка запуска " + appName + ": " + ex.Message, Color.FromRgb(255, 82, 82));
                }
            });

            Point targetPt = targetCard.TranslatePoint(new Point(14, targetCard.ActualHeight * 0.5), fxLayer);
            double tx = targetPt.X, ty = targetPt.Y;
            double holdX = tx - 55, holdY = ty;

            Point[][] paths = new Point[][] {
                new[] { new Point(0,0), new Point(95,75), new Point(220,40), new Point(175,115), new Point(255,95), new Point(390,90), new Point(holdX,holdY) },
                new[] { new Point(0,0), new Point(65,130), new Point(195,120), new Point(240,185), new Point(155,190), new Point(210,125), new Point(370,135), new Point(holdX,holdY) },
                new[] { new Point(0,0), new Point(55,155), new Point(135,145), new Point(110,235), new Point(185,220), new Point(235,165), new Point(365,180), new Point(holdX,holdY) },
                new[] { new Point(0,0), new Point(55,190), new Point(115,280), new Point(215,245), new Point(165,180), new Point(145,265), new Point(340,225), new Point(holdX,holdY) },
                new[] { new Point(0,0), new Point(40,210), new Point(80,320), new Point(195,295), new Point(225,215), new Point(135,235), new Point(245,275), new Point(390,265), new Point(holdX,holdY) },
                new[] { new Point(0,0), new Point(25,230), new Point(65,365), new Point(175,355), new Point(210,275), new Point(125,295), new Point(265,310), new Point(400,305), new Point(holdX,holdY) },
                new[] { new Point(0,0), new Point(20,260), new Point(60,415), new Point(185,405), new Point(235,330), new Point(165,305), new Point(220,375), new Point(385,345), new Point(holdX,holdY) },
                new[] { new Point(0,0), new Point(15,290), new Point(35,485), new Point(145,455), new Point(295,435), new Point(355,365), new Point(255,345), new Point(315,395), new Point(420,385), new Point(holdX,holdY) }
            };

            Point[] pts = (waveIdx >= 0 && waveIdx < paths.Length) ? paths.ElementAt(waveIdx) : paths.First();
            PointCollection hexShape = new PointCollection {
                new Point(15, 0), new Point(28, 7.5), new Point(28, 22.5),
                new Point(15, 30), new Point(2, 22.5), new Point(2, 7.5)
            };

            Polyline trail = new Polyline {
                Stroke = new SolidColorBrush(Color.FromArgb(200, accentColor.R, accentColor.G, accentColor.B)),
                StrokeThickness = 5.5, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round,
                Effect = new DropShadowEffect { Color = accentColor, BlurRadius = 18, ShadowDepth = 0, Opacity = 0.95 }
            };
            fxLayer.Children.Add(trail);

            Polygon bullet = new Polygon {
                Width = 30, Height = 30, Fill = new SolidColorBrush(accentColor), Stroke = Brushes.White, StrokeThickness = 1.4,
                Points = hexShape, RenderTransformOrigin = new Point(0.5, 0.5),
                Effect = new DropShadowEffect { Color = accentColor, BlurRadius = 24, ShadowDepth = 0, Opacity = 1 }
            };

            RotateTransform rot = new RotateTransform(0);
            ScaleTransform sc = new ScaleTransform(1.25, 1.25);
            TranslateTransform tr = new TranslateTransform(pts.First().X - 15, pts.First().Y - 15);
            TransformGroup tg = new TransformGroup();
            tg.Children.Add(sc); tg.Children.Add(rot); tg.Children.Add(tr);
            bullet.RenderTransform = tg;
            fxLayer.Children.Add(bullet);
// === ЧАСТЬ 12 из 20 (КОНЕЦ) ===
// === ЧАСТЬ 13 из 20 (НАЧАЛО) ===
            int routeMs = launchTask.IsCompleted ? 850 : 1450;
            DoubleAnimationUsingKeyFrames animX = new DoubleAnimationUsingKeyFrames();
            DoubleAnimationUsingKeyFrames animY = new DoubleAnimationUsingKeyFrames();

            List<Point> smooth = new List<Point>(pts);
            for (int iter = 0; iter < 1; iter++) {
                List<Point> next = new List<Point>();
                next.Add(smooth.First());
                for (int i = 0; i < smooth.Count - 1; i++) {
                    Point p0 = smooth.ElementAt(i), p1 = smooth.ElementAt(i + 1);
                    next.Add(new Point(0.75 * p0.X + 0.25 * p1.X, 0.75 * p0.Y + 0.25 * p1.Y));
                    next.Add(new Point(0.25 * p0.X + 0.75 * p1.X, 0.25 * p0.Y + 0.75 * p1.Y));
                }
                next.Add(smooth.Last());
                smooth = next;
            }

            for (int i = 0; i < smooth.Count; i++) {
                double progress = (double)i / (smooth.Count - 1);
                KeyTime kt = KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(routeMs * progress));
                animX.KeyFrames.Add(new LinearDoubleKeyFrame(smooth.ElementAt(i).X - 15, kt));
                animY.KeyFrames.Add(new LinearDoubleKeyFrame(smooth.ElementAt(i).Y - 15, kt));
            }

            rot.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(0, 1440, TimeSpan.FromSeconds(4)) { RepeatBehavior = RepeatBehavior.Forever });

            int tickStep = 0;
            DispatcherTimer trailTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
            trailTimer.Tick += (s, e) => {
                trail.Points.Add(new Point(tr.X + 15, tr.Y + 15));
                if (trail.Points.Count > 36) trail.Points.RemoveAt(0);
                tickStep++;
                if (tickStep % 3 == 0) {
                    Polygon ghost = new Polygon { Width = 30, Height = 30, Fill = new SolidColorBrush(Color.FromArgb(130, accentColor.R, accentColor.G, accentColor.B)), Points = hexShape, RenderTransformOrigin = new Point(0.5, 0.5), Opacity = 0.75 };
                    ScaleTransform gSc = new ScaleTransform(0.85, 0.85);
                    RotateTransform gRt = new RotateTransform(rot.Angle);
                    TransformGroup gTg = new TransformGroup(); gTg.Children.Add(gSc); gTg.Children.Add(gRt);
                    ghost.RenderTransform = gTg; Canvas.SetLeft(ghost, tr.X); Canvas.SetTop(ghost, tr.Y);
                    fxLayer.Children.Insert(0, ghost);
                    DoubleAnimation gFade = new DoubleAnimation(0.75, 0, TimeSpan.FromMilliseconds(420));
                    DoubleAnimation gShrink = new DoubleAnimation(0.85, 0.15, TimeSpan.FromMilliseconds(420));
                    gFade.Completed += (s2, e2) => fxLayer.Children.Remove(ghost);
                    ghost.BeginAnimation(OpacityProperty, gFade);
                    gSc.BeginAnimation(ScaleTransform.ScaleXProperty, gShrink);
                    gSc.BeginAnimation(ScaleTransform.ScaleYProperty, gShrink);
                }
            };
            trailTimer.Start();

            tr.BeginAnimation(TranslateTransform.XProperty, animX);
            tr.BeginAnimation(TranslateTransform.YProperty, animY);
            await Task.Delay(routeMs);

            if (!launchTask.IsCompleted) {
                tr.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(holdX - 24, holdX - 6, TimeSpan.FromMilliseconds(320)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever });
                tr.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(holdY - 22, holdY + 7, TimeSpan.FromMilliseconds(260)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever });
                await launchTask;
            }

            int strikeMs = 150;
            TimeSpan strikeDur = TimeSpan.FromMilliseconds(strikeMs);
            tr.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(tx - 15, strikeDur) { EasingFunction = new PowerEase { Power = 2.5, EasingMode = EasingMode.EaseIn } });
            tr.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(ty - 15, strikeDur) { EasingFunction = new PowerEase { Power = 2.5, EasingMode = EasingMode.EaseIn } });
            sc.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.8, strikeDur));
            sc.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.8, strikeDur));

            await Task.Delay(strikeMs);
            trailTimer.Stop();
            fxLayer.Children.Remove(bullet);

            DoubleAnimation trailFade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(320));
            trailFade.Completed += (s2, e2) => fxLayer.Children.Remove(trail);
            trail.BeginAnimation(OpacityProperty, trailFade);

            Brush prevBg = targetCard.Background;
            targetCard.Background = new SolidColorBrush(accentColor);
            Ellipse shockwave = new Ellipse { Width = 20, Height = 20, Stroke = new SolidColorBrush(accentColor), StrokeThickness = 3, RenderTransformOrigin = new Point(0.5, 0.5) };
            ScaleTransform swSc = new ScaleTransform(0.5, 0.5); shockwave.RenderTransform = swSc;
            Canvas.SetLeft(shockwave, tx - 10); Canvas.SetTop(shockwave, ty - 10);
            fxLayer.Children.Add(shockwave);

            DoubleAnimation swGrow = new DoubleAnimation(0.5, 6.0, TimeSpan.FromMilliseconds(320)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            DoubleAnimation swFade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(320));
            swFade.Completed += (s2, e2) => fxLayer.Children.Remove(shockwave);
            swSc.BeginAnimation(ScaleTransform.ScaleXProperty, swGrow);
            swSc.BeginAnimation(ScaleTransform.ScaleYProperty, swGrow);
            shockwave.BeginAnimation(OpacityProperty, swFade);

            await Task.Delay(110);
            targetCard.Background = prevBg;
            Status(appName + " запущен.", Color.FromRgb(105, 240, 174), true);
        }
// === ЧАСТЬ 13 из 20 (КОНЕЦ) ===
// === ЧАСТЬ 14 из 20 (НАЧАЛО) ===
        void BuildHexSplashScreen(Grid root) {
            splashOverlay = new Grid { Background = new SolidColorBrush(Color.FromRgb(8, 6, 14)), ClipToBounds = true };
            Canvas fxCanvas = new Canvas { Width = 960, Height = 580, IsHitTestVisible = false };
            splashOverlay.Children.Add(fxCanvas);

            double cx = 480, cy = 290;
            PointCollection hexPts = new PointCollection {
                new Point(15, 0), new Point(28, 7.5), new Point(28, 22.5),
                new Point(15, 30), new Point(2, 22.5), new Point(2, 7.5)
            };

            int vortexCount = 28;
            for (int i = 0; i < vortexCount; i++) {
                Polygon hex = new Polygon {
                    Width = 30, Height = 30,
                    Fill = new SolidColorBrush(Color.FromArgb(190, accentColor.R, accentColor.G, accentColor.B)),
                    Stroke = Brushes.White, StrokeThickness = 0.8,
                    Points = hexPts, RenderTransformOrigin = new Point(0.5, 0.5), Opacity = 0
                };

                ScaleTransform sc = new ScaleTransform(1.4, 1.4);
                RotateTransform rt = new RotateTransform(0);
                TranslateTransform trHex = new TranslateTransform();
                TransformGroup tg = new TransformGroup();
                tg.Children.Add(sc); tg.Children.Add(rt); tg.Children.Add(trHex);
                hex.RenderTransform = tg;
                Canvas.SetLeft(hex, cx - 15);
                Canvas.SetTop(hex, cy - 15);
                fxCanvas.Children.Add(hex);

                TimeSpan begin = TimeSpan.FromMilliseconds(i * 32);
                TimeSpan dur = TimeSpan.FromMilliseconds(1350);

                DoubleAnimationUsingKeyFrames animX = new DoubleAnimationUsingKeyFrames { BeginTime = begin };
                DoubleAnimationUsingKeyFrames animY = new DoubleAnimationUsingKeyFrames { BeginTime = begin };
                int steps = 24;
                double baseAngle = i * (Math.PI * 2.0 / 5.0);
                for (int s = 0; s <= steps; s++) {
                    double t = (double)s / steps;
                    double radius = 370 * Math.Pow(1.0 - t, 1.35);
                    double angle = baseAngle + t * Math.PI * 3.8;
                    KeyTime kt = KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(dur.TotalMilliseconds * t));
                    animX.KeyFrames.Add(new LinearDoubleKeyFrame(Math.Cos(angle) * radius, kt));
                    animY.KeyFrames.Add(new LinearDoubleKeyFrame(Math.Sin(angle) * radius, kt));
                }

                DoubleAnimationUsingKeyFrames opAnim = new DoubleAnimationUsingKeyFrames { BeginTime = begin };
                opAnim.KeyFrames.Add(new LinearDoubleKeyFrame(0.95, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(220))));
                opAnim.KeyFrames.Add(new LinearDoubleKeyFrame(0.95, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(1050))));
                opAnim.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromTimeSpan(dur)));

                DoubleAnimation scAnim = new DoubleAnimation(1.35, 0.15, dur) { BeginTime = begin };
                DoubleAnimation rotAnim = new DoubleAnimation(0, 540, dur) { BeginTime = begin };

                trHex.BeginAnimation(TranslateTransform.XProperty, animX);
                trHex.BeginAnimation(TranslateTransform.YProperty, animY);
                hex.BeginAnimation(OpacityProperty, opAnim);
                sc.BeginAnimation(ScaleTransform.ScaleXProperty, scAnim);
                sc.BeginAnimation(ScaleTransform.ScaleYProperty, scAnim);
                rt.BeginAnimation(RotateTransform.AngleProperty, rotAnim);
            }

            int[] beatTimes = { 2480, 3180 };
            for (int b = 0; b < beatTimes.Length; b++) {
                int ringCount = 16 + b * 4;
                double maxDist = 290 + b * 110;
                TimeSpan waveStart = TimeSpan.FromMilliseconds(beatTimes.ElementAt(b));
                TimeSpan waveDur = TimeSpan.FromMilliseconds(950);

                for (int k = 0; k < ringCount; k++) {
                    double ang = (2.0 * Math.PI / ringCount) * k + (b * 0.2);
                    Polygon wHex = new Polygon {
                        Width = 30, Height = 30,
                        Stroke = new SolidColorBrush(accentColor), StrokeThickness = 2.0,
                        Fill = new SolidColorBrush(Color.FromArgb(65, accentColor.R, accentColor.G, accentColor.B)),
                        Points = hexPts, RenderTransformOrigin = new Point(0.5, 0.5), Opacity = 0
                    };

                    ScaleTransform wSc = new ScaleTransform(0.3, 0.3);
                    RotateTransform wRt = new RotateTransform(ang * 180.0 / Math.PI);
                    TranslateTransform wTr = new TranslateTransform(Math.Cos(ang) * 45, Math.Sin(ang) * 45);
                    TransformGroup wTg = new TransformGroup();
                    wTg.Children.Add(wSc); wTg.Children.Add(wRt); wTg.Children.Add(wTr);
                    wHex.RenderTransform = wTg;
                    Canvas.SetLeft(wHex, cx - 15);
                    Canvas.SetTop(wHex, cy - 15);
                    fxCanvas.Children.Add(wHex);

                    CubicEase easeOut = new CubicEase { EasingMode = EasingMode.EaseOut };
                    DoubleAnimation wx = new DoubleAnimation(Math.Cos(ang) * 45, Math.Cos(ang) * maxDist, waveDur) { BeginTime = waveStart, EasingFunction = easeOut };
                    DoubleAnimation wy = new DoubleAnimation(Math.Sin(ang) * 45, Math.Sin(ang) * maxDist, waveDur) { BeginTime = waveStart, EasingFunction = easeOut };
                    DoubleAnimation ws = new DoubleAnimation(0.35, 1.25, waveDur) { BeginTime = waveStart, EasingFunction = easeOut };

                    DoubleAnimationUsingKeyFrames wOp = new DoubleAnimationUsingKeyFrames { BeginTime = waveStart };
                    wOp.KeyFrames.Add(new LinearDoubleKeyFrame(0.95, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(120))));
                    wOp.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromTimeSpan(waveDur)));

                    wTr.BeginAnimation(TranslateTransform.XProperty, wx);
                    wTr.BeginAnimation(TranslateTransform.YProperty, wy);
                    wSc.BeginAnimation(ScaleTransform.ScaleXProperty, ws);
                    wSc.BeginAnimation(ScaleTransform.ScaleYProperty, ws);
                    wHex.BeginAnimation(OpacityProperty, wOp);
                }
            }

            BitmapImage logoBmp = LoadImg("bg_logo.png") ?? LoadImg("bg_logo.jpg");
            FrameworkElement logoVisual;
            if (logoBmp != null) {
                Image img = new Image { Source = logoBmp, MaxWidth = 340, MaxHeight = 220, Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Opacity = 0, RenderTransformOrigin = new Point(0.5, 0.5) };
                RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
                logoVisual = img;
            } else {
                logoVisual = new TextBlock { Text = "RCe LAUNCHER", FontFamily = gostFont, FontSize = 44, FontWeight = FontWeights.ExtraBold, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Opacity = 0, RenderTransformOrigin = new Point(0.5, 0.5) };
            }

            ScaleTransform logoScale = new ScaleTransform(0.75, 0.75);
            logoVisual.RenderTransform = logoScale;
            logoVisual.Effect = new DropShadowEffect { Color = accentColor, BlurRadius = 26, ShadowDepth = 0, Opacity = 0.85 };
            splashOverlay.Children.Add(logoVisual);

            logoVisual.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(600)) { BeginTime = TimeSpan.FromMilliseconds(1550) });

            DoubleAnimationUsingKeyFrames heartAnim = new DoubleAnimationUsingKeyFrames();
            heartAnim.KeyFrames.Add(new LinearDoubleKeyFrame(0.75, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(1550))));
            heartAnim.KeyFrames.Add(new EasingDoubleKeyFrame(1.0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(2150)), new CubicEase { EasingMode = EasingMode.EaseOut }));
            heartAnim.KeyFrames.Add(new LinearDoubleKeyFrame(1.0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(2300))));
            heartAnim.KeyFrames.Add(new EasingDoubleKeyFrame(1.18, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(2480)), new CubicEase { EasingMode = EasingMode.EaseOut }));
            heartAnim.KeyFrames.Add(new EasingDoubleKeyFrame(1.0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(2660)), new CubicEase { EasingMode = EasingMode.EaseIn }));
            heartAnim.KeyFrames.Add(new LinearDoubleKeyFrame(1.0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(3000))));
            heartAnim.KeyFrames.Add(new EasingDoubleKeyFrame(1.22, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(3180)), new CubicEase { EasingMode = EasingMode.EaseOut }));
            heartAnim.KeyFrames.Add(new EasingDoubleKeyFrame(1.0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(3380)), new CubicEase { EasingMode = EasingMode.EaseIn }));

            logoScale.BeginAnimation(ScaleTransform.ScaleXProperty, heartAnim);
            logoScale.BeginAnimation(ScaleTransform.ScaleYProperty, heartAnim);

            root.Children.Add(splashOverlay);
        }
// === ЧАСТЬ 14 из 20 (КОНЕЦ) ===
// === ЧАСТЬ 15 из 20 (НАЧАЛО) ===
        Ellipse CreateSpinner(double size, Color color) {
            RotateTransform rt = new RotateTransform();
            Ellipse ring = new Ellipse { Width = size, Height = size, Stroke = new SolidColorBrush(color), StrokeThickness = 4.5, StrokeDashArray = new DoubleCollection { 14, 6 }, RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = rt };
            rt.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(0, 360, TimeSpan.FromSeconds(1.1)) { RepeatBehavior = RepeatBehavior.Forever });
            return ring;
        }

        BitmapImage LoadImg(string nameOrPath) {
            string p = Path.IsPathRooted(nameOrPath) ? nameOrPath : Path.Combine(dir, nameOrPath);
            if (!File.Exists(p)) return null;
            if (Path.GetDirectoryName(p) == dir.TrimEnd('\\')) {
                try { File.SetAttributes(p, FileAttributes.Hidden); } catch { }
            }
            try {
                BitmapImage b = new BitmapImage(); b.BeginInit(); b.UriSource = new Uri(p); b.CacheOption = BitmapCacheOption.OnLoad; b.EndInit(); return b;
            } catch { return null; }
        }

        string Find(string pat) {
            try {
                if (string.IsNullOrWhiteSpace(pat)) return null;
                if (Path.IsPathRooted(pat)) return File.Exists(pat) ? pat : null;
                return Directory.GetFiles(dir, pat, SearchOption.AllDirectories)
                    .FirstOrDefault(f => new FileInfo(f).Length > 1024);
            } catch { return null; }
        }

        void Status(string m, Color c, bool autoClear = false) {
            Dispatcher.BeginInvoke((Action)(async () => {
                st.Text = m.ToUpper();
                st.Foreground = new SolidColorBrush(c);
                if (autoClear) {
                    string current = st.Text;
                    await Task.Delay(4500);
                    if (st.Text == current) st.Text = "";
                }
            }));
        }

        bool IsValidBinary(string filePath, out bool isZip) {
            isZip = false;
            try {
                if (!File.Exists(filePath) || new FileInfo(filePath).Length < 250000) return false;
                byte[] hdr = { 0, 0 };
                using (FileStream fs = File.OpenRead(filePath)) { fs.Read(hdr, 0, 2); }
                if (hdr.ElementAt(0) == 0x50 && hdr.ElementAt(1) == 0x4B) { isZip = true; return true; }
                return (hdr.ElementAt(0) == 0x4D && hdr.ElementAt(1) == 0x5A);
            } catch { return false; }
        }

        string RunCurl(string args, int timeoutMs = 120000) {
            ProcessStartInfo psi = new ProcessStartInfo("curl.exe", args) {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = System.Text.Encoding.UTF8
            };
            using (Process p = Process.Start(psi)) {
                string output = p.StandardOutput.ReadToEnd();
                p.WaitForExit(timeoutMs);
                return output;
            }
        }

        string HttpGetString(string url, string referer) {
            string refArg = string.IsNullOrEmpty(referer) ? "" : (" -e \"" + referer + "\"");
            string ua = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";
            return RunCurl("-s -L --compressed -A \"" + ua + "\"" + refArg + " \"" + url + "\"", 30000);
        }

        void HttpDownloadFile(string url, string referer, string destPath) {
            if (File.Exists(destPath)) File.Delete(destPath);
            string refArg = string.IsNullOrEmpty(referer) ? "" : (" -e \"" + referer + "\"");
            string ua = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";
            RunCurl("-s -L -A \"" + ua + "\"" + refArg + " -o \"" + destPath + "\" \"" + url + "\"", 900000);
        }
// === ЧАСТЬ 15 из 20 (КОНЕЦ) ===
// === ЧАСТЬ 16 из 20 (НАЧАЛО) ===
        async Task UpdateAll(bool force) {
            await Task.Run(() => {
                List<string> missing = new List<string>();
                List<BtnConfig> snapshot = btnConfigs.ToList();

                foreach (BtnConfig bc in snapshot) {
                    if (!bc.AutoUpdate) continue;
                    string t = bc.Target ?? "";

                    if (!string.IsNullOrWhiteSpace(bc.DownloadUrl)) {
                        string safeFolder = Regex.Replace(bc.Name, "[^a-zA-Zа-яА-Я0-9_-]", "_");
                        if (string.IsNullOrWhiteSpace(safeFolder)) safeFolder = "CustomApp";
                        bool ok = GetFromCustomUrl(bc.Name, safeFolder, t, bc.DownloadUrl, force);
                        if (!ok) missing.Add(bc.Name);
                        continue;
                    }

                    if (t == "DiskInfo*.exe") {
                        GetViaWingetCli("CrystalDiskInfo", "DiskInfo*.exe", "CrystalDewWorld.CrystalDiskInfo", force);
                        if (Find("DiskInfo*.exe") == null && Find("CrystalDiskInfo*.exe") == null) {
                            GetGit("CrystalDiskInfo", "DiskInfo*.exe", "hiyohiyo/CrystalDiskInfo", force);
                        }
                        if (Find("DiskInfo*.exe") == null && Find("CrystalDiskInfo*.exe") == null) missing.Add(bc.Name);
                    } else if (t == "DiskMark*.exe") {
                        string sfCdmRef = "https://sourceforge." + "net/projects/crystaldiskmark/";
                        GetFromPageRegex("CrystalDiskMark", "DiskMark*.exe", sfCdmRef + "files/", "href=[\"']([^\"']*CrystalDiskMark[^\"']*\\.zip[^\"']*)[\"']", sfCdmRef, "DiskMark64.exe", force);
                        if (Find("DiskMark*.exe") == null) {
                            GetViaWingetCli("CrystalDiskMark", "DiskMark*.exe", "CrystalDewWorld.CrystalDiskMark", force);
                        }
                        if (Find("DiskMark*.exe") == null) missing.Add(bc.Name);
                    } else if (t == "aida64*.exe") {
                        GetViaWingetCli("AIDA64", "aida64*.exe", "FinalWire.AIDA64.Extreme", force);
                        if (Find("aida64*.exe") == null) {
                            string aidaDom = "https://www." + "aida64" + ".com";
                            GetFromPageRegex("AIDA64", "aida64*.exe", aidaDom + "/downloads", "href=[\"']([^\"']*aida64extreme[^\"']*\\.zip)[\"']", aidaDom, "aida64.exe", force);
                        }
                        if (Find("aida64*.exe") == null) missing.Add(bc.Name);
                    } else if (t == "Cinebench*.exe") {
                        GetViaWingetCli("Cinebench", "Cinebench*.exe", "Maxon.CinebenchR23", force);
                        if (Find("Cinebench*.exe") == null) {
                            GetViaWingetCli("Cinebench", "Cinebench*.exe", "Maxon.Cinebench2024", force);
                        }
                        if (Find("Cinebench*.exe") == null) missing.Add(bc.Name);
                    } else if (t == "FurMark*.exe") {
                        GetFurMark2(force);
                        if (Find("FurMark*.exe") == null) {
                            GetViaWingetCli("FurMark", "FurMark*.exe", "Geeks3D.FurMark.2", force);
                        }
                        if (Find("FurMark*.exe") == null) missing.Add(bc.Name);
                    } else if (t == "*Superposition*.exe") {
                        GetViaWingetCli("Superposition", "*Superposition*.exe", "Unigine.SuperpositionBenchmark", force);
                        if (Find("*Superposition*.exe") == null) {
                            string supDom = "https://benchmark." + "unigine" + ".com";
                            string supDirect = "https://assets." + "unigine" + ".com/d/Unigine_Superposition-1.1.exe";
                            GetDirectBinary("Superposition", "*Superposition*.exe", supDirect, supDom + "/superposition", "Unigine_Superposition-1.1.exe", force);
                        }
                        if (Find("*Superposition*.exe") == null) missing.Add(bc.Name);
                    } else if (t == "FanControl*.exe") {
                        GetGit("FanControl", "FanControl*.exe", "Rem0o/FanControl.Releases", force);
                        if (Find("FanControl*.exe") == null) {
                            GetViaWingetCli("FanControl", "FanControl*.exe", "Rem0o.FanControl", force);
                        }
                        if (Find("FanControl*.exe") == null) missing.Add(bc.Name);
                    } else if (t == "ZAPRET_BUILTIN") {
                        GetGit("Zapret", "service.bat", "Flowseal/zapret-discord-youtube", force);
                        if (Find("service.bat") == null && Find("general*.bat") == null) missing.Add(bc.Name);
                    } else if (t == "cpuz*.exe") {
                        GetViaWingetCli("CPU-Z", "cpuz*.exe", "CPUID.CPU-Z", force);
                        if (Find("cpuz*.exe") == null) missing.Add(bc.Name);
                    } else if (t == "OCCT*.exe") {
                        GetViaWingetCli("OCCT", "OCCT*.exe", "OCBase.OCCT", force);
                        if (Find("OCCT*.exe") == null) {
                            GetViaWingetCli("OCCT", "OCCT*.exe", "OCBase.OCCT.Personal", force);
                        }
                        if (Find("OCCT*.exe") == null) missing.Add(bc.Name);
                    } else if (t == "AnyViewer*.exe") {
                        GetViaWingetCli("AnyViewer", "AnyViewer*.exe", "AOMEI.AnyViewer", force);
                        if (Find("AnyViewer*.exe") == null) missing.Add(bc.Name);
                    } else if (t == "cureit.exe" || t == "*cureit*.exe") {
                        GetViaWingetCli("DrWeb", "*cureit*.exe", "DoctorWeb.DrWebCureIt", force);
                        if (Find("*cureit*.exe") == null) {
                            string dwDirect = "https://download.geo." + "drweb" + ".com/pub/drweb/cureit/cureit.exe";
                            GetDirectBinary("DrWeb", "*cureit*.exe", dwDirect, "https://free." + "drweb" + ".ru/", "cureit.exe", force);
                        }
                        if (Find("*cureit*.exe") == null) missing.Add(bc.Name);
                    }
                }

                foreach (string d in Directory.GetDirectories(dir)) {
                    try { File.SetAttributes(d, FileAttributes.Hidden); } catch { }
                }

                if (missing.Count == 0) {
                    Status("Готово! Все активные компоненты проверены и установлены.", Color.FromRgb(105, 240, 174), true);
                } else {
                    Status("Не удалось скачать: " + string.Join(", ", missing), Color.FromRgb(255, 167, 38), false);
                }
            });
        }
// === ЧАСТЬ 16 из 20 (КОНЕЦ) ===
// === ЧАСТЬ 17 из 20 (НАЧАЛО) ===
        void GetFurMark2(bool force) {
            string td = Path.Combine(dir, "FurMark");
            if (!force && Find("FurMark*.exe") != null) return;
            Status("Поиск свежей версии FurMark...", Color.FromRgb(255, 213, 79));
            try {
                if (Directory.Exists(td)) Directory.Delete(td, true);
                Directory.CreateDirectory(td);
                string fmDom = "https://" + "geeks3d" + ".com";
                string dlPage = fmDom + "/furmark/downloads/";
                string html = HttpGetString(dlPage, fmDom + "/");
                Match mShow = Regex.Match(html, "href=[\"']([^\"']*dl/show/[^\"']*)[\"']", RegexOptions.IgnoreCase);
                if (mShow.Success) {
                    string showUrl = mShow.Groups[1].Value;
                    if (showUrl.StartsWith("/")) showUrl = fmDom + showUrl;
                    string showHtml = HttpGetString(showUrl, dlPage);
                    Match mGet = Regex.Match(showHtml, "href=[\"']([^\"']*dl/get/[^\"']*)[\"']", RegexOptions.IgnoreCase);
                    if (mGet.Success) {
                        string getUrl = mGet.Groups[1].Value;
                        if (getUrl.StartsWith("/")) getUrl = fmDom + getUrl;
                        Status("Загрузка FurMark...", Color.FromRgb(255, 213, 79));
                        string tmp = Path.Combine(td, "fm.tmp");
                        HttpDownloadFile(getUrl, showUrl, tmp);
                        bool isZip;
                        if (IsValidBinary(tmp, out isZip)) {
                            if (isZip) { ZipFile.ExtractToDirectory(tmp, td); File.Delete(tmp); }
                            else File.Move(tmp, Path.Combine(td, "FurMark2.exe"));
                        } else if (File.Exists(tmp)) File.Delete(tmp);
                    }
                }
            } catch (Exception ex) { Status("Ошибка FurMark: " + ex.Message, Color.FromRgb(255, 82, 82)); }
        }

        void GetFromPageRegex(string name, string pat, string pageUrl, string pattern, string refererUrl, string outExe, bool force) {
            string td = Path.Combine(dir, name);
            if (!force && Find(pat) != null) return;
            Status("Поиск свежей версии " + name + "...", Color.FromRgb(255, 213, 79));
            try {
                if (Directory.Exists(td)) Directory.Delete(td, true);
                Directory.CreateDirectory(td);
                string html = HttpGetString(pageUrl, refererUrl);
                Match m = Regex.Match(html, pattern, RegexOptions.IgnoreCase);
                if (m.Success) {
                    string dlUrl = m.Groups[1].Value;
                    if (dlUrl.StartsWith("/")) {
                        Uri u = new Uri(pageUrl);
                        dlUrl = u.Scheme + "://" + u.Host + dlUrl;
                    }
                    Status("Загрузка " + name + "...", Color.FromRgb(255, 213, 79));
                    string tmp = Path.Combine(td, "pkg.tmp");
                    HttpDownloadFile(dlUrl, pageUrl, tmp);
                    bool isZip;
                    if (IsValidBinary(tmp, out isZip)) {
                        if (isZip) {
                            ZipFile.ExtractToDirectory(tmp, td);
                            File.Delete(tmp);
                        } else {
                            File.Move(tmp, Path.Combine(td, outExe));
                        }
                    } else if (File.Exists(tmp)) {
                        File.Delete(tmp);
                    }
                }
            } catch (Exception ex) { Status("Ошибка " + name + ": " + ex.Message, Color.FromRgb(255, 82, 82)); }
        }
// === ЧАСТЬ 17 из 20 (КОНЕЦ) ===
// === ЧАСТЬ 18 из 20 (НАЧАЛО) ===
        bool IsWingetInstalled() {
            try {
                ProcessStartInfo psi = new ProcessStartInfo("winget", "--version") {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true
                };
                using (Process p = Process.Start(psi)) {
                    p.WaitForExit(5000);
                    return p.ExitCode == 0;
                }
            } catch { return false; }
        }

        void BuildWingetOverlay(Grid root) {
            if (wingetOverlay != null) root.Children.Remove(wingetOverlay);
            wingetOverlay = new Grid { Background = new SolidColorBrush(Color.FromArgb(242, 8, 6, 15)), Visibility = Visibility.Collapsed };
            Border box = new Border { Width = 470, Padding = new Thickness(26, 22, 26, 22), CornerRadius = new CornerRadius(12), Background = new SolidColorBrush(Color.FromArgb(250, 20, 17, 34)), BorderBrush = new SolidColorBrush(accentColor), BorderThickness = new Thickness(1.5), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = "НЕ НАЙДЕН КОМПОНЕНТ WINGET", FontFamily = gostFont, FontSize = 21, FontWeight = FontWeights.ExtraBold, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 10) });
            sp.Children.Add(new TextBlock { Text = "В вашей системе отсутствует менеджер пакетов Windows (App Installer / winget). Без него часть утилит (Superposition, CPU-Z, AnyViewer) не сможет загрузиться автоматически.\n\nУстановить официальный winget прямо сейчас?", FontFamily = gostFont, FontSize = 14, Foreground = new SolidColorBrush(Color.FromRgb(215, 210, 235)), TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 0, 0, 14) });

            CheckBox dontShowChk = new CheckBox {
                Content = "Не показывать при запуске",
                IsChecked = hideWingetPrompt,
                FontFamily = gostFont, FontSize = 14, FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(215, 210, 235)),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 18),
                Cursor = Cursors.Hand
            };
            sp.Children.Add(dontShowChk);

            StackPanel btns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
            btns.Children.Add(CreateUnifiedBottomButton("УСТАНОВИТЬ", 145, async () => {
                hideWingetPrompt = (dontShowChk.IsChecked == true);
                SaveConfig();
                wingetOverlay.Visibility = Visibility.Collapsed;
                await InstallWingetAsync();
                if (autoCheckOnStart) await UpdateAll(false);
            }));
            btns.Children.Add(new Border { Width = 16 });
            btns.Children.Add(CreateUnifiedBottomButton("ПРОПУСТИТЬ", 145, async () => {
                hideWingetPrompt = (dontShowChk.IsChecked == true);
                SaveConfig();
                wingetOverlay.Visibility = Visibility.Collapsed;
                if (autoCheckOnStart) await UpdateAll(false);
            }));
            sp.Children.Add(btns);
            box.Child = sp;
            wingetOverlay.Children.Add(box);
            root.Children.Add(wingetOverlay);
        }

        async Task InstallWingetAsync() {
            await Task.Run(() => {
                string tmpDir = Path.Combine(dir, "_winget_setup");
                try {
                    Status("Загрузка официального компонента winget...", Color.FromRgb(255, 213, 79));
                    if (Directory.Exists(tmpDir)) Directory.Delete(tmpDir, true);
                    Directory.CreateDirectory(tmpDir);

                    string hGhRef = "github" + ".com";
                    string hGhApi = "api." + "github" + ".com";
                    string ghRef = new UriBuilder("https", hGhRef, 443, "").Uri.ToString();
                    string ghApi = new UriBuilder("https", hGhApi, 443, "repos/microsoft/winget-cli/releases/latest").Uri.ToString();
                    string json = HttpGetString(ghApi, ghRef);

                    Match mBundle = Regex.Match(json, "\"browser_download_url\"\\s*:\\s*\"([^\"]+\\.msixbundle)\"", RegexOptions.IgnoreCase);
                    if (!mBundle.Success) {
                        Status("Не удалось получить ссылку на winget.", Color.FromRgb(255, 82, 82));
                        return;
                    }
                    string bundleUrl = mBundle.Groups[1].Value;
                    string bundlePath = Path.Combine(tmpDir, "winget.msixbundle");
                    HttpDownloadFile(bundleUrl, ghRef, bundlePath);

                    Match mDeps = Regex.Match(json, "\"browser_download_url\"\\s*:\\s*\"([^\"]+Dependencies\\.zip)\"", RegexOptions.IgnoreCase);
                    List<string> depPaths = new List<string>();
                    if (mDeps.Success) {
                        string depsZip = Path.Combine(tmpDir, "deps.zip");
                        HttpDownloadFile(mDeps.Groups[1].Value, ghRef, depsZip);
                        if (File.Exists(depsZip) && new FileInfo(depsZip).Length > 100000) {
                            string depsDir = Path.Combine(tmpDir, "deps");
                            ZipFile.ExtractToDirectory(depsZip, depsDir);
                            string arch = Environment.Is64BitOperatingSystem ? "x64" : "x86";
                            depPaths.AddRange(Directory.GetFiles(depsDir, "*.appx", SearchOption.AllDirectories)
                                .Where(f => f.IndexOf(arch, StringComparison.OrdinalIgnoreCase) >= 0));
                        }
                    }

                    Status("Установка winget в систему...", Color.FromRgb(255, 213, 79));
                    string depArg = depPaths.Count > 0
                        ? (" -DependencyPath " + string.Join(",", depPaths.Select(p => "'" + p.Replace("'", "''") + "'")))
                        : "";
                    string psCmd = "Add-AppxPackage -Path '" + bundlePath.Replace("'", "''") + "'" + depArg;
                    ProcessStartInfo psi = new ProcessStartInfo("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -Command \"" + psCmd + "\"") {
                        UseShellExecute = false,
                        CreateNoWindow = true
                    };
                    using (Process p = Process.Start(psi)) {
                        p.WaitForExit(180000);
                    }

                    if (IsWingetInstalled()) {
                        Status("Winget успешно установлен!", Color.FromRgb(105, 240, 174), true);
                    } else {
                        Status("Не удалось автоматически установить winget.", Color.FromRgb(255, 167, 38));
                    }
                } catch (Exception ex) {
                    Status("Ошибка установки winget: " + ex.Message, Color.FromRgb(255, 82, 82));
                } finally {
                    try { if (Directory.Exists(tmpDir)) Directory.Delete(tmpDir, true); } catch { }
                }
            });
        }

        void GetViaWingetCli(string name, string pat, string packageId, bool force) {
            string td = Path.Combine(dir, name);
            if (!force && Find(pat) != null) return;
            if (!IsWingetInstalled()) return;
            Status("Загрузка " + name + " через Winget...", Color.FromRgb(255, 213, 79));
            string tmp = td + "_tmp";
            try {
                if (Directory.Exists(tmp)) Directory.Delete(tmp, true);
                Directory.CreateDirectory(tmp);
                ProcessStartInfo psi = new ProcessStartInfo("winget", "download --id " + packageId + " -e --source winget --skip-license -d \"" + tmp + "\" --accept-source-agreements --accept-package-agreements") {
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                using (Process p = Process.Start(psi)) {
                    p.WaitForExit(900000);
                }
                foreach (string z in Directory.GetFiles(tmp, "*.zip", SearchOption.AllDirectories)) {
                    try { ZipFile.ExtractToDirectory(z, tmp); File.Delete(z); } catch { }
                }
                string anyExe = Directory.GetFiles(tmp, "*.exe", SearchOption.AllDirectories)
                    .OrderByDescending(f => new FileInfo(f).Length)
                    .FirstOrDefault(f => new FileInfo(f).Length > 1000000);
                if (anyExe != null) {
                    if (Directory.Exists(td)) Directory.Delete(td, true);
                    Directory.Move(tmp, td);
                    if (Find(pat) == null) {
                        string movedExe = Directory.GetFiles(td, "*.exe", SearchOption.AllDirectories)
                            .OrderByDescending(f => new FileInfo(f).Length).FirstOrDefault();
                        if (movedExe != null) {
                            string fallbackName = pat.Replace("*", "");
                            if (!fallbackName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) fallbackName += ".exe";
                            File.Move(movedExe, Path.Combine(td, fallbackName));
                        }
                    }
                }
            } catch (Exception ex) {
                Status("Ошибка " + name + ": " + ex.Message, Color.FromRgb(255, 82, 82));
            } finally {
                try { if (Directory.Exists(tmp)) Directory.Delete(tmp, true); } catch { }
            }
        }
// === ЧАСТЬ 18 из 20 (КОНЕЦ) ===
// === ЧАСТЬ 19 из 20 (НАЧАЛО) ===
        bool GetFromCustomUrl(string appName, string folderName, string targetPat, string url, bool force) {
            string td = Path.Combine(dir, folderName);
            if (!force && !string.IsNullOrWhiteSpace(targetPat) && Find(targetPat) != null) return true;
            Status("Загрузка " + appName + "...", Color.FromRgb(255, 213, 79));
            try {
                if (Directory.Exists(td)) Directory.Delete(td, true);
                Directory.CreateDirectory(td);
                string tmpFile = Path.Combine(td, "download.tmp");
                HttpDownloadFile(url, "https://" + new Uri(url).Host + "/", tmpFile);
                bool isZip;
                if (!IsValidBinary(tmpFile, out isZip)) {
                    if (File.Exists(tmpFile)) File.Delete(tmpFile);
                    return false;
                }
                if (isZip) {
                    ZipFile.ExtractToDirectory(tmpFile, td);
                    File.Delete(tmpFile);
                } else {
                    string exeName = Path.GetFileName(new Uri(url).LocalPath);
                    if (string.IsNullOrEmpty(exeName) || !exeName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) exeName = folderName + ".exe";
                    string finalExe = Path.Combine(td, exeName);
                    File.Move(tmpFile, finalExe);
                    BtnConfig match = btnConfigs.FirstOrDefault(x => x.Name == appName);
                    if (match != null && (string.IsNullOrWhiteSpace(match.Target) || !Path.IsPathRooted(match.Target))) {
                        match.Target = exeName;
                        SaveButtonsConfig();
                    }
                }
                return true;
            } catch (Exception ex) {
                Status("Ошибка " + appName + ": " + ex.Message, Color.FromRgb(255, 82, 82));
                return false;
            }
        }
// === ЧАСТЬ 19 из 20 (КОНЕЦ) ===
// === ЧАСТЬ 20 из 20 (НАЧАЛО) ===
        void GetGit(string name, string pat, string repo, bool force) {
            string td = Path.Combine(dir, name);
            if (!force && Find(pat) != null) return;
            Status("Загрузка " + name + "...", Color.FromRgb(255, 213, 79));
            string tmp = td + "_tmp";
            try {
                if (Directory.Exists(tmp)) Directory.Delete(tmp, true);
                Directory.CreateDirectory(tmp);
                string hGhRef = "github" + ".com";
                string hGhApi = "api." + "github" + ".com";
                string ghRef = new UriBuilder("https", hGhRef, 443, "").Uri.ToString();
                string ghApi = new UriBuilder("https", hGhApi, 443, "repos/" + repo + "/releases/latest").Uri.ToString();
                string j = HttpGetString(ghApi, ghRef);
                MatchCollection matches = Regex.Matches(j, "\"browser_download_url\"\\s*:\\s*\"([^\"]+\\.zip)\"");
                string url = null;
                foreach (Match m in matches) {
                    string u = m.Groups.OfType<Group>().ElementAt(1).Value;
                    if (!u.Contains("Shizuku") && !u.Contains("KureiKei") && !u.Contains("Aoi")) { url = u; break; }
                }
                if (url == null && matches.Count > 0) url = matches.OfType<Match>().First().Groups.OfType<Group>().ElementAt(1).Value;

                if (url == null) {
                    string relPage = new UriBuilder("https", hGhRef, 443, repo + "/releases/latest").Uri.ToString();
                    string html = HttpGetString(relPage, ghRef);
                    MatchCollection htmlMatches = Regex.Matches(html, "href=[\"'](/[^\"']+/releases/download/[^\"']+\\.zip)[\"']", RegexOptions.IgnoreCase);
                    foreach (Match hm in htmlMatches) {
                        string u = "https://" + hGhRef + hm.Groups[1].Value;
                        if (!u.Contains("Shizuku") && !u.Contains("KureiKei") && !u.Contains("Aoi")) { url = u; break; }
                    }
                    if (url == null && htmlMatches.Count > 0) url = "https://" + hGhRef + htmlMatches[0].Groups[1].Value;
                }

                if (url != null) {
                    string zp = Path.Combine(tmp, "r.zip");
                    HttpDownloadFile(url, ghRef, zp);
                    bool isZip;
                    if (IsValidBinary(zp, out isZip) && isZip) {
                        ZipFile.ExtractToDirectory(zp, tmp);
                        File.Delete(zp);
                        if (Directory.Exists(td)) Directory.Delete(td, true);
                        Directory.Move(tmp, td);
                    }
                }
            } catch (Exception ex) {
                Status("Ошибка " + name + ": " + ex.Message, Color.FromRgb(255, 82, 82));
            } finally {
                try { if (Directory.Exists(tmp)) Directory.Delete(tmp, true); } catch { }
            }
        }

        void GetDirectBinary(string name, string pat, string url, string referer, string outExe, bool force) {
            string td = Path.Combine(dir, name);
            if (!force && Find(pat) != null) return;
            Status("Загрузка " + name + "...", Color.FromRgb(255, 213, 79));
            string tmp = td + "_tmp";
            try {
                if (Directory.Exists(tmp)) Directory.Delete(tmp, true);
                Directory.CreateDirectory(tmp);
                string dest = Path.Combine(tmp, outExe);
                HttpDownloadFile(url, referer, dest);
                bool isZip;
                if (IsValidBinary(dest, out isZip)) {
                    if (isZip) {
                        ZipFile.ExtractToDirectory(dest, tmp);
                        File.Delete(dest);
                    }
                    if (Directory.Exists(td)) Directory.Delete(td, true);
                    Directory.Move(tmp, td);
                }
            } catch (Exception ex) {
                Status("Ошибка " + name + ": " + ex.Message, Color.FromRgb(255, 82, 82));
            } finally {
                try { if (Directory.Exists(tmp)) Directory.Delete(tmp, true); } catch { }
            }
        }
    }
}
// === ЧАСТЬ 20 из 20 (КОНЕЦ) ===