using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("BloodLight")]
[assembly: AssemblyDescription("BloodLight Global Hotkey, Warm Daemon, Clipboard & Window Switcher")]
[assembly: AssemblyProduct("BloodLight")]
[assembly: AssemblyVersion("1.1.0.0")]
[assembly: AssemblyFileVersion("1.1.0.0")]

internal sealed class DarkColorTable : ProfessionalColorTable {
    private static readonly Color Bg = Color.FromArgb(14, 14, 18);
    private static readonly Color Border = Color.FromArgb(44, 44, 52);
    private static readonly Color Hover = Color.FromArgb(36, 18, 22);
    private static readonly Color HoverBorder = Color.FromArgb(220, 31, 58);

    public override Color ToolStripDropDownBackground { get { return Bg; } }
    public override Color MenuBorder { get { return Border; } }
    public override Color MenuItemBorder { get { return HoverBorder; } }
    public override Color MenuItemSelected { get { return Hover; } }
    public override Color MenuItemSelectedGradientBegin { get { return Hover; } }
    public override Color MenuItemSelectedGradientEnd { get { return Hover; } }
    public override Color ImageMarginGradientBegin { get { return Bg; } }
    public override Color ImageMarginGradientMiddle { get { return Bg; } }
    public override Color ImageMarginGradientEnd { get { return Bg; } }
    public override Color SeparatorDark { get { return Border; } }
    public override Color SeparatorLight { get { return Bg; } }
}

internal sealed class DarkMenuRenderer : ToolStripProfessionalRenderer {
    public DarkMenuRenderer() : base(new DarkColorTable()) {
        RoundedEdges = false;
    }
    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e) {
        e.TextColor = e.Item.Enabled ? Color.FromArgb(242, 242, 246) : Color.FromArgb(120, 120, 130);
        base.OnRenderItemText(e);
    }
    protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e) {
        var r = new Rectangle(e.ImageRectangle.X + 2, e.ImageRectangle.Y + 2, e.ImageRectangle.Width - 4, e.ImageRectangle.Height - 4);
        using (var br = new SolidBrush(Color.FromArgb(220, 31, 58))) {
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            e.Graphics.FillEllipse(br, r);
        }
    }
}

