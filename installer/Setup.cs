using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Bloodlight Setup")]
[assembly: AssemblyProduct("Bloodlight")]
[assembly: AssemblyVersion("1.1.0.0")]
[assembly: AssemblyFileVersion("1.1.0.0")]

public class SetupForm : Form {
    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int val, int sz);

    private readonly CheckBox _chkStartup;
    private readonly CheckBox _chkDesktop;
    private readonly CheckBox _chkLaunch;
    private readonly Button _btnInstall;
    private readonly Label _status;
    private readonly ProgressBar _bar;

    public SetupForm() {
        Text = "Bloodlight Setup";
        Size = new Size(460, 360);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        BackColor = Color.FromArgb(6, 6, 8);
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 9.5f);

        try {
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("bloodlight.ico")) {
                if (s != null) Icon = new Icon(s);
            }
        } catch {}

        HandleCreated += (s, e) => {
            int dark = 1;
            try { DwmSetWindowAttribute(Handle, 20, ref dark, 4); } catch {}
            int round = 2;
            try { DwmSetWindowAttribute(Handle, 33, ref round, 4); } catch {}
        };

        var title = new Label {
            Text = "BLOODLIGHT",
            Font = new Font("Segoe UI", 20f, FontStyle.Bold),
            ForeColor = Color.White,
            Location = new Point(28, 22),
            AutoSize = true
        };
        Controls.Add(title);

        var sub = new Label {
            Text = "Instant Spotlight for Windows  ·  Built in Blood v0.0.28",
            ForeColor = Color.FromArgb(148, 148, 158),
            Location = new Point(30, 62),
            AutoSize = true
        };
        Controls.Add(sub);

        var card = new Panel {
            Location = new Point(28, 98),
            Size = new Size(388, 132),
            BackColor = Color.FromArgb(18, 18, 22),
            BorderStyle = BorderStyle.FixedSingle
        };
        Controls.Add(card);

        _chkStartup = new CheckBox {
            Text = "Start Bloodlight automatically with Windows",
            Checked = true,
            ForeColor = Color.White,
            Location = new Point(16, 18),
            Size = new Size(356, 26)
        };
        card.Controls.Add(_chkStartup);

        _chkDesktop = new CheckBox {
            Text = "Create Desktop & Start Menu shortcuts",
            Checked = true,
            ForeColor = Color.White,
            Location = new Point(16, 52),
            Size = new Size(356, 26)
        };
        card.Controls.Add(_chkDesktop);

        _chkLaunch = new CheckBox {
            Text = "Launch Bloodlight in System Tray after setup",
            Checked = true,
            ForeColor = Color.White,
            Location = new Point(16, 86),
            Size = new Size(356, 26)
        };
        card.Controls.Add(_chkLaunch);

        _bar = new ProgressBar {
            Location = new Point(28, 244),
            Size = new Size(388, 6),
            Minimum = 0,
            Maximum = 100,
            Value = 0,
            Visible = false
        };
        Controls.Add(_bar);

        _status = new Label {
            Text = "Installs to %LOCALAPPDATA%\\Programs\\Bloodlight",
            ForeColor = Color.FromArgb(120, 120, 130),
            Location = new Point(28, 262),
            Size = new Size(240, 32)
        };
        Controls.Add(_status);

        _btnInstall = new Button {
            Text = "Install Bloodlight",
            Location = new Point(268, 258),
            Size = new Size(148, 40),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(220, 31, 58),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
        };
        _btnInstall.FlatAppearance.BorderSize = 0;
        _btnInstall.Click += OnInstallClick;
        Controls.Add(_btnInstall);
    }

    private static void ExtractResource(string resName, string outPath) {
        var dir = Path.GetDirectoryName(outPath);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        using (var src = Assembly.GetExecutingAssembly().GetManifestResourceStream(resName)) {
            if (src == null) throw new Exception("Missing embedded resource: " + resName);
            using (var dst = File.Create(outPath)) {
                src.CopyTo(dst);
            }
        }
    }

    private static void CreateShortcut(string lnkPath, string targetPath, string workDir, string iconPath, string desc) {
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
        if (!string.IsNullOrEmpty(desc)) {
            scType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, new object[] { desc });
        }
        scType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
    }

    private static void StopExistingProcesses() {
        foreach (string name in new[] { "bloodlight", "bloodlight-tray" }) {
            foreach (var p in Process.GetProcessesByName(name)) {
                try { p.Kill(); p.WaitForExit(2000); } catch {}
            }
        }
        try {
            var psi = new ProcessStartInfo(
                "powershell.exe",
                "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -Command \"Get-CimInstance Win32_Process | Where-Object { $_.CommandLine -like '*bloodlight-hotkey.ps1*' } | ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }\""
            ) {
                UseShellExecute = false,
                CreateNoWindow = true
            };
            var p = Process.Start(psi);
            if (p != null) p.WaitForExit(4000);
        } catch {}
    }

    private static void RegisterUninstall(string installDir, string icoPath, string uninstallScript) {
        try {
            using (var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\Bloodlight")) {
                if (key == null) return;
                key.SetValue("DisplayName", "Bloodlight");
                key.SetValue("DisplayVersion", "1.1.0");
                key.SetValue("Publisher", "LavSarkari");
                key.SetValue("InstallLocation", installDir);
                key.SetValue("DisplayIcon", icoPath);
                key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                key.SetValue("UninstallString", "powershell.exe -NoProfile -ExecutionPolicy Bypass -File \"" + uninstallScript + "\"");
            }
        } catch {}
    }

    private void OnInstallClick(object sender, EventArgs e) {
        _btnInstall.Enabled = false;
        _bar.Visible = true;
        _bar.Value = 15;
        _status.Text = "Stopping previous instance...";
        Application.DoEvents();

        try {
            StopExistingProcesses();

            string installDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Programs", "Bloodlight"
            );
            string assetsDir = Path.Combine(installDir, "assets");
            Directory.CreateDirectory(assetsDir);

            // Clean up legacy script-based launcher files
            foreach (string legacy in new[] { "bloodlight-hotkey.ps1", "bloodlight-settings.ps1", "start-bloodlight.vbs" }) {
                string lp = Path.Combine(installDir, legacy);
                try { if (File.Exists(lp)) File.Delete(lp); } catch {}
            }
            string legacyStartupVbs = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.Startup),
                "Bloodlight.vbs"
            );
            try { if (File.Exists(legacyStartupVbs)) File.Delete(legacyStartupVbs); } catch {}

            _bar.Value = 45;
            _status.Text = "Installing Bloodlight files...";
            Application.DoEvents();

            string exePath = Path.Combine(installDir, "bloodlight.exe");
            string trayPath = Path.Combine(installDir, "bloodlight-tray.exe");
            string uninstallPath = Path.Combine(installDir, "uninstall.ps1");
            string icoPath = Path.Combine(assetsDir, "bloodlight.ico");

            ExtractResource("bloodlight.exe", exePath);
            ExtractResource("bloodlight-tray.exe", trayPath);
            ExtractResource("uninstall.ps1", uninstallPath);
            ExtractResource("bloodlight.ico", icoPath);

            _bar.Value = 75;
            string startupLnk = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.Startup),
                "Bloodlight.lnk"
            );
            if (_chkStartup.Checked) {
                CreateShortcut(startupLnk, trayPath, installDir, icoPath, "Bloodlight Global Hotkey Launcher (Alt+Space)");
            } else {
                try { if (File.Exists(startupLnk)) File.Delete(startupLnk); } catch {}
            }

            if (_chkDesktop.Checked) {
                string desktopLnk = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                    "Bloodlight.lnk"
                );
                CreateShortcut(desktopLnk, exePath, installDir, icoPath, "Bloodlight Instant Launcher");

                string smLnk = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.StartMenu),
                    "Programs", "Bloodlight.lnk"
                );
                CreateShortcut(smLnk, exePath, installDir, icoPath, "Bloodlight Instant Launcher");
            }

            RegisterUninstall(installDir, icoPath, uninstallPath);

            _bar.Value = 100;
            if (_chkLaunch.Checked) {
                Process.Start(new ProcessStartInfo(trayPath) {
                    WorkingDirectory = installDir,
                    UseShellExecute = false,
                    CreateNoWindow = true
                });
            }

            _status.ForeColor = Color.FromArgb(52, 211, 153);
            _status.Text = "Installed! Press Alt+Space anywhere.";
            _btnInstall.Text = "Done";
            _btnInstall.BackColor = Color.FromArgb(40, 40, 46);
            _btnInstall.Enabled = true;
            _btnInstall.Click -= OnInstallClick;
            _btnInstall.Click += (s2, e2) => Close();
        } catch (Exception ex) {
            _status.ForeColor = Color.FromArgb(220, 31, 58);
            _status.Text = "Error: " + ex.Message;
            _btnInstall.Enabled = true;
        }
    }

    public static void PerformInstall(bool startup, bool desktop, bool launch) {
        StopExistingProcesses();

        string installDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Programs", "Bloodlight"
        );
        string assetsDir = Path.Combine(installDir, "assets");
        Directory.CreateDirectory(assetsDir);

        foreach (string legacy in new[] { "bloodlight-hotkey.ps1", "bloodlight-settings.ps1", "start-bloodlight.vbs" }) {
            string lp = Path.Combine(installDir, legacy);
            try { if (File.Exists(lp)) File.Delete(lp); } catch {}
        }
        string legacyStartupVbs = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.Startup),
            "Bloodlight.vbs"
        );
        try { if (File.Exists(legacyStartupVbs)) File.Delete(legacyStartupVbs); } catch {}

        string exePath = Path.Combine(installDir, "bloodlight.exe");
        string trayPath = Path.Combine(installDir, "bloodlight-tray.exe");
        string uninstallPath = Path.Combine(installDir, "uninstall.ps1");
        string icoPath = Path.Combine(assetsDir, "bloodlight.ico");

        ExtractResource("bloodlight.exe", exePath);
        ExtractResource("bloodlight-tray.exe", trayPath);
        ExtractResource("uninstall.ps1", uninstallPath);
        ExtractResource("bloodlight.ico", icoPath);

        string startupLnk = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.Startup),
            "Bloodlight.lnk"
        );
        if (startup) {
            CreateShortcut(startupLnk, trayPath, installDir, icoPath, "BloodLight Global Hotkey Launcher");
        } else {
            try { if (File.Exists(startupLnk)) File.Delete(startupLnk); } catch {}
        }

        if (desktop) {
            string desktopLnk = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                "Bloodlight.lnk"
            );
            CreateShortcut(desktopLnk, exePath, installDir, icoPath, "BloodLight Instant Launcher");

            string smLnk = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.StartMenu),
                "Programs", "Bloodlight.lnk"
            );
            CreateShortcut(smLnk, exePath, installDir, icoPath, "BloodLight Instant Launcher");
        }

        RegisterUninstall(installDir, icoPath, uninstallPath);

        if (launch) {
            Process.Start(new ProcessStartInfo(trayPath) {
                WorkingDirectory = installDir,
                UseShellExecute = false,
                CreateNoWindow = true
            });
        }
    }

    [STAThread]
    public static int Main(string[] args) {
        foreach (string a in args) {
            string la = (a ?? "").Trim().ToLowerInvariant();
            if (la == "/s" || la == "/silent" || la == "--silent" || la == "/quiet" || la == "-s") {
                try {
                    PerformInstall(true, true, false);
                    return 0;
                } catch {
                    return 1;
                }
            }
        }
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new SetupForm());
        return 0;
    }
}
