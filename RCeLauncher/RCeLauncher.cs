// === ЧАСТЬ 1 из 25 (НАЧАЛО) ===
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
// === ЧАСТЬ 1 из 25 (КОНЕЦ) ===
// === ЧАСТЬ 2 из 25 (НАЧАЛО) ===
    public class MainWindow : Window {
        string dir = AppDomain.CurrentDomain.BaseDirectory;
        string codeDir, confDir, pngDir, proDir;
        string cfgPath, btnsPath;
        FontFamily gostFont = new FontFamily("GOST Type BU, GOST type B, Segoe UI");
        Color accentColor = Color.FromRgb(186, 134, 255);
        Image bgBack, bgFront; BitmapImage defBg; MediaElement bgVideo; TranslateTransform tr;
        Rectangle darkLayer;
        TextBlock st, launchTitle, launchSub, hintTitle, hintDesc; Border hintBox; TranslateTransform hintSlide;
        StackPanel errorPanel;
        Ellipse launchRing;
        MediaPlayer mp; Grid splashOverlay, launchOverlay, settingsOverlay, btnEditOverlay, confirmOverlay, wingetOverlay, selectOverlay;
        Canvas fxLayer; StackPanel menuPanel;
        Border btnDlAll, btnUpdAll, btnSelApps, btnSettings, btnExit;
        double parallaxPower = 26, musicVol = 0.45, bgDim = 0.25;
        bool autoCheckOnStart = false, showSplash = true, musicEnabled = true, hideWingetPrompt = false, isEnglish = false;
        string customMusicPath = "";
        List<string> customMainBgs = new List<string>();
        int activeMainBgIdx = 0;

        string Tr(string ru, string en) { return isEnglish ? en : ru; }

        List<BtnConfig> btnConfigs = new List<BtnConfig>();
        List<Border> waveCards = new List<Border>();
        List<Border> accentBars = new List<Border>();
        double waveOriginIdx = -1, waveRadius = 0;
        Color[] palettePresets = { Color.FromRgb(186, 134, 255), Color.FromRgb(0, 185, 255), Color.FromRgb(0, 230, 118), Color.FromRgb(255, 145, 0) };
        BtnConfig editingBtn = null;
        bool isNewBtnMode = false;

        void EnsureHiddenDirs() {
            codeDir = Path.Combine(dir, "1Code");
            confDir = Path.Combine(dir, "RCLconf");
            pngDir = Path.Combine(dir, "RCLpng");
            proDir = Path.Combine(dir, "RCLpro");
            foreach (string d in new[] { codeDir, confDir, pngDir, proDir }) {
                if (!Directory.Exists(d)) Directory.CreateDirectory(d);
                try { File.SetAttributes(d, FileAttributes.Hidden); } catch { }
            }
        }

        [STAThread]
        public static void Main() {
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls12;
            new Application().Run(new MainWindow());
        }
// === ЧАСТЬ 2 из 25 (КОНЕЦ) ===
// =// === ЧАСТЬ 3 из 25 (НАЧАЛО) ===
        public MainWindow() {
            EnsureHiddenDirs();
            cfgPath = Path.Combine(confDir, "config.ini");
            btnsPath = Path.Combine(confDir, "buttons.ini");
            LoadConfig();
            LoadButtonsConfig();

            Title = "RCeLauncher"; Width = 960; Height = 580;
            FontFamily = gostFont; FontWeight = FontWeights.ExtraBold;
            WindowStartupLocation = WindowStartupLocation.CenterScreen; ResizeMode = ResizeMode.CanMinimize;
            Background = new RadialGradientBrush(Color.FromRgb(26, 20, 44), Color.FromRgb(9, 7, 16));
            Grid root = new Grid { ClipToBounds = true }; Content = root;

            tr = new TranslateTransform();
            defBg = ResolveMainBg();
            bgBack = new Image { Source = defBg, Stretch = Stretch.UniformToFill, Width = 1000, Height = 620, Margin = new Thickness(-20), RenderTransform = tr };
            bgFront = new Image { Source = defBg, Stretch = Stretch.UniformToFill, Width = 1000, Height = 620, Margin = new Thickness(-20), RenderTransform = tr, Opacity = 1 };
            RenderOptions.SetBitmapScalingMode(bgBack, BitmapScalingMode.HighQuality);
            RenderOptions.SetBitmapScalingMode(bgFront, BitmapScalingMode.HighQuality);
            root.Children.Add(bgBack);
            root.Children.Add(bgFront);

            string vid = Path.Combine(pngDir, "bg.mp4");
            if (File.Exists(vid)) {
                bgVideo = new MediaElement { Source = new Uri(vid), LoadedBehavior = MediaState.Manual, UnloadedBehavior = MediaState.Manual, Stretch = Stretch.UniformToFill, Width = 1000, Height = 620, Margin = new Thickness(-20), RenderTransform = tr, IsMuted = true };
                bgVideo.MediaEnded += (s, e) => { bgVideo.Position = TimeSpan.Zero; bgVideo.Play(); };
                root.Children.Add(bgVideo);
                if (activeMainBgIdx == 0) bgVideo.Play(); else bgVideo.Opacity = 0;
            }

            darkLayer = new Rectangle { Fill = Brushes.Black, Opacity = bgDim, IsHitTestVisible = false };
            root.Children.Add(darkLayer);

            Rectangle vignette = new Rectangle {
                Width = 530, HorizontalAlignment = HorizontalAlignment.Right,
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
                Width = 460, Height = 468,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 22, 26, 0),
                VerticalScrollBarVisibility = ScrollBarVisibility.Hidden
            };
            menuPanel = new StackPanel { Width = 440, HorizontalAlignment = HorizontalAlignment.Right };
            menuScroll.Content = menuPanel;
            RebuildMenuButtons();
            root.Children.Add(menuScroll);
// === ЧАСТЬ 3 из 25 (КОНЕЦ) ===
// === ЧАСТЬ 4 из 25 (НАЧАЛО) ===
            hintSlide = new TranslateTransform(-360, 0);
            hintBox = new Border { Width = 410, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 68), Padding = new Thickness(24, 12, 18, 12), CornerRadius = new CornerRadius(0, 10, 10, 0), Background = new SolidColorBrush(Color.FromArgb(210, 14, 12, 24)), BorderBrush = new SolidColorBrush(accentColor), BorderThickness = new Thickness(0, 1.5, 1.5, 1.5), Opacity = 0, RenderTransform = hintSlide, IsHitTestVisible = false };
            StackPanel hintStack = new StackPanel();
            hintTitle = new TextBlock { Text = "", FontFamily = gostFont, FontSize = 17, FontWeight = FontWeights.ExtraBold, Foreground = new SolidColorBrush(accentColor), Margin = new Thickness(0, 0, 0, 4) };
            hintDesc = new TextBlock { Text = "", FontFamily = gostFont, FontSize = 14.5, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(235, 230, 245)), TextWrapping = TextWrapping.Wrap };
            hintStack.Children.Add(hintTitle); hintStack.Children.Add(hintDesc); hintBox.Child = hintStack;
            root.Children.Add(hintBox);

            errorPanel = new StackPanel {
                Orientation = Orientation.Vertical,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(28, 24, 0, 0),
                MaxWidth = 440
            };
            root.Children.Add(errorPanel);

            st = new TextBlock {
                Text = "", FontFamily = gostFont, FontSize = 16.5, FontWeight = FontWeights.ExtraBold,
                Foreground = new SolidColorBrush(accentColor),
                HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(28, 0, 0, 24), MaxWidth = 440, TextWrapping = TextWrapping.Wrap
            };
            root.Children.Add(st);

            StackPanel bottomRight = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 26, 20) };
            btnDlAll = (Border)CreateUnifiedBottomButton(Tr("СКАЧАТЬ", "DOWNLOAD"), 88, async () => await UpdateAll(false));
            btnUpdAll = (Border)CreateUnifiedBottomButton(Tr("ОБНОВИТЬ", "UPDATE"), 92, async () => await UpdateAll(true));
            btnSelApps = (Border)CreateUnifiedBottomButton(Tr("ВЫБОР", "SELECT"), 74, () => { BuildSelectAppsOverlay(root); selectOverlay.Visibility = Visibility.Visible; });
            btnSettings = (Border)CreateUnifiedBottomButton(Tr("НАСТРОЙКИ", "SETTINGS"), 98, () => { BuildSettingsOverlay(root); settingsOverlay.Visibility = Visibility.Visible; });
            btnExit = (Border)CreateUnifiedBottomButton(Tr("ВЫХОД", "EXIT"), 68, () => Application.Current.Shutdown());

            bottomRight.Children.Add(btnDlAll);
            bottomRight.Children.Add(new Border { Width = 5 });
            bottomRight.Children.Add(btnUpdAll);
            bottomRight.Children.Add(new Border { Width = 5 });
            bottomRight.Children.Add(btnSelApps);
            bottomRight.Children.Add(new Border { Width = 5 });
            bottomRight.Children.Add(btnSettings);
            bottomRight.Children.Add(new Border { Width = 5 });
            bottomRight.Children.Add(btnExit);
            root.Children.Add(bottomRight);

            BuildSettingsOverlay(root);
            BuildSelectAppsOverlay(root);
            BuildButtonEditorOverlay(root);
            BuildConfirmOverlay(root);
            BuildWingetOverlay(root);
            StartWaveTimer();

            launchOverlay = new Grid { Background = new SolidColorBrush(Color.FromArgb(238, 8, 6, 14)), Visibility = Visibility.Collapsed };
            StackPanel lBox = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            launchTitle = new TextBlock { Text = Tr("Запуск", "Launching"), FontFamily = gostFont, FontSize = 34, FontWeight = FontWeights.ExtraBold, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 8) };
            launchSub = new TextBlock { Text = Tr("Ожидание появления окна программы...", "Waiting for program window..."), FontFamily = gostFont, FontSize = 15, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(185, 190, 210)), HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 24) };
            lBox.Children.Add(launchTitle);
            lBox.Children.Add(launchSub);
            launchRing = CreateSpinner(58, accentColor);
            lBox.Children.Add(launchRing);
            launchOverlay.Children.Add(lBox);
            root.Children.Add(launchOverlay);

            fxLayer = new Canvas { IsHitTestVisible = false, ClipToBounds = true };
            root.Children.Add(fxLayer);

            InitMusicPlayer();

            Loaded += async (s, e) => {
                CleanupWaitFolders();
                EnsureShortcutsAndHideExe();

                if (showSplash) {
                    BuildHexSplashScreen(root);
                    Task splashHideTask = Task.Run(async () => {
                        await Task.Delay(4200);
                        Dispatcher.Invoke(() => {
                            if (splashOverlay != null && splashOverlay.Visibility == Visibility.Visible) {
                                DoubleAnimation fadeOut = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(700));
                                fadeOut.Completed += (s2, e2) => splashOverlay.Visibility = Visibility.Collapsed;
                                splashOverlay.BeginAnimation(OpacityProperty, fadeOut);
                            }
                        });
                    });
                }

                await DownloadPngAssetsAsync();

                defBg = ResolveMainBg();
                if (defBg != null) {
                    bgBack.Source = defBg;
                    bgFront.Source = defBg;
                }
                if (bgVideo == null && File.Exists(Path.Combine(pngDir, "bg.mp4"))) {
                    bgVideo = new MediaElement { Source = new Uri(Path.Combine(pngDir, "bg.mp4")), LoadedBehavior = MediaState.Manual, UnloadedBehavior = MediaState.Manual, Stretch = Stretch.UniformToFill, Width = 1000, Height = 620, Margin = new Thickness(-20), RenderTransform = tr, IsMuted = true };
                    bgVideo.MediaEnded += (s2, e2) => { bgVideo.Position = TimeSpan.Zero; bgVideo.Play(); };
                    root.Children.Insert(2, bgVideo);
                    if (activeMainBgIdx == 0) bgVideo.Play(); else bgVideo.Opacity = 0;
                }
                InitMusicPlayer();
                RebuildMenuButtons();

                bool hasWinget = await Task.Run(() => IsWingetInstalled());
                if (!hasWinget && !hideWingetPrompt) {
                    wingetOverlay.Visibility = Visibility.Visible;
                } else if (autoCheckOnStart) {
                    await UpdateAll(false);
                }
            };
        }