internal sealed class BloodlightTrayApp : Form {
    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll")] private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
    [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern bool BringWindowToTop(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);
    [DllImport("user32.dll")] private static extern int GetWindowTextLength(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);
    [DllImport("user32.dll")] private static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);
    [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
    [DllImport("user32.dll")] private static extern bool SetCursorPos(int X, int Y);
    [DllImport("user32.dll")] private static extern void mouse_event(uint dwFlags, uint dx, uint dy, uint dwData, UIntPtr dwExtraInfo);
    [DllImport("user32.dll")] private static extern bool AddClipboardFormatListener(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern bool RemoveClipboardFormatListener(IntPtr hwnd);
    [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    private const int WM_HOTKEY = 0x0312;
    private const int WM_CLIPBOARDUPDATE = 0x031D;
    private const uint MOD_ALT = 0x0001;
    private const uint MOD_CONTROL = 0x0002;
    private const uint MOD_SHIFT = 0x0004;
    private const uint MOD_WIN = 0x0008;
    private const uint MOD_NOREPEAT = 0x4000;
    private const uint VK_SPACE = 0x20;
    private const int SW_HIDE = 0;
    private const int SW_SHOW = 5;
    private const int SW_RESTORE = 9;
    private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
    private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
    private const int DWMWA_BORDER_COLOR = 34;
    private const int DWMWA_SYSTEMBACKDROP_TYPE = 38;
    private const int DWMWCP_ROUND = 2;
    private const int DWMWA_COLOR_NONE = unchecked((int)0xFFFFFFFE);
    private const int DWMSBT_NONE = 1;
    private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
    private const uint SWP_NOSIZE = 0x0001;
    private const uint SWP_SHOWWINDOW = 0x0040;
    private const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
    private const uint MOUSEEVENTF_LEFTUP = 0x0004;

    private readonly string _baseDir;
    private readonly string _exe;
    private readonly string _trayExe;
    private readonly string _icoPath;
    private readonly NotifyIcon _tray;
    private readonly ToolStripMenuItem _startupItem;
    private readonly ToolStripMenuItem _openItem;
    private readonly FileSystemWatcher _cfgWatcher;
    private bool _hotkeyRegistered;
    private string _activeHotkeyLabel = "Alt+Space";
    private string _lastClip = "";
    private Process _warmBar;

    public BloodlightTrayApp() {
        _trayExe = Assembly.GetExecutingAssembly().Location;
        _baseDir = Path.GetDirectoryName(_trayExe) ?? AppDomain.CurrentDomain.BaseDirectory;
        _exe = Path.Combine(_baseDir, "bloodlight.exe");
        _icoPath = Path.Combine(_baseDir, "assets", "bloodlight.ico");

        Directory.CreateDirectory(GetDataDir());
        Directory.CreateDirectory(Path.Combine(GetDataDir(), "scripts"));

        ShowInTaskbar = false;
        Opacity = 0;
        Width = 0;
        Height = 0;
        StartPosition = FormStartPosition.Manual;
        Location = new Point(-32000, -32000);
        FormBorderStyle = FormBorderStyle.None;

        var menu = new ContextMenuStrip {
            Renderer = new DarkMenuRenderer(),
            ShowImageMargin = true,
            Font = new Font("Segoe UI", 9f),
            Padding = new Padding(4)
        };
        menu.Opening += (s, e) => {
            _startupItem.Checked = File.Exists(GetStartupShortcutPath());
            _openItem.Text = "Open BloodLight    " + _activeHotkeyLabel;
        };

        _openItem = new ToolStripMenuItem("Open BloodLight    Alt+Space");
        _openItem.Click += (s, e) => ToggleBloodlight();
        menu.Items.Add(_openItem);

        var settingsItem = new ToolStripMenuItem("Settings...");
        settingsItem.Click += (s, e) => OpenSettings();
        menu.Items.Add(settingsItem);

        menu.Items.Add(new ToolStripSeparator());

        _startupItem = new ToolStripMenuItem("Start with Windows") {
            Checked = File.Exists(GetStartupShortcutPath()),
            CheckOnClick = false
        };
        _startupItem.Click += (s, e) => ToggleStartup();
        menu.Items.Add(_startupItem);

        var scriptsItem = new ToolStripMenuItem("Open Scripts Folder");
        scriptsItem.Click += (s, e) => {
            string sd = Path.Combine(GetDataDir(), "scripts");
            Directory.CreateDirectory(sd);
            try { Process.Start("explorer.exe", "\"" + sd + "\""); } catch {}
        };
        menu.Items.Add(scriptsItem);

        var dataItem = new ToolStripMenuItem("Open Data Folder");
        dataItem.Click += (s, e) => {
            string dd = GetDataDir();
            Directory.CreateDirectory(dd);
            try { Process.Start("explorer.exe", "\"" + dd + "\""); } catch {}
        };
        menu.Items.Add(dataItem);

        menu.Items.Add(new ToolStripSeparator());

        var exitItem = new ToolStripMenuItem("Exit");
        exitItem.Click += (s, e) => Close();
        menu.Items.Add(exitItem);

        _tray = new NotifyIcon {
            Text = "BloodLight (Alt+Space)",
            Icon = LoadTrayIcon(),
            ContextMenuStrip = menu,
            Visible = true
        };
        _tray.DoubleClick += (s, e) => ToggleBloodlight();

        // Watch config.json for live hotkey changes from native Blood Settings
        try {
            _cfgWatcher = new FileSystemWatcher(GetDataDir(), "config.json") {
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.CreationTime | NotifyFilters.Size,
                EnableRaisingEvents = true
            };
            FileSystemEventHandler onChanged = (s, e) => {
                try {
                    BeginInvoke(new Action(() => {
                        Thread.Sleep(80);
                        ReloadHotkey();
                    }));
                } catch {}
            };
            _cfgWatcher.Changed += onChanged;
            _cfgWatcher.Created += onChanged;
        } catch {}
    }

    private Icon LoadTrayIcon() {
        try { if (File.Exists(_icoPath)) return new Icon(_icoPath); } catch {}
        try {
            Icon exeIcon = Icon.ExtractAssociatedIcon(_trayExe);
            if (exeIcon != null) return exeIcon;
        } catch {}
        var bmp = new Bitmap(16, 16);
        using (var g = Graphics.FromImage(bmp)) {
            g.Clear(Color.Transparent);
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using (var dot = new SolidBrush(Color.FromArgb(255, 220, 31, 58))) {
                g.FillEllipse(dot, 2, 2, 12, 12);
            }
        }
        return Icon.FromHandle(bmp.GetHicon());
    }

    public static string GetDataDir() {
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Bloodlight");
    }

    public static string GetStartupShortcutPath() {
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "Bloodlight.lnk");
    }

    public static void RemoveLegacyStartup() {
        try {
            string vbs = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "Bloodlight.vbs");
            if (File.Exists(vbs)) File.Delete(vbs);
        } catch {}
    }

    public static void CreateShortcut(string lnkPath, string targetPath, string workDir, string iconPath, string description) {
        string dir = Path.GetDirectoryName(lnkPath);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        Type shellType = Type.GetTypeFromProgID("WScript.Shell");
        object shell = Activator.CreateInstance(shellType);
        object shortcut = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnkPath });
        Type scType = shortcut.GetType();
        scType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { targetPath });
        scType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { workDir });
        if (!string.IsNullOrEmpty(iconPath) && File.Exists(iconPath)) {
            scType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, shortcut, new object[] { iconPath + ",0" });
        }
        if (!string.IsNullOrEmpty(description)) {
            scType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, new object[] { description });
        }
        scType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
    }

    public static void SetStartupEnabled(bool enabled, string trayExePath) {
        RemoveLegacyStartup();
        string lnk = GetStartupShortcutPath();
        if (enabled) {
            string dir = Path.GetDirectoryName(trayExePath) ?? AppDomain.CurrentDomain.BaseDirectory;
            string ico = Path.Combine(dir, "assets", "bloodlight.ico");
            CreateShortcut(lnk, trayExePath, dir, File.Exists(ico) ? ico : trayExePath, "BloodLight Global Hotkey Launcher");
        } else {
            try { if (File.Exists(lnk)) File.Delete(lnk); } catch {}
        }
    }

    private void ToggleStartup() {
        bool next = !File.Exists(GetStartupShortcutPath());
        try {
            SetStartupEnabled(next, _trayExe);
            _startupItem.Checked = File.Exists(GetStartupShortcutPath());
        } catch {}
    }

    private static string ReadConfigString(string key, string fallback) {
        try {
            string cfg = Path.Combine(GetDataDir(), "config.json");
            if (!File.Exists(cfg)) return fallback;
            string raw = File.ReadAllText(cfg);
            var m = Regex.Match(raw, "\"" + Regex.Escape(key) + "\"\\s*:\\s*\"([^\"]+)\"");
            return m.Success ? m.Groups[1].Value : fallback;
        } catch {
            return fallback;
        }
    }

    private static bool ReadAutoFocusPref() {
        try {
            string cfg = Path.Combine(GetDataDir(), "config.json");
            if (!File.Exists(cfg)) return true;
            string raw = File.ReadAllText(cfg);
            return !raw.Contains("\"auto_focus\": false") && !raw.Contains("\"auto_focus\":false");
        } catch {
            return true;
        }
    }

    private static bool ParseHotkeySpec(string spec, out uint mods, out uint vk) {
        mods = MOD_NOREPEAT;
        vk = VK_SPACE;
        string s = (spec ?? "Alt+Space").Trim();
        if (string.IsNullOrEmpty(s)) s = "Alt+Space";
        string[] parts = s.Split(new[] { '+' }, StringSplitOptions.RemoveEmptyEntries);
        string keyPart = "Space";
        foreach (string raw in parts) {
            string p = raw.Trim().ToLowerInvariant();
            if (p == "alt") mods |= MOD_ALT;
            else if (p == "ctrl" || p == "control") mods |= MOD_CONTROL;
            else if (p == "shift") mods |= MOD_SHIFT;
            else if (p == "win" || p == "super" || p == "meta") mods |= MOD_WIN;
            else keyPart = raw.Trim();
        }
        if ((mods & ~MOD_NOREPEAT) == 0) mods |= MOD_ALT;
        if (string.Equals(keyPart, "space", StringComparison.OrdinalIgnoreCase)) {
            vk = VK_SPACE;
            return true;
        }
        if (keyPart.Length == 1) {
            char c = char.ToUpperInvariant(keyPart[0]);
            if ((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9')) {
                vk = (uint)c;
                return true;
            }
        }
        Keys parsed;
        if (Enum.TryParse(keyPart, true, out parsed) && parsed != Keys.None) {
            vk = (uint)parsed;
            return true;
        }
        return false;
    }

    private void ReloadHotkey() {
        string next = ReadConfigString("hotkey", "Alt+Space").Trim();
        if (string.IsNullOrEmpty(next)) next = "Alt+Space";
        if (_hotkeyRegistered && next == _activeHotkeyLabel) return;
        uint mods;
        uint vk;
        if (!ParseHotkeySpec(next, out mods, out vk)) {
            next = "Alt+Space";
            mods = MOD_ALT | MOD_NOREPEAT;
            vk = VK_SPACE;
        }
        if (_hotkeyRegistered) {
            try { UnregisterHotKey(Handle, 1); } catch {}
            _hotkeyRegistered = false;
        }
        _activeHotkeyLabel = next;
        for (int i = 0; i < 5; i++) {
            if (RegisterHotKey(Handle, 1, mods, vk)) {
                _hotkeyRegistered = true;
                _tray.Text = "BloodLight (" + next + ")";
                return;
            }
            Thread.Sleep(200);
        }
        try {
            _tray.ShowBalloonTip(3500, "BloodLight", next + " is already in use by another app.", ToolTipIcon.Warning);
        } catch {}
    }

    private void OnClipboardChanged() {
        try {
            if (!Clipboard.ContainsText()) return;
            string text = Clipboard.GetText();
            if (string.IsNullOrWhiteSpace(text)) return;
            string clean = text.Replace("\r", " ").Replace("\n", " ").Replace("\t", " ").Trim();
            if (clean.Length > 240) clean = clean.Substring(0, 240);
            if (clean == _lastClip) return;
            _lastClip = clean;

            string clipPath = Path.Combine(GetDataDir(), "clipboard.txt");
            var list = new List<string> { clean };
            if (File.Exists(clipPath)) {
                foreach (var line in File.ReadAllLines(clipPath)) {
                    string t = line.Trim();
                    if (!string.IsNullOrEmpty(t) && t != clean && list.Count < 50) {
                        list.Add(t);
                    }
                }
            }
            File.WriteAllLines(clipPath, list.ToArray(), Encoding.UTF8);
        } catch {}
    }

    private static void WriteOpenWindowsSnapshot() {
        try {
            var rows = new List<string>();
            EnumWindows((hwnd, lParam) => {
                if (!IsWindowVisible(hwnd)) return true;
                int len = GetWindowTextLength(hwnd);
                if (len <= 0) return true;
                var sb = new StringBuilder(len + 1);
                GetWindowText(hwnd, sb, sb.Capacity);
                string title = sb.ToString().Replace("\t", " ").Replace("\r", " ").Replace("\n", " ").Trim();
                if (string.IsNullOrEmpty(title)) return true;
                if (title == "BloodLight" || title == "Bloodlight Settings" || title == "Program Manager") return true;
                rows.Add(hwnd.ToInt64().ToString() + "\t" + title);
                return rows.Count < 40;
            }, IntPtr.Zero);
            File.WriteAllLines(Path.Combine(GetDataDir(), "windows.tsv"), rows.ToArray(), Encoding.UTF8);
        } catch {}
    }

    private static void FocusWindowHandle(long rawHwnd) {
        try {
            var hwnd = new IntPtr(rawHwnd);
            if (IsIconic(hwnd)) ShowWindow(hwnd, SW_RESTORE);
            else ShowWindow(hwnd, SW_SHOW);
            ForceForeground(hwnd);
        } catch {}
    }

    private static void ApplyDwmChrome(IntPtr hwnd) {
        int dark = 1;
        try { DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, sizeof(int)); } catch {}
        int corner = DWMWCP_ROUND;
        try { DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref corner, sizeof(int)); } catch {}
        int noBorder = DWMWA_COLOR_NONE;
        try { DwmSetWindowAttribute(hwnd, DWMWA_BORDER_COLOR, ref noBorder, sizeof(int)); } catch {}
        int backdrop = DWMSBT_NONE;
        try { DwmSetWindowAttribute(hwnd, DWMWA_SYSTEMBACKDROP_TYPE, ref backdrop, sizeof(int)); } catch {}
    }

    private static void ForceForeground(IntPtr hwnd) {
        uint dummy;
        IntPtr fg = GetForegroundWindow();
        uint fgThread = GetWindowThreadProcessId(fg, out dummy);
        uint myThread = GetCurrentThreadId();
        bool attached = false;
        if (fgThread != 0 && fgThread != myThread) {
            attached = AttachThreadInput(myThread, fgThread, true);
        }
        ShowWindow(hwnd, SW_SHOW);
        BringWindowToTop(hwnd);
        SetForegroundWindow(hwnd);
        if (attached) {
            AttachThreadInput(myThread, fgThread, false);
        }
    }

    private void StyleSettingsWindow(IntPtr hwnd) {
        ApplyDwmChrome(hwnd);
        var scr = Screen.FromPoint(Cursor.Position).WorkingArea;
        int targetX = scr.Left + (scr.Width - 520) / 2;
        int targetY = scr.Top + (scr.Height - 418) / 2;
        SetWindowPos(hwnd, HWND_TOPMOST, targetX, targetY, 0, 0, SWP_NOSIZE | SWP_SHOWWINDOW);
        ForceForeground(hwnd);
    }

    private void FocusAndStyleBar(IntPtr hwnd) {
        ApplyDwmChrome(hwnd);
        var scr = Screen.FromPoint(Cursor.Position).WorkingArea;
        int targetX = scr.Left + (scr.Width - 600) / 2;
        int targetY = scr.Top + Math.Max(100, scr.Height / 4);
        SetWindowPos(hwnd, HWND_TOPMOST, targetX, targetY, 0, 0, SWP_NOSIZE | SWP_SHOWWINDOW);
        ForceForeground(hwnd);

        if (ReadAutoFocusPref()) {
            var oldPos = Cursor.Position;
            Thread.Sleep(35);
            SetCursorPos(targetX + 260, targetY + 33);
            mouse_event(MOUSEEVENTF_LEFTDOWN, 0, 0, 0, UIntPtr.Zero);
            mouse_event(MOUSEEVENTF_LEFTUP, 0, 0, 0, UIntPtr.Zero);
            SetCursorPos(oldPos.X, oldPos.Y);
        }
    }

    private void OpenSettings() {
        if (!File.Exists(_exe)) return;
        try {
            var psi = new ProcessStartInfo(_exe, "--settings") {
                WorkingDirectory = _baseDir,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            var proc = Process.Start(psi);
            if (proc != null) {
                ThreadPool.QueueUserWorkItem(_ => {
                    for (int i = 0; i < 60; i++) {
                        Thread.Sleep(25);
                        try {
                            proc.Refresh();
                            if (proc.MainWindowHandle != IntPtr.Zero) {
                                StyleSettingsWindow(proc.MainWindowHandle);
                                break;
                            }
                        } catch { break; }
                    }
                });
            }
        } catch {}
    }

    private void ToggleBloodlight() {
        // Warm hide/show: instant <10 ms toggle when already resident!
        if (_warmBar != null) {
            try {
                if (!_warmBar.HasExited) {
                    _warmBar.Refresh();
                    IntPtr hwnd = _warmBar.MainWindowHandle;
                    if (hwnd != IntPtr.Zero) {
                        if (IsWindowVisible(hwnd)) {
                            ShowWindow(hwnd, SW_HIDE);
                        } else {
                            WriteOpenWindowsSnapshot();
                            FocusAndStyleBar(hwnd);
                        }
                        return;
                    }
                }
            } catch {}
            _warmBar = null;
        }

        // Snapshot open windows before launching
        WriteOpenWindowsSnapshot();

        var existing = Process.GetProcessesByName("bloodlight");
        if (existing.Length > 0) {
            IntPtr h = existing[0].MainWindowHandle;
            if (h != IntPtr.Zero && IsWindowVisible(h)) {
                ShowWindow(h, SW_HIDE);
                _warmBar = existing[0];
                return;
            }
            if (h != IntPtr.Zero) {
                _warmBar = existing[0];
                FocusAndStyleBar(h);
                return;
            }
        }

        if (!File.Exists(_exe)) {
            _tray.ShowBalloonTip(3000, "BloodLight", "bloodlight.exe was not found in " + _baseDir, ToolTipIcon.Warning);
            return;
        }
        try {
            var psi = new ProcessStartInfo(_exe) {
                WorkingDirectory = _baseDir,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            var proc = Process.Start(psi);
            _warmBar = proc;
            if (proc != null) {
                ThreadPool.QueueUserWorkItem(_ => {
                    for (int i = 0; i < 60; i++) {
                        Thread.Sleep(25);
                        try {
                            proc.Refresh();
                            if (proc.MainWindowHandle != IntPtr.Zero) {
                                FocusAndStyleBar(proc.MainWindowHandle);
                                break;
                            }
                        } catch { break; }
                    }
                });
            }
        } catch {}
    }

    protected override CreateParams CreateParams {
        get {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x00000080;   // WS_EX_TOOLWINDOW: never appears in Alt+Tab / Task View
            cp.ExStyle &= ~0x00040000;  // remove WS_EX_APPWINDOW
            return cp;
        }
    }

    protected override void SetVisibleCore(bool value) {
        if (!IsHandleCreated) {
            CreateHandle();
            try { AddClipboardFormatListener(Handle); } catch {}
            ReloadHotkey();
        }
        base.SetVisibleCore(false);
    }

    protected override void WndProc(ref Message m) {
        if (m.Msg == WM_HOTKEY && m.WParam.ToInt32() == 1) {
            ToggleBloodlight();
        } else if (m.Msg == WM_CLIPBOARDUPDATE) {
            OnClipboardChanged();
        }
        base.WndProc(ref m);
    }

    protected override void OnFormClosed(FormClosedEventArgs e) {
        if (_cfgWatcher != null) {
            try { _cfgWatcher.EnableRaisingEvents = false; _cfgWatcher.Dispose(); } catch {}
        }
        try { RemoveClipboardFormatListener(Handle); } catch {}
        if (_hotkeyRegistered) {
            try { UnregisterHotKey(Handle, 1); } catch {}
        }
        _tray.Visible = false;
        _tray.Dispose();
        base.OnFormClosed(e);
    }

    [STAThread]
    public static int Main(string[] args) {
        string self = Assembly.GetExecutingAssembly().Location;
        if (args.Length > 0) {
            if (args[0] == "--register-startup") {
                SetStartupEnabled(true, self);
                return 0;
            }
            if (args[0] == "--remove-startup") {
                SetStartupEnabled(false, self);
                return 0;
            }
            if (args[0] == "--focus-hwnd" && args.Length > 1) {
                long h;
                if (long.TryParse(args[1], out h)) {
                    FocusWindowHandle(h);
                }
                return 0;
            }
        }

        bool createdNew;
        using (var mutex = new Mutex(true, "Local\\BloodlightTrayDaemon", out createdNew)) {
            if (!createdNew) return 0;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new BloodlightTrayApp());
            GC.KeepAlive(mutex);
        }
        return 0;
    }
}
