using System;
using System.Linq;
using System.IO;
using System.Globalization;
using Microsoft.Win32;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace CountdownDays
{
    public partial class DesktopWindow : Window
    {
        private const int GWL_EXSTYLE = -20;
        private const int GWL_HWNDPARENT = -8;
        private const int GWL_STYLE = -16;
        private const int WS_CHILD = 0x40000000;
        private const int WS_POPUP = unchecked((int)0x80000000);
        private const int WS_EX_TOOLWINDOW = 0x00000080;
        private const int WS_EX_APPWINDOW = 0x00040000;
        private const int WS_VISIBLE = 0x10000000;

        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOACTIVATE = 0x0010;
        private const uint SWP_FRAMECHANGED = 0x0020;

        [DllImport("user32.dll")]
        private static extern IntPtr SetParent(IntPtr hWndChild, IntPtr hWndNewParent);

        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr FindWindowEx(IntPtr parent, IntPtr child, string className, string windowName);

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter,
            int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessageTimeout(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam,
            uint fuFlags, uint uTimeout, out IntPtr lpdwResult);

        private const int HWND_BOTTOM = 1;
        // 设计基准尺寸，实际窗口尺寸 = 基准 × 缩放系数。
        private double _logicalWidth = 560;
        private double _logicalHeight = 260;
        private readonly CountdownDaysPlugin _plugin;
        private readonly DispatcherTimer _tickTimer;
        private readonly ScaleTransform _rootScaleTransform = new ScaleTransform(1, 1);
        private bool _positionRestored;
        private double _appliedScale = -1;
        private int _appliedStyle = -1;
        private string _appliedTextColor;
        private string _appliedAccentColor;
        private DateTime _lastAutoThemeCheck = DateTime.MinValue;
        private bool _autoLightTheme;

        public DesktopWindow(CountdownDaysPlugin plugin)
        {
            InitializeComponent();
            _plugin = plugin;
            RootBorder.RenderTransform = _rootScaleTransform;
            HeaderInitialize();
            ApplyTitles();
            _tickTimer = new DispatcherTimer(DispatcherPriority.Background)
            {
                Interval = TimeSpan.FromSeconds(1)
            };
            _tickTimer.Tick += (_, __) => Refresh();
            _tickTimer.Start();
            SourceInitialized += DesktopWindow_SourceInitialized;
            Refresh();
        }

        private void DesktopWindow_SourceInitialized(object sender, EventArgs e)
        {
            try
            {
                var hwnd = new WindowInteropHelper(this).Handle;
                EmbedIntoDesktopLayer(hwnd);
            }
            catch
            {
                // 桌面集成失败时退化为普通顶级窗口。
            }
        }

        private static void EmbedIntoDesktopLayer(IntPtr hwnd)
        {
            SetWindowLong(hwnd, GWL_HWNDPARENT, 0);
            var style = GetWindowLong(hwnd, GWL_STYLE);
            style &= ~WS_CHILD;
            style |= WS_POPUP;
            style |= WS_VISIBLE;
            SetWindowLong(hwnd, GWL_STYLE, style);

            var exStyle = GetWindowLong(hwnd, GWL_EXSTYLE);
            exStyle |= WS_EX_TOOLWINDOW;
            exStyle &= ~WS_EX_APPWINDOW;
            SetWindowLong(hwnd, GWL_EXSTYLE, exStyle);

            var workerW = ResolveWorkerW();
            if (workerW != IntPtr.Zero)
            {
                SetParent(hwnd, workerW);
                SetWindowPos(hwnd, new IntPtr(HWND_BOTTOM), 0, 0, 0, 0,
                    SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_FRAMECHANGED);
            }
        }

        private static IntPtr ResolveWorkerW()
        {
            IntPtr workerW = IntPtr.Zero;
            IntPtr result = IntPtr.Zero;
            // Progman 创建一个 WorkerW 用作桌面图标层
            var progman = FindWindowEx(IntPtr.Zero, IntPtr.Zero, "Progman", null);
            if (progman == IntPtr.Zero) return IntPtr.Zero;

            // 触发 WorkerW 的创建
            SendMessageTimeout(progman, 0x052C, new IntPtr(0xD), new IntPtr(0x1),
                0x0002, 1000, out result);

            // 枚举桌面窗口
            EnumWindows((hwnd, _) =>
            {
                IntPtr shellView = FindWindowEx(hwnd, IntPtr.Zero, "SHELLDLL_DefView", null);
                if (shellView != IntPtr.Zero)
                {
                    workerW = FindWindowEx(IntPtr.Zero, hwnd, "WorkerW", null);
                    return false;
                }
                return true;
            }, IntPtr.Zero);

            return workerW;
        }

        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        private void HeaderInitialize()
        {
        }

        private void ApplyTitles()
        {
            CompositionDaysUnit.Text = Strings.DaysUnit;
            FloatingDaysUnit.Text = Strings.DaysUnit;
            FloatingHoursUnit.Text = Strings.HoursUnit;
            FloatingMinutesUnit.Text = Strings.MinutesUnit;
            FloatingSecondsUnit.Text = Strings.SecondsUnit;
            OverlayDaysUnit.Text = Strings.DaysUnit;
        }

        public void ApplyConfig(CountdownConfig config)
        {
            Opacity = Math.Max(0.4, Math.Min(1.0, config.WindowOpacity / 100.0));
            ApplyAppearance(config);
            if (!double.IsNaN(config.WindowLeft) && !double.IsNaN(config.WindowTop))
            {
                Left = config.WindowLeft;
                Top = config.WindowTop;
                _positionRestored = true;
            }
            else
            {
                PositionAtCenterBottom();
            }
        }

        public void ApplyAppearance(CountdownConfig config)
        {
            var style = Math.Max(0, Math.Min(2, config.DesktopStyle));
            if (style != _appliedStyle)
            {
                ApplyDesktopStyle(style);
                _appliedStyle = style;
                // A style can change the logical window dimensions even when scale stays the same.
                _appliedScale = -1;
            }
            var scale = Math.Max(0.5, Math.Min(2.0, config.UiScale <= 0 ? 1.0 : config.UiScale));
            if (Math.Abs(scale - _appliedScale) > 0.001)
            {
                ApplyScale(scale);
                _appliedScale = scale;
            }

            if (config.TextColor != _appliedTextColor)
            {
                SetColorResource("CountdownForegroundBrush", config.TextColor, 0xFF, 0xFF, 0xFF);
                _appliedTextColor = config.TextColor;
            }

            if (config.AccentColor != _appliedAccentColor)
                _appliedAccentColor = config.AccentColor;

            ApplyWidgetTheme(config);
        }

        private void ApplyDesktopStyle(int style)
        {
            style = Math.Max(0, Math.Min(2, style));
            CompositionRoot.Visibility = style == 0 ? Visibility.Visible : Visibility.Collapsed;
            FloatingRoot.Visibility = style == 1 ? Visibility.Visible : Visibility.Collapsed;
            OverlayRoot.Visibility = style == 2 ? Visibility.Visible : Visibility.Collapsed;

            switch (style)
            {
                case 0:
                    _logicalWidth = 242;
                    _logicalHeight = 220;
                    RootBorder.Background = Brushes.Transparent;
                    RootBorder.BorderBrush = Brushes.Transparent;
                    RootBorder.BorderThickness = new Thickness(0);
                    RootBorder.CornerRadius = new CornerRadius(0);
                    RootBorder.Padding = new Thickness(0);
                    break;
                case 2:
                    _logicalWidth = 628;
                    _logicalHeight = 389;
                    RootBorder.Background = Brushes.Transparent;
                    RootBorder.BorderBrush = Brushes.Transparent;
                    RootBorder.BorderThickness = new Thickness(0);
                    RootBorder.CornerRadius = new CornerRadius(0);
                    RootBorder.Padding = new Thickness(0);
                    break;
                case 1:
                    // Match the 652 × 500 wallpaper-widget artboard.
                    _logicalWidth = 560;
                    _logicalHeight = 260;
                    RootBorder.Background = Brushes.Transparent;
                    RootBorder.BorderBrush = Brushes.Transparent;
                    RootBorder.BorderThickness = new Thickness(0);
                    RootBorder.CornerRadius = new CornerRadius(0);
                    RootBorder.Padding = new Thickness(0);
                    break;
            }

            RootBorder.Width = _logicalWidth;
            RootBorder.Height = _logicalHeight;
        }

        private void ApplyScale(double scale)
        {
            // 根内容保持固定逻辑尺寸（LogicalWidth×LogicalHeight），以中心为原点做 RenderTransform 缩放；
            // 窗口尺寸设为缩放后的足迹。两者精确相等，任何 scale 下内容都恰好填满窗口，
            // 不会出现「内容变大 + 窗口也变大 + 根上加 LayoutTransform」这种双重缩放导致的空白/裁剪。
            if (IsLoaded && Width > 0)
            {
                var centerX = Left + Width / 2;
                var centerY = Top + Height / 2;
                var newWidth = _logicalWidth * scale;
                var newHeight = _logicalHeight * scale;
                Width = newWidth;
                Height = newHeight;
                Left = centerX - newWidth / 2;
                Top = centerY - newHeight / 2;
                ClampToWorkArea();
            }
            else
            {
                // 初始化阶段窗口尚未定位，只设尺寸，位置交给 PositionAtCenterBottom。
                Width = _logicalWidth * scale;
                Height = _logicalHeight * scale;
            }

            _rootScaleTransform.ScaleX = scale;
            _rootScaleTransform.ScaleY = scale;
        }


        private void ApplyWidgetTheme(CountdownConfig config)
        {
            if (config.DesktopStyle == 0)
            {
                ApplyCompositionTheme(config);
                return;
            }
            if (config.DesktopStyle == 2)
            {
                ApplyOverlayTheme(config);
                return;
            }
            if (config.DesktopStyle != 1)
            {
                SetColorResource("CountdownAccentBrush", config.AccentColor, 0xC0, 0xFF, 0x9C);
                return;
            }
            var theme = Math.Max(0, Math.Min(2, config.FloatingWidgetTheme));
            var useLight = theme == 2 || (theme == 0 && ResolveAutomaticWidgetTheme());
            FloatingBackground.Background = new SolidColorBrush(useLight ? Color.FromRgb(0xF6,0xFA,0xF7) : Color.FromRgb(0x16,0x23,0x23));
            FloatingBackground.BorderBrush = new SolidColorBrush(useLight ? Color.FromRgb(0xE2,0xEC,0xE6) : Color.FromRgb(0x3C,0x50,0x4D));
            FloatingHeaderSeparator.Background = new SolidColorBrush(useLight ? Color.FromRgb(0xD2,0xE1,0xD9) : Color.FromRgb(0x39,0x4D,0x48));
            FloatingFooterSeparator.Background = new SolidColorBrush(useLight ? Color.FromRgb(0xD2,0xE1,0xD9) : Color.FromRgb(0x39,0x4D,0x48));
            FloatingDaysTile.Background = new SolidColorBrush(useLight ? Color.FromRgb(0xCC,0xF1,0xDA) : Color.FromRgb(0xA6,0xE9,0xC5));
            var tile = new SolidColorBrush(useLight ? Color.FromRgb(0xEA,0xF1,0xED) : Color.FromRgb(0x21,0x33,0x30));
            var tileBorder = new SolidColorBrush(useLight ? Color.FromRgb(0xD7,0xE4,0xDC) : Color.FromRgb(0x3B,0x51,0x4C));
            foreach (var item in new[] { FloatingHoursTile, FloatingMinutesTile, FloatingSecondsTile })
            { item.Background = tile; item.BorderBrush = tileBorder; }
            var primary = useLight ? Color.FromRgb(0x17,0x2C,0x25) : Color.FromRgb(0xEF,0xF8,0xF4);
            var secondary = useLight ? Color.FromRgb(0x46,0x5F,0x55) : Color.FromRgb(0xB5,0xC9,0xC2);
            var accent = IsCustomColor(config.AccentColor, "#C0FF9C")
                ? (Color)ColorConverter.ConvertFromString(config.AccentColor)
                : useLight ? Color.FromRgb(0x28,0x75,0x53) : Color.FromRgb(0xA6,0xE9,0xC5);
            var customText = IsCustomColor(config.TextColor, "#FFFFFF")
                ? (Color?)ColorConverter.ConvertFromString(config.TextColor) : null;
            var titleAndLabels = customText ?? primary;
            var mutedText = customText ?? secondary;

            // AccentColor is reserved for countdown values; TextColor controls every label.
            FloatingTitle.Foreground = new SolidColorBrush(titleAndLabels);
            FloatingDays.Foreground = new SolidColorBrush(accent);
            FloatingHours.Foreground = new SolidColorBrush(accent);
            FloatingMinutes.Foreground = new SolidColorBrush(accent);
            FloatingSeconds.Foreground = new SolidColorBrush(accent);
            FloatingDaysUnit.Foreground = new SolidColorBrush(mutedText);
            FloatingHoursUnit.Foreground = new SolidColorBrush(mutedText);
            FloatingMinutesUnit.Foreground = new SolidColorBrush(mutedText);
            FloatingSecondsUnit.Foreground = new SolidColorBrush(mutedText);
            FloatingDate.Foreground = new SolidColorBrush(mutedText);
            FloatingDateMarker.Fill = new SolidColorBrush(secondary);
            SetColorResource("CountdownAccentBrush", config.AccentColor, 0xA6, 0xE9, 0xC5);
        }

        private void ApplyCompositionTheme(CountdownConfig config)
        {
            var theme = Math.Max(0, Math.Min(2, config.FloatingWidgetTheme));
            var useLight = theme == 2 || (theme == 0 && ResolveAutomaticWidgetTheme());
            var primary = useLight ? Color.FromRgb(0x20, 0x35, 0x31) : Color.FromRgb(0xF1, 0xF7, 0xF4);
            var secondary = useLight ? Color.FromRgb(0x3E, 0x5A, 0x51) : Color.FromRgb(0xD7, 0xE6, 0xE1);
            var accent = IsCustomColor(config.AccentColor, "#C0FF9C")
                ? (Color)ColorConverter.ConvertFromString(config.AccentColor)
                : useLight ? Color.FromRgb(0x25, 0x9B, 0x70) : Color.FromRgb(0xA6, 0xE9, 0xC5);
            var customText = IsCustomColor(config.TextColor, "#FFFFFF")
                ? (Color?)ColorConverter.ConvertFromString(config.TextColor) : null;
            CompositionTitle.Foreground = new SolidColorBrush(customText ?? primary);
            CompositionDays.Foreground = new SolidColorBrush(accent);
            CompositionDaysUnit.Foreground = new SolidColorBrush(customText ?? secondary);
            CompositionTime.Foreground = new SolidColorBrush(accent);
            CompositionDate.Foreground = new SolidColorBrush(customText ?? secondary);
            CompositionAccentLine.Fill = new SolidColorBrush(accent);
            SetColorResource("CountdownAccentBrush", config.AccentColor, 0xA6, 0xE9, 0xC5);
        }

        private void ApplyOverlayTheme(CountdownConfig config)
        {
            var accent = IsCustomColor(config.AccentColor, "#C0FF9C")
                ? (Color)ColorConverter.ConvertFromString(config.AccentColor)
                : Color.FromRgb(0xF4, 0xF8, 0xFF);
            var customText = IsCustomColor(config.TextColor, "#FFFFFF")
                ? (Color?)ColorConverter.ConvertFromString(config.TextColor) : null;

            OverlayTitle.Foreground = new SolidColorBrush(customText ?? Color.FromRgb(0xF3, 0xF8, 0xFF));
            OverlayDays.Foreground = new SolidColorBrush(accent);
            OverlayDaysUnit.Foreground = new SolidColorBrush(customText ?? Color.FromRgb(0xB1, 0xD3, 0xFF));
            OverlayMeta.Foreground = new SolidColorBrush(customText ?? Color.FromRgb(0xE3, 0xEB, 0xFF));
            SetColorResource("CountdownAccentBrush", config.AccentColor, 0xF4, 0xF8, 0xFF);
        }

        private static bool IsCustomColor(string value, string defaultValue)
        {
            return !string.IsNullOrWhiteSpace(value)
                && !string.Equals(value, defaultValue, StringComparison.OrdinalIgnoreCase);
        }

        private bool ResolveAutomaticWidgetTheme()
        {
            if (DateTime.Now - _lastAutoThemeCheck < TimeSpan.FromSeconds(30))
                return _autoLightTheme;

            _lastAutoThemeCheck = DateTime.Now;
            try
            {
                var wallpaper = Registry.GetValue(
                    @"HKEY_CURRENT_USER\Control Panel\Desktop", "WallPaper", null) as string;
                if (!string.IsNullOrWhiteSpace(wallpaper) && File.Exists(wallpaper)
                    && TryGetWallpaperBrightness(wallpaper, out var brightness))
                {
                    _autoLightTheme = brightness >= 0.52;
                    return _autoLightTheme;
                }
            }
            catch
            {
                // Fall back to the Windows app theme if wallpaper sampling is unavailable.
            }

            try
            {
                var appsUseLightTheme = Registry.GetValue(
                    @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
                    "AppsUseLightTheme", 0);
                _autoLightTheme = Convert.ToInt32(appsUseLightTheme) == 1;
            }
            catch
            {
                _autoLightTheme = false;
            }
            return _autoLightTheme;
        }

        private static bool TryGetWallpaperBrightness(string path, out double brightness)
        {
            brightness = 0;
            try
            {
                var thumbnail = new BitmapImage();
                thumbnail.BeginInit();
                thumbnail.UriSource = new Uri(path);
                thumbnail.DecodePixelWidth = 16;
                thumbnail.CacheOption = BitmapCacheOption.OnLoad;
                thumbnail.EndInit();
                var pixels = new FormatConvertedBitmap(thumbnail, PixelFormats.Bgra32, null, 0);
                var data = new byte[16 * 16 * 4];
                pixels.CopyPixels(data, 16 * 4, 0);
                double total = 0;
                for (var i = 0; i < data.Length; i += 4)
                {
                    var blue = data[i] / 255.0;
                    var green = data[i + 1] / 255.0;
                    var red = data[i + 2] / 255.0;
                    total += 0.2126 * red + 0.7152 * green + 0.0722 * blue;
                }
                brightness = total / (16 * 16);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private void SetColorResource(string key, string colorText, byte r, byte g, byte b)
        {
            try
            {
                var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(colorText));
                brush.Freeze();
                Resources[key] = brush;
            }
            catch
            {
                Resources[key] = new SolidColorBrush(Color.FromRgb(r, g, b));
            }
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            // 仅在配置里没有保存位置时才居中，避免覆盖已恢复的位置。
            if (_positionRestored) return;
            PositionAtCenterBottom();
        }

        public void CapturePosition(CountdownConfig config)
        {
            config.WindowLeft = Left;
            config.WindowTop = Top;
            config.WindowWidth = (int)Width;
            config.WindowOpacity = (int)Math.Round(Opacity * 100);
        }

        private void PositionAtCenterBottom()
        {
            var workArea = SystemParameters.WorkArea;
            // 使用实际渲染尺寸而非 XAML Width/Height，避免 DPI / 主题导致偏差
            var actualWidth = ActualWidth > 0 ? ActualWidth : Width;
            var actualHeight = ActualHeight > 0 ? ActualHeight : Height;
            Left = workArea.Left + (workArea.Width - actualWidth) / 2;
            Top = workArea.Top + (workArea.Height - actualHeight) / 2;
            ClampToWorkArea();
        }

        private void ClampToWorkArea()
        {
            var workArea = SystemParameters.WorkArea;
            if (Left < workArea.Left) Left = workArea.Left;
            if (Top < workArea.Top) Top = workArea.Top;
            if (Left + Width > workArea.Right) Left = workArea.Right - Width;
            if (Top + Height > workArea.Bottom) Top = workArea.Bottom - Height;
        }

        private void DesktopWindow_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            // 隐藏时停表，避免后台每秒空转。
            if (IsVisible)
            {
                if (!_tickTimer.IsEnabled) _tickTimer.Start();
            }
            else
            {
                _tickTimer.Stop();
            }
        }

        private void DesktopWindow_Closed(object sender, EventArgs e)
        {
            _tickTimer.Stop();
        }

        public void Refresh()
        {
            if (_plugin == null) return;
            if ((_plugin.Config.DesktopStyle == 0 || _plugin.Config.DesktopStyle == 1)
                && _plugin.Config.FloatingWidgetTheme == 0
                && DateTime.Now - _lastAutoThemeCheck >= TimeSpan.FromSeconds(30))
                ApplyWidgetTheme(_plugin.Config);
            var entries = _plugin.Config.Entries
                .Where(entry => entry != null && !string.IsNullOrWhiteSpace(entry.Id)).ToList();
            if (entries.Count == 0)
            {
                SetCountdownText(Strings.Title, "—", "00", "00", "00", "—");
                return;
            }
            var now = DateTimeOffset.Now;
            var entry = entries.FirstOrDefault(a => a.Id == _plugin.Config.SelectedEntryId)
                ?? CountdownCalculator.Sort(entries, now).First();
            var target = CountdownCalculator.ResolveTarget(entry, now);
            var diff = target - now;
            var title = entry.Title;
            string days, hours, minutes, seconds;
            if (diff < TimeSpan.Zero)
            {
                days = Math.Max(1, (int)Math.Ceiling(-diff.TotalDays)).ToString();
                hours = minutes = seconds = "00";
            }
            else
            {
                days = ((int)Math.Floor(diff.TotalDays)).ToString();
                hours = diff.Hours.ToString("D2");
                minutes = diff.Minutes.ToString("D2");
                seconds = diff.Seconds.ToString("D2");
            }
            SetCountdownText(title, days, hours, minutes, seconds, target.ToString("yyyy.MM.dd"));
        }

        private void SetCountdownText(string title, string days, string hours, string minutes, string seconds, string date)
        {
            ApplyDayTypography(days);
            CompositionTitle.Text = title;
            FloatingTitle.Text = title;
            OverlayTitle.Text = title;
            CompositionDays.Text = days;
            FloatingDays.Text = days;
            OverlayDays.Text = days;
            CompositionTime.Text = $"{hours}:{minutes}:{seconds}";
            FloatingHours.Text = hours;
            FloatingMinutes.Text = minutes;
            FloatingSeconds.Text = seconds;
            CompositionDate.Text = date;
            FloatingDate.Text = date;
            var overlayDate = DateTime.TryParseExact(date, "yyyy.MM.dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var targetDate)
                ? targetDate.ToString("dd MMM yyyy", CultureInfo.InvariantCulture).ToUpperInvariant()
                : date;
            OverlayMeta.Text = $"{overlayDate}   •   {DateTime.Now:HH:mm:ss}";
        }

        private void ApplyDayTypography(string days)
        {
            // Keep large day counts inside each composition without changing the
            // hierarchy for the common one- and two-digit cases.
            var length = string.IsNullOrEmpty(days) ? 1 : days.Length;
            var factor = length <= 2 ? 1.0
                : length == 3 ? 0.84
                : length == 4 ? 0.70
                : length == 5 ? 0.58
                : 0.48;

            CompositionDays.FontSize = 88 * factor;
            CompositionDays.LineHeight = 100 * factor;
            FloatingDays.FontSize = 74 * factor;
            FloatingDays.LineHeight = 101 * factor;
            // Match the reference's left-aligned day-count column.
            OverlayDays.FontSize = length <= 3 ? 120
                : length == 4 ? 92
                : length == 5 ? 76
                : 64;
            OverlayDays.ClearValue(TextBlock.LineHeightProperty);
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount != 1) return;
            try { DragMove(); } catch { }
            if (_plugin != null && _plugin.Config != null)
            {
                CapturePosition(_plugin.Config);
                _plugin.SaveConfig();
            }
        }
    }
}