// === ЧАСТЬ 4 из 25 (КОНЕЦ) ===
// === ЧАСТЬ 5 из 25 (НАЧАЛО) ===
        void InitMusicPlayer() {
            try {
                if (mp != null) { mp.Stop(); mp.Close(); mp = null; }
                string snd = (!string.IsNullOrEmpty(customMusicPath) && File.Exists(customMusicPath))
                    ? customMusicPath
                    : Directory.GetFiles(pngDir, "*.mp3").Concat(Directory.GetFiles(pngDir, "*.wav"))
                        .Concat(Directory.GetFiles(dir, "*.mp3")).Concat(Directory.GetFiles(dir, "*.wav")).FirstOrDefault();
                if (snd != null) {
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
                    else if (k == "lang") isEnglish = (v == "en");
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
                EnsureHiddenDirs();
                if (File.Exists(cfgPath)) File.SetAttributes(cfgPath, FileAttributes.Normal);
                string data = string.Join("\n", new[] {
                    "auto=" + (autoCheckOnStart ? "1" : "0"),
                    "splash=" + (showSplash ? "1" : "0"),
                    "music=" + (musicEnabled ? "1" : "0"),
                    "hide_winget=" + (hideWingetPrompt ? "1" : "0"),
                    "lang=" + (isEnglish ? "en" : "ru"),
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

        void RefreshBottomButtonsLanguage() {
            if (btnDlAll != null && btnDlAll.Child is TextBlock) ((TextBlock)btnDlAll.Child).Text = Tr("СКАЧАТЬ", "DOWNLOAD");
            if (btnUpdAll != null && btnUpdAll.Child is TextBlock) ((TextBlock)btnUpdAll.Child).Text = Tr("ОБНОВИТЬ", "UPDATE");
            if (btnSelApps != null && btnSelApps.Child is TextBlock) ((TextBlock)btnSelApps.Child).Text = Tr("ВЫБОР", "SELECT");
            if (btnSettings != null && btnSettings.Child is TextBlock) ((TextBlock)btnSettings.Child).Text = Tr("НАСТРОЙКИ", "SETTINGS");
            if (btnExit != null && btnExit.Child is TextBlock) ((TextBlock)btnExit.Child).Text = Tr("ВЫХОД", "EXIT");
        }

        void ResetEverythingToDefault() {
            autoCheckOnStart = false; showSplash = true; musicEnabled = true; hideWingetPrompt = false; isEnglish = false;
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
            RefreshBottomButtonsLanguage();
            RebuildMenuButtons();
            ApplyAccentTheme(accentColor);
            Status(Tr("Все настройки и кнопки сброшены по умолчанию!", "All settings and buttons reset to default!"), Color.FromRgb(105, 240, 174), true);
        }
// === ЧАСТЬ 5 из 25 (КОНЕЦ) ===
// === ЧАСТЬ 6 из 25 (НАЧАЛО) ===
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
// === ЧАСТЬ 6 из 25 (КОНЕЦ) ===
// === ЧАСТЬ 7 из 25 (НАЧАЛО) ===
        void BuildSettingsOverlay(Grid root) {
            if (settingsOverlay != null) root.Children.Remove(settingsOverlay);
            settingsOverlay = new Grid { Background = new SolidColorBrush(Color.FromArgb(235, 10, 8, 18)), Visibility = Visibility.Collapsed };
            Border panel = new Border { Width = 540, MaxHeight = 530, Padding = new Thickness(24, 18, 24, 18), CornerRadius = new CornerRadius(12), Background = new SolidColorBrush(Color.FromArgb(245, 18, 15, 30)), BorderBrush = new SolidColorBrush(Color.FromArgb(120, 255, 255, 255)), BorderThickness = new Thickness(1), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            ScrollViewer sv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            StackPanel box = new StackPanel();
            sv.Content = box;
            panel.Child = sv;

            box.Children.Add(new TextBlock { Text = Tr("НАСТРОЙКИ ЛАУНЧЕРА", "LAUNCHER SETTINGS"), FontFamily = gostFont, FontSize = 22, FontWeight = FontWeights.ExtraBold, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 12) });

            DockPanel langRow = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
            Button langBtn = new Button {
                Content = isEnglish ? "ENGLISH (EN)" : "РУССКИЙ (RU)",
                FontFamily = gostFont, FontSize = 13.5, FontWeight = FontWeights.ExtraBold,
                Padding = new Thickness(14, 4, 14, 4),
                Background = new SolidColorBrush(accentColor), Foreground = Brushes.White,
                BorderBrush = Brushes.White, BorderThickness = new Thickness(1), Cursor = Cursors.Hand
            };
            DockPanel.SetDock(langBtn, Dock.Right);
            langBtn.Click += (s, e) => {
                isEnglish = !isEnglish;
                SaveConfig();
                RefreshBottomButtonsLanguage();
                RebuildMenuButtons();
                BuildWingetOverlay(root);
                BuildSettingsOverlay(root);
                settingsOverlay.Visibility = Visibility.Visible;
            };
            langRow.Children.Add(langBtn);
            langRow.Children.Add(new TextBlock { Text = Tr("Язык интерфейса / Language:", "Interface Language / Язык:"), FontFamily = gostFont, FontSize = 15, FontWeight = FontWeights.ExtraBold, Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center });
            box.Children.Add(langRow);

            AddToggleRow(box, Tr("Автообновление при старте", "Auto-check on startup"), autoCheckOnStart, val => { autoCheckOnStart = val; SaveConfig(); });
            AddToggleRow(box, Tr("Заставка при запуске", "Startup splash screen"), showSplash, val => { showSplash = val; SaveConfig(); });
            AddToggleRow(box, Tr("Фоновая музыка", "Background music"), musicEnabled, val => {
                musicEnabled = val;
                if (mp != null) {
                    if (musicEnabled) { mp.Volume = musicVol; mp.Play(); }
                    else { mp.Pause(); }
                }
                SaveConfig();
            });

            DockPanel musicRow = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
            Button pickMusicBtn = new Button { Content = Tr("ВЫБРАТЬ ТРЕК...", "CHOOSE TRACK..."), FontFamily = gostFont, FontSize = 13, FontWeight = FontWeights.ExtraBold, Padding = new Thickness(10, 4, 10, 4), Background = new SolidColorBrush(Color.FromRgb(35, 32, 54)), Foreground = Brushes.White, BorderBrush = new SolidColorBrush(accentColor), Cursor = Cursors.Hand };
            DockPanel.SetDock(pickMusicBtn, Dock.Right);
            string trackName = string.IsNullOrEmpty(customMusicPath) ? Tr("Базовый трек из RCLpng", "Default track from RCLpng") : Path.GetFileName(customMusicPath);
            TextBlock trackLbl = new TextBlock { Text = Tr("Трек: ", "Track: ") + trackName, FontFamily = gostFont, FontSize = 14, Foreground = new SolidColorBrush(Color.FromRgb(200, 195, 220)), VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
            pickMusicBtn.Click += (s, e) => {
                OpenFileDialog dlg = new OpenFileDialog { Title = Tr("Выберите аудиофайл (.mp3 или .wav)", "Select audio file (.mp3 or .wav)"), Filter = "Audio (*.mp3;*.wav)|*.mp3;*.wav|All files (*.*)|*.*" };
                if (dlg.ShowDialog() == true) {
                    customMusicPath = dlg.FileName;
                    trackLbl.Text = Tr("Трек: ", "Track: ") + Path.GetFileName(customMusicPath);
                    InitMusicPlayer();
                    SaveConfig();
                }
            };
            musicRow.Children.Add(pickMusicBtn);
            musicRow.Children.Add(trackLbl);
            box.Children.Add(musicRow);

            TextBlock volLbl = new TextBlock { Text = Tr("Громкость музыки: ", "Music volume: ") + (int)(musicVol * 100) + "%", FontFamily = gostFont, FontSize = 14.5, FontWeight = FontWeights.ExtraBold, Foreground = Brushes.White, Margin = new Thickness(0, 2, 0, 4) };
            Slider volSlider = new Slider { Minimum = 0, Maximum = 100, Value = musicVol * 100, Margin = new Thickness(0, 0, 0, 10) };
            volSlider.ValueChanged += (s, e) => {
                musicVol = volSlider.Value / 100.0;
                volLbl.Text = Tr("Громкость музыки: ", "Music volume: ") + (int)volSlider.Value + "%";
                if (mp != null && musicEnabled) mp.Volume = musicVol;
                SaveConfig();
            };
            box.Children.Add(volLbl); box.Children.Add(volSlider);

            double parPct = Math.Min(100, Math.Round((parallaxPower / 35.0) * 100.0));
            TextBlock parLbl = new TextBlock { Text = Tr("Движение фона за мышкой: ", "Background parallax: ") + (int)parPct + "%", FontFamily = gostFont, FontSize = 14.5, FontWeight = FontWeights.ExtraBold, Foreground = Brushes.White, Margin = new Thickness(0, 2, 0, 4) };
            Slider parSlider = new Slider { Minimum = 0, Maximum = 100, Value = parPct, Margin = new Thickness(0, 0, 0, 10) };
            parSlider.ValueChanged += (s, e) => {
                parallaxPower = (parSlider.Value / 100.0) * 35.0;
                parLbl.Text = Tr("Движение фона за мышкой: ", "Background parallax: ") + (int)parSlider.Value + "%";
                SaveConfig();
            };
            box.Children.Add(parLbl); box.Children.Add(parSlider);

            TextBlock dimLbl = new TextBlock { Text = Tr("Затемнение фона: ", "Background dim: ") + (int)(bgDim * 100) + "%", FontFamily = gostFont, FontSize = 14.5, FontWeight = FontWeights.ExtraBold, Foreground = Brushes.White, Margin = new Thickness(0, 2, 0, 4) };
            Slider dimSlider = new Slider { Minimum = 0, Maximum = 85, Value = bgDim * 100, Margin = new Thickness(0, 0, 0, 10) };
            dimSlider.ValueChanged += (s, e) => {
                bgDim = dimSlider.Value / 100.0;
                darkLayer.Opacity = bgDim;
                dimLbl.Text = Tr("Затемнение фона: ", "Background dim: ") + (int)dimSlider.Value + "%";
                SaveConfig();
            };
            box.Children.Add(dimLbl); box.Children.Add(dimSlider);
// === ЧАСТЬ 7 из 25 (КОНЕЦ) ===
// === ЧАСТЬ 8 из 25 (НАЧАЛО) ===
            box.Children.Add(new TextBlock { Text = Tr("Главный фон (1 базовый + до 3 своих):", "Main background (1 default + up to 3 custom):"), FontFamily = gostFont, FontSize = 14.5, FontWeight = FontWeights.ExtraBold, Foreground = Brushes.White, Margin = new Thickness(0, 2, 0, 6) });
            StackPanel bgSlotsRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 12) };
            for (int i = 0; i < 4; i++) {
                int slotIdx = i;
                bool isBase = (slotIdx == 0);
                bool hasCustom = (!isBase && slotIdx <= customMainBgs.Count);
                string label = isBase ? Tr("БАЗОВЫЙ", "DEFAULT") : (hasCustom ? Tr("СВОЙ #", "CUSTOM #") + slotIdx : Tr("ПУСТО", "EMPTY"));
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
            Button addMainBgBtn = new Button { Content = Tr("+ ФОН", "+ BG"), FontFamily = gostFont, FontSize = 12.5, FontWeight = FontWeights.ExtraBold, Padding = new Thickness(10, 4, 10, 4), Margin = new Thickness(6, 0, 0, 0), Background = new SolidColorBrush(Color.FromRgb(42, 38, 65)), Foreground = Brushes.White, BorderBrush = new SolidColorBrush(accentColor), Cursor = Cursors.Hand };
            addMainBgBtn.Click += (s, e) => {
                OpenFileDialog dlg = new OpenFileDialog { Title = Tr("Выберите изображение для главного фона", "Select main background image"), Filter = "Images (*.png;*.jpg;*.jpeg)|*.png;*.jpg;*.jpeg" };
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

            box.Children.Add(new TextBlock { Text = Tr("Цвет акцента (2 клика по квадрату — свой RGB):", "Accent color (double-click swatch for custom RGB):"), FontFamily = gostFont, FontSize = 14.5, FontWeight = FontWeights.ExtraBold, Foreground = Brushes.White, Margin = new Thickness(0, 2, 0, 6) });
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
                        rgbEditor.Children.Add(new TextBlock { Text = Tr("Настройка цвета слота #", "Slot #") + (idxCopy + 1) + " (R / G / B):", FontFamily = gostFont, FontSize = 13, Foreground = Brushes.White, Margin = new Thickness(8, 6, 8, 2) });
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
            rowBtns.Children.Add(CreateUnifiedBottomButton(Tr("ПАПКА ФАЙЛОВ", "FILES FOLDER"), 145, () => Process.Start("explorer.exe", dir)));
            rowBtns.Children.Add(new Border { Width = 10 });
            rowBtns.Children.Add(CreateUnifiedBottomButton(Tr("ПО УМОЛЧАНИЮ", "RESET DEFAULT"), 155, () => { BuildConfirmOverlay(root); confirmOverlay.Visibility = Visibility.Visible; }));
            rowBtns.Children.Add(new Border { Width = 10 });
            rowBtns.Children.Add(CreateUnifiedBottomButton(Tr("ГОТОВО", "DONE"), 130, () => settingsOverlay.Visibility = Visibility.Collapsed));
            box.Children.Add(rowBtns);

            settingsOverlay.Children.Add(panel);
            root.Children.Add(settingsOverlay);
        }

        void BuildConfirmOverlay(Grid root) {
            if (confirmOverlay != null) root.Children.Remove(confirmOverlay);
            confirmOverlay = new Grid { Background = new SolidColorBrush(Color.FromArgb(242, 8, 6, 15)), Visibility = Visibility.Collapsed };
            Border box = new Border { Width = 420, Padding = new Thickness(26, 22, 26, 22), CornerRadius = new CornerRadius(12), Background = new SolidColorBrush(Color.FromArgb(250, 20, 17, 34)), BorderBrush = new SolidColorBrush(accentColor), BorderThickness = new Thickness(1.5), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = Tr("ВЫ УВЕРЕНЫ?", "ARE YOU SURE?"), FontFamily = gostFont, FontSize = 24, FontWeight = FontWeights.ExtraBold, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 10) });
            sp.Children.Add(new TextBlock { Text = Tr("Все настройки, цвета, фоны, музыка и добавленные кнопки вернутся к исходным значениям по умолчанию.", "All settings, colors, backgrounds, music, and custom buttons will be reset to default values."), FontFamily = gostFont, FontSize = 14.5, Foreground = new SolidColorBrush(Color.FromRgb(215, 210, 235)), TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 0, 0, 20) });

            StackPanel btns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
            btns.Children.Add(CreateUnifiedBottomButton(Tr("ДА", "YES"), 130, () => {
                confirmOverlay.Visibility = Visibility.Collapsed;
                settingsOverlay.Visibility = Visibility.Collapsed;
                ResetEverythingToDefault();
            }));
            btns.Children.Add(new Border { Width = 18 });
            btns.Children.Add(CreateUnifiedBottomButton(Tr("НЕТ", "NO"), 130, () => { confirmOverlay.Visibility = Visibility.Collapsed; }));
            sp.Children.Add(btns);
            box.Child = sp;
            confirmOverlay.Children.Add(box);
            root.Children.Add(confirmOverlay);
        }
// === ЧАСТЬ 8 из 25 (КОНЕЦ) ===
// === ЧАСТЬ 9 из 25 (НАЧАЛО) ===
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

            sp.Children.Add(new TextBlock { Text = isNewBtnMode ? Tr("НОВАЯ ПРОГРАММА / ИГРА", "NEW PROGRAM / GAME") : Tr("НАСТРОЙКА КНОПКИ: ", "BUTTON SETTINGS: ") + editingBtn.Name, FontFamily = gostFont, FontSize = 20, FontWeight = FontWeights.ExtraBold, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 10) });

            sp.Children.Add(new TextBlock { Text = Tr("Название кнопки:", "Button title:"), FontFamily = gostFont, FontSize = 14, Foreground = Brushes.White, Margin = new Thickness(0, 0, 0, 3) });
            TextBox nameBox = new TextBox { Text = editingBtn.Name, FontFamily = gostFont, FontSize = 15, Padding = new Thickness(6, 4, 6, 4), Margin = new Thickness(0, 0, 0, 8) };
            sp.Children.Add(nameBox);

            sp.Children.Add(new TextBlock { Text = Tr("Описание (подсказка слева):", "Description (left tooltip):"), FontFamily = gostFont, FontSize = 14, Foreground = Brushes.White, Margin = new Thickness(0, 0, 0, 3) });
            TextBox descBox = new TextBox { Text = editingBtn.Desc, FontFamily = gostFont, FontSize = 14, Padding = new Thickness(6, 4, 6, 4), Margin = new Thickness(0, 0, 0, 8) };
            sp.Children.Add(descBox);

            sp.Children.Add(new TextBlock { Text = Tr("Путь к .exe / .bat / игре (или имя файла после скачивания):", "Path to .exe / .bat / game (or filename after download):"), FontFamily = gostFont, FontSize = 14, Foreground = Brushes.White, Margin = new Thickness(0, 0, 0, 3) });
            DockPanel pathRow = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            Button browseBtn = new Button { Content = Tr("ОБЗОР...", "BROWSE..."), FontFamily = gostFont, FontSize = 13, FontWeight = FontWeights.ExtraBold, Padding = new Thickness(10, 4, 10, 4), Margin = new Thickness(6, 0, 0, 0), Background = new SolidColorBrush(Color.FromRgb(42, 38, 65)), Foreground = Brushes.White, Cursor = Cursors.Hand };
            DockPanel.SetDock(browseBtn, Dock.Right);
            TextBox pathBox = new TextBox { Text = editingBtn.Target, FontFamily = gostFont, FontSize = 13.5, Padding = new Thickness(6, 4, 6, 4) };
            browseBtn.Click += (s, e) => {
                OpenFileDialog dlg = new OpenFileDialog { Title = Tr("Выберите программу, игру или скрипт", "Select program, game or script"), Filter = "Executable (*.exe;*.bat;*.cmd;*.lnk)|*.exe;*.bat;*.cmd;*.lnk|All files (*.*)|*.*" };
                if (dlg.ShowDialog() == true) {
                    pathBox.Text = dlg.FileName;
                    if (string.IsNullOrWhiteSpace(nameBox.Text) || nameBox.Text == "НОВАЯ ИГРА" || nameBox.Text == "NEW GAME") {
                        nameBox.Text = Path.GetFileNameWithoutExtension(dlg.FileName).ToUpper();
                    }
                }
            };
            pathRow.Children.Add(browseBtn); pathRow.Children.Add(pathBox);
            sp.Children.Add(pathRow);

            AddToggleRow(sp, Tr("Автообновление / Скачивание этой кнопки", "Auto-update / Download this button"), editingBtn.AutoUpdate, val => { editingBtn.AutoUpdate = val; });

            sp.Children.Add(new TextBlock { Text = Tr("Ссылка на скачивание .exe или .zip (необязательно):", "Download URL .exe or .zip (optional):"), FontFamily = gostFont, FontSize = 14, Foreground = Brushes.White, Margin = new Thickness(0, 0, 0, 3) });
            string optPlaceholder = Tr("(необязательно)", "(optional)");
            TextBox urlBox = new TextBox { Text = editingBtn.DownloadUrl ?? "", FontFamily = gostFont, FontSize = 13.5, Padding = new Thickness(6, 4, 6, 4), Margin = new Thickness(0, 0, 0, 8) };
            if (string.IsNullOrEmpty(urlBox.Text)) { urlBox.Text = optPlaceholder; urlBox.Foreground = Brushes.Gray; }
            urlBox.GotFocus += (s, e) => { if (urlBox.Text == "(необязательно)" || urlBox.Text == "(optional)") { urlBox.Text = ""; urlBox.Foreground = Brushes.Black; } };
            urlBox.LostFocus += (s, e) => { if (string.IsNullOrWhiteSpace(urlBox.Text)) { urlBox.Text = optPlaceholder; urlBox.Foreground = Brushes.Gray; } };
            sp.Children.Add(urlBox);

            sp.Children.Add(new TextBlock { Text = Tr("Вид (стиль) кнопки:", "Button visual style:"), FontFamily = gostFont, FontSize = 14, Foreground = Brushes.White, Margin = new Thickness(0, 0, 0, 4) });
            StackPanel styleRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
            string[] styleNames = isEnglish ? new[] { "1. Classic", "2. Neon Border", "3. Gradient" } : new[] { "1. Классика", "2. Неон-рамка", "3. Градиент" };
            for (int stI = 0; stI < 3; stI++) {
                int sCopy = stI;
                bool active = (editingBtn.StyleIdx == sCopy);
                Border stBtn = new Border { Width = 145, Height = 28, CornerRadius = new CornerRadius(5), Margin = new Thickness(0, 0, 8, 0), Background = new SolidColorBrush(active ? accentColor : Color.FromRgb(32, 29, 48)), BorderBrush = Brushes.White, BorderThickness = new Thickness(1), Cursor = Cursors.Hand };
                stBtn.Child = new TextBlock { Text = styleNames.ElementAt(sCopy), FontFamily = gostFont, FontSize = 13, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
                stBtn.MouseLeftButtonUp += (s, e) => { editingBtn.StyleIdx = sCopy; OpenButtonEditor(editingBtn, isNewBtnMode); };
                styleRow.Children.Add(stBtn);
            }
            sp.Children.Add(styleRow);

            sp.Children.Add(new TextBlock { Text = Tr("Траектория шестиугольника при запуске:", "Launch hex trajectory:"), FontFamily = gostFont, FontSize = 14, Foreground = Brushes.White, Margin = new Thickness(0, 0, 0, 4) });
            StackPanel waveRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
            for (int wI = 0; wI <= 8; wI++) {
                int wCopy = wI;
                bool wAct = (editingBtn.WaveIdx == wCopy);
                Border wBtn = new Border { Width = (wCopy == 0 ? 58 : 42), Height = 26, CornerRadius = new CornerRadius(5), Margin = new Thickness(0, 0, 5, 0), Background = new SolidColorBrush(wAct ? accentColor : Color.FromRgb(32, 29, 48)), BorderBrush = Brushes.White, BorderThickness = new Thickness(0.8), Cursor = Cursors.Hand };
                wBtn.Child = new TextBlock { Text = (wCopy == 0 ? Tr("АВТО", "AUTO") : "#" + wCopy), FontFamily = gostFont, FontSize = 12.5, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
                wBtn.MouseLeftButtonUp += (s, e) => { editingBtn.WaveIdx = wCopy; OpenButtonEditor(editingBtn, isNewBtnMode); };
                waveRow.Children.Add(wBtn);
            }
            sp.Children.Add(waveRow);
// === ЧАСТЬ 9 из 25 (КОНЕЦ) ===
// === ЧАСТЬ 10 из 25 (НАЧАЛО) ===
            TextBlock hLbl = new TextBlock { Text = Tr("Размер (высота) кнопки: ", "Button height: ") + (int)editingBtn.Height + " px", FontFamily = gostFont, FontSize = 14, Foreground = Brushes.White, Margin = new Thickness(0, 0, 0, 4) };
            Slider hSlider = new Slider { Minimum = 30, Maximum = 65, Value = editingBtn.Height, Margin = new Thickness(0, 0, 0, 8) };
            hSlider.ValueChanged += (s, e) => { editingBtn.Height = Math.Round(hSlider.Value); hLbl.Text = Tr("Размер (высота) кнопки: ", "Button height: ") + (int)editingBtn.Height + " px"; };
            sp.Children.Add(hLbl); sp.Children.Add(hSlider);

            sp.Children.Add(new TextBlock { Text = Tr("Фон при наведении (1 базовый + до 3 своих):", "Hover background (1 default + up to 3 custom):"), FontFamily = gostFont, FontSize = 14, Foreground = Brushes.White, Margin = new Thickness(0, 0, 0, 4) });
            StackPanel btnBgRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
            for (int bI = 0; bI < 4; bI++) {
                int bCopy = bI; bool isBase = (bCopy == 0), hasC = (!isBase && bCopy <= editingBtn.CustomBgs.Count), sel = (editingBtn.ActiveBgIdx == bCopy);
                Border bSlot = new Border { Width = 84, Height = 28, CornerRadius = new CornerRadius(5), Margin = new Thickness(0, 0, 6, 0), Background = new SolidColorBrush(sel ? accentColor : Color.FromRgb(32, 29, 48)), BorderBrush = Brushes.White, BorderThickness = new Thickness(1), Cursor = Cursors.Hand };
                bSlot.Child = new TextBlock { Text = isBase ? Tr("БАЗОВЫЙ", "DEFAULT") : (hasC ? Tr("ФОТО #", "PHOTO #") + bCopy : Tr("ПУСТО", "EMPTY")), FontFamily = gostFont, FontSize = 12, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
                bSlot.MouseLeftButtonUp += (s, e) => { if (isBase || hasC) { editingBtn.ActiveBgIdx = bCopy; OpenButtonEditor(editingBtn, isNewBtnMode); } };
                btnBgRow.Children.Add(bSlot);
            }
            Button addBtnBg = new Button { Content = Tr("+ ФОТО", "+ PHOTO"), FontFamily = gostFont, FontSize = 12.5, FontWeight = FontWeights.ExtraBold, Padding = new Thickness(8, 3, 8, 3), Background = new SolidColorBrush(Color.FromRgb(42, 38, 65)), Foreground = Brushes.White, Cursor = Cursors.Hand };
            addBtnBg.Click += (s, e) => {
                OpenFileDialog dlg = new OpenFileDialog { Title = Tr("Выберите фон для этой кнопки", "Select hover background"), Filter = "Images (*.png;*.jpg;*.jpeg)|*.png;*.jpg;*.jpeg" };
                if (dlg.ShowDialog() == true) {
                    if (editingBtn.CustomBgs.Count >= 3) editingBtn.CustomBgs.RemoveAt(0);
                    editingBtn.CustomBgs.Add(dlg.FileName); editingBtn.ActiveBgIdx = editingBtn.CustomBgs.Count;
                    OpenButtonEditor(editingBtn, isNewBtnMode);
                }
            };
            btnBgRow.Children.Add(addBtnBg); sp.Children.Add(btnBgRow);

            StackPanel actRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
            actRow.Children.Add(CreateUnifiedBottomButton(Tr("СОХРАНИТЬ", "SAVE"), 102, () => {
                editingBtn.Name = string.IsNullOrWhiteSpace(nameBox.Text) ? Tr("БЕЗ НАЗВАНИЯ", "UNTITLED") : nameBox.Text.Trim().ToUpper();
                editingBtn.Desc = descBox.Text.Trim(); editingBtn.Target = pathBox.Text.Trim();
                string rawUrl = urlBox.Text.Trim();
                editingBtn.DownloadUrl = (rawUrl == "(необязательно)" || rawUrl == "(optional)") ? "" : rawUrl;
                if (isNewBtnMode && !btnConfigs.Contains(editingBtn)) btnConfigs.Add(editingBtn);
                SaveButtonsConfig(); RebuildMenuButtons(); btnEditOverlay.Visibility = Visibility.Collapsed;
            }));
            if (!isNewBtnMode) {
                if (editingBtn.AutoUpdate || !string.IsNullOrWhiteSpace(editingBtn.DownloadUrl)) {
                    actRow.Children.Add(new Border { Width = 5 });
                    actRow.Children.Add(CreateUnifiedBottomButton(Tr("СКАЧАТЬ", "GET"), 84, async () => { btnEditOverlay.Visibility = Visibility.Collapsed; await UpdateAll(true, new List<BtnConfig> { editingBtn }); }));
                }
                int idx = btnConfigs.IndexOf(editingBtn);
                actRow.Children.Add(new Border { Width = 5 });
                actRow.Children.Add(CreateUnifiedBottomButton("▲", 34, () => { if (idx > 0) { var t = btnConfigs.ElementAt(idx); btnConfigs[idx] = btnConfigs.ElementAt(idx - 1); btnConfigs[idx - 1] = t; SaveButtonsConfig(); RebuildMenuButtons(); OpenButtonEditor(editingBtn, false); } }));
                actRow.Children.Add(new Border { Width = 5 });
                actRow.Children.Add(CreateUnifiedBottomButton("▼", 34, () => { if (idx >= 0 && idx < btnConfigs.Count - 1) { var t = btnConfigs.ElementAt(idx); btnConfigs[idx] = btnConfigs.ElementAt(idx + 1); btnConfigs[idx + 1] = t; SaveButtonsConfig(); RebuildMenuButtons(); OpenButtonEditor(editingBtn, false); } }));
                actRow.Children.Add(new Border { Width = 5 });
                actRow.Children.Add(CreateUnifiedBottomButton(Tr("УДАЛИТЬ", "DELETE"), 84, () => { btnConfigs.Remove(editingBtn); SaveButtonsConfig(); RebuildMenuButtons(); btnEditOverlay.Visibility = Visibility.Collapsed; }));
            }
            actRow.Children.Add(new Border { Width = 5 });
            actRow.Children.Add(CreateUnifiedBottomButton(Tr("ОТМЕНА", "CANCEL"), 82, () => { btnEditOverlay.Visibility = Visibility.Collapsed; }));
            sp.Children.Add(actRow); btnEditOverlay.Children.Add(panel); root.Children.Add(btnEditOverlay);
        }
        void BuildSelectAppsOverlay(Grid root) {
            if (selectOverlay != null) root.Children.Remove(selectOverlay);
            selectOverlay = new Grid { Background = new SolidColorBrush(Color.FromArgb(238, 8, 6, 16)), Visibility = Visibility.Collapsed };
            Border panel = new Border { Width = 500, MaxHeight = 520, Padding = new Thickness(24, 18, 24, 18), CornerRadius = new CornerRadius(12), Background = new SolidColorBrush(Color.FromArgb(248, 18, 15, 30)), BorderBrush = new SolidColorBrush(accentColor), BorderThickness = new Thickness(1.5), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            DockPanel dock = new DockPanel();
            TextBlock title = new TextBlock { Text = Tr("ВЫБОРОЧНОЕ СКАЧИВАНИЕ И ОБНОВЛЕНИЕ", "SELECTIVE DOWNLOAD & UPDATE"), FontFamily = gostFont, FontSize = 19, FontWeight = FontWeights.ExtraBold, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 10) };
            DockPanel.SetDock(title, Dock.Top); dock.Children.Add(title);
            List<CheckBox> checks = new List<CheckBox>();
            Dictionary<CheckBox, BtnConfig> map = new Dictionary<CheckBox, BtnConfig>();
            StackPanel topTools = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 8) };
            DockPanel.SetDock(topTools, Dock.Top);
            topTools.Children.Add(CreateUnifiedBottomButton(Tr("ВЫБРАТЬ ВСЕ", "SELECT ALL"), 135, () => { foreach (var c in checks) c.IsChecked = true; }));
            topTools.Children.Add(new Border { Width = 10 });
            topTools.Children.Add(CreateUnifiedBottomButton(Tr("СНЯТЬ ВСЕ", "DESELECT ALL"), 135, () => { foreach (var c in checks) c.IsChecked = false; }));
            dock.Children.Add(topTools);
            StackPanel bottomBtns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 12, 0, 0) };
            DockPanel.SetDock(bottomBtns, Dock.Bottom);
            bottomBtns.Children.Add(CreateUnifiedBottomButton(Tr("СКАЧАТЬ ВЫБРАННОЕ", "DOWNLOAD SELECTED"), 165, async () => { var picked = checks.Where(c => c.IsChecked == true).Select(c => map[c]).ToList(); selectOverlay.Visibility = Visibility.Collapsed; if (picked.Count > 0) await UpdateAll(false, picked); }));
            bottomBtns.Children.Add(new Border { Width = 8 });
            bottomBtns.Children.Add(CreateUnifiedBottomButton(Tr("ОБНОВИТЬ ВЫБРАННОЕ", "UPDATE SELECTED"), 170, async () => { var picked = checks.Where(c => c.IsChecked == true).Select(c => map[c]).ToList(); selectOverlay.Visibility = Visibility.Collapsed; if (picked.Count > 0) await UpdateAll(true, picked); }));
            bottomBtns.Children.Add(new Border { Width = 8 });
            bottomBtns.Children.Add(CreateUnifiedBottomButton(Tr("ОТМЕНА", "CANCEL"), 95, () => { selectOverlay.Visibility = Visibility.Collapsed; }));
            dock.Children.Add(bottomBtns);
            ScrollViewer sv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, MaxHeight = 330 };
            StackPanel listBox = new StackPanel();
            foreach (BtnConfig bc in btnConfigs) {
                if (!bc.AutoUpdate && string.IsNullOrWhiteSpace(bc.DownloadUrl)) continue;
                bool installed = (bc.Target == "ZAPRET_BUILTIN") ? (Find("*.bat") != null) : (Find(bc.Target) != null);
                string tag = installed ? Tr(" [УСТАНОВЛЕНО]", " [INSTALLED]") : Tr(" [НЕ СКАЧАНО]", " [MISSING]");
                Color col = installed ? Color.FromRgb(160, 235, 190) : Colors.White;
                CheckBox cb = new CheckBox { Content = bc.Name + tag, IsChecked = !installed, FontFamily = gostFont, FontSize = 14.5, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(col), Margin = new Thickness(6, 4, 6, 4), Cursor = Cursors.Hand };
                checks.Add(cb); map[cb] = bc; listBox.Children.Add(cb);
            }
            sv.Content = listBox; dock.Children.Add(sv); panel.Child = dock; selectOverlay.Children.Add(panel); root.Children.Add(selectOverlay);
        }

        void AddToggleRow(StackPanel parent, string labelText, bool initialState, Action<bool> onChanged) {
            bool state = initialState;
            DockPanel row = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
            Border track = new Border { Width = 52, Height = 25, CornerRadius = new CornerRadius(12.5), Background = new SolidColorBrush(state ? accentColor : Color.FromRgb(65, 62, 80)), Cursor = Cursors.Hand };
            TranslateTransform knobTr = new TranslateTransform(state ? 13 : -13, 0);
            Ellipse knob = new Ellipse { Width = 19, Height = 19, Fill = Brushes.White, RenderTransform = knobTr, RenderTransformOrigin = new Point(0.5, 0.5) };
            track.Child = knob; DockPanel.SetDock(track, Dock.Right); row.Children.Add(track);
            TextBlock lbl = new TextBlock { Text = labelText + ": " + (state ? Tr("ВКЛ", "ON") : Tr("ВЫКЛ", "OFF")), FontFamily = gostFont, FontSize = 15, FontWeight = FontWeights.ExtraBold, Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center };
            row.Children.Add(lbl);
            track.MouseLeftButtonUp += (s, e) => {
                state = !state; lbl.Text = labelText + ": " + (state ? Tr("ВКЛ", "ON") : Tr("ВЫКЛ", "OFF"));
                track.Background = new SolidColorBrush(state ? accentColor : Color.FromRgb(65, 62, 80));
                knobTr.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(state ? 13 : -13, TimeSpan.FromMilliseconds(180))); onChanged(state);
            };
            parent.Children.Add(row);
        }

        void SwitchBackgroundSmoothly(BitmapImage nextImg, bool hideVideo) {
            if (bgVideo != null) bgVideo.BeginAnimation(OpacityProperty, new DoubleAnimation(hideVideo ? 0 : 1, TimeSpan.FromMilliseconds(350)));
            if (nextImg == null || bgFront.Source == nextImg) return;
            bgBack.Source = bgFront.Source; bgFront.Opacity = 0; bgFront.Source = nextImg;
            bgFront.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(380)) { EasingFunction = new QuadraticEase() });
        }
