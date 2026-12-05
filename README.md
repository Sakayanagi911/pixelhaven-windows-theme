<div align="center">

<img src="PixelHaven/artwork/pixelhaven-logo.png" alt="PixelHaven Logo" width="88" />

# PixelHaven — Retro Games & Anime Windows Theme Suite

**A cozy, colorful, eye-friendly all-in-one Windows 10/11 theme app combining 90s lo-fi anime vibes with classic 16-bit retro gaming nostalgia.**

[![Windows 10/11](https://img.shields.io/badge/Windows-10%20%2F%2011-5CE1E6?style=flat-square&logo=windows)](https://github.com)
[![License: MIT](https://img.shields.io/badge/License-MIT-FF7A90?style=flat-square)](LICENSE)
[![Languages: EN / ID](https://img.shields.io/badge/Languages-English%20%7C%20Indonesia-FFD166?style=flat-square)](#features)
[![Zero Dependencies](https://img.shields.io/badge/Runtime-Zero%20Dependencies-64E2C6?style=flat-square)](#quick-start)

<br />

<img src="docs/screenshots/pixelhaven-app-en.png" alt="PixelHaven Theme Picker App" width="820" />

</div>

---

## Overview

**PixelHaven** transforms your entire Windows desktop, File Explorer headers, folder shapes, taskbar, cursors, system sounds, browser, terminal, and VS Code in **1 click** — powered by a lightweight (~149 KB) native C# WPF app (`PixelHaven.exe`) with **zero external runtime dependencies** and **automatic backup & 1-click Restore to Windows Default**.

### 3 Curated Eye-Friendly Presets

| Preset | Visual Vibe | Palette |
|---|---|---|
| **Twilight Lo-Fi Arcade** | Cozy 90s anime gamer bedroom at dusk with CRT RPG screen & twilight arcade city | `#161626` · `#FF7A90` · `#64E2C6` · `#FFD166` |
| **Sakura JRPG Pastel** | 16-bit SNES/GBA pixel-art cherry blossom valley, lakeside village & hilltop castle | `#1D1726` · `#F79AC0` · `#8BE0B8` · `#FFE099` |
| **Cozy Neon Synthwave** | Rainy midnight Japanese retro arcade lounge with low-glare neon glow | `#0F1424` · `#5CE1E6` · `#FF6EC7` · `#B388FF` |

<p align="center">
  <img src="PixelHaven/wallpapers/twilight-arcade-desktop.png" width="32%" alt="Twilight Lo-Fi Arcade" />
  <img src="PixelHaven/wallpapers/sakura-jrpg-desktop.png" width="32%" alt="Sakura JRPG Pastel" />
  <img src="PixelHaven/wallpapers/cozy-neon-desktop.png" width="32%" alt="Cozy Neon Synthwave" />
</p>

---

## Features

- **1-Click Native Theme Engine (< 1s, Zero Hang)** — Built directly in native C# using Windows 11 `IDesktopWallpaper` COM, `DwmSetWindowAttribute`, and non-blocking Win32 notifications.
- **Custom Player Name, Dynamic Crowned Crest Logo & Bilingual UI (`EN` / `ID`)** — Edit your name right inside the app header to personalize the **Crowned Pixel Arcade Crest** (app logo, window/taskbar icon, tray icon, shortcut, and Start Page automatically adapt to your first initial!), RPG Desktop HUD, Taskbar badge, Browser Start Page, and optional dynamic wallpaper nameplate stamp; switch between **English** and **Bahasa Indonesia** live.
- **Automatic Desktop Wallpaper + Built-In Picker** — Switches desktop wallpaper automatically per preset, includes 4 curated 1920×1080 wallpapers (including a dedicated starry rooftop Lock Screen), supports custom local image files (`+ FILE`), and optional live name-badge stamping.
- **Colored File Explorer & App Headers + Retro Pixel Folder Shapes** — Live `DwmSetWindowAttribute` window caption & border styling + full 32-byte Windows `AccentPalette` + **18 multi-resolution pixel-art `.ico` icons** (global closed/open retro cartridge folder shapes per preset, plus Documents, Downloads, Pictures, Music, Videos, This PC CRT, User Folder, and RPG Treasure Chest Recycle Bin).
- **5 Live Taskbar Styles** — Instant switch between **Neon + Name**, **Neon Line**, **Arcade Frame**, **Glass (Acrylic / TranslucentTB)**, and **Solid Color**.
- **Built-In RPG Desktop Status HUD** — Zero-dependency desktop widget with live clock & greeting, clickable anime pixel companion, real-time **HP (Battery)**, **MP (RAM)**, **ATK (CPU)**, **EXP (Daily Quest XP + Level Up)** bars, **Pomodoro Boss Focus (25m) / Cozy Inn Rest (5m)** timer, interactive **Daily Quest Log**, and **Fast-Travel Dock**.
- **Browser Header Themes & Permanent Start Page (Brave, Chrome, Edge)** — Manifest V3 **Header/Tab/Toolbar Themes** (3 presets with pixel-star frame artwork) + permanent **New Tab Start Page Extension** featuring multi-engine search, Daily Quests, Pomodoro timer, auto-saving Adventure Diary, Fast-Travel bookmarks, and **offline Web Audio Cozy Rain & 16-Bit Lo-Fi chord synth**.
- **15 Retro Pixel Cursors & 9 Cozy 16-Bit System Sounds** — Crisp `.cur` pointers, classic JRPG gloved hand, animated spinning coin (`AppStarting.ani`) & mana crystal (`Wait.ani`), plus gentle 44.1kHz stereo SNES/GBA lo-fi `.wav` system sounds.
- **Developer & Power-User Extras** — Ready-to-use **Windows Terminal** color schemes + RPG PowerShell prompt, **VS Code** 3-preset color theme extension, **TranslucentTB** preset config, and **Rainmeter** skin suite.
- **100% Safe & Reversible** — Automatically backs up your original Windows settings before the first apply; click **RESTORE DEFAULT** anytime to revert cleanly.

---

## UI Previews

### Permanent Browser Start Page (New Tab Extension — Brave, Chrome & Edge)
<p align="center">
  <img src="docs/screenshots/pixelhaven-startpage-en.png" alt="PixelHaven Browser Start Page" width="820" />
</p>

### Built-In RPG Desktop Status HUD
<p align="center">
  <img src="docs/screenshots/pixelhaven-hud-en.png" alt="PixelHaven RPG Desktop HUD" width="320" />
</p>

---

## Quick Start

1. Download the latest release or clone this repository:
   ```bash
   git clone https://github.com/Sakayanagi911/pixelhaven-windows-theme.git
   ```
2. Double-click **`PixelHaven.exe`** (no installation or extra runtimes needed on Windows 10/11).
3. Enter your **Name** in the top bar (optional), choose **`EN`** or **`ID`**, pick a preset card, and click **`APPLY THEME`**.
4. *(Optional)* Click **`REFRESH FOLDERS`** to clear Windows Explorer's icon cache so all new pixel folder shapes appear immediately.
5. *(Optional)* Click **`BROWSER HEADER`** to install the permanent **Start Page Extension** (`PixelHaven-StartPage-Extension`) and **Browser Header Theme** (`HeaderTheme-...`) in **Brave, Chrome, or Edge**.

> **Rebuilding from Source (Optional):**
> All source code and asset generators are included!
> - Rebuild `PixelHaven.exe`: `powershell -ExecutionPolicy Bypass -File .\PixelHaven\scripts\build-exe.ps1`
> - Regenerate cursors, icons, browser header art & 16-bit sounds: `node .\PixelHaven\scripts\build-assets.mjs`

---

## Project Structure

```text
PixelHaven.exe                          # Standalone native Windows WPF app + RPG HUD + Taskbar Theme
PixelHaven/
├── app-src/PixelHavenApp.cs            # Complete C# WPF source code (theme engine, HUD, taskbar bar)
├── wallpapers/                         # 3 Desktop wallpapers + Lock Screen (1920x1080 PNG)
├── artwork/                            # PixelHaven logo & 32-bit anime chibi companion portrait
├── cursors/                            # 15 Retro pixel cursors (13 .cur + 2 animated .ani)
├── icons/                              # 18 Multi-resolution pixel-art icons (16/32/48 DIB + 256 PNG)
├── sounds/                             # 9 Cozy 16-bit SNES/GBA stereo .wav system sounds
├── themes/                             # 3 Native Windows 10/11 .theme files
├── startpage/                          # Offline Retro-Anime Browser Start Page (EN / ID)
├── apps/
│   ├── browser/                        # Chromium MV3 Header Themes (3 presets) + Permanent New Tab Extension
│   ├── terminal/                       # Windows Terminal color schemes + RPG PowerShell prompt
│   ├── vscode/                         # Local VS Code 3-preset color theme extension
│   ├── translucenttb/                  # Acrylic taskbar configuration
│   └── rainmeter/                      # Modular Rainmeter RPG HUD skin suite
└── scripts/                            # Reproducible asset builders, CLI installer & verification suite
```

---

## License

Released under the [MIT License](LICENSE). Feel free to fork, customize, and share your own retro-anime presets!
