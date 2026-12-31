<p align="center">
  <img src="assets/banner.png" alt="BloodLight — Fast native Spotlight alternative and Windows launcher built in Blood" width="100%" />
</p>

<h1 align="center">BloodLight</h1>

<p align="center">
  <strong>A fast, open-source Spotlight alternative and keyboard command launcher for Windows 10/11 — built from scratch in Blood.</strong><br/>
  <em>Search apps, files, math, unit conversions, web shortcuts, and Windows settings in milliseconds with <code>Alt+Space</code>.</em>
</p>

<p align="center">
  <code>Windows 10/11</code> &nbsp;·&nbsp;
  <code>Blood 0.0.28</code> &nbsp;·&nbsp;
  <code>2.2 MB binary</code> &nbsp;·&nbsp;
  <code>55 KB tray daemon</code> &nbsp;·&nbsp;
  <code>~15 ms index</code> &nbsp;·&nbsp;
  <code>MIT License</code>
</p>

<p align="center">
  <a href="https://github.com/LavSarkari/bloodlight/releases/latest"><strong>Download Latest Release (.exe)</strong></a> &nbsp;·&nbsp;
  <a href="#live-screenshots">Screenshots</a> &nbsp;·&nbsp;
  <a href="#benchmarks--community-leaderboard">Benchmarks</a> &nbsp;·&nbsp;
  <a href="https://github.com/LavSarkari/bloodlight/issues">Issues</a> &nbsp;·&nbsp;
  <a href="#contributing">Contribute</a>
</p>

---

<p align="center">
  <img src="assets/showcase.jpg" alt="BloodLight — Instant Windows search, native speed, and local settings" width="100%" />
</p>

## Why BloodLight?

If you love **macOS Spotlight**, **Raycast**, or **PowerToys Run**, **BloodLight** brings that same instant keyboard-first workflow to Windows in a tiny, native, open-source package:

- **Native Blood speed** — GUI written from scratch in the **Blood programming language (`v0.0.28`)**, paired with a **`55 KB` native tray daemon** (`bloodlight-tray.exe`, ~18 KB code + embedded multi-res icon).
- **Canvas Ink-Black design (`#060608`)** — borderless floating command bar with Windows 11 DWM rounded corners, no native titlebar, and crisp Blood Crimson (`#DC1F3A`) accents.
- **Built for daily use & clean reboots** — single-instance OS mutex, `WS_EX_TOOLWINDOW` (stays out of `Alt+Tab` and Task View), real `Startup\Bloodlight.lnk` shortcut with its own icon, standard **Add/Remove Programs** uninstaller, and `PE_SUBSYSTEM=2` (no console window flash).
- **Private by default** — frecency, search history, clipboard snippets, and settings stay locally in `%LOCALAPPDATA%\Bloodlight\`. No accounts, no telemetry.

---

## Live Screenshots

| Floating Search Bar (`Alt+Space`) | Native Blood Settings (`bloodset`) |
| :---: | :---: |
| <img src="assets/screenshots/search.png" alt="BloodLight floating Windows search launcher" width="100%" /> | <img src="assets/screenshots/settings.png" alt="BloodLight native Blood Settings panel" width="100%" /> |

---

## Download & Install

Grab the latest standalone **`Bloodlight-Setup.exe`** (`2.35 MB`) from **[GitHub Releases → Latest](https://github.com/LavSarkari/bloodlight/releases/latest)** (recommended — single `.exe`, no extra dependencies).

The installer will:

1. Install 4 clean files to `%LOCALAPPDATA%\Programs\Bloodlight\` (`bloodlight.exe`, `bloodlight-tray.exe`, `uninstall.ps1`, `assets\bloodlight.ico`)
2. Create **Desktop** and **Start Menu** shortcuts with the transparent crimson BloodLight icon
3. Optionally enable **Start with Windows** via a real `Startup\Bloodlight.lnk` shortcut (appears cleanly as **Bloodlight** in Task Manager → Startup)
4. Register a standard **Add/Remove Programs** uninstall entry
5. Launch `bloodlight-tray.exe` immediately — press **`Alt+Space`** anywhere

### Run From Source Folder

```powershell
# Start the native System Tray daemon (Alt+Space)
powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1

# Start AND enable auto-start on Windows login
powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1 -StartWithWindows
```

### Uninstall

Use **Windows Settings → Installed apps → Bloodlight → Uninstall**, or run:

```powershell
# Preserves %LOCALAPPDATA%\Bloodlight\
powershell -NoProfile -ExecutionPolicy Bypass -File .\uninstall.ps1