// === ЧАСТЬ 10 из 25 (КОНЕЦ) ===
// === ЧАСТЬ 11 из 25 (НАЧАЛО) ===
        List<BtnConfig> GetDefaultButtons() {
            return new List<BtnConfig> {
                new BtnConfig { Name = "CRYSTALDISKINFO", Desc = "Диагностика состояния и S.M.A.R.T. дисков", Target = "DiskInfo*.exe", BaseBg = "bg_cdi", StyleIdx = 0, WaveIdx = 0, Height = 37, IsBuiltin = true, AutoUpdate = true },
                new BtnConfig { Name = "CRYSTALDISKMARK", Desc = "Тест скорости чтения и записи накопителей", Target = "DiskMark*.exe", BaseBg = "bg_cdm", StyleIdx = 0, WaveIdx = 0, Height = 37, IsBuiltin = true, AutoUpdate = true },
                new BtnConfig { Name = "AIDA64", Desc = "Полная информация о железе и стресс-тест", Target = "aida64*.exe", BaseBg = "bg_aida", StyleIdx = 0, WaveIdx = 0, Height = 37, IsBuiltin = true, AutoUpdate = true },
                new BtnConfig { Name = "CINEBENCH", Desc = "Бенчмарк производительности процессора", Target = "Cinebench*.exe", BaseBg = "bg_cb", StyleIdx = 0, WaveIdx = 0, Height = 37, IsBuiltin = true, AutoUpdate = true },
                new BtnConfig { Name = "FURMARK", Desc = "Стресс-тест и прогрев видеокарты", Target = "FurMark*.exe", BaseBg = "bg_fm", StyleIdx = 0, WaveIdx = 0, Height = 37, IsBuiltin = true, AutoUpdate = true },
                new BtnConfig { Name = "SUPERPOSITION", Desc = "Графический 3D-бенчмарк от Unigine", Target = "*Superposition*.exe", BaseBg = "bg_sp", StyleIdx = 0, WaveIdx = 0, Height = 37, IsBuiltin = true, AutoUpdate = true },
                new BtnConfig { Name = "FANCONTROL", Desc = "Гибкое управление вентиляторами ПК", Target = "FanControl*.exe", BaseBg = "bg_fc", StyleIdx = 0, WaveIdx = 0, Height = 37, IsBuiltin = true, AutoUpdate = true },
                new BtnConfig { Name = "ZAPRET", Desc = "Обход блокировок Discord и YouTube", Target = "ZAPRET_BUILTIN", BaseBg = "bg_z", StyleIdx = 0, WaveIdx = 0, Height = 37, IsBuiltin = true, AutoUpdate = true },
                new BtnConfig { Name = "CPU-Z", Desc = "Детальные характеристики процессора, платы и ОЗУ", Target = "cpuz*.exe", BaseBg = "bg_cpuz", StyleIdx = 0, WaveIdx = 0, Height = 37, IsBuiltin = true, AutoUpdate = true },
                new BtnConfig { Name = "GPU-Z", Desc = "Подробные характеристики и датчики видеокарты", Target = "GPU-Z*.exe", BaseBg = "bg_gpuz", StyleIdx = 0, WaveIdx = 0, Height = 37, IsBuiltin = true, AutoUpdate = true },
                new BtnConfig { Name = "OCCT", Desc = "Комплексный стресс-тест CPU, GPU и блока питания", Target = "OCCT*.exe", BaseBg = "bg_occt", StyleIdx = 0, WaveIdx = 0, Height = 37, IsBuiltin = true, AutoUpdate = true },
                new BtnConfig { Name = "ANYVIEWER", Desc = "Удалённый рабочий стол и доступ к ПК", Target = "AnyViewer*.exe", BaseBg = "bg_av", StyleIdx = 0, WaveIdx = 0, Height = 37, IsBuiltin = true, AutoUpdate = true },
                new BtnConfig { Name = "DR.WEB CUREIT", Desc = "Бесплатный лечащий антивирусный сканер", Target = "*cureit*.exe", BaseBg = "bg_dwc", StyleIdx = 0, WaveIdx = 0, Height = 37, IsBuiltin = true, AutoUpdate = true },
                new BtnConfig { Name = "BLUESCREENVIEW", Desc = "Анализ дампов памяти и причин синих экранов (BSOD)", Target = "BlueScreenView*.exe", BaseBg = "bg_bsv", StyleIdx = 0, WaveIdx = 0, Height = 37, IsBuiltin = true, AutoUpdate = true },
                new BtnConfig { Name = "MCINFO", Desc = "Сведения о системе Windows (msinfo32)", Target = "msinfo32.exe", BaseBg = "bg_msi", StyleIdx = 0, WaveIdx = 0, Height = 37, IsBuiltin = true, AutoUpdate = false }
            };
        }

        string GetLocalizedDesc(BtnConfig bc) {
            if (!isEnglish) return bc.Desc;
            string n = (bc.Name ?? "").ToUpperInvariant();
            if (n == "CRYSTALDISKINFO") return "Drive health diagnostics and S.M.A.R.T. monitor";
            if (n == "CRYSTALDISKMARK") return "Storage read and write speed benchmark";
            if (n == "AIDA64") return "Complete hardware info and system stress test";
            if (n == "CINEBENCH") return "CPU rendering performance benchmark";
            if (n == "FURMARK") return "GPU stress test and thermal benchmark";
            if (n == "SUPERPOSITION") return "Unigine 3D graphics benchmark";
            if (n == "FANCONTROL") return "Flexible PC fan speed control";
            if (n == "ZAPRET") return "DPI bypass tool for Discord and YouTube";
            if (n == "CPU-Z") return "Detailed CPU, motherboard and RAM specs";
            if (n == "GPU-Z") return "Detailed graphics card specs and sensors";
            if (n == "OCCT") return "All-in-one CPU, GPU and PSU stability test";
            if (n == "ANYVIEWER") return "Remote desktop and PC access utility";
            if (n == "DR.WEB CUREIT") return "Free standalone antivirus scanner";
            if (n == "BLUESCREENVIEW") return "BSOD crash dump analyzer";
            if (n == "MCINFO") return "Windows System Information (msinfo32)";
            return bc.Desc;
        }

        void LoadButtonsConfig() {
            btnConfigs = GetDefaultButtons();
            try {
                if (!File.Exists(btnsPath)) { SaveButtonsConfig(); return; }
                List<BtnConfig> loaded = new List<BtnConfig>();
                foreach (string line in File.ReadAllLines(btnsPath)) {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    List<string> p = line.Split('|').ToList();
                    if (p.Count < 10) continue;
                    loaded.Add(new BtnConfig {
                        Name = p.ElementAt(0), Desc = p.ElementAt(1), Target = p.ElementAt(2), BaseBg = p.ElementAt(3),
                        CustomBgs = string.IsNullOrEmpty(p.ElementAt(4)) ? new List<string>() : p.ElementAt(4).Split(';').Where(x => !string.IsNullOrEmpty(x)).ToList(),
                        ActiveBgIdx = int.Parse(p.ElementAt(5)), StyleIdx = int.Parse(p.ElementAt(6)), WaveIdx = int.Parse(p.ElementAt(7)),
                        Height = double.Parse(p.ElementAt(8)), IsBuiltin = (p.ElementAt(9) == "1"),
                        AutoUpdate = (p.Count > 10 ? p.ElementAt(10) == "1" : true), DownloadUrl = (p.Count > 11 ? p.ElementAt(11) : "")
                    });
                }
                if (loaded.Count > 0) btnConfigs = loaded;
            } catch { }
        }

        void SaveButtonsConfig() {
            try {
                EnsureHiddenDirs();
                if (File.Exists(btnsPath)) File.SetAttributes(btnsPath, FileAttributes.Normal);
                List<string> lines = new List<string>();
                foreach (BtnConfig bc in btnConfigs) {
                    List<string> row = new List<string> {
                        (bc.Name ?? "").Replace("|", ""), (bc.Desc ?? "").Replace("|", "").Replace("\n", " ").Replace("\r", ""),
                        (bc.Target ?? "").Replace("|", ""), (bc.BaseBg ?? "").Replace("|", ""),
                        string.Join(";", bc.CustomBgs), bc.ActiveBgIdx.ToString(), bc.StyleIdx.ToString(),
                        bc.WaveIdx.ToString(), ((int)bc.Height).ToString(), bc.IsBuiltin ? "1" : "0",
                        bc.AutoUpdate ? "1" : "0", (bc.DownloadUrl ?? "").Replace("|", "")
                    };
                    lines.Add(string.Join("|", row));
                }
                File.WriteAllLines(btnsPath, lines); File.SetAttributes(btnsPath, FileAttributes.Hidden);
            } catch { }
        }

        string ResolveButtonBg(BtnConfig bc) {
            if (bc.ActiveBgIdx > 0 && bc.ActiveBgIdx <= bc.CustomBgs.Count) return bc.CustomBgs.ElementAt(bc.ActiveBgIdx - 1);
            if (!string.IsNullOrEmpty(bc.BaseBg)) {
                string pPng = Path.Combine(pngDir, bc.BaseBg + ".png"); if (File.Exists(pPng)) return pPng;
                string pJpg = Path.Combine(pngDir, bc.BaseBg + ".jpg"); if (File.Exists(pJpg)) return pJpg;
            }
            return null;
        }
