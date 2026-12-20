using System.Globalization;
using System.Threading;

namespace CountdownDays
{
    internal static class Strings
    {
        private static bool IsEnglish => !CultureInfo.CurrentUICulture.Name.StartsWith("zh", System.StringComparison.OrdinalIgnoreCase);

        public static string Title => IsEnglish ? "Countdown Days" : "桌面倒计日";
        public static string Add => IsEnglish ? "Add" : "添加";
        public static string Edit => IsEnglish ? "Edit" : "编辑";
        public static string Delete => IsEnglish ? "Delete" : "删除";
        public static string Save => IsEnglish ? "Save" : "保存";
        public static string Cancel => IsEnglish ? "Cancel" : "取消";
        public static string Settings => IsEnglish ? "Settings" : "设置";
        public static string ShowHide => IsEnglish ? "Show / Hide" : "显示 / 隐藏";
        public static string ShowHideDesc => IsEnglish ? "Show / Hide the desktop widget" : "显示 / 隐藏桌面小窗口";
        public static string TitleLabel => IsEnglish ? "Title" : "标题";
        public static string NoteLabel => IsEnglish ? "Note" : "备注";
        public static string TargetLabel => IsEnglish ? "Date" : "目标日期";
        public static string TimeLabel => IsEnglish ? "Time (HH:mm)" : "目标时间 (HH:mm)";
        public static string KindLabel => IsEnglish ? "Type" : "类型";
        public static string KindCountdown => IsEnglish ? "Countdown" : "倒计时";
        public static string KindAnniversary => IsEnglish ? "Anniversary" : "纪念日";
        public static string NotifyDaysLabel => IsEnglish ? "Notify days before" : "提前提醒天数";
        public static string Today => IsEnglish ? "Today" : "今天";
        public static string Empty => IsEnglish ? "No entry yet." : "暂无目标，点添加添加第一个。";
        public static string DaysUnit => IsEnglish ? "days" : "天";
        public static string HoursUnit => IsEnglish ? "HRS" : "时";
        public static string MinutesUnit => IsEnglish ? "MIN" : "分";
        public static string SecondsUnit => IsEnglish ? "SEC" : "秒";
        public static string TimeUnit => IsEnglish ? "HH:MM:SS" : "时:分:秒";
        public static string TimeFormat => IsEnglish ? "{0:D2}h : {1:D2}m : {2:D2}s" : "{0:D2} 时 : {1:D2} 分 : {2:D2} 秒";
        public static string CountdownTitleFormat => IsEnglish
            ? "Countdown to {0}-{1:D2}-{2:D2} · {3}"
            : "距离 {0} 年 {1:D2} 月 {2:D2} 日 · {3}";
        public static string AnniversaryTitleFormat => IsEnglish
            ? "Next anniversary in {0} · {1}"
            : "距离 {0} 年纪念日 · {1}";
        public static string IndexFooter => IsEnglish ? "{0} / {1}" : "第 {0} 个 / 共 {1} 个";
        public static string Prev => IsEnglish ? "Previous" : "上一个";
        public static string Next => IsEnglish ? "Next" : "下一个";
        public static string Due => IsEnglish ? "Overdue" : "已到期";
        public static string UpcomingNotification(string title, int days) => IsEnglish
            ? $"{title}: due in {days} day(s)."
            : $"{title} 还有 {days} 天";
        public static string DueNotification(string title) => IsEnglish
            ? $"{title} is today."
            : $"{title} 已经到来";
        public static string CompositionChapter => IsEnglish ? "COUNTDOWN  /  A NEW CHAPTER" : "倒计时  /  开启新的篇章";
        public static string DesktopStyleLabel => IsEnglish ? "Desktop appearance" : "桌面显示样式";
        public static string DesktopStyleDescription => IsEnglish ? "Choose how the countdown blends with your wallpaper" : "选择倒计时与桌面壁纸的融合方式";
        public static string FloatingThemeLabel => IsEnglish ? "Wallpaper widget text theme" : "壁纸小组件文字主题";
        public static string FloatingThemeDescription => IsEnglish ? "Automatically choose readable text colors from wallpaper brightness, or choose a theme manually" : "根据壁纸亮度自动选择文字颜色，也可以手动指定深色或浅色主题";
        public static string[] FloatingThemeNames => IsEnglish
            ? new[] { "Automatic (wallpaper)", "Dark wallpaper", "Light wallpaper" }
            : new[] { "自动（根据壁纸）", "深色壁纸", "浅色壁纸" };
        public static string[] DesktopStyleNames => IsEnglish ? new[] { "Wallpaper composition", "Transparent wallpaper widget", "Wallpaper overlay" } : new[] { "壁纸构图式", "透明壁纸小组件式", "壁纸叠加式" };
        public static string OpacityLabel => IsEnglish ? "Window opacity" : "窗口透明度";
        public static string ScaleLabel => IsEnglish ? "UI scale" : "界面缩放";
        public static string TextColorLabel => IsEnglish ? "Text color" : "文字颜色";
        public static string AccentColorLabel => IsEnglish ? "Accent color" : "强调颜色";
        public static string OpacityDescription => IsEnglish ? "Opacity of the desktop widget" : "桌面小窗口的透明程度";
        public static string ScaleDescription => IsEnglish ? "Scales the whole widget, keeping its layout intact" : "整体缩放桌面小窗口，布局不变形";
        public static string TextColorDescription => IsEnglish ? "Main text color of the countdown" : "倒计时主体文字的颜色";
        public static string AccentColorDescription => IsEnglish ? "Color of the day / time unit labels" : "天 / 时分秒单位标签的颜色";
        public static string Reset => IsEnglish ? "Reset" : "恢复默认";
        public static string Hex => IsEnglish ? "HEX" : "HEX";
        public static string ColorPickerPresets => IsEnglish ? "Preset colors" : "预设颜色";
        public static string EntriesHeader => IsEnglish ? "Entries" : "目标列表";
        public static string AddTitle => IsEnglish ? "Add entry" : "添加目标";
        public static string EditTitle => IsEnglish ? "Edit entry" : "编辑目标";
        public static string ConfirmDeleteTitle => IsEnglish ? "Confirm delete" : "确认删除";
        public static string ConfirmDeleteMessage => IsEnglish ? "Delete this entry?" : "确定要删除这个目标吗？";
        public static string Untitled => IsEnglish ? "Untitled" : "未命名目标";
        public static string KindPrefixAnniversary => IsEnglish ? "Anniversary · " : "纪念日 · ";
        public static string KindPrefixCountdown => IsEnglish ? "Countdown · " : "倒计时 · ";
        public static string SeedTitle => IsEnglish ? "Sample anniversary" : "纪念日示例";
        public static string SeedNote => IsEnglish ? "Edit or delete in plugin settings" : "可在插件设置中编辑或删除";
        public static string LogInit => IsEnglish ? "Initializing..." : "正在初始化...";
        public static string LogShutdown => IsEnglish ? "Stopped" : "已关闭";
    }
}
