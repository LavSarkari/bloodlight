using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Bloodlight")]
[assembly: AssemblyDescription("Bloodlight Global Hotkey & System Tray Daemon")]
[assembly: AssemblyProduct("Bloodlight")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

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
    [DllImport("user32.dll")] private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
    [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern bool BringWindowToTop(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);
    [DllImport("user32.dll")] private static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);
    [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
    [DllImport("user32.dll")] private static extern bool SetCursorPos(int X, int Y);
    [DllImport("user32.dll")] private static extern void mouse_event(uint dwFlags, uint dx, uint dy, uint dwData, UIntPtr dwExtraInfo);
    [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    private const int WM_HOTKEY = 0x0312;
    private const uint MOD_ALT = 0x0001;
    private const uint MOD_NOREPEAT = 0x4000;
    private const uint VK_SPACE = 0x20;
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
    private bool _hotkeyRegistered;

    public BloodlightTrayApp() {
        _trayExe = Assembly.GetExecutingAssembly().Location;
        _baseDir = Path.GetDirectoryName(_trayExe) ?? AppDomain.CurrentDomain.BaseDirectory;
        _exe = Path.Combine(_baseDir, "bloodlight.exe");
        _icoPath = Path.Combine(_baseDir, "assets", "bloodlight.ico");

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
        };

        var openItem = new ToolStripMenuItem("Open Bloodlight    Alt+Space");
        openItem.Click += (s, e) => ToggleBloodlight();
        menu.Items.Add(openItem);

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

        var dataItem = new ToolStripMenuItem("Open Data Folder");
        dataItem.Click += (s, e) => {
            string dataDir = GetDataDir();
            Directory.CreateDirectory(dataDir);
            try { Process.Start("explorer.exe", "\"" + dataDir + "\""); } catch {}
        };
        menu.Items.Add(dataItem);

        menu.Items.Add(new ToolStripSeparator());

        var exitItem = new ToolStripMenuItem("Exit");
        exitItem.Click += (s, e) => Close();
        menu.Items.Add(exitItem);

        _tray = new NotifyIcon {
            Text = "Bloodlight (Alt+Space)",
            Icon = LoadTrayIcon(),
            ContextMenuStrip = menu,
            Visible = true
        };
        _tray.DoubleClick += (s, e) => ToggleBloodlight();
    }

    private Icon LoadTrayIcon() {
        try {
            if (File.Exists(_icoPath)) {
                return new Icon(_icoPath);
            }
        } catch {}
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
        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Bloodlight"
        );
    }

    public static string GetStartupShortcutPath() {
        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.Startup),
            "Bloodlight.lnk"
        );
    }

    public static string GetLegacyStartupVbsPath() {
        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.Startup),
            "Bloodlight.vbs"
        );
    }

    public static void RemoveLegacyStartup() {
        try {
            string vbs = GetLegacyStartupVbsPath();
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
            CreateShortcut(lnk, trayExePath, dir, File.Exists(ico) ? ico : trayExePath, "Bloodlight Global Hotkey Launcher (Alt+Space)");
        } else {
            try {
                if (File.Exists(lnk)) File.Delete(lnk);
            } catch {}
        }
    }

    private void ToggleStartup() {
        bool next = !File.Exists(GetStartupShortcutPath());
        try {
            SetStartupEnabled(next, _trayExe);
            _startupItem.Checked = File.Exists(GetStartupShortcutPath());
        } catch {}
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
        ShowWindow(hwnd, 9);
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
        int targetY = scr.Top + (scr.Height - 344) / 2;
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
            Thread.Sleep(45);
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
        var existing = Process.GetProcessesByName("bloodlight");
        if (existing.Length > 0) {
            foreach (var p in existing) {
                try { p.Kill(); } catch {}
            }
            return;
        }
        if (!File.Exists(_exe)) {
            _tray.ShowBalloonTip(3000, "Bloodlight", "bloodlight.exe was not found in " + _baseDir, ToolTipIcon.Warning);
            return;
        }
        try {
            var psi = new ProcessStartInfo(_exe) {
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
                                FocusAndStyleBar(proc.MainWindowHandle);
                                break;
                            }
                        } catch { break; }
                    }
                });
            }
        } catch {}
    }

    private void EnsureHotKeyRegistered() {
        for (int attempt = 0; attempt < 5; attempt++) {
            if (RegisterHotKey(Handle, 1, MOD_ALT | MOD_NOREPEAT, VK_SPACE)) {
                _hotkeyRegistered = true;
                return;
            }
            Thread.Sleep(400);
        }
        _hotkeyRegistered = false;
        try {
            _tray.ShowBalloonTip(4000, "Bloodlight", "Alt+Space is already used by another app. Double-click this tray icon to open Bloodlight.", ToolTipIcon.Warning);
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
            EnsureHotKeyRegistered();
        }
        base.SetVisibleCore(false);
    }

    protected override void WndProc(ref Message m) {
        if (m.Msg == WM_HOTKEY && m.WParam.ToInt32() == 1) {
            ToggleBloodlight();
        }
        base.WndProc(ref m);
    }

    protected override void OnFormClosed(FormClosedEventArgs e) {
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
        }

        bool createdNew;
        using (var mutex = new Mutex(true, "Local\\BloodlightTrayDaemon", out createdNew)) {
            if (!createdNew) {
                return 0;
            }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new BloodlightTrayApp());
            GC.KeepAlive(mutex);
        }
        return 0;
    }
}