// === ЧАСТЬ 11 из 25 (КОНЕЦ) ===
// === ЧАСТЬ 12 из 25 (НАЧАЛО) ===
        void RebuildMenuButtons() {
            if (menuPanel == null) return;
            menuPanel.Children.Clear(); waveCards.Clear(); accentBars.Clear();
            for (int i = 0; i < btnConfigs.Count; i++) AddStyledButton(btnConfigs.ElementAt(i), i);
            BtnConfig plusCfg = new BtnConfig {
                Name = Tr("+ ДОБАВИТЬ ПРОГРАММУ / ИГРУ", "+ ADD PROGRAM / GAME"),
                Desc = Tr("Нажмите ЛКМ, чтобы добавить свою программу или игру. По любой кнопке можно нажать ПКМ для её настройки.", "Left-click to add your own program or game. Right-click any button to customize it."),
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
            Thickness borderThick = new Thickness(1); CornerRadius rad = new CornerRadius(6);
            if (bc.StyleIdx == 1) { baseBgBrush = new SolidColorBrush(Color.FromArgb(115, 12, 10, 22)); baseBorderBrush = new SolidColorBrush(accentColor); borderThick = new Thickness(1.6); rad = new CornerRadius(10); }
            else if (bc.StyleIdx == 2) { baseBgBrush = new LinearGradientBrush(Color.FromArgb(200, (byte)(accentColor.R * 0.35), (byte)(accentColor.G * 0.35), (byte)(accentColor.B * 0.42)), Color.FromArgb(185, 18, 16, 28), 0); rad = new CornerRadius(8); }

            Border card = new Border { Height = bc.Height, Margin = new Thickness(0, 2.5, 0, 2.5), CornerRadius = rad, Background = baseBgBrush, BorderBrush = baseBorderBrush, BorderThickness = borderThick, RenderTransform = slide, Effect = glow, Cursor = Cursors.Hand, ClipToBounds = true };
            waveCards.Add(card);

            Grid inner = new Grid();
            Border bar = new Border { Width = (bc.StyleIdx == 0 ? 4 : 0), HorizontalAlignment = HorizontalAlignment.Left, Background = new SolidColorBrush(accentColor) };
            if (bc.StyleIdx == 0) accentBars.Add(bar);
            TranslateTransform shineTr = new TranslateTransform(-120, 0);
            Rectangle shine = new Rectangle { Width = 90, HorizontalAlignment = HorizontalAlignment.Left, RenderTransform = shineTr, IsHitTestVisible = false, Fill = new LinearGradientBrush(Color.FromArgb(0, 255, 255, 255), Color.FromArgb(65, 235, 210, 255), 20) };
            TextBlock tb = new TextBlock {
                Text = bc.Name, FontFamily = gostFont, FontSize = (bc.Height > 45 ? 18 : 16), FontWeight = FontWeights.ExtraBold,
                Foreground = new SolidColorBrush(Color.FromRgb(235, 232, 248)), VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = (bc.StyleIdx == 2 || isPlus ? HorizontalAlignment.Center : HorizontalAlignment.Left),
                Margin = new Thickness(bc.StyleIdx == 0 ? 16 : 12, 0, 12, 0)
            };
            inner.Children.Add(bar); inner.Children.Add(shine); inner.Children.Add(tb); card.Child = inner;
            string bgFile = ResolveButtonBg(bc); BitmapImage hb = !string.IsNullOrEmpty(bgFile) ? LoadImg(bgFile) : null;

            card.MouseEnter += (s, e) => {
                waveOriginIdx = myIdx; waveRadius = 0;
                slide.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(-12, TimeSpan.FromMilliseconds(200)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
                if (bc.StyleIdx == 0) bar.BeginAnimation(WidthProperty, new DoubleAnimation(10, TimeSpan.FromMilliseconds(200)));
                glow.BeginAnimation(DropShadowEffect.BlurRadiusProperty, new DoubleAnimation(18, TimeSpan.FromMilliseconds(220)));
                glow.BeginAnimation(DropShadowEffect.OpacityProperty, new DoubleAnimation(0.9, TimeSpan.FromMilliseconds(220)));
                card.Background = new SolidColorBrush(Color.FromArgb(230, (byte)(accentColor.R * 0.35), (byte)(accentColor.G * 0.35), (byte)(accentColor.B * 0.42)));
                card.BorderBrush = new SolidColorBrush(accentColor); tb.Foreground = Brushes.White;
                shineTr.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(-100, 480, TimeSpan.FromMilliseconds(480)));
                if (hb != null) SwitchBackgroundSmoothly(hb, true);
                hintTitle.Text = bc.Name;
                hintDesc.Text = GetLocalizedDesc(bc) + (isPlus ? "" : Tr("\n[ПКМ по кнопке — настроить вид, размер, волну или фон]", "\n[Right-click button — customize style, size, wave or background]"));
                hintSlide.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(600)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
                hintBox.BeginAnimation(OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(600)));
            };
            card.MouseLeave += (s, e) => {
                slide.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(220)));
                if (bc.StyleIdx == 0) bar.BeginAnimation(WidthProperty, new DoubleAnimation(4, TimeSpan.FromMilliseconds(220)));
                glow.BeginAnimation(DropShadowEffect.BlurRadiusProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(220)));
                glow.BeginAnimation(DropShadowEffect.OpacityProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(220)));
                card.Background = baseBgBrush; card.BorderBrush = baseBorderBrush; tb.Foreground = new SolidColorBrush(Color.FromRgb(235, 232, 248));
                SwitchBackgroundSmoothly(defBg, activeMainBgIdx > 0);
                hintSlide.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(-360, TimeSpan.FromMilliseconds(450)));
                hintBox.BeginAnimation(OpacityProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(450)));
            };
            card.MouseLeftButtonUp += (s, e) => {
                if (isPlus) OpenButtonEditor(new BtnConfig { Name = Tr("НОВАЯ ИГРА", "NEW GAME"), Desc = Tr("Запуск пользовательской программы или игры", "Launch custom program or game"), Target = "", StyleIdx = 0, WaveIdx = 0, Height = 37, IsBuiltin = false, AutoUpdate = false, DownloadUrl = "" }, true);
                else ExecuteButtonAction(card, bc, orderIdx);
            };
            if (!isPlus) card.MouseRightButtonUp += (s, e) => OpenButtonEditor(bc, false);
            menuPanel.Children.Add(card);
        }