# Also deletes local history, frecency, and config
powershell -NoProfile -ExecutionPolicy Bypass -File .\uninstall.ps1 -RemoveData
```

---

## Architecture

```mermaid
flowchart LR
    U["Alt+Space / System Tray"] --> T["bloodlight-tray.exe (55 KB)<br/>Single-instance mutex · WS_EX_TOOLWINDOW<br/>DWM styling · Startup .lnk manager"]
    T -- "spawn (zero console)" --> B["bloodlight.exe (2.2 MB · Blood v0.0.28)<br/>Canvas Ink-Black FloatingPanel UI"]
    B --> I["index.blood<br/>Start Menu + Files (~15 ms)"]
    B --> C["calc.blood<br/>Math · % · Units · Currency · Bases"]
    B --> S["settings_catalog.blood<br/>19 ms-settings: deep-links"]
    B --> P["store.blood<br/>%LOCALAPPDATA%\\Bloodlight\\"]
    T -. "bloodlight.exe --settings" .-> UI2["settings_ui.blood<br/>Native borderless Settings panel"]
```

---

## Benchmarks & Community Leaderboard

Curious how fast **BloodLight** runs on your hardware compared to Windows Search? Run the benchmark script locally:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\bench.ps1
```

### Community Benchmark Results

| Hardware (CPU / RAM / OS) | Windows Search RAM | BloodLight RAM *(tray / open)* | PowerShell Scan | BloodLight Index | Contributor |
| :--- | :---: | :---: | :---: | :---: | :--- |
| Reference dev PC (Windows 11) | `360.3 MB` | **`29.3 MB` / `67.7 MB`** | `308.3 ms` (2,113 items) | **`13.3–18.0 ms`** (475 items) | *Author* |
| *Your PC here!* | *run `bench.ps1`* | *run `bench.ps1`* | *run `bench.ps1`* | *run `bench.ps1`* | *Open a PR!* |

> **Challenge:** Run `.\bench.ps1` on your Windows 10/11 PC and **open a Pull Request** adding your row to the table above! Let's see how fast BloodLight runs across laptops, desktops, and older hardware.
>
> **Honest note:** Windows Search indexes file *contents*, emails, and full-drive metadata in the background. BloodLight focuses on apps, filenames, quick actions, calculations, and settings to stay tiny and instant.

---

## Features & Keyboard Launcher Capabilities

- **Typo-tolerant fuzzy search** — ranks exact, prefix, substring, subsequence, and edit-distance-1 matches (`notpad` → `Notepad`)
- **Smart file-type & app tiles** — distinct squircle tiles for `APP`, `EXE`, `PDF`, `IMG`, `ZIP`, `</> `, `DOC`, `XLS`, `PPT`, `AV`, and folders
- **Instant calculator & unit converter** — arithmetic, percentages (`18% of 2400`, `500 + 18%`), temperature, distance, weight, storage, offline currency estimates, `hex`, and `bin`
- **Quick web search prefixes** — jump directly to YouTube (`yt`), GitHub (`gh`), Wikipedia (`w`), Reddit (`r`), Stack Overflow (`so`), or Google (`g`)
- **System & developer actions** — `cmd`, `calc`, `paint`, `lock`, `ip`, `uuid`, `empty recycle bin`, `upper`/`lower`, `kill port <N>`, `in <keyword>`, `mail <keyword>`, `clear history`, and 19 Windows `ms-settings:` deep-links
- **Native Blood Settings panel** — type `bloodset` or right-click the System Tray icon → **Settings...** to toggle **Launch at login**, **Auto-focus search bar**, check local stats, open the data folder, or clear history

---

## Keyboard Shortcuts

| Shortcut | Action |
| :--- | :--- |
| `Alt+Space` | Toggle BloodLight open/closed on your active monitor |
| `↑` / `↓` | Move selection through results |
| `Enter` | Launch app / open file / copy calculation or conversion |
| `Ctrl+Enter` | Reveal selected app or file in File Explorer |
| `Ctrl+C` | Copy selected result value or path to clipboard |
| `Ctrl+1` – `Ctrl+4` | Switch filter view (`All` / `Apps` / `Files` / `CLIP`) |
| `Tab` | Cycle through filter views |
| `Ctrl+R` | Re-index apps and files |
| `Esc` | Clear query, or dismiss BloodLight / Settings |

---

## Commands & Examples

