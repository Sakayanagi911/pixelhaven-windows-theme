using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Media;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.VisualBasic.Devices;
using Microsoft.Win32;
using Forms = System.Windows.Forms;
using Drawing = System.Drawing;

namespace PixelHavenApp
{
    // =========================================================================
    // WIN32 & WINDOWS 11 COM APIS (100% NON-BLOCKING — ZERO HANG!)
    // =========================================================================
    [ComImport]
    [Guid("B92B56A9-8B55-4E14-9A89-0199BBB6F93B")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IDesktopWallpaper
    {
        void SetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string monitorID, [MarshalAs(UnmanagedType.LPWStr)] string wallpaper);
        [return: MarshalAs(UnmanagedType.LPWStr)] string GetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string monitorID);
        [return: MarshalAs(UnmanagedType.LPWStr)] string GetMonitorDevicePathAt(uint monitorIndex);
        uint GetMonitorDevicePathCount();
        void GetMonitorRECT([MarshalAs(UnmanagedType.LPWStr)] string monitorID, out RECT displayRect);
        void SetBackgroundColor(uint color);
        uint GetBackgroundColor();
        void SetPosition(int position);
        int GetPosition();
    }

    [ComImport]
    [Guid("C2CF3110-460E-4FC1-B9D0-8A1C0C9CC4BD")]
    internal class DesktopWallpaperClass { }

    [StructLayout(LayoutKind.Sequential)]
    internal struct RECT { public int Left, Top, Right, Bottom; }

    internal static class NativeWin32
    {
        public const int GWL_EXSTYLE = -20;
        public const int WS_EX_TOOLWINDOW = 0x00000080;
        public const int WS_EX_TRANSPARENT = 0x00000020;
        public const int WS_EX_NOACTIVATE = 0x08000000;

        public const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        public const int DWMWA_BORDER_COLOR = 34;
        public const int DWMWA_CAPTION_COLOR = 35;
        public const int DWMWA_TEXT_COLOR = 36;
        public const int DWMWA_COLOR_DEFAULT = unchecked((int)0xFFFFFFFF);

        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr hWnd, int nIndex);
        [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);
        [DllImport("user32.dll")] public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);
        [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hWnd);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);
        [DllImport("dwmapi.dll")] public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);
        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)] public static extern bool SystemParametersInfo(int uAction, int uParam, string lpvParam, int fuWinIni);
        [DllImport("user32.dll", SetLastError = true)] public static extern bool SystemParametersInfo(int uAction, int uParam, IntPtr lpvParam, int fuWinIni);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern bool SendNotifyMessage(IntPtr hWnd, uint Msg, UIntPtr wParam, string lParam);
        [DllImport("shell32.dll")] public static extern void SHChangeNotify(int wEventId, uint uFlags, IntPtr dwItem1, IntPtr dwItem2);

        public static int RgbToColorRef(string hex)
        {
            hex = hex.TrimStart('#');
            int r = Convert.ToInt32(hex.Substring(0, 2), 16);
            int g = Convert.ToInt32(hex.Substring(2, 2), 16);
            int b = Convert.ToInt32(hex.Substring(4, 2), 16);
            return (b << 16) | (g << 8) | r;
        }

        public static void SetWallpaperBulletproof(string filePath)
        {
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath)) return;
            try
            {
                using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Wallpapers"))
                    if (k != null) k.SetValue("BackgroundType", 0, RegistryValueKind.DWord);
                using (var k = Registry.CurrentUser.CreateSubKey(@"Control Panel\Desktop"))
                    if (k != null) { k.SetValue("Wallpaper", filePath); k.SetValue("WallpaperStyle", "10"); k.SetValue("TileWallpaper", "0"); }
            }
            catch { }
            try { var wp = (IDesktopWallpaper)new DesktopWallpaperClass(); wp.SetPosition(4); wp.SetWallpaper(null, filePath); } catch { }
            try { SystemParametersInfo(0x0014, 0, filePath, 0x01 | 0x02); } catch { }
        }

        public static void BroadcastThemeFast()
        {
            SendNotifyMessage((IntPtr)0xFFFF, 0x001A, UIntPtr.Zero, "ImmersiveColorSet");
            SendNotifyMessage((IntPtr)0xFFFF, 0x001A, UIntPtr.Zero, "WindowsThemeElement");
            SHChangeNotify(0x08000000, 0x0000, IntPtr.Zero, IntPtr.Zero);
        }
    }

    // =========================================================================
    // BILINGUAL LOCALIZATION ENGINE (ENGLISH / BAHASA INDONESIA)
    // =========================================================================
    public static class Loc
    {
        private static readonly Dictionary<string, Dictionary<string, string>> Strings = new Dictionary<string, Dictionary<string, string>>
        {
            { "en", new Dictionary<string, string> {
                { "app_title", "PixelHaven — Retro Anime Windows Theme" },
                { "header_sub", "1-click Retro Games & Anime Windows customization — Wallpapers, Folder Icons, Headers, Taskbar & RPG HUD." },
                { "name_label", "NAME:" },
                { "btn_save_name", "SAVE" },
                { "active_badge", "ACTIVE" },
                { "btn_apply", "APPLY THEME" },
                { "btn_applied", "ACTIVE (RE-APPLY)" },
                { "twilight_sub", "Cozy anime gamer room at dusk, indigo-coral folders & warm violet headers." },
                { "sakura_sub", "16-bit cherry blossom JRPG valley, plum-sakura folders & soft rose headers." },
                { "neon_sub", "Rainy midnight Japanese arcade lounge, navy-cyan folders & synth headers." },
                { "wall_hdr", "DESKTOP WALLPAPER" },
                { "wall_auto", "Auto on switch" },
                { "wall_stamp", "Stamp name" },
                { "wall_auto_item", "Auto (Match Active Theme)" },
                { "btn_pick_file", "+ FILE" },
                { "btn_set_wall", "APPLY" },
                { "tb_hdr", "TASKBAR STYLE (LIVE SWITCH!)" },
                { "tb_neon_badge", "Neon + Name" },
                { "tb_neon_line", "Neon Line" },
                { "tb_arcade", "Arcade Frame" },
                { "tb_glass", "Glass" },
                { "tb_solid", "Solid" },
                { "chk_headers", "Colored Explorer & Browser Headers" },
                { "chk_extras", "Folder Shapes, Cursors, Sounds & Apps" },
                { "chk_hud", "RPG Desktop HUD + Auto-Start" },
                { "btn_hud", "HUD ON/OFF" },
                { "btn_browser", "BROWSER HEADER" },
                { "btn_refresh", "REFRESH FOLDERS" },
                { "btn_ttb", "+ GLASS TASKBAR" },
                { "btn_restore", "RESTORE DEFAULT" },
                { "status_ready", "Ready! Pick a theme, edit your name, or switch EN/ID anytime." },
                { "status_applying", "Applying {0} natively..." },
                { "status_done", "DONE in {0}ms! {1} is now active across your Windows desktop." },
                { "status_wall_done", "Desktop wallpaper updated: {0}!" },
                { "status_tb_done", "Taskbar style switched to: {0}!" },
                { "status_name_saved", "Player name updated to '{0}' across HUD, Taskbar & Browser Start Page!" },
                { "status_lang_done", "Language switched to English!" },
                { "status_refreshing", "Refreshing Windows icon cache & File Explorer..." },
                { "status_refreshed", "File Explorer & pixel folder icons refreshed!" },
                { "status_ttb_wait", "Installing TranslucentTB in background..." },
                { "status_ttb_done", "TranslucentTB ready for glass/acrylic taskbar!" },
                { "status_hud_on", "RPG Desktop HUD shown in upper-right corner!" },
                { "status_hud_off", "RPG Desktop HUD hidden." },
                { "restore_confirm", "Restore original Windows wallpaper, headers, folder icons, taskbar, cursors, and sounds from backup?" },
                { "restore_title", "Restore Windows Default" },
                { "status_restoring", "Restoring original Windows appearance..." },
                { "status_restored", "Original Windows appearance restored safely!" },
                { "hud_greet_m", "GOOD MORNING, {0}!" },
                { "hud_greet_a", "GOOD AFTERNOON, {0}!" },
                { "hud_greet_e", "GOOD EVENING, {0}!" },
                { "hud_greet_n", "COZY NIGHT, {0}!" },
                { "hud_quests", "[DAILY QUESTS]" },
                { "hud_pomo_focus", "BOSS FOCUS (25M)" },
                { "hud_pomo_inn", "COZY INN REST (5M)" },
                { "hud_dock_theme", "THEME" },
                { "hud_msg_chill", "System is cool & cozy! Click me or THEME~" },
                { "hud_msg_focus", "Boss Focus active! Stay sharp, {0}~" },
                { "hud_msg_bat", "Battery is running low! Plug in soon, {0}~" },
                { "hud_msg_cpu", "CPU running at full power! Let's go, {0}!" },
                { "hud_msg_late", "It's getting late — remember to rest, {0}~" },
                { "hud_msg_quest", "Quest cleared! +25 XP earned~" },
                { "hud_msg_lvlup", "LEVEL UP!! Awesome job {0}, welcome to LV.{1}!" },
                { "br_title", "Browser Header Theme & Permanent Start Page" },
                { "br_h1", "INSTALL BROWSER HEADER & PERMANENT NEW TAB" },
                { "br_desc", "Startup Page, Homepage, and base browser colors are configured automatically. For the full pixel-star Header & permanent New Tab in {0}, load these 2 folders once in Extensions:" },
                { "br_s1", "1. Click your browser button below -> enable 'Developer Mode' (top-right)." },
                { "br_s2", "2. Click 'Load unpacked' and pick both folders from the Explorer window:" },
                { "br_f1", "   • {0}  -> Themes Browser Header, Tabs & Toolbar!" },
                { "br_f2", "   • PixelHaven-StartPage-Extension  -> Permanent Start Page on every New Tab!" },
                { "br_open_dir", "OPEN EXTENSIONS FOLDER" },
                { "br_open_sp", "OPEN START PAGE NOW" },
                { "tray_open", "Open PixelHaven App" },
                { "tray_apply", "Apply: {0}" },
                { "tray_hud", "Show / Hide RPG HUD" },
                { "tray_sp", "Open Browser Start Page" },
                { "tray_exit", "Quit PixelHaven" }
            } },
            { "id", new Dictionary<string, string> {
                { "app_title", "PixelHaven — Tema Windows Retro Anime" },
                { "header_sub", "Tema Windows Retro Games & Anime 1 klik — Wallpaper, Bentuk Folder, Header, Taskbar & RPG HUD." },
                { "name_label", "NAMA:" },
                { "btn_save_name", "SIMPAN" },
                { "active_badge", "AKTIF" },
                { "btn_apply", "PASANG TEMA INI" },
                { "btn_applied", "TERPASANG (ULANGI)" },
                { "twilight_sub", "Kamar gamer anime senja hangat, folder indigo-coral & header violet." },
                { "sakura_sub", "Desa sakura 16-bit senja, folder plum-sakura & header rose pastel." },
                { "neon_sub", "Arcade Jepang hujan malam, folder navy-cyan & header synth blue." },
                { "wall_hdr", "WALLPAPER DESKTOP" },
                { "wall_auto", "Otomatis" },
                { "wall_stamp", "Nama di wallpaper" },
                { "wall_auto_item", "Otomatis (Sesuai Tema Aktif)" },
                { "btn_pick_file", "+ FILE" },
                { "btn_set_wall", "PASANG" },
                { "tb_hdr", "PILIH GAYA TASKBAR (LANGSUNG BERUBAH!)" },
                { "tb_neon_badge", "Neon + Nama" },
                { "tb_neon_line", "Garis Neon" },
                { "tb_arcade", "Arcade Frame" },
                { "tb_glass", "Kaca" },
                { "tb_solid", "Solid" },
                { "chk_headers", "Header Folder & Browser Berwarna" },
                { "chk_extras", "Bentuk Folder, Kursor, Suara & Aplikasi" },
                { "chk_hud", "RPG HUD Desktop + Auto-Start" },
                { "btn_hud", "HUD ON/OFF" },
                { "btn_browser", "HEADER BROWSER" },
                { "btn_refresh", "REFRESH FOLDER" },
                { "btn_ttb", "+ TASKBAR KACA" },
                { "btn_restore", "RESTORE ASLI" },
                { "status_ready", "Siap! Pilih tema, ubah nama kamu, atau ganti bahasa EN/ID kapan saja." },
                { "status_applying", "Menerapkan {0} secara native..." },
                { "status_done", "SELESAI dalam {0}ms! Tema {1} langsung aktif di laptop kamu." },
                { "status_wall_done", "Wallpaper desktop berhasil diganti: {0}!" },
                { "status_tb_done", "Gaya Taskbar diubah ke: {0}!" },
                { "status_name_saved", "Nama berhasil diubah menjadi '{0}' di HUD, Taskbar & Browser Start Page!" },
                { "status_lang_done", "Bahasa diubah ke Bahasa Indonesia!" },
                { "status_refreshing", "Menyegarkan icon cache & File Explorer..." },
                { "status_refreshed", "File Explorer & bentuk folder pixel sudah disegarkan!" },
                { "status_ttb_wait", "Memasang TranslucentTB di background..." },
                { "status_ttb_done", "TranslucentTB siap dipakai untuk Taskbar Kaca!" },
                { "status_hud_on", "RPG Desktop HUD tampil di pojok kanan atas!" },
                { "status_hud_off", "RPG Desktop HUD disembunyikan." },
                { "restore_confirm", "Kembalikan wallpaper, header, bentuk folder, taskbar, kursor & suara ke pengaturan asli Windows?" },
                { "restore_title", "Restore Windows Asli" },
                { "status_restoring", "Memulihkan tampilan asli Windows..." },
                { "status_restored", "Tampilan asli Windows berhasil dipulihkan!" },
                { "hud_greet_m", "SELAMAT PAGI, {0}!" },
                { "hud_greet_a", "SELAMAT SIANG, {0}!" },
                { "hud_greet_e", "SELAMAT SORE, {0}!" },
                { "hud_greet_n", "SELAMAT MALAM, {0}!" },
                { "hud_quests", "[DAILY QUEST]" },
                { "hud_pomo_focus", "BOSS FOCUS (25M)" },
                { "hud_pomo_inn", "COZY INN REST (5M)" },
                { "hud_dock_theme", "TEMA" },
                { "hud_msg_chill", "Laptop adem & santai! Klik aku atau TEMA~" },
                { "hud_msg_focus", "Mode Boss Focus aktif! Semangat {0}~" },
                { "hud_msg_bat", "Baterai mulai rendah, colok charger yuk {0}~" },
                { "hud_msg_cpu", "CPU lagi ngebut keras! Keren banget {0}!" },
                { "hud_msg_late", "Udah larut malam, jangan lupa istirahat ya {0}~" },
                { "hud_msg_quest", "Quest selesai! +25 XP didapat~" },
                { "hud_msg_lvlup", "LEVEL UP!! Keren banget {0}, naik ke LV.{1}!" },
                { "br_title", "Tema Header Browser & Start Page Permanen" },
                { "br_h1", "PASANG HEADER BROWSER & NEW TAB PERMANEN" },
                { "br_desc", "Startup Page, Homepage & warna dasar browser sudah diatur otomatis. Untuk Header Pixel Berbintang + New Tab permanen di {0}, muat 2 folder ini di halaman Extensions:" },
                { "br_s1", "1. Klik tombol browser di bawah -> aktifkan 'Developer Mode' di kanan atas." },
                { "br_s2", "2. Klik 'Load unpacked' dan pilih 2 folder dari jendela Explorer yang terbuka:" },
                { "br_f1", "   • {0}  -> Mewarnai KEPALA/HEADER, Tab & Toolbar Browser!" },
                { "br_f2", "   • PixelHaven-StartPage-Extension  -> Start Page permanen tiap New Tab!" },
                { "br_open_dir", "BUKA FOLDER EKSTENSI" },
                { "br_open_sp", "BUKA START PAGE SEKARANG" },
                { "tray_open", "Buka Aplikasi PixelHaven" },
                { "tray_apply", "Pasang: {0}" },
                { "tray_hud", "Tampilkan / Sembunyikan RPG HUD" },
                { "tray_sp", "Buka Browser Start Page" },
                { "tray_exit", "Keluar PixelHaven" }
            } }
        };

        public static string Get(string lang, string key, params object[] args)
        {
            string l = (lang == "id") ? "id" : "en";
            string val;
            if (!Strings[l].TryGetValue(key, out val)) Strings["en"].TryGetValue(key, out val);
            if (val == null) return key;
            return (args != null && args.Length > 0) ? string.Format(val, args) : val;
        }
    }

    // =========================================================================
    // PRESET CATALOG & CONFIG STATE
    // =========================================================================
    public class PaletteTheme
    {
        public string Key, ShortKey, Title, ShortName, DescKey;
        public string WallpaperFile, FolderClosed, FolderOpen, BrowserHeaderDir;
        public string TerminalScheme, VSCodeTheme, RainmeterInc, TaskbarTint;
        public string Bg, Card, CardAlt, Border, Primary, Mint, Gold, Mana, Text, Muted, BarTrack;
        public string CaptionHex, BorderGlowHex;
        public uint AccentABGR, InactiveABGR, StartMenuABGR, ColorizationARGB;
        public int BrowserSeedARGB;
        public string HilightRGB, HotTrackRGB;
        public string[] PaletteHex;
    }

    public class QuestItem { public string text { get; set; } public bool done { get; set; } }

    public class AppConfigState
    {
        public string playerName { get; set; }
        public string language { get; set; } // "en" | "id"
        public string preset { get; set; }
        public string taskbarStyle { get; set; }
        public string customWallpaper { get; set; }
        public bool autoWallpaper { get; set; }
        public bool stampWallpaperName { get; set; }
        public bool liveHeaders { get; set; }
        public double hudLeft { get; set; }
        public double hudTop { get; set; }
        public bool hudExpanded { get; set; }
        public bool hudTopmost { get; set; }
        public int xp { get; set; }
        public int level { get; set; }
        public List<QuestItem> quests { get; set; }
    }

    public static class ThemeCatalog
    {
        public static readonly Dictionary<string, PaletteTheme> Presets = new Dictionary<string, PaletteTheme>
        {
            {
                "TwilightArcade", new PaletteTheme {
                    Key = "TwilightArcade", ShortKey = "twilight",
                    Title = "Twilight Lo-Fi Arcade", ShortName = "TWILIGHT ARCADE", DescKey = "twilight_sub",
                    WallpaperFile = "twilight-arcade-desktop.png",
                    FolderClosed = "folder-default-twilight.ico", FolderOpen = "folder-open-twilight.ico",
                    BrowserHeaderDir = "HeaderTheme-TwilightArcade",
                    TerminalScheme = "PixelHaven - Twilight Lo-Fi Arcade", VSCodeTheme = "PixelHaven: Twilight Lo-Fi Arcade",
                    RainmeterInc = "Theme-TwilightArcade.inc", TaskbarTint = "#161626",
                    Bg = "#EB161626", Card = "#F0202038", CardAlt = "#F22A2A48",
                    Border = "#57538C", Primary = "#FF7A90", Mint = "#64E2C6",
                    Gold = "#FFD166", Mana = "#82B1FF", Text = "#F4F1FF", Muted = "#B8B3D8", BarTrack = "#111120",
                    CaptionHex = "#2B2254", BorderGlowHex = "#FF7A90",
                    AccentABGR = 0xFF907AFFu, InactiveABGR = 0xFF54222Bu, StartMenuABGR = 0xFF54222Bu, ColorizationARGB = 0xC4FF7A90u,
                    BrowserSeedARGB = unchecked((int)0xFF7B5BF2u),
                    HilightRGB = "255 122 144", HotTrackRGB = "100 226 198",
                    PaletteHex = new[] { "#FFD1DA","#FFA8B8","#FF7A90","#D95B74","#B3425E","#6E3256","#2B2254","#64E2C6" }
                }
            },
            {
                "SakuraJRPG", new PaletteTheme {
                    Key = "SakuraJRPG", ShortKey = "sakura",
                    Title = "Sakura JRPG Pastel", ShortName = "SAKURA JRPG", DescKey = "sakura_sub",
                    WallpaperFile = "sakura-jrpg-desktop.png",
                    FolderClosed = "folder-default-sakura.ico", FolderOpen = "folder-open-sakura.ico",
                    BrowserHeaderDir = "HeaderTheme-SakuraJRPG",
                    TerminalScheme = "PixelHaven - Sakura JRPG Pastel", VSCodeTheme = "PixelHaven: Sakura JRPG Pastel",
                    RainmeterInc = "Theme-SakuraJRPG.inc", TaskbarTint = "#1D1726",
                    Bg = "#EB1D1726", Card = "#F0282035", CardAlt = "#F2362A47",
                    Border = "#75578A", Primary = "#F79AC0", Mint = "#8BE0B8",
                    Gold = "#FFE099", Mana = "#9CCBFF", Text = "#FFF6FA", Muted = "#D4BDD6", BarTrack = "#140F1C",
                    CaptionHex = "#4A2557", BorderGlowHex = "#F79AC0",
                    AccentABGR = 0xFFC09AF7u, InactiveABGR = 0xFF57254Au, StartMenuABGR = 0xFF57254Au, ColorizationARGB = 0xC4F79AC0u,
                    BrowserSeedARGB = unchecked((int)0xFFE878B4u),
                    HilightRGB = "247 154 192", HotTrackRGB = "139 224 184",
                    PaletteHex = new[] { "#FFE0EE","#FFB8D6","#F79AC0","#D1739C","#A8527B","#6E305C","#4A2557","#8BE0B8" }
                }
            },
            {
                "CozyNeon", new PaletteTheme {
                    Key = "CozyNeon", ShortKey = "neon",
                    Title = "Cozy Neon Synthwave", ShortName = "COZY NEON", DescKey = "neon_sub",
                    WallpaperFile = "cozy-neon-desktop.png",
                    FolderClosed = "folder-default-neon.ico", FolderOpen = "folder-open-neon.ico",
                    BrowserHeaderDir = "HeaderTheme-CozyNeon",
                    TerminalScheme = "PixelHaven - Cozy Neon Synthwave", VSCodeTheme = "PixelHaven: Cozy Neon Synthwave",
                    RainmeterInc = "Theme-CozyNeon.inc", TaskbarTint = "#0F1424",
                    Bg = "#EB0F1424", Card = "#F0171F36", CardAlt = "#F2212C4B",
                    Border = "#425B91", Primary = "#5CE1E6", Mint = "#FF6EC7",
                    Gold = "#FFCB57", Mana = "#B388FF", Text = "#EAF6FF", Muted = "#9BB4D6", BarTrack = "#0A0E1B",
                    CaptionHex = "#132452", BorderGlowHex = "#5CE1E6",
                    AccentABGR = 0xFFE6E15Cu, InactiveABGR = 0xFF522413u, StartMenuABGR = 0xFF522413u, ColorizationARGB = 0xC45CE1E6u,
                    BrowserSeedARGB = unchecked((int)0xFF28B8D8u),
                    HilightRGB = "92 225 230", HotTrackRGB = "255 110 199",
                    PaletteHex = new[] { "#C7F9FA","#8CEEF2","#5CE1E6","#35B8C2","#248EA0","#1B4B75","#132452","#FF6EC7" }
                }
            }
        };

        public static readonly string[] Order = { "TwilightArcade", "SakuraJRPG", "CozyNeon" };
        public static SolidColorBrush Brush(string hex) { return (SolidColorBrush)new BrushConverter().ConvertFromString(hex); }
        public static Color HexColor(string hex) { return (Color)ColorConverter.ConvertFromString(hex); }
        public static Drawing.Color DrawColor(string hex, int alpha = 255)
        {
            hex = hex.TrimStart('#');
            return Drawing.Color.FromArgb(alpha, Convert.ToInt32(hex.Substring(0, 2), 16), Convert.ToInt32(hex.Substring(2, 2), 16), Convert.ToInt32(hex.Substring(4, 2), 16));
        }

        public static BitmapImage LoadImage(string path, int decodeWidth)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
            try
            {
                var bmp = new BitmapImage();
                bmp.BeginInit(); bmp.UriSource = new Uri(path, UriKind.Absolute);
                if (decodeWidth > 0) bmp.DecodePixelWidth = decodeWidth;
                bmp.CacheOption = BitmapCacheOption.OnLoad; bmp.EndInit(); bmp.Freeze();
                return bmp;
            }
            catch { return null; }
        }

        public static void PlayWav(string path) { if (!string.IsNullOrEmpty(path) && File.Exists(path)) { try { new SoundPlayer(path).Play(); } catch { } } }

        public static ControlTemplate CreateRoundedBtnTemplate(double radius)
        {
            var tpl = new ControlTemplate(typeof(Button));
            var bd = new FrameworkElementFactory(typeof(Border)); bd.Name = "bd";
            bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(radius));
            bd.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("Background") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
            bd.SetBinding(Border.BorderBrushProperty, new System.Windows.Data.Binding("BorderBrush") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
            bd.SetBinding(Border.BorderThicknessProperty, new System.Windows.Data.Binding("BorderThickness") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
            bd.SetBinding(Border.PaddingProperty, new System.Windows.Data.Binding("Padding") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
            var cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            bd.AppendChild(cp); tpl.VisualTree = bd;
            var trig = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            trig.Setters.Add(new Setter(UIElement.OpacityProperty, 0.87, "bd"));
            tpl.Triggers.Add(trig);
            return tpl;
        }
    }

    public static class AppPaths
    {
        public static string AssetsRoot { get; private set; }
        public static string DataDir { get; private set; }
        public static string BackupDir { get; private set; }
        public static string ExePath { get; private set; }

        public static void Init()
        {
            string asmLoc = typeof(AppPaths).Assembly.Location;
            ExePath = !string.IsNullOrEmpty(asmLoc) ? asmLoc : Process.GetCurrentProcess().MainModule.FileName;
            string exeDir = System.IO.Path.GetDirectoryName(ExePath);
            DataDir = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PixelHaven");
            BackupDir = System.IO.Path.Combine(DataDir, "backup");
            Directory.CreateDirectory(DataDir); Directory.CreateDirectory(BackupDir);

            string sub = System.IO.Path.Combine(exeDir, "PixelHaven");
            if (Directory.Exists(System.IO.Path.Combine(sub, "wallpapers"))) AssetsRoot = sub;
            else if (Directory.Exists(System.IO.Path.Combine(exeDir, "wallpapers"))) AssetsRoot = exeDir;
            else AssetsRoot = DataDir;
        }

        public static string Asset(params string[] parts) { var a = new List<string> { AssetsRoot }; a.AddRange(parts); return System.IO.Path.Combine(a.ToArray()); }
        public static string Installed(params string[] parts) { var a = new List<string> { DataDir }; a.AddRange(parts); return System.IO.Path.Combine(a.ToArray()); }
        public static string InstalledOrAsset(params string[] parts) { string p = Installed(parts); return (File.Exists(p) || Directory.Exists(p)) ? p : Asset(parts); }
        public static string Data(string file) { return System.IO.Path.Combine(DataDir, file); }

        public static AppConfigState LoadConfig()
        {
            var def = new AppConfigState
            {
                playerName = "Player 1",
                language = "en",
                preset = "TwilightArcade",
                taskbarStyle = "NeonBadge",
                customWallpaper = "",
                autoWallpaper = true,
                stampWallpaperName = true,
                liveHeaders = true,
                hudLeft = -1, hudTop = 24, hudExpanded = true, hudTopmost = false,
                xp = 35, level = 1,
                quests = new List<QuestItem>
                {
                    new QuestItem { text = "Drink water & stretch for 1 minute", done = false },
                    new QuestItem { text = "Finish 1 Boss Focus session (25m)", done = false },
                    new QuestItem { text = "Relax & play a favorite retro game!", done = false }
                }
            };
            try
            {
                string f = Data("app-config-v3.json");
                if (File.Exists(f))
                {
                    var s = new JavaScriptSerializer().Deserialize<AppConfigState>(File.ReadAllText(f));
                    if (s != null)
                    {
                        if (!string.IsNullOrWhiteSpace(s.playerName)) def.playerName = s.playerName.Trim();
                        if (s.language == "en" || s.language == "id") def.language = s.language;
                        if (!string.IsNullOrEmpty(s.preset) && ThemeCatalog.Presets.ContainsKey(s.preset)) def.preset = s.preset;
                        if (!string.IsNullOrEmpty(s.taskbarStyle)) def.taskbarStyle = s.taskbarStyle;
                        if (s.customWallpaper != null) def.customWallpaper = s.customWallpaper;
                        def.autoWallpaper = s.autoWallpaper;
                        def.stampWallpaperName = s.stampWallpaperName;
                        def.liveHeaders = s.liveHeaders;
                        def.hudLeft = s.hudLeft; def.hudTop = s.hudTop;
                        def.hudExpanded = s.hudExpanded; def.hudTopmost = s.hudTopmost;
                        def.xp = s.xp; def.level = Math.Max(1, s.level);
                        if (s.quests != null && s.quests.Count > 0) def.quests = s.quests;
                    }
                }
            }
            catch { }
            return def;
        }

        public static void SaveConfig(AppConfigState cfg) { try { File.WriteAllText(Data("app-config-v3.json"), new JavaScriptSerializer().Serialize(cfg)); } catch { } }
    }

    // =========================================================================
    // LIVE WINDOWS 11 FILE EXPLORER & BROWSER HEADER STYLER
    // =========================================================================
    public static class WindowHeaderStyler
    {
        private static readonly HashSet<string> TargetClasses = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        { "CabinetWClass", "ExploreWClass", "Chrome_WidgetWin_1", "CASCADIA_HOSTING_WINDOW_CLASS", "ApplicationFrameWindow" };

        public static void ApplyToOpenWindows(PaletteTheme p, bool resetToDefault = false)
        {
            try
            {
                int dark = 1;
                int capCol = resetToDefault ? NativeWin32.DWMWA_COLOR_DEFAULT : NativeWin32.RgbToColorRef(p.CaptionHex);
                int brdCol = resetToDefault ? NativeWin32.DWMWA_COLOR_DEFAULT : NativeWin32.RgbToColorRef(p.BorderGlowHex);
                int txtCol = resetToDefault ? NativeWin32.DWMWA_COLOR_DEFAULT : NativeWin32.RgbToColorRef(p.Text);
                var sb = new StringBuilder(128);
                NativeWin32.EnumWindows((hwnd, lParam) =>
                {
                    if (!NativeWin32.IsWindowVisible(hwnd)) return true;
                    sb.Clear();
                    if (NativeWin32.GetClassName(hwnd, sb, sb.Capacity) > 0 && TargetClasses.Contains(sb.ToString()))
                    {
                        if (!resetToDefault) NativeWin32.DwmSetWindowAttribute(hwnd, NativeWin32.DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, 4);
                        NativeWin32.DwmSetWindowAttribute(hwnd, NativeWin32.DWMWA_CAPTION_COLOR, ref capCol, 4);
                        NativeWin32.DwmSetWindowAttribute(hwnd, NativeWin32.DWMWA_BORDER_COLOR, ref brdCol, 4);
                        NativeWin32.DwmSetWindowAttribute(hwnd, NativeWin32.DWMWA_TEXT_COLOR, ref txtCol, 4);
                    }
                    return true;
                }, IntPtr.Zero);
            }
            catch { }
        }
    }

    // =========================================================================
    // DYNAMIC CROWNED PIXEL ARCADE CREST GENERATOR (ADAPTS TO ANY PLAYER NAME!)
    // =========================================================================
    public class CrestBundle
    {
        public BitmapImage WpfBitmap;
        public Drawing.Icon TrayIcon;
        public string IcoPath;
        public char Initial;
    }

    public static class PixelCrestGenerator
    {
        private static readonly string[] BaseCrest = {
            "................................",
            "................................",
            "..........OOOOOGGOOOOO..........",
            "..........OGGOOGGOOGGO..........",
            "..........OGGOOGGOOGGO..........",
            "..........OHHHHHHHHHHO..........",
            "......OOOOOOOOOOOOOOOOOOOO......",
            ".....OOOOOOOOOOOOOOOOOOOOOO.G...",
            "....OCCCCCCCCCCCCCCCCCCCCCCGG...",
            "....OCSSSSSSSSSSSSSSSSSSSSCO....",
            "..HHOCSMSSSSSSSSSSSSSSSSMSCO....",
            "..HHOCDDDDDDDDDDDDDDDDDDDDCO....",
            "....OCDDDDDDDDDDDDDDDDDDDDCO....",
            "....OCDDDDDDDDDDDDDDDDDDDDCO....",
            "....OCDDDDDDDDDDDDDDDDDDDDCO....",
            "....OCDDDDDDDDDDDDDDDDDDDDCO....",
            "....OCDDDDDDDDDDDDDDDDDDDDCO....",
            "....OCDDDDDDDDDDDDDDDDDDDDCO....",
            "....OCDDDDDDDDDDDDDDDDDDDDCOMM..",
            "....OCDDDDDDDDDDDDDDDDDDDDCOMM..",
            "....OCDDDDDDDDDDDDDDDDDDDDCO....",
            "....OCDDDDDDDDDDDDDDDDDDDDCO....",
            "....OCDDDDDDDDDDDDDDDDDDDDCO....",
            "....OCDDDDDDDDDDDDDDDDDDDDCO....",
            "....OCDGDDDDDDDDDDDDDDDDGDCO....",
            "....OCDDDDDDDDDDDDDDDDDDDDCO....",
            "....OCCCCCCCCCCCCCCCCCCCCCCO....",
            ".....OOOOOOOOOOOOOOOOOOOOOO.....",
            "......OOOOOOOOOOOOOOOOOOOO......",
            "................................",
            "................................",
            "................................"
        };

        private static readonly string[] CustomI = {
            "WWWWWWWWWW",
            "MMMMMMMMMM",
            "MMMMMMMMMM",
            "...WWMM...",
            "...WWMM...",
            "...WWMM...",
            "...WWMM...",
            "...WWMM...",
            "...WWMM...",
            "...WWMM...",
            "HHHHHHHHHH",
            "GGGGGGGGGG",
            "GGGGGGGGGG"
        };

        private static readonly string[] CustomP = {
            "WWWWWWWW..",
            "MMMMMMMMM.",
            "WWMM...MMM",
            "WWMM...MMM",
            "WWMM...MMM",
            "WWMM...MMM",
            "WWMMMMMMM.",
            "WWMMMMMM..",
            "WWMM......",
            "WWMM......",
            "HHHHHH....",
            "GGGGGG....",
            "GGGGGG...."
        };

        private static readonly Dictionary<char, string[]> Glyphs5x7 = new Dictionary<char, string[]>
        {
            { 'A', new[] { "01110","11011","11011","11111","11011","11011","11011" } },
            { 'B', new[] { "11110","11011","11011","11110","11011","11011","11110" } },
            { 'C', new[] { "01111","11000","11000","11000","11000","11000","01111" } },
            { 'D', new[] { "11110","11011","11011","11011","11011","11011","11110" } },
            { 'E', new[] { "11111","11000","11000","11110","11000","11000","11111" } },
            { 'F', new[] { "11111","11000","11000","11110","11000","11000","11000" } },
            { 'G', new[] { "01111","11000","11000","11011","11011","11011","01111" } },
            { 'H', new[] { "11011","11011","11011","11111","11011","11011","11011" } },
            { 'J', new[] { "00111","00011","00011","00011","11011","11011","01110" } },
            { 'K', new[] { "11011","11011","11110","11100","11110","11011","11011" } },
            { 'L', new[] { "11000","11000","11000","11000","11000","11000","11111" } },
            { 'M', new[] { "11011","11111","11111","10101","10001","10001","10001" } },
            { 'N', new[] { "11011","11111","11111","11111","11011","11011","11011" } },
            { 'O', new[] { "01110","11011","11011","11011","11011","11011","01110" } },
            { 'Q', new[] { "01110","11011","11011","11011","11111","11011","01101" } },
            { 'R', new[] { "11110","11011","11011","11110","11110","11011","11011" } },
            { 'S', new[] { "01111","11000","11000","01110","00011","00011","11110" } },
            { 'T', new[] { "11111","11111","00100","00100","00100","00100","01110" } },
            { 'U', new[] { "11011","11011","11011","11011","11011","11011","01110" } },
            { 'V', new[] { "11011","11011","11011","11011","11011","01110","00100" } },
            { 'W', new[] { "10001","10001","10001","10101","11111","11111","11011" } },
            { 'X', new[] { "11011","11011","01110","00100","01110","11011","11011" } },
            { 'Y', new[] { "11011","11011","01110","00100","00100","00100","01110" } },
            { 'Z', new[] { "11111","00011","00110","01100","11000","11000","11111" } },
            { '0', new[] { "01110","11011","11011","11011","11011","11011","01110" } },
            { '1', new[] { "01110","11110","00110","00110","00110","00110","11111" } },
            { '2', new[] { "01110","11011","00011","00110","01100","11000","11111" } },
            { '3', new[] { "11110","00011","00011","01110","00011","00011","11110" } },
            { '4', new[] { "11011","11011","11011","11111","00011","00011","00011" } },
            { '5', new[] { "11111","11000","11110","00011","00011","11011","01110" } },
            { '6', new[] { "01110","11000","11110","11011","11011","11011","01110" } },
            { '7', new[] { "11111","00011","00110","00110","01100","01100","01100" } },
            { '8', new[] { "01110","11011","11011","01110","11011","11011","01110" } },
            { '9', new[] { "01110","11011","11011","01111","00011","00011","01110" } }
        };

        private static Drawing.Color PaletteColor(char ch)
        {
            switch (ch)
            {
                case 'O': return Drawing.Color.FromArgb(255, 0x16, 0x16, 0x26);
                case 'G': return Drawing.Color.FromArgb(255, 0xFF, 0xD1, 0x66);
                case 'H': return Drawing.Color.FromArgb(255, 0xFF, 0xF4, 0xCC);
                case 'C': return Drawing.Color.FromArgb(255, 0xFF, 0x7A, 0x90);
                case 'S': return Drawing.Color.FromArgb(255, 0x2F, 0x2C, 0x57);
                case 'M': return Drawing.Color.FromArgb(255, 0x64, 0xE2, 0xC6);
                case 'D': return Drawing.Color.FromArgb(255, 0x1B, 0x1A, 0x33);
                case 'W': return Drawing.Color.FromArgb(255, 0xFA, 0xF7, 0xFF);
                default:  return Drawing.Color.FromArgb(0, 0, 0, 0);
            }
        }

        public static char GetInitial(string playerName)
        {
            if (!string.IsNullOrWhiteSpace(playerName))
            {
                foreach (char c in playerName.Trim())
                {
                    char u = char.ToUpperInvariant(c);
                    if ((u >= 'A' && u <= 'Z') || (u >= '0' && u <= '9')) return u;
                }
            }
            return 'P';
        }

        private static Drawing.Bitmap RenderBase32(char initial)
        {
            var bmp = new Drawing.Bitmap(32, 32, Drawing.Imaging.PixelFormat.Format32bppArgb);
            for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                    bmp.SetPixel(x, y, PaletteColor(BaseCrest[y][x]));

            if (initial == 'I' || initial == 'P')
            {
                string[] grid = (initial == 'I') ? CustomI : CustomP;
                for (int r = 0; r < grid.Length; r++)
                    for (int c = 0; c < grid[r].Length; c++)
                        if (grid[r][c] != '.') bmp.SetPixel(11 + c, 11 + r, PaletteColor(grid[r][c]));
                return bmp;
            }

            string[] g5 = Glyphs5x7.ContainsKey(initial) ? Glyphs5x7[initial] : Glyphs5x7['A'];
            for (int r = 0; r < 7; r++)
            {
                for (int c = 0; c < 5; c++)
                {
                    if (g5[r][c] != '1') continue;
                    bool leftEdge = (c == 0 || g5[r][c - 1] != '1');
                    int px = 11 + c * 2;
                    if (r == 0)
                    {
                        bmp.SetPixel(px, 11, PaletteColor('W')); bmp.SetPixel(px + 1, 11, PaletteColor('W'));
                        bmp.SetPixel(px, 12, PaletteColor('M')); bmp.SetPixel(px + 1, 12, PaletteColor('M'));
                    }
                    else if (r <= 4)
                    {
                        int py = 11 + r * 2;
                        Drawing.Color cL = leftEdge ? PaletteColor('W') : PaletteColor('M');
                        Drawing.Color cR = PaletteColor('M');
                        bmp.SetPixel(px, py, cL); bmp.SetPixel(px + 1, py, cR);
                        bmp.SetPixel(px, py + 1, cL); bmp.SetPixel(px + 1, py + 1, cR);
                    }
                    else if (r == 5)
                    {
                        bmp.SetPixel(px, 21, PaletteColor('H')); bmp.SetPixel(px + 1, 21, PaletteColor('H'));
                    }
                    else
                    {
                        bmp.SetPixel(px, 22, PaletteColor('G')); bmp.SetPixel(px + 1, 22, PaletteColor('G'));
                        bmp.SetPixel(px, 23, PaletteColor('G')); bmp.SetPixel(px + 1, 23, PaletteColor('G'));
                    }
                }
            }
            return bmp;
        }

        private static Drawing.Bitmap ScaleNearest(Drawing.Bitmap src, int size)
        {
            var dst = new Drawing.Bitmap(size, size, Drawing.Imaging.PixelFormat.Format32bppArgb);
            using (var g = Drawing.Graphics.FromImage(dst))
            {
                g.InterpolationMode = Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = Drawing.Drawing2D.PixelOffsetMode.Half;
                g.SmoothingMode = Drawing.Drawing2D.SmoothingMode.None;
                g.CompositingQuality = Drawing.Drawing2D.CompositingQuality.HighSpeed;
                g.Clear(Drawing.Color.Transparent);
                g.DrawImage(src, new Drawing.Rectangle(0, 0, size, size), new Drawing.Rectangle(0, 0, src.Width, src.Height), Drawing.GraphicsUnit.Pixel);
            }
            return dst;
        }

        private static byte[] EncodeDibFrame(Drawing.Bitmap bmp)
        {
            int w = bmp.Width, h = bmp.Height;
            int xorSize = w * h * 4;
            int maskStride = ((w + 31) / 32) * 4;
            int maskSize = maskStride * h;
            using (var ms = new MemoryStream(40 + xorSize + maskSize))
            using (var bw = new BinaryWriter(ms))
            {
                bw.Write(40); bw.Write(w); bw.Write(h * 2); bw.Write((ushort)1); bw.Write((ushort)32);
                bw.Write(0); bw.Write(xorSize + maskSize); bw.Write(0); bw.Write(0); bw.Write(0); bw.Write(0);
                for (int y = h - 1; y >= 0; y--)
                {
                    for (int x = 0; x < w; x++)
                    {
                        var px = bmp.GetPixel(x, y);
                        bw.Write(px.B); bw.Write(px.G); bw.Write(px.R); bw.Write(px.A);
                    }
                }
                byte[] mask = new byte[maskSize];
                for (int y = h - 1; y >= 0; y--)
                {
                    int row = (h - 1 - y) * maskStride;
                    for (int x = 0; x < w; x++)
                        if (bmp.GetPixel(x, y).A < 128) mask[row + (x >> 3)] |= (byte)(0x80 >> (x & 7));
                }
                bw.Write(mask);
                return ms.ToArray();
            }
        }

        private static byte[] EncodePngBytes(Drawing.Bitmap bmp)
        {
            using (var ms = new MemoryStream()) { bmp.Save(ms, Drawing.Imaging.ImageFormat.Png); return ms.ToArray(); }
        }

        private static byte[] BuildMultiIco(Drawing.Bitmap base32)
        {
            var frames = new List<Tuple<int, byte[]>>();
            foreach (int sz in new[] { 16, 32, 48 })
            {
                using (var b = (sz == 32) ? new Drawing.Bitmap(base32) : ScaleNearest(base32, sz))
                    frames.Add(Tuple.Create(sz, EncodeDibFrame(b)));
            }
            using (var b256 = ScaleNearest(base32, 256))
                frames.Add(Tuple.Create(256, EncodePngBytes(b256)));

            using (var ms = new MemoryStream())
            using (var bw = new BinaryWriter(ms))
            {
                bw.Write((ushort)0); bw.Write((ushort)1); bw.Write((ushort)frames.Count);
                int offset = 6 + frames.Count * 16;
                foreach (var f in frames)
                {
                    bw.Write((byte)(f.Item1 >= 256 ? 0 : f.Item1));
                    bw.Write((byte)(f.Item1 >= 256 ? 0 : f.Item1));
                    bw.Write((byte)0); bw.Write((byte)0);
                    bw.Write((ushort)1); bw.Write((ushort)32);
                    bw.Write(f.Item2.Length); bw.Write(offset);
                    offset += f.Item2.Length;
                }
                foreach (var f in frames) bw.Write(f.Item2);
                return ms.ToArray();
            }
        }

        public static void UpdateShortcutIcons(string icoPath)
        {
            if (string.IsNullOrEmpty(icoPath) || !File.Exists(icoPath)) return;
            try
            {
                var candidates = new List<string> {
                    System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "PixelHaven.lnk"),
                    System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), @"OneDrive\Desktop\PixelHaven.lnk"),
                    System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "PixelHaven-HUD.lnk")
                };
                dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
                bool changed = false;
                foreach (string lnk in candidates.Distinct(StringComparer.OrdinalIgnoreCase))
                {
                    if (!File.Exists(lnk)) continue;
                    try { dynamic sc = shell.CreateShortcut(lnk); sc.IconLocation = icoPath + ",0"; sc.Save(); changed = true; } catch { }
                }
                if (changed) NativeWin32.SHChangeNotify(0x08000000, 0x0000, IntPtr.Zero, IntPtr.Zero);
            }
            catch { }
        }

        public static CrestBundle Build(string playerName, bool updateShortcuts)
        {
            char init = GetInitial(playerName);
            string icoPath = AppPaths.Installed("icons", "player-crest.ico");
            string pngPath = AppPaths.Installed("artwork", "player-crest.png");
            try
            {
                using (var base32 = RenderBase32(init))
                {
                    byte[] icoBytes = BuildMultiIco(base32);
                    byte[] png256, png512;
                    using (var b256 = ScaleNearest(base32, 256)) png256 = EncodePngBytes(b256);
                    using (var b512 = ScaleNearest(base32, 512)) png512 = EncodePngBytes(b512);

                    try
                    {
                        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(icoPath));
                        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(pngPath));
                        File.WriteAllBytes(icoPath, icoBytes);
                        File.WriteAllBytes(pngPath, png512);
                        foreach (string mirror in new[] {
                            AppPaths.Installed("artwork", "pixelhaven-logo.png"),
                            AppPaths.Installed("startpage", "assets", "pixelhaven-logo.png"),
                            AppPaths.Installed("apps", "browser", "PixelHaven-StartPage-Extension", "assets", "pixelhaven-logo.png")
                        })
                        {
                            try { if (Directory.Exists(System.IO.Path.GetDirectoryName(mirror))) File.WriteAllBytes(mirror, png512); } catch { }
                        }
                    }
                    catch { }

                    if (updateShortcuts) UpdateShortcutIcons(icoPath);

                    var wpf = new BitmapImage();
                    using (var ms = new MemoryStream(png256))
                    {
                        wpf.BeginInit(); wpf.StreamSource = ms; wpf.CacheOption = BitmapCacheOption.OnLoad; wpf.EndInit(); wpf.Freeze();
                    }
                    Drawing.Icon trayIco;
                    using (var msIco = new MemoryStream(icoBytes)) { trayIco = new Drawing.Icon(msIco); }
                    return new CrestBundle { WpfBitmap = wpf, TrayIcon = trayIco, IcoPath = icoPath, Initial = init };
                }
            }
            catch
            {
                return new CrestBundle { WpfBitmap = ThemeCatalog.LoadImage(AppPaths.Asset("artwork", "pixelhaven-logo.png"), 128), TrayIcon = Drawing.SystemIcons.Application, IcoPath = AppPaths.Asset("icons", "pixelhaven-hub.ico"), Initial = init };
            }
        }
    }

    // =========================================================================
    // 100% NATIVE C# THEME ENGINE + DYNAMIC WALLPAPER NAME STAMP!
    // =========================================================================
    public static class NativeThemeEngine
    {
        private static void CopyDirectoryFast(string src, string dst)
        {
            if (!Directory.Exists(src)) return;
            Directory.CreateDirectory(dst);
            foreach (string file in Directory.GetFiles(src))
            {
                string df = System.IO.Path.Combine(dst, System.IO.Path.GetFileName(file));
                try
                {
                    if (!File.Exists(df) || new FileInfo(file).Length != new FileInfo(df).Length || File.GetLastWriteTimeUtc(file) > File.GetLastWriteTimeUtc(df))
                        File.Copy(file, df, true);
                }
                catch { }
            }
            foreach (string sub in Directory.GetDirectories(src)) CopyDirectoryFast(sub, System.IO.Path.Combine(dst, System.IO.Path.GetFileName(sub)));
        }

        public static void SyncAssetsFast()
        {
            if (string.Equals(AppPaths.AssetsRoot.TrimEnd('\\'), AppPaths.DataDir.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)) return;
            foreach (string folder in new[] { "wallpapers", "artwork", "cursors", "icons", "sounds", "themes", "apps", "startpage", "scripts" })
                CopyDirectoryFast(AppPaths.Asset(folder), AppPaths.Installed(folder));
            try
            {
                string dstExe = AppPaths.Installed("PixelHaven.exe");
                if (!string.Equals(AppPaths.ExePath, dstExe, StringComparison.OrdinalIgnoreCase)) File.Copy(AppPaths.ExePath, dstExe, true);
                string winThemes = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\Windows\Themes");
                if (Directory.Exists(winThemes) && Directory.Exists(AppPaths.Installed("themes")))
                    foreach (string tf in Directory.GetFiles(AppPaths.Installed("themes"), "*.theme"))
                        File.Copy(tf, System.IO.Path.Combine(winThemes, System.IO.Path.GetFileName(tf)), true);
            }
            catch { }
        }

        private static byte[] MakeAccentPaletteBytes(string[] hexes)
        {
            byte[] b = new byte[32];
            for (int i = 0; i < 8; i++)
            {
                string h = hexes[i].TrimStart('#');
                b[i * 4 + 0] = Convert.ToByte(h.Substring(0, 2), 16);
                b[i * 4 + 1] = Convert.ToByte(h.Substring(2, 2), 16);
                b[i * 4 + 2] = Convert.ToByte(h.Substring(4, 2), 16);
                b[i * 4 + 3] = 0x00;
            }
            return b;
        }

        public static void BackupOnce()
        {
            string bakFile = System.IO.Path.Combine(AppPaths.BackupDir, "original-state-v3.json");
            if (File.Exists(bakFile)) return;
            try
            {
                var d = new Dictionary<string, object>();
                using (var k = Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop"))
                    if (k != null) { d["Wallpaper"] = Convert.ToString(k.GetValue("Wallpaper", "")); d["WallpaperStyle"] = Convert.ToString(k.GetValue("WallpaperStyle", "10")); }
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                    if (k != null) { d["AppsUseLightTheme"] = k.GetValue("AppsUseLightTheme", 0); d["SystemUsesLightTheme"] = k.GetValue("SystemUsesLightTheme", 0); d["EnableTransparency"] = k.GetValue("EnableTransparency", 1); d["PersColorPrevalence"] = k.GetValue("ColorPrevalence", 0); }
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\DWM"))
                    if (k != null) { d["DwmAccentColor"] = k.GetValue("AccentColor", 0); d["DwmColorization"] = k.GetValue("ColorizationColor", 0); d["DwmColorPrevalence"] = k.GetValue("ColorPrevalence", 0); }
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Accent"))
                    if (k != null && k.GetValue("AccentPalette") is byte[]) d["AccentPaletteB64"] = Convert.ToBase64String((byte[])k.GetValue("AccentPalette"));
                File.WriteAllText(bakFile, new JavaScriptSerializer().Serialize(d));
            }
            catch { }
        }

        // Dynamically stamps sleek retro nameplate badge with ANY user's name onto a local copy of the wallpaper!
        public static void ApplyWallpaper(string sourcePath, PaletteTheme p, string playerName, bool stampName)
        {
            if (string.IsNullOrEmpty(sourcePath) || !File.Exists(sourcePath)) return;
            string applyPath = sourcePath;

            if (stampName && !string.IsNullOrWhiteSpace(playerName))
            {
                try
                {
                    string outDir = AppPaths.Installed("wallpapers");
                    Directory.CreateDirectory(outDir);
                    string stamped = System.IO.Path.Combine(outDir, "active-stamped-wallpaper.png");
                    using (var img = new Drawing.Bitmap(sourcePath))
                    using (var g = Drawing.Graphics.FromImage(img))
                    {
                        g.SmoothingMode = Drawing.Drawing2D.SmoothingMode.AntiAlias;
                        g.TextRenderingHint = Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                        string nameUp = playerName.Trim().ToUpper();
                        if (nameUp.Length > 18) nameUp = nameUp.Substring(0, 18);
                        string suffix = " // " + p.ShortKey.ToUpper();
                        using (var font = new Drawing.Font("Consolas", Math.Max(14f, img.Width / 115f), Drawing.FontStyle.Bold))
                        {
                            var szName = g.MeasureString(nameUp, font);
                            var szSuf = g.MeasureString(suffix, font);
                            int padX = 16, heartW = 24;
                            int boxW = (int)(padX * 2 + heartW + szName.Width + szSuf.Width);
                            int boxH = (int)(szName.Height + 14);
                            int bx = img.Width - boxW - 32;
                            int by = img.Height - boxH - 68;

                            using (var bgBrush = new Drawing.SolidBrush(Drawing.Color.FromArgb(212, 18, 18, 34)))
                            using (var penTop = new Drawing.Pen(ThemeCatalog.DrawColor(p.Primary), 2f))
                            using (var penBot = new Drawing.Pen(ThemeCatalog.DrawColor(p.Mint), 2f))
                            using (var goldBr = new Drawing.SolidBrush(ThemeCatalog.DrawColor(p.Gold)))
                            using (var txtBr = new Drawing.SolidBrush(ThemeCatalog.DrawColor(p.Text)))
                            using (var heartBr = new Drawing.SolidBrush(ThemeCatalog.DrawColor(p.Primary)))
                            {
                                g.FillRectangle(bgBrush, bx, by, boxW, boxH);
                                g.DrawLine(penTop, bx, by, bx + boxW, by);
                                g.DrawLine(penTop, bx, by, bx, by + boxH);
                                g.DrawLine(penBot, bx, by + boxH, bx + boxW, by + boxH);
                                g.DrawLine(penBot, bx + boxW, by, bx + boxW, by + boxH);

                                // Crisp little retro square diamond / heart emblem
                                int hx = bx + 14, hy = by + (boxH - 10) / 2;
                                g.FillRectangle(heartBr, hx + 2, hy, 3, 3);
                                g.FillRectangle(heartBr, hx + 7, hy, 3, 3);
                                g.FillRectangle(heartBr, hx, hy + 2, 12, 4);
                                g.FillRectangle(heartBr, hx + 2, hy + 6, 8, 2);
                                g.FillRectangle(heartBr, hx + 4, hy + 8, 4, 2);

                                float ty = by + (boxH - szName.Height) / 2f + 1f;
                                g.DrawString(nameUp, font, goldBr, bx + padX + heartW, ty);
                                g.DrawString(suffix, font, txtBr, bx + padX + heartW + szName.Width - 6f, ty);
                            }
                        }
                        img.Save(stamped, Drawing.Imaging.ImageFormat.Png);
                    }
                    applyPath = stamped;
                }
                catch { applyPath = sourcePath; }
            }

            NativeWin32.SetWallpaperBulletproof(applyPath);
        }

        public static void ApplyColorsAndTaskbar(PaletteTheme p, string taskbarStyle)
        {
            bool solidTb = (taskbarStyle != "GlassAcrylic");
            using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                if (k != null) { k.SetValue("AppsUseLightTheme", 0, RegistryValueKind.DWord); k.SetValue("SystemUsesLightTheme", 0, RegistryValueKind.DWord); k.SetValue("EnableTransparency", 1, RegistryValueKind.DWord); k.SetValue("ColorPrevalence", solidTb ? 1 : 0, RegistryValueKind.DWord); }
            using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\DWM"))
                if (k != null) { k.SetValue("AccentColor", unchecked((int)p.AccentABGR), RegistryValueKind.DWord); k.SetValue("AccentColorInactive", unchecked((int)p.InactiveABGR), RegistryValueKind.DWord); k.SetValue("ColorizationColor", unchecked((int)p.ColorizationARGB), RegistryValueKind.DWord); k.SetValue("ColorizationAfterglow", unchecked((int)p.ColorizationARGB), RegistryValueKind.DWord); k.SetValue("ColorPrevalence", 1, RegistryValueKind.DWord); k.SetValue("EnableWindowColorization", 1, RegistryValueKind.DWord); }
            using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Accent"))
                if (k != null) { k.SetValue("AccentPalette", MakeAccentPaletteBytes(p.PaletteHex), RegistryValueKind.Binary); k.SetValue("AccentColorMenu", unchecked((int)p.AccentABGR), RegistryValueKind.DWord); k.SetValue("StartColorMenu", unchecked((int)p.StartMenuABGR), RegistryValueKind.DWord); }
            using (var k = Registry.CurrentUser.CreateSubKey(@"Control Panel\Colors"))
                if (k != null) { k.SetValue("Hilight", p.HilightRGB); k.SetValue("HotTrackingColor", p.HotTrackRGB); k.SetValue("MenuHilight", p.HilightRGB); }

            try
            {
                string pkgRoot = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Packages");
                string srcCfg = AppPaths.InstalledOrAsset("apps", "translucenttb", "config.json");
                if (Directory.Exists(pkgRoot) && File.Exists(srcCfg))
                {
                    string json = File.ReadAllText(srcCfg).Replace("#161626", p.TaskbarTint);
                    if (taskbarStyle == "GlassAcrylic") json = json.Replace("99\"", "44\"").Replace("C2\"", "66\"");
                    foreach (string dir in Directory.GetDirectories(pkgRoot, "*TranslucentTB*"))
                    {
                        string rs = System.IO.Path.Combine(dir, "RoamingState");
                        if (Directory.Exists(rs)) File.WriteAllText(System.IO.Path.Combine(rs, "config.json"), json, Encoding.UTF8);
                    }
                }
            }
            catch { }
            NativeWin32.BroadcastThemeFast();
        }

        private static void WriteFolderDesktopIni(string folderPath, string iconPath)
        {
            if (!Directory.Exists(folderPath) || !File.Exists(iconPath)) return;
            try
            {
                string ini = System.IO.Path.Combine(folderPath, "desktop.ini");
                if (File.Exists(ini)) File.SetAttributes(ini, FileAttributes.Normal);
                var lines = File.Exists(ini)
                    ? File.ReadAllLines(ini).Where(l => !l.TrimStart().StartsWith("IconResource=", StringComparison.OrdinalIgnoreCase) && !l.TrimStart().StartsWith("IconFile=", StringComparison.OrdinalIgnoreCase) && !l.TrimStart().StartsWith("IconIndex=", StringComparison.OrdinalIgnoreCase)).ToList()
                    : new List<string>();
                if (!lines.Any(l => l.Trim().Equals("[.ShellClassInfo]", StringComparison.OrdinalIgnoreCase))) lines.Insert(0, "[.ShellClassInfo]");
                int idx = lines.FindIndex(l => l.Trim().Equals("[.ShellClassInfo]", StringComparison.OrdinalIgnoreCase));
                lines.Insert(idx + 1, "IconResource=" + iconPath + ",0");
                File.WriteAllLines(ini, lines, Encoding.Unicode);
                File.SetAttributes(ini, FileAttributes.Hidden | FileAttributes.System);
                new DirectoryInfo(folderPath).Attributes |= FileAttributes.ReadOnly;
            }
            catch { }
        }

        public static void ApplyFoldersAndIcons(PaletteTheme p)
        {
            string iDir = AppPaths.InstalledOrAsset("icons");
            string closed = System.IO.Path.Combine(iDir, p.FolderClosed), open = System.IO.Path.Combine(iDir, p.FolderOpen);
            using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Shell Icons"))
                if (k != null) { if (File.Exists(closed)) k.SetValue("3", closed + ",0"); if (File.Exists(open)) k.SetValue("4", open + ",0"); }

            string clsid = @"Software\Microsoft\Windows\CurrentVersion\Explorer\CLSID\";
            using (var k = Registry.CurrentUser.CreateSubKey(clsid + @"{20D04FE0-3AEA-1069-A2D8-08002B30309D}\DefaultIcon")) if (k != null) k.SetValue("", System.IO.Path.Combine(iDir, "this-pc.ico"));
            using (var k = Registry.CurrentUser.CreateSubKey(clsid + @"{59031A47-3F72-44A7-89C5-5595FE6B30EE}\DefaultIcon")) if (k != null) k.SetValue("", System.IO.Path.Combine(iDir, "user-folder.ico"));
            using (var k = Registry.CurrentUser.CreateSubKey(clsid + @"{645FF040-5081-101B-9F08-00AA002F954E}\DefaultIcon"))
                if (k != null) { k.SetValue("", System.IO.Path.Combine(iDir, "recycle-empty.ico")); k.SetValue("empty", System.IO.Path.Combine(iDir, "recycle-empty.ico")); k.SetValue("full", System.IO.Path.Combine(iDir, "recycle-full.ico")); }

            string downloads = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            WriteFolderDesktopIni(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), System.IO.Path.Combine(iDir, "folder-documents.ico"));
            WriteFolderDesktopIni(downloads, System.IO.Path.Combine(iDir, "folder-downloads.ico"));
            WriteFolderDesktopIni(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), System.IO.Path.Combine(iDir, "folder-pictures.ico"));
            WriteFolderDesktopIni(Environment.GetFolderPath(Environment.SpecialFolder.MyMusic), System.IO.Path.Combine(iDir, "folder-music.ico"));
            WriteFolderDesktopIni(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), System.IO.Path.Combine(iDir, "folder-videos.ico"));

            try { Process.Start(new ProcessStartInfo("ie4uinit.exe", "-show") { CreateNoWindow = true, UseShellExecute = false }); } catch { }
            NativeWin32.SHChangeNotify(0x08000000, 0x0000, IntPtr.Zero, IntPtr.Zero);
        }

        public static void ApplyCursors()
        {
            string cDir = AppPaths.InstalledOrAsset("cursors");
            var map = new Dictionary<string, string> {
                {"Arrow","Arrow.cur"},{"Help","Help.cur"},{"AppStarting","AppStarting.ani"},{"Wait","Wait.ani"},
                {"Crosshair","Cross.cur"},{"IBeam","IBeam.cur"},{"NWPen","NWPen.cur"},{"No","No.cur"},
                {"SizeNS","SizeNS.cur"},{"SizeWE","SizeWE.cur"},{"SizeNWSE","SizeNWSE.cur"},{"SizeNESW","SizeNESW.cur"},
                {"SizeAll","SizeAll.cur"},{"UpArrow","UpArrow.cur"},{"Hand","Hand.cur"}
            };
            using (var k = Registry.CurrentUser.CreateSubKey(@"Control Panel\Cursors"))
                if (k != null) { foreach (var kv in map) { string fp = System.IO.Path.Combine(cDir, kv.Value); if (File.Exists(fp)) k.SetValue(kv.Key, fp); } k.SetValue("", "PixelHaven Retro Pixel"); k.SetValue("Scheme Source", 1, RegistryValueKind.DWord); }
            NativeWin32.SystemParametersInfo(0x0057, 0, IntPtr.Zero, 0x01 | 0x02);
        }

        public static void ApplySounds()
        {
            string sDir = AppPaths.InstalledOrAsset("sounds"), scheme = "PixelHavenRetro";
            using (var k = Registry.CurrentUser.CreateSubKey(@"AppEvents\Schemes\Names\" + scheme)) if (k != null) k.SetValue("", "PixelHaven Retro 16-Bit");
            using (var k = Registry.CurrentUser.CreateSubKey(@"AppEvents\Schemes")) if (k != null) k.SetValue("", scheme);
            var evs = new Dictionary<string, string> { {"SystemNotification","notify.wav"},{"Notification.Default","notify.wav"},{"DeviceConnect","device-connect.wav"},{"DeviceDisconnect","device-disconnect.wav"},{"SystemExclamation","exclamation.wav"},{"SystemAsterisk","exclamation.wav"},{"SystemHand","critical.wav"},{"WindowsLogon","startup.wav"},{"MenuCommand","menu-blip.wav"} };
            foreach (var kv in evs) { string wav = System.IO.Path.Combine(sDir, kv.Value); if (File.Exists(wav)) foreach (string sub in new[] { ".Current", scheme }) using (var k = Registry.CurrentUser.CreateSubKey(@"AppEvents\Schemes\Apps\.Default\" + kv.Key + @"\" + sub)) if (k != null) k.SetValue("", wav); }
            string rec = System.IO.Path.Combine(sDir, "recycle.wav");
            if (File.Exists(rec)) foreach (string sub in new[] { ".Current", scheme }) using (var k = Registry.CurrentUser.CreateSubKey(@"AppEvents\Schemes\Apps\Explorer\EmptyRecycleBin\" + sub)) if (k != null) k.SetValue("", rec);
        }

        public static void SyncBrowserConfig(PaletteTheme p, string playerName, string lang)
        {
            string safeName = (playerName ?? "Player 1").Replace("\\", "").Replace("'", "").Trim();
            if (string.IsNullOrEmpty(safeName)) safeName = "Player 1";
            string js = "// Auto-synced by PixelHaven\r\nwindow.PIXELHAVEN_DEFAULT_PRESET = '" + p.ShortKey + "';\r\nwindow.PIXELHAVEN_OWNER = '" + safeName + "';\r\nwindow.PIXELHAVEN_LANG = '" + (lang == "id" ? "id" : "en") + "';\r\n";
            foreach (string target in new[] {
                AppPaths.Asset("apps", "browser", "PixelHaven-StartPage-Extension", "preset-config.js"),
                AppPaths.Asset("startpage", "preset-config.js"),
                AppPaths.Installed("apps", "browser", "PixelHaven-StartPage-Extension", "preset-config.js"),
                AppPaths.Installed("startpage", "preset-config.js")
            }) { try { if (Directory.Exists(System.IO.Path.GetDirectoryName(target))) File.WriteAllText(target, js, Encoding.UTF8); } catch { } }
        }

        public static void ApplyBrowserStartPageAndHeaderTint(PaletteTheme p, string playerName, string lang)
        {
            SyncBrowserConfig(p, playerName, lang);
            string startPage = AppPaths.InstalledOrAsset("startpage", "startpage.html");
            string startUri = new Uri(startPage).AbsoluteUri;
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var prefFiles = new[] {
                Tuple.Create("Brave", System.IO.Path.Combine(local, @"BraveSoftware\Brave-Browser\User Data\Default\Preferences")),
                Tuple.Create("Chrome", System.IO.Path.Combine(local, @"Google\Chrome\User Data\Default\Preferences")),
                Tuple.Create("Edge", System.IO.Path.Combine(local, @"Microsoft\Edge\User Data\Default\Preferences"))
            };
            var ser = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
            foreach (var pf in prefFiles)
            {
                if (!File.Exists(pf.Item2)) continue;
                try
                {
                    string bak = System.IO.Path.Combine(AppPaths.BackupDir, "browser-" + pf.Item1 + "-Prefs.bak");
                    if (!File.Exists(bak)) File.Copy(pf.Item2, bak, false);
                    var root = ser.Deserialize<Dictionary<string, object>>(File.ReadAllText(pf.Item2, Encoding.UTF8));
                    if (root == null) continue;
                    root["homepage"] = startUri; root["homepage_is_newtabpage"] = false;
                    var sess = root.ContainsKey("session") && root["session"] is Dictionary<string, object> ? (Dictionary<string, object>)root["session"] : new Dictionary<string, object>();
                    sess["restore_on_startup"] = 4; sess["startup_urls"] = new[] { startUri }; root["session"] = sess;
                    var br = root.ContainsKey("browser") && root["browser"] is Dictionary<string, object> ? (Dictionary<string, object>)root["browser"] : new Dictionary<string, object>();
                    var th = br.ContainsKey("theme") && br["theme"] is Dictionary<string, object> ? (Dictionary<string, object>)br["theme"] : new Dictionary<string, object>();
                    th["color_scheme2"] = 2; th["is_grayscale2"] = false; th["color_variant2"] = 1; th["user_color2"] = p.BrowserSeedARGB;
                    br["theme"] = th; root["browser"] = br;
                    File.WriteAllText(pf.Item2, ser.Serialize(root), Encoding.UTF8);
                }
                catch { }
            }
        }

        public static void ApplyVSCodeAndTerminal(PaletteTheme p)
        {
            try
            {
                string srcExt = AppPaths.InstalledOrAsset("apps", "vscode", "pixelhaven-vscode-theme");
                string dstExt = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), @".vscode\extensions\pixelhaven.pixelhaven-retro-anime-theme-3.1.0");
                CopyDirectoryFast(srcExt, dstExt);
                string vscSettings = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Code\User\settings.json");
                if (File.Exists(vscSettings))
                {
                    var ser = new JavaScriptSerializer();
                    var obj = ser.Deserialize<Dictionary<string, object>>(File.ReadAllText(vscSettings, Encoding.UTF8)) ?? new Dictionary<string, object>();
                    obj["workbench.colorTheme"] = p.VSCodeTheme;
                    File.WriteAllText(vscSettings, ser.Serialize(obj), Encoding.UTF8);
                }
            }
            catch { }

            try
            {
                string wtPath = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Packages\Microsoft.WindowsTerminal_8wekyb3d8bbwe\LocalState\settings.json");
                string schemesPath = AppPaths.InstalledOrAsset("apps", "terminal", "pixelhaven-schemes.json");
                if (File.Exists(wtPath) && File.Exists(schemesPath))
                {
                    var ser = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
                    string raw = string.Join("\n", File.ReadAllLines(wtPath, Encoding.UTF8).Where(l => !l.TrimStart().StartsWith("//")));
                    var wt = ser.Deserialize<Dictionary<string, object>>(raw);
                    var scFile = ser.Deserialize<Dictionary<string, object>>(File.ReadAllText(schemesPath, Encoding.UTF8));
                    if (wt != null && scFile != null && scFile.ContainsKey("schemes"))
                    {
                        var existing = wt.ContainsKey("schemes") && wt["schemes"] is System.Collections.ArrayList
                            ? ((System.Collections.ArrayList)wt["schemes"]).Cast<object>().Where(o => !(o is Dictionary<string, object> && Convert.ToString(((Dictionary<string, object>)o)["name"]).StartsWith("PixelHaven - "))).ToList()
                            : new List<object>();
                        foreach (var ns in (System.Collections.ArrayList)scFile["schemes"]) existing.Add(ns);
                        wt["schemes"] = existing;
                        if (!wt.ContainsKey("profiles") || !(wt["profiles"] is Dictionary<string, object>)) wt["profiles"] = new Dictionary<string, object>();
                        var profs = (Dictionary<string, object>)wt["profiles"];
                        if (!profs.ContainsKey("defaults") || !(profs["defaults"] is Dictionary<string, object>)) profs["defaults"] = new Dictionary<string, object>();
                        var defs = (Dictionary<string, object>)profs["defaults"];
                        defs["colorScheme"] = p.TerminalScheme; defs["useAcrylic"] = true; defs["opacity"] = 92;
                        File.WriteAllText(wtPath, ser.Serialize(wt), Encoding.UTF8);
                    }
                }
            }
            catch { }
        }

        public static void SetAutostartShortcut(bool enabled)
        {
            try
            {
                string stDir = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
                foreach (string f in Directory.GetFiles(stDir, "*PixelHaven*.lnk")) File.Delete(f);
                if (!enabled) return;
                string lnk = System.IO.Path.Combine(stDir, "PixelHaven-HUD.lnk");
                dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
                dynamic sc = shell.CreateShortcut(lnk);
                sc.TargetPath = AppPaths.ExePath; sc.Arguments = "--hud";
                sc.WorkingDirectory = System.IO.Path.GetDirectoryName(AppPaths.ExePath);
                string crestIco = AppPaths.Installed("icons", "player-crest.ico");
                sc.IconLocation = File.Exists(crestIco) ? (crestIco + ",0") : AppPaths.InstalledOrAsset("icons", "pixelhaven-hub.ico");
                sc.Description = "PixelHaven RPG HUD & Taskbar Theme";
                sc.Save();
            }
            catch { }
        }

        public static void RefreshExplorerAndIcons()
        {
            try
            {
                foreach (var p in Process.GetProcessesByName("explorer")) { try { p.Kill(); p.WaitForExit(2000); } catch { } }
                string expDir = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\Windows\Explorer");
                if (Directory.Exists(expDir)) foreach (string db in Directory.GetFiles(expDir, "iconcache_*.db")) { try { File.Delete(db); } catch { } }
                System.Threading.Thread.Sleep(350);
                if (Process.GetProcessesByName("explorer").Length == 0) Process.Start("explorer.exe");
            }
            catch { }
        }

        public static void RestoreDefaultWindows()
        {
            SetAutostartShortcut(false);
            WindowHeaderStyler.ApplyToOpenWindows(ThemeCatalog.Presets["TwilightArcade"], true);
            try { using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Shell Icons", true)) if (k != null) { k.DeleteValue("3", false); k.DeleteValue("4", false); } } catch { }
            string clsid = @"Software\Microsoft\Windows\CurrentVersion\Explorer\CLSID\";
            foreach (string guid in new[] { "{20D04FE0-3AEA-1069-A2D8-08002B30309D}", "{59031A47-3F72-44A7-89C5-5595FE6B30EE}", "{645FF040-5081-101B-9F08-00AA002F954E}" })
                try { Registry.CurrentUser.DeleteSubKeyTree(clsid + guid + @"\DefaultIcon", false); } catch { }
            using (var k = Registry.CurrentUser.CreateSubKey(@"Control Panel\Cursors"))
                if (k != null) foreach (string cn in new[] { "Arrow","Help","AppStarting","Wait","Crosshair","IBeam","NWPen","No","SizeNS","SizeWE","SizeNWSE","SizeNESW","SizeAll","UpArrow","Hand","" }) k.SetValue(cn, "");
            NativeWin32.SystemParametersInfo(0x0057, 0, IntPtr.Zero, 0x01 | 0x02);
            using (var k = Registry.CurrentUser.CreateSubKey(@"AppEvents\Schemes")) if (k != null) k.SetValue("", ".Default");

            string downloads = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            foreach (string fp in new[] { Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), downloads, Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), Environment.GetFolderPath(Environment.SpecialFolder.MyMusic), Environment.GetFolderPath(Environment.SpecialFolder.MyVideos) })
            {
                try
                {
                    string ini = System.IO.Path.Combine(fp, "desktop.ini");
                    if (File.Exists(ini)) { File.SetAttributes(ini, FileAttributes.Normal); File.WriteAllLines(ini, File.ReadAllLines(ini).Where(l => !l.Contains("PixelHaven")).ToArray(), Encoding.Unicode); File.SetAttributes(ini, FileAttributes.Hidden | FileAttributes.System); }
                }
                catch { }
            }

            string bakFile = System.IO.Path.Combine(AppPaths.BackupDir, "original-state-v3.json");
            if (File.Exists(bakFile))
            {
                try
                {
                    var d = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(File.ReadAllText(bakFile));
                    if (d != null)
                    {
                        if (d.ContainsKey("Wallpaper") && File.Exists(Convert.ToString(d["Wallpaper"]))) NativeWin32.SetWallpaperBulletproof(Convert.ToString(d["Wallpaper"]));
                        using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize")) if (k != null && d.ContainsKey("PersColorPrevalence")) k.SetValue("ColorPrevalence", Convert.ToInt32(d["PersColorPrevalence"]), RegistryValueKind.DWord);
                        using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\DWM")) if (k != null) { k.SetValue("ColorPrevalence", d.ContainsKey("DwmColorPrevalence") ? Convert.ToInt32(d["DwmColorPrevalence"]) : 0, RegistryValueKind.DWord); k.DeleteValue("AccentColorInactive", false); }
                        if (d.ContainsKey("AccentPaletteB64") && !string.IsNullOrEmpty(Convert.ToString(d["AccentPaletteB64"])))
                            using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Accent")) if (k != null) k.SetValue("AccentPalette", Convert.FromBase64String(Convert.ToString(d["AccentPaletteB64"])), RegistryValueKind.Binary);
                    }
                }
                catch { }
            }
            NativeWin32.BroadcastThemeFast();
        }
    }

    // =========================================================================
    // MULTI-STYLE TASKBAR THEME OVERLAY (DYNAMIC PLAYER NAME!)
    // =========================================================================
    public class TaskbarThemeOverlay : Window
    {
        private Border _topGlowLine, _bottomGlowLine, _badgeBox;
        private TextBlock _badgeText;

        public TaskbarThemeOverlay()
        {
            WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent;
            ShowInTaskbar = false; ResizeMode = ResizeMode.NoResize; Topmost = true; IsHitTestVisible = false;

            var root = new Grid();
            _badgeText = new TextBlock { FontFamily = new FontFamily("Consolas"), FontWeight = FontWeights.Bold, FontSize = 9.5 };
            _badgeBox = new Border { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(10, 0, 0, 0), Padding = new Thickness(8, 2, 8, 2), CornerRadius = new CornerRadius(5), BorderThickness = new Thickness(1), Opacity = 0.92, Child = _badgeText };
            _topGlowLine = new Border { Height = 3, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 21, 0, 0), Opacity = 0.96 };
            _bottomGlowLine = new Border { Height = 2, VerticalAlignment = VerticalAlignment.Bottom, Opacity = 0.85, Visibility = Visibility.Collapsed };
            root.Children.Add(_badgeBox); root.Children.Add(_topGlowLine); root.Children.Add(_bottomGlowLine);
            Content = root;

            SourceInitialized += (s, e) =>
            {
                var h = new WindowInteropHelper(this).Handle;
                NativeWin32.SetWindowLong(h, NativeWin32.GWL_EXSTYLE, NativeWin32.GetWindowLong(h, NativeWin32.GWL_EXSTYLE) | NativeWin32.WS_EX_TOOLWINDOW | NativeWin32.WS_EX_TRANSPARENT | NativeWin32.WS_EX_NOACTIVATE);
            };
        }

        public void ApplyVisual(string presetKey, string style, string playerName)
        {
            if (style == "SolidColor" || style == "GlassAcrylic") { Hide(); return; }
            var p = ThemeCatalog.Presets[ThemeCatalog.Presets.ContainsKey(presetKey) ? presetKey : "TwilightArcade"];
            string nameUp = string.IsNullOrWhiteSpace(playerName) ? "PLAYER 1" : playerName.Trim().ToUpper();
            var grad = new LinearGradientBrush { StartPoint = new Point(0, 0.5), EndPoint = new Point(1, 0.5) };
            grad.GradientStops.Add(new GradientStop(ThemeCatalog.HexColor(p.Primary), 0.0));
            grad.GradientStops.Add(new GradientStop(ThemeCatalog.HexColor(p.Gold), 0.5));
            grad.GradientStops.Add(new GradientStop(ThemeCatalog.HexColor(p.Mint), 1.0));

            _topGlowLine.Background = grad; _bottomGlowLine.Background = grad;
            _badgeBox.Background = ThemeCatalog.Brush(p.Bg); _badgeBox.BorderBrush = ThemeCatalog.Brush(p.Primary);
            _badgeText.Foreground = ThemeCatalog.Brush(p.Gold);
            _badgeText.Text = "[*] " + nameUp + " // " + p.ShortName;

            var wa = SystemParameters.WorkArea;
            double tbH = Math.Max(40, SystemParameters.PrimaryScreenHeight - wa.Bottom);
            Left = wa.Left; Width = wa.Width;

            if (style == "NeonBadge")
            { _badgeBox.Visibility = Visibility.Visible; _topGlowLine.Margin = new Thickness(0, 21, 0, 0); _topGlowLine.Height = 3; _bottomGlowLine.Visibility = Visibility.Collapsed; Height = 24; Top = wa.Bottom - 21; }
            else if (style == "NeonLine")
            { _badgeBox.Visibility = Visibility.Collapsed; _topGlowLine.Margin = new Thickness(0); _topGlowLine.Height = 3; _bottomGlowLine.Visibility = Visibility.Collapsed; Height = 4; Top = wa.Bottom; }
            else if (style == "ArcadeFrame")
            { _badgeBox.Visibility = Visibility.Visible; _topGlowLine.Margin = new Thickness(12, 21, 12, 0); _topGlowLine.Height = 3; _bottomGlowLine.Margin = new Thickness(12, 0, 12, 1); _bottomGlowLine.Visibility = Visibility.Visible; Height = 21 + tbH; Top = wa.Bottom - 21; }
            Show();
        }
    }

    // =========================================================================
    // NATIVE RPG DESKTOP STATUS HUD (BILINGUAL EN/ID + CUSTOM PLAYER NAME!)
    // =========================================================================
    public class RpgHudWindow : Window
    {
        private Border _mainFrame, _headerBar, _clockCard, _avatarFrame, _lvlBadge, _bubbleBox, _statsCard, _pomoCard, _questCard;
        private Border _trackHP, _fillHP, _trackMP, _fillMP, _trackATK, _fillATK, _trackEXP, _fillEXP;
        private TextBlock _txtStar, _txtTitle, _txtGreet, _txtHM, _txtSec, _txtDate, _txtPlayer, _txtLevel, _txtMsg;
        private TextBlock _lblHP, _valHP, _lblMP, _valMP, _lblATK, _valATK, _lblEXP, _valEXP;
        private TextBlock _txtPomoLbl, _txtPomoTime, _txtQuestHdr;
        private StackPanel _drawer, _questPanel;
        private TextBox _txtNewQuest;
        private Button _btnPin, _btnToggle, _btnClose, _btnPomoStart, _btnPomoMode, _btnPomoReset, _btnAddQuest;
        private Button _btnFiles, _btnTerm, _btnWeb, _btnPicker, _btnMood;

        private AppConfigState _cfg;
        private PerformanceCounter _cpu;
        private ComputerInfo _compInfo = new ComputerInfo();
        private DispatcherTimer _timer;
        private int _ticks = 0, _quoteIdx = 0;
        private DateTime _customMsgUntil = DateTime.MinValue;
        private bool _pomoFocus = true, _pomoRunning = false;
        private int _pomoSec = 25 * 60;
        private Action _onOpenPicker;
        private Action<string> _onMoodCycle;

        private static readonly string[] DaysEN = { "Sunday","Monday","Tuesday","Wednesday","Thursday","Friday","Saturday" };
        private static readonly string[] MonthsEN = { "","January","February","March","April","May","June","July","August","September","October","November","December" };
        private static readonly string[] DaysID = { "Minggu","Senin","Selasa","Rabu","Kamis","Jumat","Sabtu" };
        private static readonly string[] MonthsID = { "","Januari","Februari","Maret","April","Mei","Juni","Juli","Agustus","September","Oktober","November","Desember" };

        private static readonly string[] QuotesEN = {
            "Stay chill, {0}! Slow and steady is the most OP RPG build~",
            "Hey {0}, remember to drink water & rest your eyes for 20s!",
            "Don't forget to save your progress before the next quest, {0}!",
            "Cozy retro-anime vibes are 10/10 today! Keep rocking, {0}!",
            "Every cleared quest gives +25 XP toward your next level up!",
            "Feeling tired? Switch the timer to INN 5M for a cozy breather~"
        };
        private static readonly string[] QuotesID = {
            "Semangat {0}! Kerjakan pelan-pelan tapi pasti~",
            "{0}, jangan lupa minum air & istirahatkan mata 20 detik!",
            "Save game dulu sebelum lanjut quest berikutnya, {0}!",
            "Vibes retro anime hari ini 10/10! Keren banget {0}!",
            "Satu quest selesai = +25 XP makin dekat level up!",
            "Kalau capek, coba mode INN 5M buat santai sejenak~"
        };

        public RpgHudWindow(AppConfigState cfg, Action onOpenPicker, Action<string> onMoodCycle)
        {
            _cfg = cfg; _onOpenPicker = onOpenPicker; _onMoodCycle = onMoodCycle;
            Title = "PixelHaven RPG HUD"; Width = 344; SizeToContent = SizeToContent.Height;
            WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent;
            ShowInTaskbar = false; ResizeMode = ResizeMode.NoResize;

            BuildUI();
            SyncVisuals();
            PositionWindow();
            try { _cpu = new PerformanceCounter("Processor", "% Processor Time", "_Total"); _cpu.NextValue(); } catch { }

            SourceInitialized += (s, e) => { var h = new WindowInteropHelper(this).Handle; NativeWin32.SetWindowLong(h, NativeWin32.GWL_EXSTYLE, NativeWin32.GetWindowLong(h, NativeWin32.GWL_EXSTYLE) | NativeWin32.WS_EX_TOOLWINDOW); };
            ContentRendered += (s, e) => { RefreshExp(); RebuildQuests(); UpdatePomoUI(); TickTelemetry(); _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) }; _timer.Tick += (ts, te) => TickTelemetry(); _timer.Start(); };
        }

        public void SyncVisuals()
        {
            ApplyPalette(_cfg.preset);
            string n = string.IsNullOrWhiteSpace(_cfg.playerName) ? "PLAYER 1" : _cfg.playerName.Trim().ToUpper();
            _txtPlayer.Text = n;
            _txtTitle.Text = n + " // " + ThemeCatalog.Presets[_cfg.preset].ShortName;
            _txtQuestHdr.Text = Loc.Get(_cfg.language, "hud_quests");
            _btnPicker.Content = Loc.Get(_cfg.language, "hud_dock_theme");
            UpdatePomoUI();
            TickTelemetry();
            RebuildQuests();
        }

        private void PositionWindow()
        {
            var wa = SystemParameters.WorkArea;
            if (_cfg.hudLeft < 0 || _cfg.hudLeft > wa.Width - 100) { Left = Math.Max(20, wa.Right - 360); Top = Math.Max(18, wa.Top + 20); }
            else { Left = _cfg.hudLeft; Top = _cfg.hudTop; }
            Topmost = _cfg.hudTopmost;
        }

        private Button MakeMiniBtn(string text, double width = double.NaN)
        {
            var btn = new Button { Content = text, FontFamily = new FontFamily("Consolas"), FontWeight = FontWeights.Bold, FontSize = 10, Padding = new Thickness(7, 3, 7, 3), Cursor = Cursors.Hand, BorderThickness = new Thickness(1), Template = ThemeCatalog.CreateRoundedBtnTemplate(5) };
            if (!double.IsNaN(width)) btn.Width = width;
            return btn;
        }

        private Grid MakeStatRow(string labelText, out TextBlock lbl, out Border track, out Border fill, out TextBlock val, Thickness margin)
        {
            var g = new Grid { Margin = margin };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(62) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(52) });
            lbl = new TextBlock { Text = labelText, FontFamily = new FontFamily("Consolas"), FontWeight = FontWeights.Bold, FontSize = 10.5, VerticalAlignment = VerticalAlignment.Center };
            fill = new Border { HorizontalAlignment = HorizontalAlignment.Left, Width = 60, CornerRadius = new CornerRadius(3) };
            track = new Border { Height = 10, CornerRadius = new CornerRadius(4), Padding = new Thickness(1), VerticalAlignment = VerticalAlignment.Center, Child = fill };
            val = new TextBlock { Text = "0%", FontFamily = new FontFamily("Consolas"), FontWeight = FontWeights.Bold, FontSize = 10.5, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(track, 1); Grid.SetColumn(val, 2); g.Children.Add(lbl); g.Children.Add(track); g.Children.Add(val);
            return g;
        }

        private void BuildUI()
        {
            _mainFrame = new Border { Margin = new Thickness(8), CornerRadius = new CornerRadius(14), BorderThickness = new Thickness(2), Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 16, ShadowDepth = 4, Opacity = 0.55 } };
            _mainFrame.MouseLeftButtonDown += (s, e) => { if (e.OriginalSource is TextBox) return; try { DragMove(); _cfg.hudLeft = Math.Round(Left); _cfg.hudTop = Math.Round(Top); AppPaths.SaveConfig(_cfg); } catch { } };

            var rootStack = new StackPanel();
            _headerBar = new Border { CornerRadius = new CornerRadius(12, 12, 0, 0), Padding = new Thickness(12, 7, 12, 7) };
            var hdrGrid = new Grid(); hdrGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); hdrGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var titleRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _txtStar = new TextBlock { Text = "[*]", FontFamily = new FontFamily("Consolas"), FontWeight = FontWeights.Bold, FontSize = 11, Margin = new Thickness(0, 0, 5, 0) };
            _txtTitle = new TextBlock { FontFamily = new FontFamily("Consolas"), FontWeight = FontWeights.Bold, FontSize = 10, VerticalAlignment = VerticalAlignment.Center };
            titleRow.Children.Add(_txtStar); titleRow.Children.Add(_txtTitle);

            var hdrBtns = new StackPanel { Orientation = Orientation.Horizontal };
            _btnPin = MakeMiniBtn(_cfg.hudTopmost ? "TOP" : "PIN"); _btnPin.Margin = new Thickness(0, 0, 4, 0);
            _btnToggle = MakeMiniBtn(_cfg.hudExpanded ? "-" : "+", 22); _btnToggle.Margin = new Thickness(0, 0, 4, 0);
            _btnClose = MakeMiniBtn("X", 22);
            _btnPin.Click += (s, e) => { _cfg.hudTopmost = !_cfg.hudTopmost; Topmost = _cfg.hudTopmost; _btnPin.Content = _cfg.hudTopmost ? "TOP" : "PIN"; AppPaths.SaveConfig(_cfg); };
            _btnToggle.Click += (s, e) => { _cfg.hudExpanded = !_cfg.hudExpanded; _drawer.Visibility = _cfg.hudExpanded ? Visibility.Visible : Visibility.Collapsed; _btnToggle.Content = _cfg.hudExpanded ? "-" : "+"; AppPaths.SaveConfig(_cfg); };
            _btnClose.Click += (s, e) => Hide();
            hdrBtns.Children.Add(_btnPin); hdrBtns.Children.Add(_btnToggle); hdrBtns.Children.Add(_btnClose);
            Grid.SetColumn(hdrBtns, 1); hdrGrid.Children.Add(titleRow); hdrGrid.Children.Add(hdrBtns);
            _headerBar.Child = hdrGrid; rootStack.Children.Add(_headerBar);

            var body = new StackPanel { Margin = new Thickness(12, 10, 12, 10) };
            _clockCard = new Border { BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10), Padding = new Thickness(10, 8, 10, 8), Margin = new Thickness(0, 0, 0, 9) };
            var clkStack = new StackPanel();
            _txtGreet = new TextBlock { FontFamily = new FontFamily("Consolas"), FontWeight = FontWeights.Bold, FontSize = 10.5, HorizontalAlignment = HorizontalAlignment.Center };
            var timeRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
            _txtHM = new TextBlock { Text = "00:00", FontFamily = new FontFamily("Consolas"), FontWeight = FontWeights.Bold, FontSize = 34 };
            _txtSec = new TextBlock { Text = ":00", FontFamily = new FontFamily("Consolas"), FontWeight = FontWeights.Bold, FontSize = 15, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(2, 0, 0, 6) };
            timeRow.Children.Add(_txtHM); timeRow.Children.Add(_txtSec);
            _txtDate = new TextBlock { FontFamily = new FontFamily("Segoe UI"), FontSize = 11, HorizontalAlignment = HorizontalAlignment.Center };
            clkStack.Children.Add(_txtGreet); clkStack.Children.Add(timeRow); clkStack.Children.Add(_txtDate);
            _clockCard.Child = clkStack; body.Children.Add(_clockCard);

            var compGrid = new Grid { Margin = new Thickness(0, 0, 0, 9) };
            compGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(74) }); compGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _avatarFrame = new Border { Width = 68, Height = 68, CornerRadius = new CornerRadius(10), BorderThickness = new Thickness(2), HorizontalAlignment = HorizontalAlignment.Left, Cursor = Cursors.Hand, Padding = new Thickness(2) };
            var avBmp = ThemeCatalog.LoadImage(AppPaths.Asset("artwork", "companion-chibi.png"), 128);
            var avIn = new Border { CornerRadius = new CornerRadius(7) }; if (avBmp != null) avIn.Background = new ImageBrush(avBmp) { Stretch = Stretch.UniformToFill };
            _avatarFrame.Child = avIn;
            _avatarFrame.MouseLeftButtonUp += (s, e) =>
            {
                var arr = _cfg.language == "id" ? QuotesID : QuotesEN;
                _quoteIdx = (_quoteIdx + 1) % arr.Length;
                _txtMsg.Text = string.Format(arr[_quoteIdx], _cfg.playerName);
                _customMsgUntil = DateTime.Now.AddSeconds(14);
                ThemeCatalog.PlayWav(AppPaths.Asset("sounds", "menu-blip.wav"));
            };

            var compInfo = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 0, 0) };
            var nameRow = new Grid();
            _txtPlayer = new TextBlock { FontFamily = new FontFamily("Consolas"), FontWeight = FontWeights.Bold, FontSize = 13.5 };
            _txtLevel = new TextBlock { Text = "LV.1", FontFamily = new FontFamily("Consolas"), FontWeight = FontWeights.Bold, FontSize = 10, Foreground = ThemeCatalog.Brush("#161626") };
            _lvlBadge = new Border { HorizontalAlignment = HorizontalAlignment.Right, CornerRadius = new CornerRadius(5), Padding = new Thickness(6, 1, 6, 1), Child = _txtLevel };
            nameRow.Children.Add(_txtPlayer); nameRow.Children.Add(_lvlBadge);
            _txtMsg = new TextBlock { FontFamily = new FontFamily("Segoe UI"), FontSize = 10.5, TextWrapping = TextWrapping.Wrap };
            _bubbleBox = new Border { BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(8, 5, 8, 5), Margin = new Thickness(0, 5, 0, 0), Child = _txtMsg };
            compInfo.Children.Add(nameRow); compInfo.Children.Add(_bubbleBox);
            Grid.SetColumn(compInfo, 1); compGrid.Children.Add(_avatarFrame); compGrid.Children.Add(compInfo);
            body.Children.Add(compGrid);

            _statsCard = new Border { BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10), Padding = new Thickness(10, 8, 10, 8), Margin = new Thickness(0, 0, 0, 9) };
            var st = new StackPanel();
            st.Children.Add(MakeStatRow("HP PWR", out _lblHP, out _trackHP, out _fillHP, out _valHP, new Thickness(0, 0, 0, 6)));
            st.Children.Add(MakeStatRow("MP RAM", out _lblMP, out _trackMP, out _fillMP, out _valMP, new Thickness(0, 0, 0, 6)));
            st.Children.Add(MakeStatRow("ATK CPU", out _lblATK, out _trackATK, out _fillATK, out _valATK, new Thickness(0, 0, 0, 6)));
            st.Children.Add(MakeStatRow("EXP QST", out _lblEXP, out _trackEXP, out _fillEXP, out _valEXP, new Thickness(0)));
            _statsCard.Child = st; body.Children.Add(_statsCard);

            _drawer = new StackPanel { Visibility = _cfg.hudExpanded ? Visibility.Visible : Visibility.Collapsed };
            _pomoCard = new Border { BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10), Padding = new Thickness(10, 7, 10, 7), Margin = new Thickness(0, 0, 0, 9) };
            var pg = new Grid(); pg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); pg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var pl = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            _txtPomoLbl = new TextBlock { FontFamily = new FontFamily("Consolas"), FontWeight = FontWeights.Bold, FontSize = 9.5 };
            _txtPomoTime = new TextBlock { Text = "25:00", FontFamily = new FontFamily("Consolas"), FontWeight = FontWeights.Bold, FontSize = 20 };
            pl.Children.Add(_txtPomoLbl); pl.Children.Add(_txtPomoTime);
            var pr = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _btnPomoStart = MakeMiniBtn("START"); _btnPomoStart.Margin = new Thickness(0, 0, 4, 0);
            _btnPomoMode = MakeMiniBtn("INN 5M"); _btnPomoMode.Margin = new Thickness(0, 0, 4, 0);
            _btnPomoReset = MakeMiniBtn("RST");
            _btnPomoStart.Click += (s, e) => { _pomoRunning = !_pomoRunning; UpdatePomoUI(); };
            _btnPomoMode.Click += (s, e) => { _pomoRunning = false; _pomoFocus = !_pomoFocus; _pomoSec = _pomoFocus ? 25 * 60 : 5 * 60; UpdatePomoUI(); };
            _btnPomoReset.Click += (s, e) => { _pomoRunning = false; _pomoSec = _pomoFocus ? 25 * 60 : 5 * 60; UpdatePomoUI(); };
            pr.Children.Add(_btnPomoStart); pr.Children.Add(_btnPomoMode); pr.Children.Add(_btnPomoReset);
            Grid.SetColumn(pr, 1); pg.Children.Add(pl); pg.Children.Add(pr); _pomoCard.Child = pg; _drawer.Children.Add(_pomoCard);

            _questCard = new Border { BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10), Padding = new Thickness(10, 8, 10, 8), Margin = new Thickness(0, 0, 0, 9) };
            var qs = new StackPanel();
            var qh = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            _txtQuestHdr = new TextBlock { FontFamily = new FontFamily("Consolas"), FontWeight = FontWeights.Bold, FontSize = 10 };
            qh.Children.Add(_txtQuestHdr); qh.Children.Add(new TextBlock { Text = "+25 XP / quest", FontFamily = new FontFamily("Consolas"), FontSize = 9.5, Foreground = ThemeCatalog.Brush("#B8B3D8"), HorizontalAlignment = HorizontalAlignment.Right });
            _questPanel = new StackPanel { Margin = new Thickness(0, 0, 0, 6) };
            var qa = new Grid(); qa.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); qa.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            _txtNewQuest = new TextBox { Background = ThemeCatalog.Brush("#141426"), Foreground = ThemeCatalog.Brush("#F4F1FF"), BorderBrush = ThemeCatalog.Brush("#49467A"), BorderThickness = new Thickness(1), Padding = new Thickness(6, 4, 6, 4), FontFamily = new FontFamily("Segoe UI"), FontSize = 11 };
            _txtNewQuest.KeyDown += (s, e) => { if (e.Key == Key.Return) AddQuest(); };
            _btnAddQuest = MakeMiniBtn("+ ADD"); _btnAddQuest.Margin = new Thickness(5, 0, 0, 0); _btnAddQuest.Click += (s, e) => AddQuest();
            Grid.SetColumn(_btnAddQuest, 1); qa.Children.Add(_txtNewQuest); qa.Children.Add(_btnAddQuest);
            qs.Children.Add(qh); qs.Children.Add(_questPanel); qs.Children.Add(qa); _questCard.Child = qs; _drawer.Children.Add(_questCard);
            body.Children.Add(_drawer);

            var dock = new System.Windows.Controls.Primitives.UniformGrid { Columns = 5 };
            _btnFiles = MakeMiniBtn("FILES"); _btnFiles.Margin = new Thickness(0, 0, 3, 0);
            _btnTerm = MakeMiniBtn("TERM"); _btnTerm.Margin = new Thickness(2, 0, 2, 0);
            _btnWeb = MakeMiniBtn("START"); _btnWeb.Margin = new Thickness(2, 0, 2, 0);
            _btnPicker = MakeMiniBtn("THEME"); _btnPicker.Margin = new Thickness(2, 0, 2, 0);
            _btnMood = MakeMiniBtn("MOOD"); _btnMood.Margin = new Thickness(3, 0, 0, 0);
            _btnFiles.Click += (s, e) => Process.Start("explorer.exe");
            _btnTerm.Click += (s, e) => { try { Process.Start("wt.exe"); } catch { Process.Start("powershell.exe"); } };
            _btnWeb.Click += (s, e) => { string sp = AppPaths.InstalledOrAsset("startpage", "startpage.html"); if (File.Exists(sp)) Process.Start(sp); };
            _btnPicker.Click += (s, e) => { if (_onOpenPicker != null) _onOpenPicker(); };
            _btnMood.Click += (s, e) => { int idx = Array.IndexOf(ThemeCatalog.Order, _cfg.preset); string next = ThemeCatalog.Order[(idx + 1) % ThemeCatalog.Order.Length]; _cfg.preset = next; SyncVisuals(); if (_onMoodCycle != null) _onMoodCycle(next); };
            dock.Children.Add(_btnFiles); dock.Children.Add(_btnTerm); dock.Children.Add(_btnWeb); dock.Children.Add(_btnPicker); dock.Children.Add(_btnMood);
            body.Children.Add(dock);

            rootStack.Children.Add(body); _mainFrame.Child = rootStack; Content = _mainFrame;
        }

        private void ApplyPalette(string key)
        {
            var p = ThemeCatalog.Presets[key];
            _mainFrame.Background = ThemeCatalog.Brush(p.Bg); _mainFrame.BorderBrush = ThemeCatalog.Brush(p.Border);
            _headerBar.Background = ThemeCatalog.Brush(p.Card); _txtStar.Foreground = ThemeCatalog.Brush(p.Gold); _txtTitle.Foreground = ThemeCatalog.Brush(p.Text);
            _clockCard.Background = ThemeCatalog.Brush(p.Card); _clockCard.BorderBrush = ThemeCatalog.Brush(p.Border);
            _txtGreet.Foreground = ThemeCatalog.Brush(p.Gold); _txtHM.Foreground = ThemeCatalog.Brush(p.Text); _txtSec.Foreground = ThemeCatalog.Brush(p.Primary); _txtDate.Foreground = ThemeCatalog.Brush(p.Muted);
            _avatarFrame.Background = ThemeCatalog.Brush(p.Card); _avatarFrame.BorderBrush = ThemeCatalog.Brush(p.Primary);
            _txtPlayer.Foreground = ThemeCatalog.Brush(p.Text); _lvlBadge.Background = ThemeCatalog.Brush(p.Primary);
            _bubbleBox.Background = ThemeCatalog.Brush(p.Card); _bubbleBox.BorderBrush = ThemeCatalog.Brush(p.Border); _txtMsg.Foreground = ThemeCatalog.Brush(p.Text);
            _statsCard.Background = ThemeCatalog.Brush(p.Card); _statsCard.BorderBrush = ThemeCatalog.Brush(p.Border);
            _pomoCard.Background = ThemeCatalog.Brush(p.Card); _pomoCard.BorderBrush = ThemeCatalog.Brush(p.Border);
            _questCard.Background = ThemeCatalog.Brush(p.Card); _questCard.BorderBrush = ThemeCatalog.Brush(p.Border);
            _lblHP.Foreground = _fillHP.Background = ThemeCatalog.Brush(p.Primary);
            _lblMP.Foreground = _fillMP.Background = ThemeCatalog.Brush(p.Mana);
            _lblATK.Foreground = _fillATK.Background = ThemeCatalog.Brush(p.Mint);
            _lblEXP.Foreground = _fillEXP.Background = _valEXP.Foreground = ThemeCatalog.Brush(p.Gold);
            _valHP.Foreground = _valMP.Foreground = _valATK.Foreground = _txtPomoTime.Foreground = ThemeCatalog.Brush(p.Text);
            _txtPomoLbl.Foreground = ThemeCatalog.Brush(p.Mint); _txtQuestHdr.Foreground = ThemeCatalog.Brush(p.Gold);
            foreach (var tr in new[] { _trackHP, _trackMP, _trackATK, _trackEXP }) tr.Background = ThemeCatalog.Brush(p.BarTrack);
            foreach (var b in new[] { _btnPin, _btnToggle, _btnClose, _btnPomoStart, _btnPomoMode, _btnPomoReset, _btnAddQuest, _btnFiles, _btnTerm, _btnWeb, _btnPicker, _btnMood })
            { b.Background = ThemeCatalog.Brush(p.CardAlt); b.BorderBrush = ThemeCatalog.Brush(p.Border); b.Foreground = ThemeCatalog.Brush(p.Text); }
            _btnPicker.Foreground = ThemeCatalog.Brush(p.Gold); _btnMood.Foreground = ThemeCatalog.Brush(p.Primary);
        }

        private void RefreshExp() { _txtLevel.Text = "LV." + _cfg.level; _valEXP.Text = _cfg.xp + "/100"; _fillEXP.Width = Math.Max(4, (_cfg.xp / 100.0) * Math.Max(140, _trackEXP.ActualWidth - 2)); }
        private void AddQuest() { string t = _txtNewQuest.Text.Trim(); if (string.IsNullOrEmpty(t)) return; _cfg.quests.Add(new QuestItem { text = t, done = false }); _txtNewQuest.Text = ""; AppPaths.SaveConfig(_cfg); RebuildQuests(); }

        private void RebuildQuests()
        {
            _questPanel.Children.Clear(); var p = ThemeCatalog.Presets[_cfg.preset];
            for (int i = 0; i < _cfg.quests.Count; i++)
            {
                int idx = i; var q = _cfg.quests[idx];
                var row = new Grid { Margin = new Thickness(0, 2, 0, 2) }; row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var cb = new CheckBox { IsChecked = q.done, Content = q.text, Foreground = ThemeCatalog.Brush(q.done ? p.Muted : p.Text), FontFamily = new FontFamily("Segoe UI"), FontSize = 11, VerticalAlignment = VerticalAlignment.Center, Cursor = Cursors.Hand };
                cb.Click += (s, e) =>
                {
                    bool was = q.done; q.done = cb.IsChecked == true;
                    if (!was && q.done)
                    {
                        _cfg.xp += 25;
                        if (_cfg.xp >= 100) { _cfg.xp -= 100; _cfg.level++; _txtMsg.Text = Loc.Get(_cfg.language, "hud_msg_lvlup", _cfg.playerName, _cfg.level); _customMsgUntil = DateTime.Now.AddSeconds(12); ThemeCatalog.PlayWav(AppPaths.Asset("sounds", "pomodoro-done.wav")); }
                        else { _txtMsg.Text = Loc.Get(_cfg.language, "hud_msg_quest"); _customMsgUntil = DateTime.Now.AddSeconds(6); ThemeCatalog.PlayWav(AppPaths.Asset("sounds", "exclamation.wav")); }
                    }
                    RefreshExp(); AppPaths.SaveConfig(_cfg); RebuildQuests();
                };
                var del = new Button { Content = "x", Width = 20, Height = 20, Background = Brushes.Transparent, BorderThickness = new Thickness(0), Foreground = ThemeCatalog.Brush(p.Muted), FontFamily = new FontFamily("Consolas"), FontWeight = FontWeights.Bold, Cursor = Cursors.Hand };
                del.Click += (s, e) => { _cfg.quests.RemoveAt(idx); AppPaths.SaveConfig(_cfg); RebuildQuests(); };
                Grid.SetColumn(del, 1); row.Children.Add(cb); row.Children.Add(del); _questPanel.Children.Add(row);
            }
        }

        private void UpdatePomoUI()
        {
            _txtPomoTime.Text = string.Format("{0:D2}:{1:D2}", _pomoSec / 60, _pomoSec % 60);
            _txtPomoLbl.Text = _pomoFocus ? Loc.Get(_cfg.language, "hud_pomo_focus") : Loc.Get(_cfg.language, "hud_pomo_inn");
            _btnPomoStart.Content = _pomoRunning ? "PAUSE" : "START";
            _btnPomoMode.Content = _pomoFocus ? "INN 5M" : "FOC 25M";
        }

        private void TickTelemetry()
        {
            var now = DateTime.Now; string lang = _cfg.language; string nUp = (string.IsNullOrWhiteSpace(_cfg.playerName) ? "PLAYER 1" : _cfg.playerName.Trim()).ToUpper();
            _txtHM.Text = now.ToString("HH:mm"); _txtSec.Text = now.ToString(":ss");
            var days = lang == "id" ? DaysID : DaysEN; var months = lang == "id" ? MonthsID : MonthsEN;
            _txtDate.Text = string.Format("{0}, {1:D2} {2} {3}", days[(int)now.DayOfWeek], now.Day, months[now.Month], now.Year);
            int h = now.Hour;
            string gKey = (h >= 5 && h < 11) ? "hud_greet_m" : (h >= 11 && h < 15) ? "hud_greet_a" : (h >= 15 && h < 18) ? "hud_greet_e" : "hud_greet_n";
            _txtGreet.Text = Loc.Get(lang, gKey, nUp);

            if (_pomoRunning)
            {
                if (_pomoSec > 0) { _pomoSec--; UpdatePomoUI(); }
                else
                {
                    _pomoRunning = false; ThemeCatalog.PlayWav(AppPaths.Asset("sounds", "pomodoro-done.wav"));
                    if (_pomoFocus) { _cfg.xp += 30; if (_cfg.xp >= 100) { _cfg.xp -= 100; _cfg.level++; } RefreshExp(); AppPaths.SaveConfig(_cfg); _pomoFocus = false; _pomoSec = 5 * 60; }
                    else { _pomoFocus = true; _pomoSec = 25 * 60; }
                    UpdatePomoUI();
                }
            }

            _ticks++;
            if (_ticks % 2 == 1)
            {
                double maxW = Math.Max(140, _trackHP.ActualWidth - 2);
                var pwr = Forms.SystemInformation.PowerStatus;
                int bat = (pwr.BatteryLifePercent >= 0 && pwr.BatteryLifePercent <= 1f) ? (int)Math.Round(pwr.BatteryLifePercent * 100) : 100;
                bool chg = pwr.PowerLineStatus == Forms.PowerLineStatus.Online;
                _valHP.Text = chg ? (bat + "%+") : (bat + "%"); _fillHP.Width = Math.Max(4, (bat / 100.0) * maxW);

                double tot = _compInfo.TotalPhysicalMemory, avail = _compInfo.AvailablePhysicalMemory;
                int ram = tot > 0 ? (int)Math.Round(((tot - avail) / tot) * 100) : 40;
                _valMP.Text = ram + "%"; _fillMP.Width = Math.Max(4, (ram / 100.0) * maxW);

                int cpu = 0; try { if (_cpu != null) cpu = Math.Min(100, Math.Max(0, (int)Math.Round(_cpu.NextValue()))); } catch { }
                _valATK.Text = cpu + "%"; _fillATK.Width = Math.Max(4, (cpu / 100.0) * maxW);

                if (DateTime.Now > _customMsgUntil)
                {
                    if (_pomoRunning && _pomoFocus) _txtMsg.Text = Loc.Get(lang, "hud_msg_focus", _cfg.playerName);
                    else if (!chg && bat <= 22) _txtMsg.Text = Loc.Get(lang, "hud_msg_bat", _cfg.playerName);
                    else if (cpu >= 75) _txtMsg.Text = Loc.Get(lang, "hud_msg_cpu", _cfg.playerName);
                    else if (h >= 23 || h < 4) _txtMsg.Text = Loc.Get(lang, "hud_msg_late", _cfg.playerName);
                    else _txtMsg.Text = Loc.Get(lang, "hud_msg_chill");
                }
            }
        }
    }

    // =========================================================================
    // BROWSER HEADER & PERMANENT START PAGE DIALOG (BILINGUAL!)
    // =========================================================================
    public class BrowserSetupWindow : Window
    {
        public BrowserSetupWindow(string activePreset, string lang)
        {
            var p = ThemeCatalog.Presets[activePreset];
            Title = Loc.Get(lang, "br_title"); Width = 640; SizeToContent = SizeToContent.Height;
            WindowStartupLocation = WindowStartupLocation.CenterOwner; ResizeMode = ResizeMode.NoResize;
            Background = ThemeCatalog.Brush("#141424"); Foreground = ThemeCatalog.Brush("#F4F1FF");

            string browserRoot = AppPaths.InstalledOrAsset("apps", "browser");
            var browsers = new List<Tuple<string, string, string>>();
            foreach (var item in new[] {
                Tuple.Create("Brave Browser", @"C:\Program Files\BraveSoftware\Brave-Browser\Application\brave.exe", "brave://extensions"),
                Tuple.Create("Google Chrome", @"C:\Program Files\Google\Chrome\Application\chrome.exe", "chrome://extensions"),
                Tuple.Create("Microsoft Edge", @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe", "edge://extensions")
            }) { if (File.Exists(item.Item2)) browsers.Add(item); }

            var root = new StackPanel { Margin = new Thickness(18) };
            root.Children.Add(new TextBlock { Text = Loc.Get(lang, "br_h1"), FontFamily = new FontFamily("Consolas"), FontWeight = FontWeights.Bold, FontSize = 14, Foreground = ThemeCatalog.Brush("#FFD166"), Margin = new Thickness(0, 0, 0, 6) });
            root.Children.Add(new TextBlock { Text = Loc.Get(lang, "br_desc", p.Title), FontSize = 12, Foreground = ThemeCatalog.Brush("#D4CFF2"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10) });

            var box = new Border { Background = ThemeCatalog.Brush("#1E1E36"), BorderBrush = ThemeCatalog.Brush("#4D4980"), BorderThickness = new Thickness(1.5), CornerRadius = new CornerRadius(11), Padding = new Thickness(13, 10, 13, 10), Margin = new Thickness(0, 0, 0, 12) };
            var st = new StackPanel();
            st.Children.Add(new TextBlock { Text = Loc.Get(lang, "br_s1"), FontSize = 12, Foreground = ThemeCatalog.Brush("#F4F1FF"), Margin = new Thickness(0, 0, 0, 4) });
            st.Children.Add(new TextBlock { Text = Loc.Get(lang, "br_s2"), FontSize = 12, Foreground = ThemeCatalog.Brush("#F4F1FF"), Margin = new Thickness(0, 0, 0, 4) });
            st.Children.Add(new TextBlock { Text = Loc.Get(lang, "br_f1", p.BrowserHeaderDir), FontFamily = new FontFamily("Consolas"), FontSize = 11.5, Foreground = ThemeCatalog.Brush(p.Primary), Margin = new Thickness(0, 0, 0, 3) });
            st.Children.Add(new TextBlock { Text = Loc.Get(lang, "br_f2"), FontFamily = new FontFamily("Consolas"), FontSize = 11.5, Foreground = ThemeCatalog.Brush("#64E2C6") });
            box.Child = st; root.Children.Add(box);

            if (browsers.Count > 0)
            {
                var bGrid = new System.Windows.Controls.Primitives.UniformGrid { Columns = browsers.Count, Margin = new Thickness(0, 0, 0, 10) };
                foreach (var b in browsers)
                {
                    var cap = b;
                    var btn = new Button { Content = cap.Item1.ToUpper(), Background = ThemeCatalog.Brush(p.Primary), Foreground = ThemeCatalog.Brush("#161626"), BorderBrush = ThemeCatalog.Brush(p.Primary), BorderThickness = new Thickness(1.5), FontFamily = new FontFamily("Consolas"), FontWeight = FontWeights.Bold, FontSize = 11, Padding = new Thickness(8, 9, 8, 9), Margin = new Thickness(3, 0, 3, 0), Cursor = Cursors.Hand, Template = ThemeCatalog.CreateRoundedBtnTemplate(8) };
                    btn.Click += (s, e) => { try { Process.Start("explorer.exe", "\"" + browserRoot + "\""); } catch { } try { Process.Start(cap.Item2, cap.Item3); } catch { } };
                    bGrid.Children.Add(btn);
                }
                root.Children.Add(bGrid);
            }

            var bot = new System.Windows.Controls.Primitives.UniformGrid { Columns = 2 };
            var b1 = new Button { Content = Loc.Get(lang, "br_open_dir"), Background = ThemeCatalog.Brush("#252445"), Foreground = ThemeCatalog.Brush("#FFD166"), BorderBrush = ThemeCatalog.Brush("#4D4980"), BorderThickness = new Thickness(1.5), FontFamily = new FontFamily("Consolas"), FontWeight = FontWeights.Bold, FontSize = 11, Padding = new Thickness(8, 8, 8, 8), Margin = new Thickness(0, 0, 4, 0), Cursor = Cursors.Hand, Template = ThemeCatalog.CreateRoundedBtnTemplate(8) };
            b1.Click += (s, e) => { try { Process.Start("explorer.exe", "\"" + browserRoot + "\""); } catch { } };
            var b2 = new Button { Content = Loc.Get(lang, "br_open_sp"), Background = ThemeCatalog.Brush("#252445"), Foreground = ThemeCatalog.Brush("#82B1FF"), BorderBrush = ThemeCatalog.Brush("#4D4980"), BorderThickness = new Thickness(1.5), FontFamily = new FontFamily("Consolas"), FontWeight = FontWeights.Bold, FontSize = 11, Padding = new Thickness(8, 8, 8, 8), Margin = new Thickness(4, 0, 0, 0), Cursor = Cursors.Hand, Template = ThemeCatalog.CreateRoundedBtnTemplate(8) };
            b2.Click += (s, e) => { string sp = AppPaths.InstalledOrAsset("startpage", "startpage.html"); if (File.Exists(sp)) Process.Start(sp); };
            bot.Children.Add(b1); bot.Children.Add(b2); root.Children.Add(bot);
            Content = root;
        }
    }

    // =========================================================================
    // MAIN THEME PICKER WINDOW V3.1 (EDITABLE NAME + EN/ID LANGUAGE SWITCHER!)
    // =========================================================================
    public class MainPickerWindow : Window
    {
        private AppConfigState _cfg;
        private bool _busy = false;
        private Dictionary<string, Border> _cards = new Dictionary<string, Border>();
        private Dictionary<string, TextBlock> _badges = new Dictionary<string, TextBlock>();
        private Dictionary<string, TextBlock> _descs = new Dictionary<string, TextBlock>();
        private Dictionary<string, Button> _applyBtns = new Dictionary<string, Button>();
        private Dictionary<string, Button> _tbBtns = new Dictionary<string, Button>();
        private Border _logoIn;
        private TextBlock _txtHeaderSub, _txtNameLbl, _txtWallHdr, _txtTbHdr, _txtStatus;
        private TextBox _txtPlayerName;
        private Button _btnSaveName, _btnLangEN, _btnLangID, _btnPickFile, _btnSetWall;
        private Button _bHud, _bBrowser, _bRefresh, _bTtb, _bRestore;
        private ComboBox _cmbWallpaper;
        private ComboBoxItem _autoWallItem;
        private CheckBox _chkAutoWall, _chkStampName, _chkLiveHeaders, _chkFoldersExtras, _chkHudAuto;
        private RpgHudWindow _hud;
        private TaskbarThemeOverlay _taskbarBar;
        private Forms.NotifyIcon _tray;
        private Action _onRebuildTray;

        private static readonly Tuple<string, string>[] TaskbarStyles = {
            Tuple.Create("NeonBadge",    "tb_neon_badge"),
            Tuple.Create("NeonLine",     "tb_neon_line"),
            Tuple.Create("ArcadeFrame",  "tb_arcade"),
            Tuple.Create("GlassAcrylic", "tb_glass"),
            Tuple.Create("SolidColor",   "tb_solid")
        };

        private static readonly Tuple<string, string>[] WallpaperChoices = {
            Tuple.Create("twilight-arcade-desktop.png", "Twilight Lo-Fi Arcade"),
            Tuple.Create("sakura-jrpg-desktop.png",     "Sakura JRPG Pastel"),
            Tuple.Create("cozy-neon-desktop.png",       "Cozy Neon Synthwave"),
            Tuple.Create("pixelhaven-lockscreen.png",   "Starry Rooftop Balcony")
        };

        public MainPickerWindow(AppConfigState cfg, RpgHudWindow hud, TaskbarThemeOverlay taskbarBar, Forms.NotifyIcon tray, Action onRebuildTray)
        {
            _cfg = cfg; _hud = hud; _taskbarBar = taskbarBar; _tray = tray; _onRebuildTray = onRebuildTray;
            Width = 960; Height = 730; WindowStartupLocation = WindowStartupLocation.CenterScreen;
            ResizeMode = ResizeMode.CanMinimize; Background = ThemeCatalog.Brush("#141424"); Foreground = ThemeCatalog.Brush("#F4F1FF");
            BuildUI();
            ApplyPlayerCrest(false);
            ApplyLocalization();
            RefreshUIHighlights();
        }

        public void ApplyPlayerCrest(bool updateShortcuts)
        {
            var crest = PixelCrestGenerator.Build(_cfg.playerName, updateShortcuts);
            if (crest.WpfBitmap != null)
            {
                Icon = crest.WpfBitmap;
                if (_logoIn != null) _logoIn.Background = new ImageBrush(crest.WpfBitmap) { Stretch = Stretch.Uniform };
            }
            if (_tray != null && crest.TrayIcon != null)
            {
                try { _tray.Icon = crest.TrayIcon; } catch { }
            }
        }

        private Button Btn(string text, string bg, string fg, string border, double fs = 11, double rad = 8)
        {
            return new Button { Content = text, Background = ThemeCatalog.Brush(bg), Foreground = ThemeCatalog.Brush(fg), BorderBrush = ThemeCatalog.Brush(border), BorderThickness = new Thickness(1.5), FontFamily = new FontFamily("Consolas"), FontWeight = FontWeights.Bold, FontSize = fs, Padding = new Thickness(9, 7, 9, 7), Cursor = Cursors.Hand, Template = ThemeCatalog.CreateRoundedBtnTemplate(rad) };
        }

        private void BuildUI()
        {
            var root = new Grid { Margin = new Thickness(18) };
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 0: Header + Editable Name + EN/ID Toggle
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // 1: 3 Preset Cards
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 2: Wallpaper + Taskbar Styles
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 3: Checkboxes
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 4: Action buttons
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 5: Status bar

            // 0. Header with Editable Name Input + EN/ID Switcher!
            var header = new Border { Background = ThemeCatalog.Brush("#1E1E36"), BorderBrush = ThemeCatalog.Brush("#49467A"), BorderThickness = new Thickness(1.5), CornerRadius = new CornerRadius(14), Padding = new Thickness(14, 10, 14, 10), Margin = new Thickness(0, 0, 0, 12) };
            var hGrid = new Grid();
            hGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(56) });
            hGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            hGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _logoIn = new Border { CornerRadius = new CornerRadius(7) };
            var logoBox = new Border { Width = 48, Height = 48, CornerRadius = new CornerRadius(10), Background = ThemeCatalog.Brush("#141424"), BorderBrush = ThemeCatalog.Brush("#FF7A90"), BorderThickness = new Thickness(2), Padding = new Thickness(3), HorizontalAlignment = HorizontalAlignment.Left, Child = _logoIn };

            var hTitles = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 10, 0) };
            var br = new StackPanel { Orientation = Orientation.Horizontal };
            br.Children.Add(new TextBlock { Text = "PIXELHAVEN", FontFamily = new FontFamily("Consolas"), FontWeight = FontWeights.Bold, FontSize = 20, Foreground = ThemeCatalog.Brush("#FFD166") });
            br.Children.Add(new TextBlock { Text = " // RETRO ANIME WINDOWS", FontFamily = new FontFamily("Consolas"), FontWeight = FontWeights.Bold, FontSize = 13, Foreground = ThemeCatalog.Brush("#FF7A90"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 2, 0, 0) });
            _txtHeaderSub = new TextBlock { FontFamily = new FontFamily("Segoe UI"), FontSize = 11, Foreground = ThemeCatalog.Brush("#B8B3D8"), TextTrimming = TextTrimming.CharacterEllipsis };
            hTitles.Children.Add(br); hTitles.Children.Add(_txtHeaderSub);
            Grid.SetColumn(hTitles, 1);

            // Right side: Editable Name Box + Save + EN/ID language toggle!
            var rightControls = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _txtNameLbl = new TextBlock { FontFamily = new FontFamily("Consolas"), FontWeight = FontWeights.Bold, FontSize = 10.5, Foreground = ThemeCatalog.Brush("#FFD166"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 5, 0) };
            _txtPlayerName = new TextBox { Text = _cfg.playerName, Width = 110, Height = 28, MaxLength = 20, Background = ThemeCatalog.Brush("#141424"), Foreground = ThemeCatalog.Brush("#F4F1FF"), BorderBrush = ThemeCatalog.Brush("#57538C"), BorderThickness = new Thickness(1.2), Padding = new Thickness(6, 4, 6, 4), FontFamily = new FontFamily("Consolas"), FontWeight = FontWeights.Bold, FontSize = 11.5, VerticalContentAlignment = VerticalAlignment.Center };
            _txtPlayerName.KeyDown += (s, e) => { if (e.Key == Key.Return) SavePlayerName(); };
            _btnSaveName = Btn("SAVE", "#64E2C6", "#161626", "#64E2C6", 10, 6); _btnSaveName.Height = 28; _btnSaveName.Padding = new Thickness(8, 3, 8, 3); _btnSaveName.Margin = new Thickness(4, 0, 10, 0);
            _btnSaveName.Click += (s, e) => SavePlayerName();

            var langWrap = new Border { Background = ThemeCatalog.Brush("#141424"), BorderBrush = ThemeCatalog.Brush("#49467A"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(7), Padding = new Thickness(2) };
            var langRow = new StackPanel { Orientation = Orientation.Horizontal };
            _btnLangEN = Btn("EN", "#FF7A90", "#161626", "#FF7A90", 10, 5); _btnLangEN.Height = 24; _btnLangEN.Padding = new Thickness(8, 2, 8, 2); _btnLangEN.BorderThickness = new Thickness(0);
            _btnLangID = Btn("ID", "#141424", "#B8B3D8", "#141424", 10, 5); _btnLangID.Height = 24; _btnLangID.Padding = new Thickness(8, 2, 8, 2); _btnLangID.BorderThickness = new Thickness(0);
            _btnLangEN.Click += (s, e) => SwitchLanguage("en");
            _btnLangID.Click += (s, e) => SwitchLanguage("id");
            langRow.Children.Add(_btnLangEN); langRow.Children.Add(_btnLangID);
            langWrap.Child = langRow;

            rightControls.Children.Add(_txtNameLbl); rightControls.Children.Add(_txtPlayerName); rightControls.Children.Add(_btnSaveName); rightControls.Children.Add(langWrap);
            Grid.SetColumn(rightControls, 2);
            hGrid.Children.Add(logoBox); hGrid.Children.Add(hTitles); hGrid.Children.Add(rightControls);
            header.Child = hGrid; root.Children.Add(header);

            // 1. Three Visual Theme Cards
            var cardsGrid = new System.Windows.Controls.Primitives.UniformGrid { Columns = 3, Margin = new Thickness(0, 0, 0, 12) };
            foreach (string key in ThemeCatalog.Order)
            {
                var p = ThemeCatalog.Presets[key];
                var card = new Border { Background = ThemeCatalog.Brush("#202038"), BorderBrush = ThemeCatalog.Brush("#3E3B6E"), BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(13), Padding = new Thickness(10), Margin = key == "TwilightArcade" ? new Thickness(0, 0, 7, 0) : key == "CozyNeon" ? new Thickness(7, 0, 0, 0) : new Thickness(3, 0, 3, 0) };
                var cGrid = new Grid();
                cGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(136) });
                cGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                cGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
                cGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                cGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

                var wallBmp = ThemeCatalog.LoadImage(AppPaths.Asset("wallpapers", p.WallpaperFile), 440);
                var imgWrap = new Border { CornerRadius = new CornerRadius(9), Background = wallBmp != null ? (Brush)new ImageBrush(wallBmp) { Stretch = Stretch.UniformToFill } : ThemeCatalog.Brush("#121220") };
                Grid.SetRow(imgWrap, 0); cGrid.Children.Add(imgWrap);

                var tRow = new Grid { Margin = new Thickness(2, 9, 2, 3) };
                tRow.Children.Add(new TextBlock { Text = p.Title, FontFamily = new FontFamily("Consolas"), FontWeight = FontWeights.Bold, FontSize = 13, Foreground = ThemeCatalog.Brush("#F4F1FF") });
                var badge = new TextBlock { FontFamily = new FontFamily("Consolas"), FontWeight = FontWeights.Bold, FontSize = 10, Foreground = ThemeCatalog.Brush(p.Mint), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
                tRow.Children.Add(badge); Grid.SetRow(tRow, 1); cGrid.Children.Add(tRow);

                var desc = new TextBlock { FontFamily = new FontFamily("Segoe UI"), FontSize = 11, Foreground = ThemeCatalog.Brush("#B8B3D8"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(2, 0, 2, 6) };
                Grid.SetRow(desc, 2); cGrid.Children.Add(desc);

                var dots = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(2, 0, 0, 8) };
                foreach (string c in new[] { p.CaptionHex, p.Primary, p.Mint, p.Gold }) dots.Children.Add(new Ellipse { Width = 12, Height = 12, Fill = ThemeCatalog.Brush(c), Stroke = ThemeCatalog.Brush("#6E6A9E"), StrokeThickness = 0.8, Margin = new Thickness(0, 0, 6, 0) });
                Grid.SetRow(dots, 3); cGrid.Children.Add(dots);

                string ck = key;
                var bApply = Btn("APPLY THEME", p.Primary, "#161626", p.Primary, 12, 9); bApply.Height = 34;
                bApply.Click += async (s, e) => await ApplyPresetAsync(ck);
                Grid.SetRow(bApply, 4); cGrid.Children.Add(bApply);

                card.Child = cGrid; _cards[key] = card; _badges[key] = badge; _descs[key] = desc; _applyBtns[key] = bApply;
                cardsGrid.Children.Add(card);
            }
            Grid.SetRow(cardsGrid, 1); root.Children.Add(cardsGrid);

            // 2. Wallpaper Picker (Left) + 5 Taskbar Style Selector (Right)
            var midGrid = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            midGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.1, GridUnitType.Star) });
            midGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            midGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.2, GridUnitType.Star) });

            var wallCard = new Border { Background = ThemeCatalog.Brush("#1B1B32"), BorderBrush = ThemeCatalog.Brush("#3E3B6E"), BorderThickness = new Thickness(1.2), CornerRadius = new CornerRadius(11), Padding = new Thickness(12, 9, 12, 9) };
            var wStack = new StackPanel();
            var wHead = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            _txtWallHdr = new TextBlock { FontFamily = new FontFamily("Consolas"), FontWeight = FontWeights.Bold, FontSize = 10.5, Foreground = ThemeCatalog.Brush("#FFD166"), VerticalAlignment = VerticalAlignment.Center };
            var wOpts = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            _chkStampName = new CheckBox { IsChecked = _cfg.stampWallpaperName, Foreground = ThemeCatalog.Brush("#B8B3D8"), FontSize = 10, Margin = new Thickness(0, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center, Cursor = Cursors.Hand };
            _chkStampName.Click += (s, e) => { _cfg.stampWallpaperName = _chkStampName.IsChecked == true; AppPaths.SaveConfig(_cfg); };
            _chkAutoWall = new CheckBox { IsChecked = _cfg.autoWallpaper, Foreground = ThemeCatalog.Brush("#B8B3D8"), FontSize = 10, VerticalAlignment = VerticalAlignment.Center, Cursor = Cursors.Hand };
            _chkAutoWall.Click += (s, e) => { _cfg.autoWallpaper = _chkAutoWall.IsChecked == true; AppPaths.SaveConfig(_cfg); };
            wOpts.Children.Add(_chkStampName); wOpts.Children.Add(_chkAutoWall);
            wHead.Children.Add(_txtWallHdr); wHead.Children.Add(wOpts); wStack.Children.Add(wHead);

            var wRow = new Grid();
            wRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            wRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            wRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            _cmbWallpaper = new ComboBox { Height = 30, FontFamily = new FontFamily("Segoe UI"), FontSize = 11.5, VerticalContentAlignment = VerticalAlignment.Center };
            _autoWallItem = new ComboBoxItem { Tag = "AUTO" }; _cmbWallpaper.Items.Add(_autoWallItem);
            foreach (var wc in WallpaperChoices) _cmbWallpaper.Items.Add(new ComboBoxItem { Content = wc.Item2, Tag = wc.Item1 });
            if (!string.IsNullOrEmpty(_cfg.customWallpaper) && File.Exists(_cfg.customWallpaper))
            { _cmbWallpaper.Items.Add(new ComboBoxItem { Content = "Custom: " + System.IO.Path.GetFileName(_cfg.customWallpaper), Tag = _cfg.customWallpaper }); _cmbWallpaper.SelectedIndex = _cmbWallpaper.Items.Count - 1; }
            else _cmbWallpaper.SelectedIndex = 0;

            _btnPickFile = Btn("+ FILE", "#262547", "#82B1FF", "#4D4980", 10.5, 7); _btnPickFile.Height = 30; _btnPickFile.Margin = new Thickness(5, 0, 4, 0);
            _btnPickFile.Click += (s, e) =>
            {
                var dlg = new OpenFileDialog { Filter = "Image Files|*.png;*.jpg;*.jpeg;*.bmp" };
                if (dlg.ShowDialog() == true)
                {
                    _cfg.customWallpaper = dlg.FileName; AppPaths.SaveConfig(_cfg);
                    _cmbWallpaper.Items.Add(new ComboBoxItem { Content = "Custom: " + System.IO.Path.GetFileName(dlg.FileName), Tag = dlg.FileName });
                    _cmbWallpaper.SelectedIndex = _cmbWallpaper.Items.Count - 1;
                    ApplySelectedWallpaperNow();
                }
            };
            _btnSetWall = Btn("APPLY", "#64E2C6", "#161626", "#64E2C6", 10.5, 7); _btnSetWall.Height = 30;
            _btnSetWall.Click += (s, e) => ApplySelectedWallpaperNow();
            Grid.SetColumn(_btnPickFile, 1); Grid.SetColumn(_btnSetWall, 2);
            wRow.Children.Add(_cmbWallpaper); wRow.Children.Add(_btnPickFile); wRow.Children.Add(_btnSetWall);
            wStack.Children.Add(wRow); wallCard.Child = wStack;
            Grid.SetColumn(wallCard, 0); midGrid.Children.Add(wallCard);

            var tbCard = new Border { Background = ThemeCatalog.Brush("#1B1B32"), BorderBrush = ThemeCatalog.Brush("#3E3B6E"), BorderThickness = new Thickness(1.2), CornerRadius = new CornerRadius(11), Padding = new Thickness(12, 9, 12, 9) };
            var tbStack = new StackPanel();
            _txtTbHdr = new TextBlock { FontFamily = new FontFamily("Consolas"), FontWeight = FontWeights.Bold, FontSize = 10.5, Foreground = ThemeCatalog.Brush("#64E2C6"), Margin = new Thickness(0, 0, 0, 6) };
            tbStack.Children.Add(_txtTbHdr);
            var tbGrid = new System.Windows.Controls.Primitives.UniformGrid { Columns = 5 };
            foreach (var ts in TaskbarStyles)
            {
                string stKey = ts.Item1, locKey = ts.Item2;
                var b = Btn("", "#252445", "#F4F1FF", "#4D4980", 9.5, 7); b.Height = 30; b.Padding = new Thickness(4); b.Margin = new Thickness(2, 0, 2, 0);
                b.Click += async (s, e) =>
                {
                    _cfg.taskbarStyle = stKey; AppPaths.SaveConfig(_cfg); RefreshUIHighlights();
                    var p = ThemeCatalog.Presets[_cfg.preset];
                    _taskbarBar.ApplyVisual(_cfg.preset, stKey, _cfg.playerName);
                    await Task.Run(() => NativeThemeEngine.ApplyColorsAndTaskbar(p, stKey));
                    ThemeCatalog.PlayWav(AppPaths.Asset("sounds", "menu-blip.wav"));
                    SetStatus(Loc.Get(_cfg.language, "status_tb_done", Loc.Get(_cfg.language, locKey)), "#64E2C6");
                };
                _tbBtns[stKey] = b; tbGrid.Children.Add(b);
            }
            tbStack.Children.Add(tbGrid); tbCard.Child = tbStack;
            Grid.SetColumn(tbCard, 2); midGrid.Children.Add(tbCard);
            Grid.SetRow(midGrid, 2); root.Children.Add(midGrid);

            // 3. Checkboxes
            var togBar = new Border { Background = ThemeCatalog.Brush("#1B1B32"), BorderBrush = ThemeCatalog.Brush("#393666"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10), Padding = new Thickness(12, 7, 12, 7), Margin = new Thickness(0, 0, 0, 10) };
            var togGrid = new System.Windows.Controls.Primitives.UniformGrid { Columns = 3 };
            _chkLiveHeaders = new CheckBox { IsChecked = _cfg.liveHeaders, Foreground = ThemeCatalog.Brush("#F4F1FF"), FontSize = 11.5, VerticalAlignment = VerticalAlignment.Center, Cursor = Cursors.Hand };
            _chkLiveHeaders.Click += (s, e) => { _cfg.liveHeaders = _chkLiveHeaders.IsChecked == true; AppPaths.SaveConfig(_cfg); WindowHeaderStyler.ApplyToOpenWindows(ThemeCatalog.Presets[_cfg.preset], !_cfg.liveHeaders); };
            _chkFoldersExtras = new CheckBox { IsChecked = true, Foreground = ThemeCatalog.Brush("#F4F1FF"), FontSize = 11.5, VerticalAlignment = VerticalAlignment.Center, Cursor = Cursors.Hand };
            _chkHudAuto = new CheckBox { IsChecked = true, Foreground = ThemeCatalog.Brush("#F4F1FF"), FontSize = 11.5, VerticalAlignment = VerticalAlignment.Center, Cursor = Cursors.Hand };
            togGrid.Children.Add(_chkLiveHeaders); togGrid.Children.Add(_chkFoldersExtras); togGrid.Children.Add(_chkHudAuto);
            togBar.Child = togGrid; Grid.SetRow(togBar, 3); root.Children.Add(togBar);

            // 4. Five Quick Action Buttons
            var actGrid = new System.Windows.Controls.Primitives.UniformGrid { Columns = 5, Margin = new Thickness(0, 0, 0, 9) };
            _bHud = Btn("HUD ON/OFF", "#262547", "#FFD166", "#4D4980", 11, 8); _bHud.Margin = new Thickness(0, 0, 5, 0);
            _bBrowser = Btn("BROWSER HEADER", "#262547", "#82B1FF", "#4D4980", 11, 8); _bBrowser.Margin = new Thickness(2, 0, 2, 0);
            _bRefresh = Btn("REFRESH FOLDERS", "#262547", "#C39BFF", "#4D4980", 11, 8); _bRefresh.Margin = new Thickness(2, 0, 2, 0);
            _bTtb = Btn("+ GLASS TASKBAR", "#262547", "#64E2C6", "#4D4980", 11, 8); _bTtb.Margin = new Thickness(2, 0, 2, 0);
            _bRestore = Btn("RESTORE DEFAULT", "#2E1E32", "#FF98AA", "#8A4860", 11, 8); _bRestore.Margin = new Thickness(5, 0, 0, 0);

            _bHud.Click += (s, e) => { if (_hud.IsVisible) { _hud.Hide(); SetStatus(Loc.Get(_cfg.language, "status_hud_off")); } else { _hud.SyncVisuals(); _hud.Show(); SetStatus(Loc.Get(_cfg.language, "status_hud_on"), "#64E2C6"); } };
            _bBrowser.Click += (s, e) => { new BrowserSetupWindow(_cfg.preset, _cfg.language) { Owner = this }.ShowDialog(); };
            _bRefresh.Click += async (s, e) =>
            {
                SetStatus(Loc.Get(_cfg.language, "status_refreshing"), "#FFD166");
                await Task.Run(() => { NativeThemeEngine.ApplyFoldersAndIcons(ThemeCatalog.Presets[_cfg.preset]); NativeThemeEngine.RefreshExplorerAndIcons(); });
                if (_cfg.liveHeaders) WindowHeaderStyler.ApplyToOpenWindows(ThemeCatalog.Presets[_cfg.preset], false);
                SetStatus(Loc.Get(_cfg.language, "status_refreshed"), "#64E2C6");
            };
            _bTtb.Click += async (s, e) =>
            {
                SetStatus(Loc.Get(_cfg.language, "status_ttb_wait"), "#FFD166");
                await Task.Run(() => { try { var pr = Process.Start(new ProcessStartInfo("winget", "install --id 9PF4KZ2VN4W9 --source msstore --accept-package-agreements --accept-source-agreements --silent") { CreateNoWindow = true, UseShellExecute = false }); if (pr != null) pr.WaitForExit(35000); Process.Start(new ProcessStartInfo("TranslucentTB.exe") { UseShellExecute = true }); } catch { } });
                _cfg.taskbarStyle = "GlassAcrylic"; AppPaths.SaveConfig(_cfg); RefreshUIHighlights();
                _taskbarBar.ApplyVisual(_cfg.preset, "GlassAcrylic", _cfg.playerName);
                SetStatus(Loc.Get(_cfg.language, "status_ttb_done"), "#64E2C6");
            };
            _bRestore.Click += async (s, e) => await RestoreWindowsAsync();
            actGrid.Children.Add(_bHud); actGrid.Children.Add(_bBrowser); actGrid.Children.Add(_bRefresh); actGrid.Children.Add(_bTtb); actGrid.Children.Add(_bRestore);
            Grid.SetRow(actGrid, 4); root.Children.Add(actGrid);

            // 5. Status Bar
            _txtStatus = new TextBlock { FontFamily = new FontFamily("Consolas"), FontSize = 11, Foreground = ThemeCatalog.Brush("#B8B3D8"), TextTrimming = TextTrimming.CharacterEllipsis };
            var sBar = new Border { Background = ThemeCatalog.Brush("#10101E"), BorderBrush = ThemeCatalog.Brush("#35335E"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(10, 6, 10, 6), Child = _txtStatus };
            Grid.SetRow(sBar, 5); root.Children.Add(sBar);
            Content = root;
        }

        private async void SavePlayerName()
        {
            string val = _txtPlayerName.Text.Trim();
            if (string.IsNullOrEmpty(val)) val = "Player 1";
            _cfg.playerName = val;
            _txtPlayerName.Text = val;
            AppPaths.SaveConfig(_cfg);
            ApplyPlayerCrest(true);
            _hud.SyncVisuals();
            _taskbarBar.ApplyVisual(_cfg.preset, _cfg.taskbarStyle, _cfg.playerName);
            await Task.Run(() =>
            {
                NativeThemeEngine.SyncBrowserConfig(ThemeCatalog.Presets[_cfg.preset], _cfg.playerName, _cfg.language);
                if (_cfg.stampWallpaperName && _cfg.autoWallpaper)
                    NativeThemeEngine.ApplyWallpaper(ResolveChosenWallpaperPath(_cfg.preset), ThemeCatalog.Presets[_cfg.preset], _cfg.playerName, true);
            });
            ThemeCatalog.PlayWav(AppPaths.Asset("sounds", "menu-blip.wav"));
            SetStatus(Loc.Get(_cfg.language, "status_name_saved", val), "#64E2C6");
        }

        private async void SwitchLanguage(string lang)
        {
            _cfg.language = lang;
            AppPaths.SaveConfig(_cfg);
            ApplyLocalization();
            RefreshUIHighlights();
            _hud.SyncVisuals();
            if (_onRebuildTray != null) _onRebuildTray();
            await Task.Run(() => NativeThemeEngine.SyncBrowserConfig(ThemeCatalog.Presets[_cfg.preset], _cfg.playerName, _cfg.language));
            ThemeCatalog.PlayWav(AppPaths.Asset("sounds", "menu-blip.wav"));
            SetStatus(Loc.Get(lang, "status_lang_done"), "#64E2C6");
        }

        public void ApplyLocalization()
        {
            string l = _cfg.language;
            Title = Loc.Get(l, "app_title");
            _txtHeaderSub.Text = Loc.Get(l, "header_sub");
            _txtNameLbl.Text = Loc.Get(l, "name_label");
            _btnSaveName.Content = Loc.Get(l, "btn_save_name");
            _txtWallHdr.Text = Loc.Get(l, "wall_hdr");
            _chkAutoWall.Content = Loc.Get(l, "wall_auto");
            _chkStampName.Content = Loc.Get(l, "wall_stamp");
            _autoWallItem.Content = Loc.Get(l, "wall_auto_item");
            _btnPickFile.Content = Loc.Get(l, "btn_pick_file");
            _btnSetWall.Content = Loc.Get(l, "btn_set_wall");
            _txtTbHdr.Text = Loc.Get(l, "tb_hdr");
            _chkLiveHeaders.Content = Loc.Get(l, "chk_headers");
            _chkFoldersExtras.Content = Loc.Get(l, "chk_extras");
            _chkHudAuto.Content = Loc.Get(l, "chk_hud");
            _bHud.Content = Loc.Get(l, "btn_hud");
            _bBrowser.Content = Loc.Get(l, "btn_browser");
            _bRefresh.Content = Loc.Get(l, "btn_refresh");
            _bTtb.Content = Loc.Get(l, "btn_ttb");
            _bRestore.Content = Loc.Get(l, "btn_restore");
            foreach (string key in ThemeCatalog.Order) _descs[key].Text = Loc.Get(l, ThemeCatalog.Presets[key].DescKey);
            foreach (var ts in TaskbarStyles) _tbBtns[ts.Item1].Content = Loc.Get(l, ts.Item2);
            if (string.IsNullOrEmpty(_txtStatus.Text)) SetStatus(Loc.Get(l, "status_ready"));
        }

        private string ResolveChosenWallpaperPath(string presetKey)
        {
            var item = _cmbWallpaper.SelectedItem as ComboBoxItem;
            string tag = item != null ? Convert.ToString(item.Tag) : "AUTO";
            if (tag == "AUTO" || string.IsNullOrEmpty(tag)) return AppPaths.InstalledOrAsset("wallpapers", ThemeCatalog.Presets[presetKey].WallpaperFile);
            return File.Exists(tag) ? tag : AppPaths.InstalledOrAsset("wallpapers", tag);
        }

        private async void ApplySelectedWallpaperNow()
        {
            string wp = ResolveChosenWallpaperPath(_cfg.preset);
            if (!File.Exists(wp)) return;
            bool stamp = _chkStampName.IsChecked == true;
            await Task.Run(() => NativeThemeEngine.ApplyWallpaper(wp, ThemeCatalog.Presets[_cfg.preset], _cfg.playerName, stamp));
            ThemeCatalog.PlayWav(AppPaths.Asset("sounds", "menu-blip.wav"));
            SetStatus(Loc.Get(_cfg.language, "status_wall_done", System.IO.Path.GetFileName(wp)), "#64E2C6");
        }

        private void SetStatus(string msg, string hex = "#B8B3D8") { _txtStatus.Text = "[*] " + msg; _txtStatus.Foreground = ThemeCatalog.Brush(hex); }

        public void RefreshUIHighlights()
        {
            var actP = ThemeCatalog.Presets[_cfg.preset];
            string l = _cfg.language;
            foreach (string key in ThemeCatalog.Order)
            {
                var p = ThemeCatalog.Presets[key]; bool isAct = (key == _cfg.preset);
                _cards[key].BorderBrush = ThemeCatalog.Brush(isAct ? p.Primary : "#3E3B6E");
                _cards[key].BorderThickness = new Thickness(isAct ? 2.5 : 1.5);
                _badges[key].Text = isAct ? Loc.Get(l, "active_badge") : "";
                _applyBtns[key].Content = isAct ? Loc.Get(l, "btn_applied") : Loc.Get(l, "btn_apply");
            }
            foreach (var kv in _tbBtns)
            {
                bool on = (kv.Key == _cfg.taskbarStyle);
                kv.Value.Background = ThemeCatalog.Brush(on ? actP.Primary : "#252445");
                kv.Value.Foreground = ThemeCatalog.Brush(on ? "#161626" : "#F4F1FF");
                kv.Value.BorderBrush = ThemeCatalog.Brush(on ? actP.Primary : "#4D4980");
            }
            _btnLangEN.Background = ThemeCatalog.Brush(l == "en" ? actP.Primary : "#141424");
            _btnLangEN.Foreground = ThemeCatalog.Brush(l == "en" ? "#161626" : "#B8B3D8");
            _btnLangID.Background = ThemeCatalog.Brush(l == "id" ? actP.Primary : "#141424");
            _btnLangID.Foreground = ThemeCatalog.Brush(l == "id" ? "#161626" : "#B8B3D8");
        }

        public async Task ApplyPresetAsync(string presetKey)
        {
            if (_busy) return;
            _busy = true; foreach (var b in _applyBtns.Values) b.IsEnabled = false;

            string typedName = _txtPlayerName.Text.Trim();
            if (!string.IsNullOrEmpty(typedName)) _cfg.playerName = typedName;

            var sw = Stopwatch.StartNew();
            var p = ThemeCatalog.Presets[presetKey];
            bool doAutoWall = _chkAutoWall.IsChecked == true, doStamp = _chkStampName.IsChecked == true;
            bool doLiveHeaders = _chkLiveHeaders.IsChecked == true, doExtras = _chkFoldersExtras.IsChecked == true, doHud = _chkHudAuto.IsChecked == true;
            string wpPath = ResolveChosenWallpaperPath(presetKey), tbStyle = _cfg.taskbarStyle, pName = _cfg.playerName, lang = _cfg.language;

            SetStatus(Loc.Get(lang, "status_applying", p.Title), "#FFD166");

            await Task.Run(() =>
            {
                NativeThemeEngine.SyncAssetsFast();
                NativeThemeEngine.BackupOnce();
                if (doAutoWall) NativeThemeEngine.ApplyWallpaper(wpPath, p, pName, doStamp);
                NativeThemeEngine.ApplyColorsAndTaskbar(p, tbStyle);
                if (doExtras)
                {
                    NativeThemeEngine.ApplyFoldersAndIcons(p);
                    NativeThemeEngine.ApplyCursors();
                    NativeThemeEngine.ApplySounds();
                    NativeThemeEngine.ApplyBrowserStartPageAndHeaderTint(p, pName, lang);
                    NativeThemeEngine.ApplyVSCodeAndTerminal(p);
                }
                NativeThemeEngine.SetAutostartShortcut(doHud);
            });

            _cfg.preset = presetKey; _cfg.liveHeaders = doLiveHeaders; _cfg.stampWallpaperName = doStamp;
            AppPaths.SaveConfig(_cfg);
            ApplyPlayerCrest(true);

            if (doLiveHeaders) WindowHeaderStyler.ApplyToOpenWindows(p, false);
            _taskbarBar.ApplyVisual(presetKey, _cfg.taskbarStyle, _cfg.playerName);
            if (doHud) { _hud.SyncVisuals(); _hud.Show(); }

            RefreshUIHighlights();
            ThemeCatalog.PlayWav(AppPaths.Asset("sounds", "startup.wav"));
            sw.Stop();

            SetStatus(Loc.Get(lang, "status_done", sw.ElapsedMilliseconds, p.Title), "#64E2C6");
            foreach (var b in _applyBtns.Values) b.IsEnabled = true;
            _busy = false;
        }

        private async Task RestoreWindowsAsync()
        {
            if (_busy) return;
            if (MessageBox.Show(Loc.Get(_cfg.language, "restore_confirm"), Loc.Get(_cfg.language, "restore_title"), MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            _busy = true;
            SetStatus(Loc.Get(_cfg.language, "status_restoring"), "#FFD166");
            _hud.Hide(); _taskbarBar.Hide();
            await Task.Run(() => NativeThemeEngine.RestoreDefaultWindows());
            SetStatus(Loc.Get(_cfg.language, "status_restored"), "#64E2C6");
            _busy = false;
        }
    }

    // =========================================================================
    // ENTRY POINT + LIVE HEADER MONITOR + BILINGUAL SYSTEM TRAY
    // =========================================================================
    public class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            AppPaths.Init();
            var cfg = AppPaths.LoadConfig();
            bool hudOnly = args != null && args.Any(a => a.Equals("--hud", StringComparison.OrdinalIgnoreCase) || a.Equals("--tray", StringComparison.OrdinalIgnoreCase));

            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            Forms.NotifyIcon tray = new Forms.NotifyIcon { Text = "PixelHaven — Retro Anime Windows Theme", Visible = true };
            var initCrest = PixelCrestGenerator.Build(cfg.playerName, false);
            tray.Icon = initCrest.TrayIcon ?? Drawing.SystemIcons.Application;

            MainPickerWindow picker = null;
            TaskbarThemeOverlay taskbarBar = new TaskbarThemeOverlay();
            RpgHudWindow hud = null;

            var headerTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1500) };
            headerTimer.Tick += (s, e) => { if (cfg.liveHeaders && ThemeCatalog.Presets.ContainsKey(cfg.preset)) WindowHeaderStyler.ApplyToOpenWindows(ThemeCatalog.Presets[cfg.preset], false); };
            headerTimer.Start();

            Action rebuildTray = null;
            Action showPicker = () =>
            {
                if (picker == null)
                {
                    picker = new MainPickerWindow(cfg, hud, taskbarBar, tray, () => { if (rebuildTray != null) rebuildTray(); });
                    picker.Closing += (s, e) =>
                    {
                        if ((hud != null && hud.IsVisible) || (taskbarBar != null && taskbarBar.IsVisible) || cfg.liveHeaders) { e.Cancel = true; picker.Hide(); }
                        else { headerTimer.Stop(); tray.Visible = false; tray.Dispose(); app.Shutdown(); }
                    };
                }
                picker.ApplyLocalization();
                picker.RefreshUIHighlights();
                picker.Show();
                if (picker.WindowState == WindowState.Minimized) picker.WindowState = WindowState.Normal;
                picker.Activate();
            };

            hud = new RpgHudWindow(cfg, showPicker, nextKey =>
            {
                cfg.preset = nextKey; AppPaths.SaveConfig(cfg);
                taskbarBar.ApplyVisual(nextKey, cfg.taskbarStyle, cfg.playerName);
                if (cfg.liveHeaders) WindowHeaderStyler.ApplyToOpenWindows(ThemeCatalog.Presets[nextKey], false);
            });

            rebuildTray = () =>
            {
                string l = cfg.language;
                var menu = new Forms.ContextMenuStrip();
                menu.Items.Add(Loc.Get(l, "tray_open"), null, (s, e) => app.Dispatcher.BeginInvoke(showPicker));
                menu.Items.Add(new Forms.ToolStripSeparator());
                foreach (string key in ThemeCatalog.Order)
                {
                    string k = key;
                    menu.Items.Add(Loc.Get(l, "tray_apply", ThemeCatalog.Presets[k].Title), null, (s, e) =>
                        app.Dispatcher.BeginInvoke(new Action(async () => { if (picker == null) showPicker(); await picker.ApplyPresetAsync(k); })));
                }
                menu.Items.Add(new Forms.ToolStripSeparator());
                menu.Items.Add(Loc.Get(l, "tray_hud"), null, (s, e) => app.Dispatcher.BeginInvoke(new Action(() => { if (hud.IsVisible) hud.Hide(); else { hud.SyncVisuals(); hud.Show(); } })));
                menu.Items.Add(Loc.Get(l, "tray_sp"), null, (s, e) => { string sp = AppPaths.InstalledOrAsset("startpage", "startpage.html"); if (File.Exists(sp)) Process.Start(sp); });
                menu.Items.Add(new Forms.ToolStripSeparator());
                menu.Items.Add(Loc.Get(l, "tray_exit"), null, (s, e) => app.Dispatcher.BeginInvoke(new Action(() => { headerTimer.Stop(); tray.Visible = false; tray.Dispose(); app.Shutdown(); })));
                tray.ContextMenuStrip = menu;
            };
            rebuildTray();
            tray.DoubleClick += (s, e) => app.Dispatcher.BeginInvoke(showPicker);

            if (hudOnly) { hud.Show(); taskbarBar.ApplyVisual(cfg.preset, cfg.taskbarStyle, cfg.playerName); if (cfg.liveHeaders) WindowHeaderStyler.ApplyToOpenWindows(ThemeCatalog.Presets[cfg.preset], false); }
            else showPicker();

            app.Run();
        }
    }
}
