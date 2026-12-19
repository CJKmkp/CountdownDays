using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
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
            OverlayDaysUnit.Text = Strings.DaysUnit;
            FloatingTimeUnit.Text = Strings.TimeUnit;
            OverlayTimeUnit.Text = Strings.TimeUnit;
            CompositionChapter.Text = Strings.CompositionChapter;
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
            {
                SetColorResource("CountdownAccentBrush", config.AccentColor, 0xC0, 0xFF, 0x9C);
                _appliedAccentColor = config.AccentColor;
            }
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
                    _logicalWidth = 720;
                    _logicalHeight = 420;
                    RootBorder.Background = Brushes.Transparent;
                    RootBorder.BorderBrush = Brushes.Transparent;
                    RootBorder.BorderThickness = new Thickness(0);
                    RootBorder.CornerRadius = new CornerRadius(0);
                    RootBorder.Padding = new Thickness(28, 20, 28, 20);
                    break;
                case 2:
                    _logicalWidth = 650;
                    _logicalHeight = 260;
                    RootBorder.Background = Brushes.Transparent;
                    RootBorder.BorderBrush = Brushes.Transparent;
                    RootBorder.BorderThickness = new Thickness(0);
                    RootBorder.CornerRadius = new CornerRadius(0);
                    RootBorder.Padding = new Thickness(12);
                    break;
                default:
                    _logicalWidth = 560;
                    _logicalHeight = 260;
                    RootBorder.Background = new SolidColorBrush(Color.FromArgb(255, 17, 24, 39));
                    RootBorder.BorderBrush = new SolidColorBrush(Color.FromArgb(35, 255, 255, 255));
                    RootBorder.BorderThickness = new Thickness(1);
                    RootBorder.CornerRadius = new CornerRadius(20);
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
            var entries = _plugin.Config.Entries
                .Where(entry => entry != null && !string.IsNullOrWhiteSpace(entry.Id))
                .ToList();
            if (entries.Count == 0)
            {
                SetCountdownText(Strings.Title, "—", "—");
                return;
            }

            var now = DateTimeOffset.Now;
            var entry = entries.FirstOrDefault(a => a.Id == _plugin.Config.SelectedEntryId)
                ?? CountdownCalculator.Sort(entries, now).First();
            var target = CountdownCalculator.ResolveTarget(entry, now);
            var diff = target - now;
            var title = entry.Kind == CountdownKind.Anniversary
                ? string.Format(Strings.AnniversaryTitleFormat, target.Year, entry.Title)
                : string.Format(Strings.CountdownTitleFormat, target.Year, target.Month, target.Day, entry.Title);
            string days;
            string time;
            if (diff < TimeSpan.Zero)
            {
                days = Math.Max(1, (int)Math.Ceiling(-diff.TotalDays)).ToString();
                time = Strings.Due;
            }
            else
            {
                days = diff.Days.ToString();
                time = string.Format(Strings.TimeFormat, diff.Hours, diff.Minutes, diff.Seconds);
            }
            SetCountdownText(title, days, time);
        }

        private void SetCountdownText(string title, string days, string time)
        {
            ApplyDayTypography(days);
            CompositionTitle.Text = title;
            FloatingTitle.Text = title;
            OverlayTitle.Text = title;
            CompositionDays.Text = days;
            FloatingDays.Text = days;
            OverlayDays.Text = days;
            CompositionTime.Text = time;
            FloatingTime.Text = time;
            OverlayTime.Text = time;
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

            CompositionDays.FontSize = 150 * factor;
            CompositionDays.LineHeight = 154 * factor;
            FloatingDays.FontSize = 100 * factor;
            FloatingDays.LineHeight = 104 * factor;
            OverlayDays.FontSize = 92 * factor;
            OverlayDays.LineHeight = 96 * factor;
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