| Category | Examples |
| :--- | :--- |
| **Settings** | `bloodset` (or right-click tray icon → **Settings...**) |
| **Math** | `25*48+100`, `(150+50)*3`, `1024/8` |
| **Percentages** | `18% of 2400`, `500 + 18%`, `1200 - 15%` |
| **Units** | `100 c to f`, `5 km to mi`, `70 kg to lb`, `4 gb to mb`, `2 l to gal` |
| **Currency *(est.)*** | `10 usd to inr`, `50 eur to usd`, `20 gbp to inr` |
| **Bases** | `hex 255` → `0xFF`, `bin 10` → `0b1010` |
| **Web Search** | `yt lofi`, `gh anomalyco/blood`, `w rust`, `r programming`, `so async`, `g query` |
| **System & Dev** | `cmd`, `calc`, `paint`, `lock`, `ip`, `uuid`, `empty recycle bin`, `upper hello`, `lower HELLO`, `kill port 3000`, `clear history` |
| **Windows Search** | `in invoice`, `mail flight` |

---

## Build From Source

Requires **Blood `v0.0.28`**, **LLVM (Clang/LLD)**, and **Visual Studio 2022 C++ Build Tools** (with Windows SDK).

```powershell
# 1. Check, test, and compile the Blood launcher (patch PE subsystem to WINDOWS_GUI = 2)
blood pkg lock
blood check
blood test --engine vm
blood build -o bloodlight.exe

# 2. Compile the native 55 KB tray & hotkey daemon
& "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe" `
  /nologo /optimize+ /target:winexe `
  /out:bloodlight-tray.exe `
  /win32icon:assets\bloodlight.ico `
  /reference:System.Windows.Forms.dll /reference:System.Drawing.dll `
  tray\BloodlightTray.cs

# 3. Package the single-file installer (dist\Bloodlight-Setup.exe)
& "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe" `
  /nologo /optimize+ /target:winexe `
  /out:dist\Bloodlight-Setup.exe `
  /win32icon:assets\bloodlight.ico `
  /reference:System.Windows.Forms.dll /reference:System.Drawing.dll `
  /resource:bloodlight.exe,bloodlight.exe `
  /resource:bloodlight-tray.exe,bloodlight-tray.exe `
  /resource:uninstall.ps1,uninstall.ps1 `
  /resource:assets\bloodlight.ico,bloodlight.ico `
  installer\Setup.cs
```

---

## Project Structure

```text
bloodlight/
├── main.blood               # Window loop, --settings dispatch, actions, unit tests
├── gui.blood                # Canvas Ink-Black floating Spotlight UI
├── settings_ui.blood        # Native borderless Blood Settings panel
├── index.blood              # Start Menu & file indexer, fuzzy + typo ranking
├── calc.blood               # Math, %, unit, currency, and base evaluator
├── settings_catalog.blood   # 19 Windows ms-settings: deep-links
├── store.blood              # Local TSV/text persistence for frecency & history
├── tray/BloodlightTray.cs   # Native 55 KB System Tray + Alt+Space daemon
├── installer/Setup.cs       # Standalone Bloodlight-Setup.exe installer
├── assets/                  # banner.png, showcase.jpg, icon.png, bloodlight.ico, screenshots/
├── bench.ps1                # Reproducible benchmark script
├── install.ps1              # Quick local launcher
├── uninstall.ps1            # Clean uninstaller
└── LICENSE                  # MIT License
```

---

## Contributing

**Contributors are warmly welcome!** BloodLight is an open-source community project, and whether you're fixing a small bug, adding a benchmark, or improving the launcher UI, your PR helps make it better for everyone.

Great ways to jump in:

- **Share your benchmark** — run `.\bench.ps1` and submit a PR adding your PC to the leaderboard above.
- **Add quick commands & conversions** — new units, developer utilities, or `ms-settings:` deep-links in `calc.blood` and `settings_catalog.blood`.
- **Speed & UX polish** — warm hide/show daemon mode, custom hotkey configuration in `settings_ui.blood`, or multi-monitor improvements.
- **Docs & accessibility** — tutorials, screenshots, and keyboard usability improvements.

If you find BloodLight useful, give it a **star** on GitHub and share it with someone who loves fast Windows tools.

---

## License

Released under the [MIT License](LICENSE).

> **Keywords:** Windows launcher, Spotlight alternative for Windows, native command palette, Alt+Space launcher, keyboard launcher Windows 11, open source Windows utility, PowerToys Run alternative, Raycast for Windows, Blood programming language.
>
> **Pre-alpha note:** BloodLight is built with **Blood `v0.0.28`** (Windows support is experimental/pre-alpha). Offline currency rates are approximate reference values.