// === ЧАСТЬ 12 из 25 (КОНЕЦ) ===
// === ЧАСТЬ 13 из 25 (НАЧАЛО) ===
        async void RunHexUntilWindow(Border targetCard, string appName, string fileName, string args, int waveIdx, int delayMs = 0) {
            if (fxLayer == null) return;
            Status(Tr("Запуск ", "Launching ") + appName + "...", accentColor);

            Task launchTask = Task.Run(async () => {
                try {
                    if (delayMs > 0) await Task.Delay(delayMs);
                    ProcessStartInfo psi = new ProcessStartInfo(fileName) { WorkingDirectory = Path.GetDirectoryName(fileName) ?? proDir, UseShellExecute = string.IsNullOrEmpty(args) };
                    if (!string.IsNullOrEmpty(args)) psi.Arguments = args;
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
                } catch (Exception ex) { Status(Tr("Ошибка запуска ", "Launch error ") + appName + ": " + ex.Message, Color.FromRgb(255, 82, 82)); }
            });

            Point targetPt = targetCard.TranslatePoint(new Point(14, targetCard.ActualHeight * 0.5), fxLayer);
            double tx = targetPt.X, ty = targetPt.Y, holdX = tx - 55, holdY = ty;
            List<List<Point>> paths = new List<List<Point>> {
                new List<Point> { new Point(0,0), new Point(95,75), new Point(220,40), new Point(175,115), new Point(255,95), new Point(390,90), new Point(holdX,holdY) },
                new List<Point> { new Point(0,0), new Point(65,130), new Point(195,120), new Point(240,185), new Point(155,190), new Point(210,125), new Point(370,135), new Point(holdX,holdY) },
                new List<Point> { new Point(0,0), new Point(55,155), new Point(135,145), new Point(110,235), new Point(185,220), new Point(235,165), new Point(365,180), new Point(holdX,holdY) },
                new List<Point> { new Point(0,0), new Point(55,190), new Point(115,280), new Point(215,245), new Point(165,180), new Point(145,265), new Point(340,225), new Point(holdX,holdY) },
                new List<Point> { new Point(0,0), new Point(40,210), new Point(80,320), new Point(195,295), new Point(225,215), new Point(135,235), new Point(245,275), new Point(390,265), new Point(holdX,holdY) },
                new List<Point> { new Point(0,0), new Point(25,230), new Point(65,365), new Point(175,355), new Point(210,275), new Point(125,295), new Point(265,310), new Point(400,305), new Point(holdX,holdY) },
                new List<Point> { new Point(0,0), new Point(20,260), new Point(60,415), new Point(185,405), new Point(235,330), new Point(165,305), new Point(220,375), new Point(385,345), new Point(holdX,holdY) },
                new List<Point> { new Point(0,0), new Point(15,290), new Point(35,485), new Point(145,455), new Point(295,435), new Point(355,365), new Point(255,345), new Point(315,395), new Point(420,385), new Point(holdX,holdY) }
            };
            List<Point> pts = (waveIdx >= 0 && waveIdx < paths.Count) ? paths.ElementAt(waveIdx) : paths.First();
            PointCollection hexShape = new PointCollection { new Point(15, 0), new Point(28, 7.5), new Point(28, 22.5), new Point(15, 30), new Point(2, 22.5), new Point(2, 7.5) };
            Polyline trail = new Polyline { Stroke = new SolidColorBrush(Color.FromArgb(200, accentColor.R, accentColor.G, accentColor.B)), StrokeThickness = 5.5, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round, Effect = new DropShadowEffect { Color = accentColor, BlurRadius = 18, ShadowDepth = 0, Opacity = 0.95 } };
            fxLayer.Children.Add(trail);
            Polygon bullet = new Polygon { Width = 30, Height = 30, Fill = new SolidColorBrush(accentColor), Stroke = Brushes.White, StrokeThickness = 1.4, Points = hexShape, RenderTransformOrigin = new Point(0.5, 0.5), Effect = new DropShadowEffect { Color = accentColor, BlurRadius = 24, ShadowDepth = 0, Opacity = 1 } };
            RotateTransform rot = new RotateTransform(0); ScaleTransform sc = new ScaleTransform(1.25, 1.25); TranslateTransform tr = new TranslateTransform(pts.First().X - 15, pts.First().Y - 15);
            TransformGroup tg = new TransformGroup(); tg.Children.Add(sc); tg.Children.Add(rot); tg.Children.Add(tr); bullet.RenderTransform = tg; fxLayer.Children.Add(bullet);
// === ЧАСТЬ 13 из 25 (КОНЕЦ) ===
// === ЧАСТЬ 14 из 25 (НАЧАЛО) ===
            int routeMs = launchTask.IsCompleted ? 850 : 1450;
            DoubleAnimationUsingKeyFrames animX = new DoubleAnimationUsingKeyFrames();
            DoubleAnimationUsingKeyFrames animY = new DoubleAnimationUsingKeyFrames();

            List<Point> smooth = new List<Point>(pts);
            for (int iter = 0; iter < 1; iter++) {
                List<Point> next = new List<Point>(); next.Add(smooth.First());
                for (int i = 0; i < smooth.Count - 1; i++) {
                    Point p0 = smooth.ElementAt(i), p1 = smooth.ElementAt(i + 1);
                    next.Add(new Point(0.75 * p0.X + 0.25 * p1.X, 0.75 * p0.Y + 0.25 * p1.Y));
                    next.Add(new Point(0.25 * p0.X + 0.75 * p1.X, 0.25 * p0.Y + 0.75 * p1.Y));
                }
                next.Add(smooth.Last()); smooth = next;
            }
            for (int i = 0; i < smooth.Count; i++) {
                KeyTime kt = KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(routeMs * ((double)i / (smooth.Count - 1))));
                animX.KeyFrames.Add(new LinearDoubleKeyFrame(smooth.ElementAt(i).X - 15, kt));
                animY.KeyFrames.Add(new LinearDoubleKeyFrame(smooth.ElementAt(i).Y - 15, kt));
            }
            rot.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(0, 1440, TimeSpan.FromSeconds(4)) { RepeatBehavior = RepeatBehavior.Forever });

            int tickStep = 0;
            DispatcherTimer trailTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
            trailTimer.Tick += (s, e) => {
                trail.Points.Add(new Point(tr.X + 15, tr.Y + 15));
                if (trail.Points.Count > 36) trail.Points.RemoveAt(0);
                if (++tickStep % 3 == 0) {
                    Polygon ghost = new Polygon { Width = 30, Height = 30, Fill = new SolidColorBrush(Color.FromArgb(130, accentColor.R, accentColor.G, accentColor.B)), Points = hexShape, RenderTransformOrigin = new Point(0.5, 0.5), Opacity = 0.75 };
                    ScaleTransform gSc = new ScaleTransform(0.85, 0.85); RotateTransform gRt = new RotateTransform(rot.Angle);
                    TransformGroup gTg = new TransformGroup(); gTg.Children.Add(gSc); gTg.Children.Add(gRt);
                    ghost.RenderTransform = gTg; Canvas.SetLeft(ghost, tr.X); Canvas.SetTop(ghost, tr.Y); fxLayer.Children.Insert(0, ghost);
                    DoubleAnimation gFade = new DoubleAnimation(0.75, 0, TimeSpan.FromMilliseconds(420));
                    DoubleAnimation gShrink = new DoubleAnimation(0.85, 0.15, TimeSpan.FromMilliseconds(420));
                    gFade.Completed += (s2, e2) => fxLayer.Children.Remove(ghost);
                    ghost.BeginAnimation(OpacityProperty, gFade); gSc.BeginAnimation(ScaleTransform.ScaleXProperty, gShrink); gSc.BeginAnimation(ScaleTransform.ScaleYProperty, gShrink);
                }
            };
            trailTimer.Start();
            tr.BeginAnimation(TranslateTransform.XProperty, animX); tr.BeginAnimation(TranslateTransform.YProperty, animY);
            await Task.Delay(routeMs);

            if (!launchTask.IsCompleted) {
                tr.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(holdX - 24, holdX - 6, TimeSpan.FromMilliseconds(320)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever });
                tr.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(holdY - 22, holdY + 7, TimeSpan.FromMilliseconds(260)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever });
                await launchTask;
            }

            TimeSpan strikeDur = TimeSpan.FromMilliseconds(150);
            tr.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(tx - 15, strikeDur) { EasingFunction = new PowerEase { Power = 2.5, EasingMode = EasingMode.EaseIn } });
            tr.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(ty - 15, strikeDur) { EasingFunction = new PowerEase { Power = 2.5, EasingMode = EasingMode.EaseIn } });
            sc.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.8, strikeDur)); sc.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.8, strikeDur));
            await Task.Delay(150);
            trailTimer.Stop(); fxLayer.Children.Remove(bullet);
            DoubleAnimation trailFade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(320));
            trailFade.Completed += (s2, e2) => fxLayer.Children.Remove(trail); trail.BeginAnimation(OpacityProperty, trailFade);

            Brush prevBg = targetCard.Background; targetCard.Background = new SolidColorBrush(accentColor);
            Ellipse shockwave = new Ellipse { Width = 20, Height = 20, Stroke = new SolidColorBrush(accentColor), StrokeThickness = 3, RenderTransformOrigin = new Point(0.5, 0.5) };
            ScaleTransform swSc = new ScaleTransform(0.5, 0.5); shockwave.RenderTransform = swSc;
            Canvas.SetLeft(shockwave, tx - 10); Canvas.SetTop(shockwave, ty - 10); fxLayer.Children.Add(shockwave);
            DoubleAnimation swGrow = new DoubleAnimation(0.5, 6.0, TimeSpan.FromMilliseconds(320)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            DoubleAnimation swFade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(320));
            swFade.Completed += (s2, e2) => fxLayer.Children.Remove(shockwave);
            swSc.BeginAnimation(ScaleTransform.ScaleXProperty, swGrow); swSc.BeginAnimation(ScaleTransform.ScaleYProperty, swGrow); shockwave.BeginAnimation(OpacityProperty, swFade);
            await Task.Delay(110);
            targetCard.Background = prevBg;
            Status(appName + Tr(" запущен.", " launched."), Color.FromRgb(105, 240, 174), true);
        }
// === ЧАСТЬ 14 из 25 (КОНЕЦ) ===
// === ЧАСТЬ 15 из 25 (НАЧАЛО) ===
        void BuildHexSplashScreen(Grid root) {
            if (splashOverlay != null) root.Children.Remove(splashOverlay);
            splashOverlay = new Grid { Background = new SolidColorBrush(Color.FromRgb(8, 6, 14)), ClipToBounds = true };
            Canvas fxCanvas = new Canvas { Width = 960, Height = 580, IsHitTestVisible = false };
            splashOverlay.Children.Add(fxCanvas);
            double cx = 480, cy = 290;
            PointCollection hexPts = new PointCollection { new Point(15, 0), new Point(28, 7.5), new Point(28, 22.5), new Point(15, 30), new Point(2, 22.5), new Point(2, 7.5) };

            for (int i = 0; i < 28; i++) {
                Polygon hex = new Polygon { Width = 30, Height = 30, Fill = new SolidColorBrush(Color.FromArgb(190, accentColor.R, accentColor.G, accentColor.B)), Stroke = Brushes.White, StrokeThickness = 0.8, Points = hexPts, RenderTransformOrigin = new Point(0.5, 0.5), Opacity = 0 };
                ScaleTransform sc = new ScaleTransform(1.4, 1.4); RotateTransform rt = new RotateTransform(0); TranslateTransform trHex = new TranslateTransform();
                TransformGroup tg = new TransformGroup(); tg.Children.Add(sc); tg.Children.Add(rt); tg.Children.Add(trHex);
                hex.RenderTransform = tg; Canvas.SetLeft(hex, cx - 15); Canvas.SetTop(hex, cy - 15); fxCanvas.Children.Add(hex);
                TimeSpan begin = TimeSpan.FromMilliseconds(i * 32), dur = TimeSpan.FromMilliseconds(1350);
                DoubleAnimationUsingKeyFrames animX = new DoubleAnimationUsingKeyFrames { BeginTime = begin }, animY = new DoubleAnimationUsingKeyFrames { BeginTime = begin };
                double baseAngle = i * (Math.PI * 2.0 / 5.0);
                for (int s = 0; s <= 24; s++) {
                    double t = (double)s / 24, radius = 370 * Math.Pow(1.0 - t, 1.35), angle = baseAngle + t * Math.PI * 3.8;
                    KeyTime kt = KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(dur.TotalMilliseconds * t));
                    animX.KeyFrames.Add(new LinearDoubleKeyFrame(Math.Cos(angle) * radius, kt)); animY.KeyFrames.Add(new LinearDoubleKeyFrame(Math.Sin(angle) * radius, kt));
                }
                DoubleAnimationUsingKeyFrames opAnim = new DoubleAnimationUsingKeyFrames { BeginTime = begin };
                opAnim.KeyFrames.Add(new LinearDoubleKeyFrame(0.95, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(220))));
                opAnim.KeyFrames.Add(new LinearDoubleKeyFrame(0.95, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(1050))));
                opAnim.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromTimeSpan(dur)));
                trHex.BeginAnimation(TranslateTransform.XProperty, animX); trHex.BeginAnimation(TranslateTransform.YProperty, animY);
                hex.BeginAnimation(OpacityProperty, opAnim);
                sc.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(1.35, 0.15, dur) { BeginTime = begin });
                sc.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(1.35, 0.15, dur) { BeginTime = begin });
                rt.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(0, 540, dur) { BeginTime = begin });
            }

            List<int> beatTimes = new List<int> { 2480, 3180 };
            for (int b = 0; b < beatTimes.Count; b++) {
                int ringCount = 16 + b * 4; double maxDist = 290 + b * 110;
                TimeSpan waveStart = TimeSpan.FromMilliseconds(beatTimes.ElementAt(b)), waveDur = TimeSpan.FromMilliseconds(950);
                for (int k = 0; k < ringCount; k++) {
                    double ang = (2.0 * Math.PI / ringCount) * k + (b * 0.2);
                    Polygon wHex = new Polygon { Width = 30, Height = 30, Stroke = new SolidColorBrush(accentColor), StrokeThickness = 2.0, Fill = new SolidColorBrush(Color.FromArgb(65, accentColor.R, accentColor.G, accentColor.B)), Points = hexPts, RenderTransformOrigin = new Point(0.5, 0.5), Opacity = 0 };
                    ScaleTransform wSc = new ScaleTransform(0.3, 0.3); RotateTransform wRt = new RotateTransform(ang * 180.0 / Math.PI); TranslateTransform wTr = new TranslateTransform(Math.Cos(ang) * 45, Math.Sin(ang) * 45);
                    TransformGroup wTg = new TransformGroup(); wTg.Children.Add(wSc); wTg.Children.Add(wRt); wTg.Children.Add(wTr);
                    wHex.RenderTransform = wTg; Canvas.SetLeft(wHex, cx - 15); Canvas.SetTop(wHex, cy - 15); fxCanvas.Children.Add(wHex);
                    CubicEase easeOut = new CubicEase { EasingMode = EasingMode.EaseOut };
                    wTr.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(Math.Cos(ang) * 45, Math.Cos(ang) * maxDist, waveDur) { BeginTime = waveStart, EasingFunction = easeOut });
                    wTr.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(Math.Sin(ang) * 45, Math.Sin(ang) * maxDist, waveDur) { BeginTime = waveStart, EasingFunction = easeOut });
                    wSc.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.35, 1.25, waveDur) { BeginTime = waveStart, EasingFunction = easeOut });
                    wSc.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.35, 1.25, waveDur) { BeginTime = waveStart, EasingFunction = easeOut });
                    DoubleAnimationUsingKeyFrames wOp = new DoubleAnimationUsingKeyFrames { BeginTime = waveStart };
                    wOp.KeyFrames.Add(new LinearDoubleKeyFrame(0.95, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(120))));
                    wOp.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromTimeSpan(waveDur)));
                    wHex.BeginAnimation(OpacityProperty, wOp);
                }
            }

            BitmapImage logoBmp = LoadImg("bg_logo.png") ?? LoadImg("bg_logo.jpg");
            FrameworkElement logoVisual = logoBmp != null
                ? (FrameworkElement)new Image { Source = logoBmp, MaxWidth = 340, MaxHeight = 220, Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Opacity = 0, RenderTransformOrigin = new Point(0.5, 0.5) }
                : new TextBlock { Text = "RCe LAUNCHER", FontFamily = gostFont, FontSize = 44, FontWeight = FontWeights.ExtraBold, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Opacity = 0, RenderTransformOrigin = new Point(0.5, 0.5) };
            if (logoVisual is Image) RenderOptions.SetBitmapScalingMode(logoVisual, BitmapScalingMode.HighQuality);
            ScaleTransform logoScale = new ScaleTransform(0.75, 0.75); logoVisual.RenderTransform = logoScale;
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
            logoScale.BeginAnimation(ScaleTransform.ScaleXProperty, heartAnim); logoScale.BeginAnimation(ScaleTransform.ScaleYProperty, heartAnim);
            root.Children.Add(splashOverlay);
        }
// === ЧАСТЬ 15 из 25 (КОНЕЦ) ===
// === ЧАСТЬ 16 из 25 (НАЧАЛО) ===
        void ExecuteButtonAction(Border targetCard, BtnConfig bc, int orderIdx) {
            int waveToUse = (bc.WaveIdx >= 1 && bc.WaveIdx <= 8) ? (bc.WaveIdx - 1) : (orderIdx % 8);
            string t = bc.Target ?? "";

            if (t == "ZAPRET_BUILTIN") {
                string b = Find("service.bat") ?? Find("general*.bat") ?? Find("*.bat");
                if (b == null) { Status(Tr("[ОШИБКА] ZAPRET НЕ НАЙДЕН! НАЖМИТЕ СКАЧАТЬ.", "[ERROR] ZAPRET NOT FOUND! CLICK DOWNLOAD."), Color.FromRgb(255, 82, 82)); return; }
                RunHexUntilWindow(targetCard, bc.Name, "cmd.exe", "/c start \"\" \"" + b + "\"", waveToUse);
            } else if (t.Equals("mshelp.exe", StringComparison.OrdinalIgnoreCase) || t.Equals("msinfo32.exe", StringComparison.OrdinalIgnoreCase) || bc.Name.Equals("MCINFO", StringComparison.OrdinalIgnoreCase)) {
                RunHexUntilWindow(targetCard, bc.Name, "msinfo32.exe", null, waveToUse, 1500);
            } else if (t.Contains("*")) {
                string found = Find(t);
                if (found == null) { Status(Tr("[ОШИБКА] ", "[ERROR] ") + bc.Name + Tr(" НЕ НАЙДЕН! НАЖМИТЕ СКАЧАТЬ.", " NOT FOUND! CLICK DOWNLOAD."), Color.FromRgb(255, 82, 82)); return; }
                string launchArgs = t.Equals("GPU-Z*.exe", StringComparison.OrdinalIgnoreCase) ? "/noconfig" : null;
                RunHexUntilWindow(targetCard, bc.Name, found, launchArgs, waveToUse);
            } else {
                string resolved = File.Exists(t) ? t : Find(t);
                if (string.IsNullOrEmpty(resolved) || !File.Exists(resolved)) {
                    Status(Tr("[ОШИБКА] ФАЙЛ НЕ НАЙДЕН: ", "[ERROR] FILE NOT FOUND: ") + bc.Name + Tr(" (ПКМ — указать путь)", " (Right-click to set path)"), Color.FromRgb(255, 82, 82));
                    return;
                }
                RunHexUntilWindow(targetCard, bc.Name, resolved, null, waveToUse);
            }
        }

        Ellipse CreateSpinner(double size, Color color) {
            RotateTransform rt = new RotateTransform();
            Ellipse ring = new Ellipse { Width = size, Height = size, Stroke = new SolidColorBrush(color), StrokeThickness = 4.5, StrokeDashArray = new DoubleCollection { 14, 6 }, RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = rt };
            rt.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(0, 360, TimeSpan.FromSeconds(1.1)) { RepeatBehavior = RepeatBehavior.Forever });
            return ring;
        }

        BitmapImage LoadImg(string nameOrPath) {
            string p = Path.IsPathRooted(nameOrPath) ? nameOrPath : Path.Combine(pngDir, nameOrPath);
            if (!File.Exists(p)) return null;
            try {
                BitmapImage b = new BitmapImage(); b.BeginInit(); b.UriSource = new Uri(p); b.CacheOption = BitmapCacheOption.OnLoad; b.EndInit(); return b;
            } catch { return null; }
        }
// === ЧАСТЬ 16 из 25 (КОНЕЦ) ===
// === ЧАСТЬ 17 из 25 (НАЧАЛО) ===
        string Find(string pat) {
            try {
                if (string.IsNullOrWhiteSpace(pat)) return null;
                if (Path.IsPathRooted(pat)) return File.Exists(pat) ? pat : null;
                EnsureHiddenDirs();
                return Directory.GetFiles(proDir, pat, SearchOption.AllDirectories)
                    .Where(f => {
                        string fn = Path.GetFileName(f).ToLowerInvariant();
                        return !fn.Contains("setup") && !fn.Contains("install") && !fn.Contains("unins");
                    })
                    .OrderByDescending(f => new FileInfo(f).Length)
                    .FirstOrDefault(f => new FileInfo(f).Length > 1024);
            } catch { return null; }
        }

        void ExtractInstallerOrArchive(string folder) {
            try {
                foreach (string z in Directory.GetFiles(folder, "*.zip", SearchOption.AllDirectories)) {
                    try { ZipFile.ExtractToDirectory(z, folder); File.Delete(z); } catch { }
                }

                List<string> exes = Directory.GetFiles(folder, "*.exe", SearchOption.AllDirectories).ToList();
                foreach (string exe in exes) {
                    string fn = Path.GetFileName(exe).ToLowerInvariant();
                    if (fn.Contains("unins")) continue;
                    if (!(fn.Contains("setup") || fn.Contains("install") || exes.Count == 1)) continue;

                    string extDir = Path.Combine(folder, "_unpacked");
                    Directory.CreateDirectory(extDir);

                    List<string> zPaths = new List<string> { @"C:\Program Files\7-Zip\7z.exe", @"C:\Program Files (x86)\7-Zip\7z.exe" };
                    string sevenZip = zPaths.FirstOrDefault(File.Exists);
                    if (sevenZip != null) {
                        try {
                            using (Process p = Process.Start(new ProcessStartInfo(sevenZip, "x \"" + exe + "\" -o\"" + extDir + "\" -y") { UseShellExecute = false, CreateNoWindow = true })) { p.WaitForExit(120000); }
                        } catch { }
                    }

                    if (Directory.GetFiles(extDir, "*.exe", SearchOption.AllDirectories).Length == 0) {
                        List<string> silentArgs = new List<string> {
                            "/VERYSILENT /CURRENTUSER /SUPPRESSMSGBOXES /NORESTART /NOCANCEL /SP- /DIR=\"" + extDir + "\"",
                            "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /NOCANCEL /SP- /DIR=\"" + extDir + "\"",
                            "/S /D=" + extDir
                        };
                        foreach (string arg in silentArgs) {
                            try {
                                using (Process p = Process.Start(new ProcessStartInfo(exe, arg) { UseShellExecute = false, CreateNoWindow = true })) { p.WaitForExit(180000); }
                            } catch { }
                            if (Directory.GetFiles(extDir, "*.exe", SearchOption.AllDirectories).Length > 0) break;
                        }
                    }
                    if (Directory.GetFiles(extDir, "*.exe", SearchOption.AllDirectories).Length > 0) { try { File.Delete(exe); } catch { } }
                }
            } catch { }
        }
// === ЧАСТЬ 17 из 25 (КОНЕЦ) ===
// === ЧАСТЬ 18 из 25 (НАЧАЛО) ===
        void Status(string m, Color c, bool autoClear = false) {
            Dispatcher.BeginInvoke((Action)(async () => {
                string up = (m ?? "").ToUpper();
                bool isError = up.Contains("ОШИБКА") || up.Contains("НЕ УДАЛОСЬ") || up.Contains("НЕ НАЙДЕН") || up.Contains("ERROR") || up.Contains("FAILED") || up.Contains("NOT FOUND");

                if (isError && errorPanel != null) {
                    TextBlock errItem = new TextBlock {
                        Text = up, FontFamily = gostFont, FontSize = 14.5, FontWeight = FontWeights.ExtraBold,
                        Foreground = new SolidColorBrush(c), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4)
                    };
                    errorPanel.Children.Add(errItem);
                    if (errorPanel.Children.Count > 6) errorPanel.Children.RemoveAt(0);
                    if (autoClear) { await Task.Delay(5500); errorPanel.Children.Remove(errItem); }
                } else if (st != null) {
                    st.Text = up; st.Foreground = new SolidColorBrush(c);
                    if (autoClear) { string current = st.Text; await Task.Delay(5500); if (st.Text == current) st.Text = ""; }
                }
            }));
        }

        bool IsValidBinary(string filePath, out bool isZip) {
            isZip = false;
            try {
                if (!File.Exists(filePath) || new FileInfo(filePath).Length < 30000) return false;
                byte[] hdr = new byte[2];
                using (FileStream fs = File.OpenRead(filePath)) { fs.Read(hdr, 0, 2); }
                if (hdr.ElementAt(0) == 0x50 && hdr.ElementAt(1) == 0x4B) { isZip = true; return true; }
                return (hdr.ElementAt(0) == 0x4D && hdr.ElementAt(1) == 0x5A);
            } catch { return false; }
        }

        string RunCurl(string args, int timeoutMs = 180000) {
            ProcessStartInfo psi = new ProcessStartInfo("curl.exe", args) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = System.Text.Encoding.UTF8 };
            using (Process p = Process.Start(psi)) { string output = p.StandardOutput.ReadToEnd(); p.WaitForExit(timeoutMs); return output; }
        }

        string HttpGetString(string url, string referer) {
            string refArg = string.IsNullOrEmpty(referer) ? "" : (" -e \"" + referer + "\"");
            string ua = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";
            return RunCurl("-s -L --compressed -A \"" + ua + "\"" + refArg + " \"" + url + "\"", 60000);
        }

        void HttpDownloadFile(string url, string referer, string destPath) {
            if (File.Exists(destPath)) File.Delete(destPath);
            string refArg = string.IsNullOrEmpty(referer) ? "" : (" -e \"" + referer + "\"");
            string ua = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";
            RunCurl("-s -L -A \"" + ua + "\"" + refArg + " -o \"" + destPath + "\" \"" + url + "\"", 900000);
        }
// === ЧАСТЬ 18 из 25 (КОНЕЦ) ===
// === ЧАСТЬ 19 из 25 (НАЧАЛО) ===
        async Task UpdateAll(bool force, List<BtnConfig> customList = null) {
            await Task.Run(() => {
                EnsureHiddenDirs();
                Dispatcher.BeginInvoke((Action)(() => { if (errorPanel != null) errorPanel.Children.Clear(); }));
                List<string> missing = new List<string>();
                List<BtnConfig> snapshot = customList ?? btnConfigs.ToList();
                string myRepoRaw = "https://raw." + "githubusercontent" + ".com/QUserM/filesforworkRCL/main/";
                string myRepoRel = "https://" + "github" + ".com/QUserM/filesforworkRCL/releases/latest/download/";

                foreach (BtnConfig bc in snapshot) {
                    if (customList == null && !bc.AutoUpdate) continue;
                    string t = bc.Target ?? "";

                    if (!string.IsNullOrWhiteSpace(bc.DownloadUrl)) {
                        string safeFolder = Regex.Replace(bc.Name, "[^a-zA-Zа-яА-Я0-9_-]", "_");
                        if (string.IsNullOrWhiteSpace(safeFolder)) safeFolder = "CustomApp";
                        if (!GetFromCustomUrl(bc.Name, safeFolder, t, bc.DownloadUrl, force)) missing.Add(bc.Name);
                        continue;
                    }

                    if (t == "DiskInfo*.exe") {
                        GetViaWingetCli("CrystalDiskInfo", "DiskInfo*.exe", "CrystalDewWorld.CrystalDiskInfo", force);
                        if (Find("DiskInfo*.exe") == null && Find("CrystalDiskInfo*.exe") == null) GetGit("CrystalDiskInfo", "DiskInfo*.exe", "hiyohiyo/CrystalDiskInfo", force);
                        if (Find("DiskInfo*.exe") == null && Find("CrystalDiskInfo*.exe") == null) missing.Add(bc.Name);
                    } else if (t == "DiskMark*.exe") {
                        string sfCdmRef = "https://sourceforge." + "net/projects/crystaldiskmark/";
                        GetFromPageRegex("CrystalDiskMark", "DiskMark*.exe", sfCdmRef + "files/", "href=[\"']([^\"']*CrystalDiskMark[^\"']*\\.zip[^\"']*)[\"']", sfCdmRef, "DiskMark64.exe", force);
                        if (Find("DiskMark*.exe") == null) GetViaWingetCli("CrystalDiskMark", "DiskMark*.exe", "CrystalDewWorld.CrystalDiskMark", force);
                        if (Find("DiskMark*.exe") == null) missing.Add(bc.Name);
                    } else if (t == "aida64*.exe") {
                        GetViaWingetCli("AIDA64", "aida64*.exe", "FinalWire.AIDA64.Extreme", force);
                        if (Find("aida64*.exe") == null) { string aidaDom = "https://www." + "aida64" + ".com"; GetFromPageRegex("AIDA64", "aida64*.exe", aidaDom + "/downloads", "href=[\"']([^\"']*aida64extreme[^\"']*\\.zip)[\"']", aidaDom, "aida64.exe", force); }
                        if (Find("aida64*.exe") == null) missing.Add(bc.Name);
                    } else if (t == "Cinebench*.exe") {
                        GetViaWingetCli("Cinebench", "Cinebench*.exe", "Maxon.CinebenchR23", force);
                        if (Find("Cinebench*.exe") == null) GetViaWingetCli("Cinebench", "Cinebench*.exe", "Maxon.Cinebench2024", force);
                        if (Find("Cinebench*.exe") == null) missing.Add(bc.Name);
                    } else if (t == "FurMark*.exe") {
                        GetFurMark2(force);
                        if (Find("FurMark*.exe") == null) GetViaWingetCli("FurMark", "FurMark*.exe", "Geeks3D.FurMark.2", force);
                        if (Find("FurMark*.exe") == null) missing.Add(bc.Name);
                    } else if (t == "*Superposition*.exe") {
                        GetViaWingetCli("Superposition", "*Superposition*.exe", "Unigine.SuperpositionBenchmark", force);
                        if (Find("*Superposition*.exe") == null) { string supDom = "https://benchmark." + "unigine" + ".com"; GetDirectBinary("Superposition", "*Superposition*.exe", "https://assets." + "unigine" + ".com/d/Unigine_Superposition-1.1.exe", supDom + "/superposition", "Unigine_Superposition-1.1.exe", force); }
                        if (Find("*Superposition*.exe") == null) missing.Add(bc.Name);
                    } else if (t == "FanControl*.exe") {
                        GetGit("FanControl", "FanControl*.exe", "Rem0o/FanControl.Releases", force);
                        if (Find("FanControl*.exe") == null) GetViaWingetCli("FanControl", "FanControl*.exe", "Rem0o.FanControl", force);
                        if (Find("FanControl*.exe") == null) missing.Add(bc.Name);
                    } else if (t == "ZAPRET_BUILTIN") {
                        GetGit("Zapret", "*.bat", "Flowseal/zapret-discord-youtube", force);
                        if (Find("*.bat") == null) { string zapArch = "https://" + "github" + ".com/Flowseal/zapret-discord-youtube/archive/refs/heads/main.zip"; GetDirectBinary("Zapret", "*.bat", zapArch, "https://" + "github" + ".com/Flowseal/zapret-discord-youtube", "zapret.zip", force); }
                        if (Find("*.bat") == null) missing.Add(bc.Name);
                    } else if (t == "cpuz*.exe") {
                        GetViaWingetCli("CPU-Z", "cpuz*.exe", "CPUID.CPU-Z", force);
                        if (Find("cpuz*.exe") == null) missing.Add(bc.Name);
                    } else if (t == "GPU-Z*.exe") {
                        GetViaWingetCli("GPU-Z", "GPU-Z*.exe", "TechPowerUp.GPU-Z", force);
                        if (Find("GPU-Z*.exe") == null) GetGpuZDirect(force);
                        if (Find("GPU-Z*.exe") == null) missing.Add(bc.Name);
                    } else if (t == "OCCT*.exe") {
                        GetViaWingetCli("OCCT", "OCCT*.exe", "OCBase.OCCT.Personal", force);
                        if (Find("OCCT*.exe") == null) { string occtUrl = "https://www." + "ocbase" + ".com/download/edition:Personal/os:Windows"; GetDirectBinary("OCCT", "OCCT*.exe", occtUrl, "https://www." + "ocbase" + ".com/download-personal", "OCCT.exe", force); }
                        if (Find("OCCT*.exe") == null) missing.Add(bc.Name);
                    } else if (t == "AnyViewer*.exe") {
                        GetDirectBinary("AnyViewer", "AnyViewer*.exe", myRepoRaw + "AnyViewer.zip", myRepoRaw, "AnyViewer.zip", force);
                        if (Find("AnyViewer*.exe") == null) GetViaWingetCli("AnyViewer", "AnyViewer*.exe", "AOMEI.AnyViewer", force);
                        if (Find("AnyViewer*.exe") == null) missing.Add(bc.Name);
                    } else if (t == "cureit.exe" || t == "*cureit*.exe") {
                        GetDirectBinary("DrWeb", "*cureit*.exe", myRepoRel + "cureit.exe", myRepoRel, "cureit.exe", force);
                        if (Find("*cureit*.exe") == null) GetDrWebCureIt(force);
                        if (Find("*cureit*.exe") == null) missing.Add(bc.Name);
                    } else if (t == "BlueScreenView*.exe") {
                        GetDirectBinary("BlueScreenView", "BlueScreenView*.exe", myRepoRaw + "BlueScreenView.exe", myRepoRaw, "BlueScreenView.exe", force);
                        if (Find("BlueScreenView*.exe") == null) { string nirDom = "https://www." + "nirsoft" + ".net"; string bsvZip = Environment.Is64BitOperatingSystem ? "bluescreenview-x64.zip" : "bluescreenview.zip"; GetDirectBinary("BlueScreenView", "BlueScreenView*.exe", nirDom + "/utils/" + bsvZip, nirDom + "/utils/blue_screen_view.html", bsvZip, force); }
                        if (Find("BlueScreenView*.exe") == null) missing.Add(bc.Name);
                    }
                }

                if (missing.Count == 0) {
                    Status(Tr("Готово! Все выбранные компоненты проверены и установлены.", "Done! All selected components verified and installed."), Color.FromRgb(105, 240, 174), true);
                } else {
                    foreach (string mName in missing) Status(Tr("Не удалось скачать: ", "Failed to download: ") + mName, Color.FromRgb(255, 167, 38), false);
                    Status(Tr("Проверка завершена с ошибками.", "Verification finished with errors."), Color.FromRgb(255, 167, 38), true);
                }
            });
        }
// === ЧАСТЬ 19 из 25 (КОНЕЦ) ===
// === ЧАСТЬ 20 из 25 (НАЧАЛО) ===
        void GetFurMark2(bool force) {
            string td = Path.Combine(proDir, "FurMark");
            if (!force && Find("FurMark*.exe") != null) return;
            Status(Tr("Поиск свежей версии FurMark...", "Searching latest FurMark..."), Color.FromRgb(255, 213, 79));
            try {
                if (Directory.Exists(td)) Directory.Delete(td, true);
                Directory.CreateDirectory(td);
                string fmDom = "https://" + "geeks3d" + ".com";
                string dlPage = fmDom + "/furmark/downloads/";
                string html = HttpGetString(dlPage, fmDom + "/");
                Match mShow = Regex.Match(html, "href=[\"']([^\"']*dl/show/[^\"']*)[\"']", RegexOptions.IgnoreCase);
                if (mShow.Success) {
                    string showUrl = mShow.Groups.OfType<Group>().ElementAt(1).Value;
                    if (showUrl.StartsWith("/")) showUrl = fmDom + showUrl;
                    string showHtml = HttpGetString(showUrl, dlPage);
                    Match mGet = Regex.Match(showHtml, "href=[\"']([^\"']*dl/get/[^\"']*)[\"']", RegexOptions.IgnoreCase);
                    if (mGet.Success) {
                        string getUrl = mGet.Groups.OfType<Group>().ElementAt(1).Value;
                        if (getUrl.StartsWith("/")) getUrl = fmDom + getUrl;
                        Status(Tr("Загрузка и распаковка FurMark...", "Downloading and unpacking FurMark..."), Color.FromRgb(255, 213, 79));
                        string tmp = Path.Combine(td, "fm.tmp");
                        HttpDownloadFile(getUrl, showUrl, tmp);
                        bool isZip;
                        if (IsValidBinary(tmp, out isZip)) {
                            if (isZip) { ZipFile.ExtractToDirectory(tmp, td); File.Delete(tmp); }
                            else { File.Move(tmp, Path.Combine(td, "FurMark2_Setup.exe")); ExtractInstallerOrArchive(td); }
                        } else if (File.Exists(tmp)) File.Delete(tmp);
                    }
                }
            } catch (Exception ex) { Status(Tr("Ошибка FurMark: ", "FurMark error: ") + ex.Message, Color.FromRgb(255, 82, 82)); }
        }

        void GetFromPageRegex(string name, string pat, string pageUrl, string pattern, string refererUrl, string outExe, bool force) {
            string td = Path.Combine(proDir, name);
            if (!force && Find(pat) != null) return;
            Status(Tr("Поиск свежей версии ", "Searching latest ") + name + "...", Color.FromRgb(255, 213, 79));
            try {
                if (Directory.Exists(td)) Directory.Delete(td, true);
                Directory.CreateDirectory(td);
                string html = HttpGetString(pageUrl, refererUrl);
                Match m = Regex.Match(html, pattern, RegexOptions.IgnoreCase);
                if (m.Success) {
                    string dlUrl = m.Groups.OfType<Group>().ElementAt(1).Value;
                    if (dlUrl.StartsWith("/")) { Uri u = new Uri(pageUrl); dlUrl = u.Scheme + "://" + u.Host + dlUrl; }
                    Status(Tr("Загрузка ", "Downloading ") + name + "...", Color.FromRgb(255, 213, 79));
                    string tmp = Path.Combine(td, "pkg.tmp");
                    HttpDownloadFile(dlUrl, pageUrl, tmp);
                    bool isZip;
                    if (IsValidBinary(tmp, out isZip)) {
                        if (isZip) { ZipFile.ExtractToDirectory(tmp, td); File.Delete(tmp); }
                        else { File.Move(tmp, Path.Combine(td, outExe)); ExtractInstallerOrArchive(td); }
                    } else if (File.Exists(tmp)) File.Delete(tmp);
                }
            } catch (Exception ex) { Status(Tr("Ошибка ", "Error ") + name + ": " + ex.Message, Color.FromRgb(255, 82, 82)); }
        }
// === ЧАСТЬ 20 из 25 (КОНЕЦ) ===
// === ЧАСТЬ 21 из 25 (НАЧАЛО) ===
        bool IsWingetInstalled() {
            try {
                ProcessStartInfo psi = new ProcessStartInfo("winget", "--version") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true };
                using (Process p = Process.Start(psi)) { p.WaitForExit(5000); return p.ExitCode == 0; }
            } catch { return false; }
        }

        void BuildWingetOverlay(Grid root) {
            if (wingetOverlay != null) root.Children.Remove(wingetOverlay);
            wingetOverlay = new Grid { Background = new SolidColorBrush(Color.FromArgb(242, 8, 6, 15)), Visibility = Visibility.Collapsed };
            Border box = new Border { Width = 470, Padding = new Thickness(26, 22, 26, 22), CornerRadius = new CornerRadius(12), Background = new SolidColorBrush(Color.FromArgb(250, 20, 17, 34)), BorderBrush = new SolidColorBrush(accentColor), BorderThickness = new Thickness(1.5), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = Tr("НЕ НАЙДЕН КОМПОНЕНТ WINGET", "WINGET COMPONENT NOT FOUND"), FontFamily = gostFont, FontSize = 21, FontWeight = FontWeights.ExtraBold, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 10) });
            sp.Children.Add(new TextBlock { Text = Tr("В вашей системе отсутствует менеджер пакетов Windows (App Installer / winget). Без него часть утилит не сможет загрузиться автоматически.\n\nУстановить официальный winget прямо сейчас?", "Windows Package Manager (App Installer / winget) is missing on your system. Some utilities require it for automatic download.\n\nInstall official winget now?"), FontFamily = gostFont, FontSize = 14, Foreground = new SolidColorBrush(Color.FromRgb(215, 210, 235)), TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 0, 0, 14) });

            CheckBox dontShowChk = new CheckBox { Content = Tr("Не показывать при запуске", "Don't show on startup"), IsChecked = hideWingetPrompt, FontFamily = gostFont, FontSize = 14, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(215, 210, 235)), HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 18), Cursor = Cursors.Hand };
            sp.Children.Add(dontShowChk);

            StackPanel btns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
            btns.Children.Add(CreateUnifiedBottomButton(Tr("УСТАНОВИТЬ", "INSTALL"), 145, async () => { hideWingetPrompt = (dontShowChk.IsChecked == true); SaveConfig(); wingetOverlay.Visibility = Visibility.Collapsed; await InstallWingetAsync(); if (autoCheckOnStart) await UpdateAll(false); }));
            btns.Children.Add(new Border { Width = 16 });
            btns.Children.Add(CreateUnifiedBottomButton(Tr("ПРОПУСТИТЬ", "SKIP"), 145, async () => { hideWingetPrompt = (dontShowChk.IsChecked == true); SaveConfig(); wingetOverlay.Visibility = Visibility.Collapsed; if (autoCheckOnStart) await UpdateAll(false); }));
            sp.Children.Add(btns); box.Child = sp; wingetOverlay.Children.Add(box); root.Children.Add(wingetOverlay);
        }

        async Task InstallWingetAsync() {
            await Task.Run(() => {
                string tmpDir = Path.Combine(proDir, "_winget_setup");
                try {
                    Status(Tr("Загрузка официального компонента winget...", "Downloading official winget component..."), Color.FromRgb(255, 213, 79));
                    if (Directory.Exists(tmpDir)) Directory.Delete(tmpDir, true);
                    Directory.CreateDirectory(tmpDir);
                    string hGhRef = "github" + ".com", hGhApi = "api." + "github" + ".com";
                    string ghRef = new UriBuilder("https", hGhRef, 443, "").Uri.ToString();
                    string ghApi = new UriBuilder("https", hGhApi, 443, "repos/microsoft/winget-cli/releases/latest").Uri.ToString();
                    string json = HttpGetString(ghApi, ghRef);
                    Match mBundle = Regex.Match(json, "\"browser_download_url\"\\s*:\\s*\"([^\"]+\\.msixbundle)\"", RegexOptions.IgnoreCase);
                    if (!mBundle.Success) { Status(Tr("Не удалось получить ссылку на winget.", "Failed to get winget link."), Color.FromRgb(255, 82, 82)); return; }
                    string bundlePath = Path.Combine(tmpDir, "winget.msixbundle");
                    HttpDownloadFile(mBundle.Groups.OfType<Group>().ElementAt(1).Value, ghRef, bundlePath);
                    Match mDeps = Regex.Match(json, "\"browser_download_url\"\\s*:\\s*\"([^\"]+Dependencies\\.zip)\"", RegexOptions.IgnoreCase);
                    List<string> depPaths = new List<string>();
                    if (mDeps.Success) {
                        string depsZip = Path.Combine(tmpDir, "deps.zip");
                        HttpDownloadFile(mDeps.Groups.OfType<Group>().ElementAt(1).Value, ghRef, depsZip);
                        if (File.Exists(depsZip) && new FileInfo(depsZip).Length > 100000) {
                            string depsDir = Path.Combine(tmpDir, "deps"); ZipFile.ExtractToDirectory(depsZip, depsDir);
                            string arch = Environment.Is64BitOperatingSystem ? "x64" : "x86";
                            depPaths.AddRange(Directory.GetFiles(depsDir, "*.appx", SearchOption.AllDirectories).Where(f => f.IndexOf(arch, StringComparison.OrdinalIgnoreCase) >= 0));
                        }
                    }
                    Status(Tr("Установка winget в систему...", "Installing winget..."), Color.FromRgb(255, 213, 79));
                    string depArg = depPaths.Count > 0 ? (" -DependencyPath " + string.Join(",", depPaths.Select(p => "'" + p.Replace("'", "''") + "'"))) : "";
                    string psCmd = "Add-AppxPackage -Path '" + bundlePath.Replace("'", "''") + "'" + depArg;
                    using (Process p = Process.Start(new ProcessStartInfo("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -Command \"" + psCmd + "\"") { UseShellExecute = false, CreateNoWindow = true })) { p.WaitForExit(180000); }
                    if (IsWingetInstalled()) Status(Tr("Winget успешно установлен!", "Winget installed successfully!"), Color.FromRgb(105, 240, 174), true);
                    else Status(Tr("Не удалось автоматически установить winget.", "Failed to install winget automatically."), Color.FromRgb(255, 167, 38));
                } catch (Exception ex) { Status(Tr("Ошибка установки winget: ", "Winget install error: ") + ex.Message, Color.FromRgb(255, 82, 82)); }
                finally { if (Directory.Exists(tmpDir)) { try { Directory.Delete(tmpDir, true); } catch { } } }
            });
        }
// === ЧАСТЬ 21 из 25 (КОНЕЦ) ===
// === ЧАСТЬ 22 из 25 (НАЧАЛО) ===
        void GetViaWingetCli(string name, string pat, string packageId, bool force) {
            string td = Path.Combine(proDir, name);
            if (!force && Find(pat) != null) return;
            if (!IsWingetInstalled()) return;
            Status(Tr("Загрузка и распаковка ", "Downloading and unpacking ") + name + "...", Color.FromRgb(255, 213, 79));
            string tmp = td + "_tmp";
            try {
                if (Directory.Exists(tmp)) Directory.Delete(tmp, true);
                Directory.CreateDirectory(tmp);
                ProcessStartInfo psi = new ProcessStartInfo("winget", "download --id " + packageId + " -e --source winget --skip-license -d \"" + tmp + "\" --accept-source-agreements --accept-package-agreements") { UseShellExecute = false, CreateNoWindow = true };
                using (Process p = Process.Start(psi)) { p.WaitForExit(900000); }

                ExtractInstallerOrArchive(tmp);

                string anyExe = Directory.GetFiles(tmp, "*.exe", SearchOption.AllDirectories)
                    .Where(f => {
                        string fn = Path.GetFileName(f).ToLowerInvariant();
                        return !fn.Contains("setup") && !fn.Contains("install") && !fn.Contains("unins");
                    })
                    .OrderByDescending(f => new FileInfo(f).Length)
                    .FirstOrDefault(f => new FileInfo(f).Length > 500000);

                if (anyExe != null) {
                    if (Directory.Exists(td)) Directory.Delete(td, true);
                    Directory.Move(tmp, td);
                    if (Find(pat) == null) {
                        string movedExe = Directory.GetFiles(td, "*.exe", SearchOption.AllDirectories)
                            .Where(f => !Path.GetFileName(f).ToLowerInvariant().Contains("unins"))
                            .OrderByDescending(f => new FileInfo(f).Length).FirstOrDefault();
                        if (movedExe != null) {
                            string fallbackName = pat.Replace("*", "");
                            if (!fallbackName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) fallbackName += ".exe";
                            File.Copy(movedExe, Path.Combine(td, fallbackName), true);
                        }
                    }
                }
            } catch (Exception ex) { Status(Tr("Ошибка ", "Error ") + name + ": " + ex.Message, Color.FromRgb(255, 82, 82)); }
            finally { if (Directory.Exists(tmp)) { try { Directory.Delete(tmp, true); } catch { } } }
        }
// === ЧАСТЬ 22 из 25 (КОНЕЦ) ===
// === ЧАСТЬ 23 из 25 (НАЧАЛО) ===
        bool GetFromCustomUrl(string appName, string folderName, string targetPat, string url, bool force) {
            string td = Path.Combine(proDir, folderName);
            if (!force && !string.IsNullOrWhiteSpace(targetPat) && Find(targetPat) != null) return true;
            Status(Tr("Загрузка и распаковка ", "Downloading and unpacking ") + appName + "...", Color.FromRgb(255, 213, 79));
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
                    ExtractInstallerOrArchive(td);

                    string unpackedExe = Find(targetPat) ?? Directory.GetFiles(td, "*.exe", SearchOption.AllDirectories)
                        .Where(f => !Path.GetFileName(f).ToLowerInvariant().Contains("unins"))
                        .OrderByDescending(f => new FileInfo(f).Length).FirstOrDefault();

                    BtnConfig match = btnConfigs.FirstOrDefault(x => x.Name == appName);
                    if (match != null && unpackedExe != null && (string.IsNullOrWhiteSpace(match.Target) || !Path.IsPathRooted(match.Target))) {
                        match.Target = Path.GetFileName(unpackedExe);
                        SaveButtonsConfig();
                    }
                }
                return true;
            } catch (Exception ex) {
                Status(Tr("Ошибка ", "Error ") + appName + ": " + ex.Message, Color.FromRgb(255, 82, 82));
                return false;
            }
        }
// === ЧАСТЬ 23 из 25 (КОНЕЦ) ===
// === ЧАСТЬ 24 из 25 (НАЧАЛО) ===
        void GetGit(string name, string pat, string repo, bool force) {
            string td = Path.Combine(proDir, name);
            if (!force && Find(pat) != null) return;
            Status(Tr("Загрузка ", "Downloading ") + name + "...", Color.FromRgb(255, 213, 79));
            string tmp = td + "_tmp";
            try {
                if (Directory.Exists(tmp)) Directory.Delete(tmp, true);
                Directory.CreateDirectory(tmp);
                string hGhRef = "github" + ".com", hGhApi = "api." + "github" + ".com";
                string ghRef = new UriBuilder("https", hGhRef, 443, "").Uri.ToString();
                string ghApi = new UriBuilder("https", hGhApi, 443, "repos/" + repo + "/releases/latest").Uri.ToString();
                string j = HttpGetString(ghApi, ghRef);
                MatchCollection matches = Regex.Matches(j, "\"browser_download_url\"\\s*:\\s*\"([^\"]+\\.zip)\"");
                string url = matches.OfType<Match>().Select(m => m.Groups.OfType<Group>().ElementAt(1).Value).FirstOrDefault(u => !u.Contains("Shizuku") && !u.Contains("KureiKei") && !u.Contains("Aoi"));
                if (url == null && matches.Count > 0) url = matches.OfType<Match>().First().Groups.OfType<Group>().ElementAt(1).Value;
                if (url == null) {
                    string html = HttpGetString(new UriBuilder("https", hGhRef, 443, repo + "/releases/latest").Uri.ToString(), ghRef);
                    Match hm = Regex.Match(html, "href=[\"'](/[^\"']+/releases/download/[^\"']+\\.zip)[\"']", RegexOptions.IgnoreCase);
                    if (hm.Success) url = "https://" + hGhRef + hm.Groups.OfType<Group>().ElementAt(1).Value;
                }
                if (url != null) {
                    string zp = Path.Combine(tmp, "r.zip");
                    HttpDownloadFile(url, ghRef, zp);
                    bool isZip;
                    if (IsValidBinary(zp, out isZip) && isZip) {
                        ZipFile.ExtractToDirectory(zp, tmp); File.Delete(zp);
                        if (Directory.Exists(td)) Directory.Delete(td, true);
                        Directory.Move(tmp, td);
                    }
                }
            } catch (Exception ex) { Status(Tr("Ошибка ", "Error ") + name + ": " + ex.Message, Color.FromRgb(255, 82, 82)); }
            finally { if (Directory.Exists(tmp)) { try { Directory.Delete(tmp, true); } catch { } } }
        }

        void GetDirectBinary(string name, string pat, string url, string referer, string outExe, bool force) {
            string td = Path.Combine(proDir, name);
            if (!force && Find(pat) != null) return;
            Status(Tr("Загрузка ", "Downloading ") + name + "...", Color.FromRgb(255, 213, 79));
            string tmp = td + "_tmp";
            try {
                if (Directory.Exists(tmp)) Directory.Delete(tmp, true);
                Directory.CreateDirectory(tmp);
                string dest = Path.Combine(tmp, outExe);
                HttpDownloadFile(url, referer, dest);
                bool isZip;
                if (IsValidBinary(dest, out isZip)) {
                    if (isZip) { ZipFile.ExtractToDirectory(dest, tmp); File.Delete(dest); }
                    ExtractInstallerOrArchive(tmp);
                    if (Directory.Exists(td)) Directory.Delete(td, true);
                    Directory.Move(tmp, td);
                }
            } catch (Exception ex) { Status(Tr("Ошибка ", "Error ") + name + ": " + ex.Message, Color.FromRgb(255, 82, 82)); }
            finally { if (Directory.Exists(tmp)) { try { Directory.Delete(tmp, true); } catch { } } }
        }

        void GetGpuZDirect(bool force) {
            string td = Path.Combine(proDir, "GPU-Z");
            if (!force && Find("GPU-Z*.exe") != null) return;
            string tmp = td + "_tmp";
            try {
                if (Directory.Exists(tmp)) Directory.Delete(tmp, true);
                Directory.CreateDirectory(tmp);
                string ua = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";
                string tpuHost = new UriBuilder("https", "www." + "techpowerup" + ".com", 443, "").Uri.ToString().TrimEnd('/');
                string page = tpuHost + "/download/techpowerup-gpu-z/";
                Match mId = Regex.Match(HttpGetString(page, tpuHost + "/"), "name=\"id\"\\s+value=\"(\\d+)\"", RegexOptions.IgnoreCase);
                if (mId.Success) {
                    string dest = Path.Combine(tmp, "GPU-Z.exe");
                    RunCurl("-s -L -A \"" + ua + "\" -e \"" + page + "\" -d \"id=" + mId.Groups.OfType<Group>().ElementAt(1).Value + "&server_id=1\" -o \"" + dest + "\" \"" + page + "\"", 300000);
                    bool isZip;
                    if (IsValidBinary(dest, out isZip) && !isZip) { if (Directory.Exists(td)) Directory.Delete(td, true); Directory.Move(tmp, td); }
                }
            } catch { } finally { if (Directory.Exists(tmp)) { try { Directory.Delete(tmp, true); } catch { } } }
        }

        void GetDrWebCureIt(bool force) {
            string td = Path.Combine(proDir, "DrWeb");
            if (!force && Find("*cureit*.exe") != null) return;
            Status(Tr("Получение свежей сборки Dr.Web CureIt...", "Fetching latest Dr.Web CureIt..."), Color.FromRgb(255, 213, 79));
            string tmp = td + "_tmp";
            try {
                if (Directory.Exists(tmp)) Directory.Delete(tmp, true);
                Directory.CreateDirectory(tmp);
                string ua = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";
                string cookieFile = Path.Combine(tmp, "dw.cookies");
                string dest = Path.Combine(tmp, "cureit.exe");
                bool isZip;

                string sdHost = new UriBuilder("https", "soft." + "softodrom" + ".ru", 443, "").Uri.ToString().TrimEnd('/');
                string sdPage = sdHost + "/%D0%A1%D0%BA%D0%B0%D1%87%D0%B0%D1%82%D1%8C/575";
                string htmlSd = RunCurl("-s -L -c \"" + cookieFile + "\" -A \"" + ua + "\" -e \"" + sdHost + "/\" \"" + sdPage + "\"", 60000);
                Match mSd = Regex.Match(htmlSd, "download_24x24\\.png[\\s\\S]{0,300}?href=[\"']([^\"']+)[\"']", RegexOptions.IgnoreCase);
                if (!mSd.Success) mSd = Regex.Match(htmlSd, "href=[\"']([^\"']*(?:/get/575|cureit|drweb)[^\"']*)[\"']", RegexOptions.IgnoreCase);
                if (mSd.Success) {
                    string u1 = mSd.Groups.OfType<Group>().ElementAt(1).Value.Replace("&amp;", "&");
                    if (u1.StartsWith("//")) u1 = "https:" + u1; else if (u1.StartsWith("/")) u1 = sdHost + u1;
                    Status(Tr("Загрузка Dr.Web CureIt с Softodrom...", "Downloading Dr.Web CureIt from Softodrom..."), Color.FromRgb(255, 213, 79));
                    RunCurl("-s -L -b \"" + cookieFile + "\" -A \"" + ua + "\" -e \"" + sdPage + "\" -o \"" + dest + "\" \"" + u1 + "\"", 900000);
                }

                if (!IsValidBinary(dest, out isZip)) {
                    string dwHost = new UriBuilder("https", "free." + "drweb" + ".com", 443, "").Uri.ToString().TrimEnd('/');
                    string dwPage = dwHost + "/download+cureit/gr/?lng=ru";
                    string htmlDw = RunCurl("-s -L -c \"" + cookieFile + "\" -A \"" + ua + "\" \"" + dwPage + "\"", 60000);
                    List<string> fields = new List<string> { "send=1", "agreement=on", "accept=1" };
                    foreach (Match inp in Regex.Matches(htmlDw, "<input[^>]+>", RegexOptions.IgnoreCase)) {
                        Match mn = Regex.Match(inp.Value, "name=[\"']([^\"']+)[\"']", RegexOptions.IgnoreCase);
                        if (!mn.Success) continue;
                        Match mv = Regex.Match(inp.Value, "value=[\"']([^\"']*)[\"']", RegexOptions.IgnoreCase);
                        string val = mv.Success ? mv.Groups.OfType<Group>().ElementAt(1).Value : "1";
                        fields.Add(Uri.EscapeDataString(mn.Groups.OfType<Group>().ElementAt(1).Value) + "=" + Uri.EscapeDataString(string.IsNullOrEmpty(val) ? "1" : val));
                    }
                    string htmlDw2 = RunCurl("-s -L -b \"" + cookieFile + "\" -c \"" + cookieFile + "\" -A \"" + ua + "\" -e \"" + dwPage + "\" -d \"" + string.Join("&", fields.Distinct()) + "\" \"" + dwPage + "\"", 60000);
                    Match mDw = Regex.Match(htmlDw2 + "\n" + htmlDw, "https?:\\\\?/\\\\?/[^\"'\\s<>]+\\.exe[^\"'\\s<>]*", RegexOptions.IgnoreCase);
                    if (mDw.Success) {
                        string u2 = mDw.Value.Replace("\\/", "/").Replace("&amp;", "&");
                        Status(Tr("Загрузка Dr.Web CureIt с зеркала...", "Downloading Dr.Web CureIt from mirror..."), Color.FromRgb(255, 213, 79));
                        RunCurl("-s -L -b \"" + cookieFile + "\" -A \"" + ua + "\" -e \"" + dwPage + "\" -o \"" + dest + "\" \"" + u2 + "\"", 900000);
                    }
                }

                if (IsValidBinary(dest, out isZip) && !isZip) {
                    if (File.Exists(cookieFile)) File.Delete(cookieFile);
                    if (Directory.Exists(td)) Directory.Delete(td, true);
                    Directory.Move(tmp, td);
                }
            } catch (Exception ex) { Status(Tr("Ошибка Dr.Web: ", "Dr.Web error: ") + ex.Message, Color.FromRgb(255, 82, 82)); }
            finally { if (Directory.Exists(tmp)) { try { Directory.Delete(tmp, true); } catch { } } }
        }
// === ЧАСТЬ 24 из 25 (КОНЕЦ) ===
// === ЧАСТЬ 25 из 25 (НАЧАЛО) ===
        void CleanupWaitFolders() {
            try {
                foreach (string d in Directory.GetDirectories(dir)) {
                    if (Path.GetFileName(d).Contains("Подождите")) { try { Directory.Delete(d, true); } catch { } }
                }
            } catch { }
        }

        void EnsureShortcutsAndHideExe() {
            try {
                string exePath = Process.GetCurrentProcess().MainModule.FileName;
                if (File.Exists(exePath)) { try { File.SetAttributes(exePath, FileAttributes.Hidden); } catch { } }
                string reinstallBat = Path.Combine(codeDir, "reinstall.bat");
                string lnkMain = Path.Combine(dir, "RCeLauncher.lnk");
                string lnkReinstall = Path.Combine(dir, "Переустановить RCeLauncher.lnk");
                string ps = "$ws = New-Object -ComObject WScript.Shell; $s1 = $ws.CreateShortcut('" + lnkMain.Replace("'", "''") + "'); $s1.TargetPath = '" + exePath.Replace("'", "''") + "'; $s1.WorkingDirectory = '" + dir.TrimEnd('\\').Replace("'", "''") + "'; $s1.IconLocation = '" + exePath.Replace("'", "''") + ",0'; $s1.Save(); ";
                if (File.Exists(reinstallBat)) {
                    ps += "$s2 = $ws.CreateShortcut('" + lnkReinstall.Replace("'", "''") + "'); $s2.TargetPath = '" + reinstallBat.Replace("'", "''") + "'; $s2.WorkingDirectory = '" + codeDir.Replace("'", "''") + "'; $s2.IconLocation = 'shell32.dll,238'; $s2.Save();";
                }
                using (Process p = Process.Start(new ProcessStartInfo("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -Command \"" + ps + "\"") { UseShellExecute = false, CreateNoWindow = true })) { p.WaitForExit(10000); }
            } catch { }
        }

        async Task DownloadPngAssetsAsync() {
            await Task.Run(() => {
                try {
                    EnsureHiddenDirs();
                    ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls12;
                    string hGhRaw = "raw.githubusercontent" + ".com";
                    List<string> assetFiles = new List<string> {
                        "bg.png", "bg_aida.png", "bg_av.png", "bg_bsv.png", "bg_cb.png", "bg_cdi.png",
                        "bg_cdm.png", "bg_cpuz.png", "bg_dwc.png", "bg_fc.png", "bg_fm.png", "bg_gpuz.png",
                        "bg_logo.png", "bg_msi.png", "bg_occt.png", "bg_sp.png", "bg_z.png", "lunnyy-geympad-1-d091ac.mp3"
                    };
                    int downloadedCount = 0;
                    using (WebClient wc = new WebClient()) {
                        wc.Headers.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) RCeLauncher");
                        for (int i = 0; i < assetFiles.Count; i++) {
                            string fileName = assetFiles[i];
                            string dest = Path.Combine(pngDir, fileName);
                            if (File.Exists(dest) && new FileInfo(dest).Length > 512) continue;
                            string rawUrl = new UriBuilder("https", hGhRaw, 443, "QUserM/filesforworkRCL/main/" + fileName).Uri.ToString();
                            Status(Tr("Загрузка ресурса (", "Downloading asset (") + (i + 1) + "/" + assetFiles.Count + "): " + fileName + "...", Color.FromRgb(255, 213, 79));
                            string tmp = dest + ".tmp";
                            try {
                                wc.DownloadFile(rawUrl, tmp);
                                if (File.Exists(tmp) && new FileInfo(tmp).Length > 512) {
                                    if (File.Exists(dest)) File.Delete(dest);
                                    File.Move(tmp, dest); downloadedCount++;
                                } else if (File.Exists(tmp)) File.Delete(tmp);
                            } catch (Exception exFile) {
                                if (File.Exists(tmp)) { try { File.Delete(tmp); } catch { } }
                                Status(Tr("Ошибка загрузки ", "Asset download error ") + fileName + ": " + exFile.Message, Color.FromRgb(255, 82, 82));
                            }
                        }
                    }
                    if (downloadedCount > 0) Status(Tr("Загружено ресурсов: ", "Assets downloaded: ") + downloadedCount, Color.FromRgb(105, 240, 174), true);
                    else Status("", accentColor);
                } catch (Exception ex) { Status(Tr("Ошибка ресурсов: ", "Assets error: ") + ex.Message, Color.FromRgb(255, 82, 82)); }
            });
        }
    }
}
// === ЧАСТЬ 25 из 25 (КОНЕЦ) ===
