<#
.SYNOPSIS
    PixelHaven — Windows Retro Anime Theme Engine (CLI)
.DESCRIPTION
    Applies cohesive Retro-Game & Anime theme across Desktop, Lock Screen,
    File Explorer Folder Shapes (Global Shell Icons + Special Folders desktop.ini),
    Explorer & Window Headers (Active + Inactive DWM + full 32-byte AccentPalette),
    Dedicated Taskbar Color Theme, 15 Pixel Cursors, 16-bit Cozy Sounds,
    Browser Startup/Homepage & Extension sync (Chrome/Edge/Brave), Windows Terminal,
    VS Code, optional TranslucentTB / Rainmeter, and 100% safe Backup & Restore.
#>
[CmdletBinding()]
param(
    [ValidateSet('TwilightArcade', 'SakuraJRPG', 'CozyNeon')]
    [string]$Preset = 'TwilightArcade',

    [switch]$ApplyWallpaper,
    [switch]$ApplyColors,
    [switch]$ApplyFolders,
    [switch]$ApplyCursors,
    [switch]$ApplySounds,
    [switch]$ApplyBrowser,
    [switch]$ApplyTerminal,
    [switch]$ApplyVSCode,
    [switch]$EnableHudAutostart,
    [switch]$CreateShortcuts,
    [switch]$RefreshExplorer,
    [switch]$ApplyAll,

    [switch]$InstallTranslucentTB,
    [switch]$InstallRainmeter,
    [switch]$Restore,
    [switch]$Silent
)

$ErrorActionPreference = 'Continue'

$ScriptDir   = Split-Path -Parent $MyInvocation.MyCommand.Path
$SourceRoot  = Split-Path -Parent $ScriptDir
$InstallRoot = Join-Path $env:LOCALAPPDATA 'PixelHaven'
$BackupDir   = Join-Path $InstallRoot 'backup'
$BackupFile  = Join-Path $BackupDir 'original-state.json'
$StateFile   = Join-Path $InstallRoot 'active-preset.json'

function New-AccentPaletteBytes {
    param([string[]]$HexColors)
    # 8 RGBA entries = 32 bytes for Explorer\Accent\AccentPalette
    $bytes = New-Object byte[] 32
    for ($i = 0; $i -lt 8; $i++) {
        $h = $HexColors[$i].TrimStart('#')
        $bytes[$i * 4 + 0] = [Convert]::ToByte($h.Substring(0, 2), 16)
        $bytes[$i * 4 + 1] = [Convert]::ToByte($h.Substring(2, 2), 16)
        $bytes[$i * 4 + 2] = [Convert]::ToByte($h.Substring(4, 2), 16)
        $bytes[$i * 4 + 3] = 0x00
    }
    return $bytes
}

$Presets = @{
    'TwilightArcade' = @{
        DisplayName      = 'Twilight Lo-Fi Arcade'
        ShortKey         = 'twilight'
        WallpaperFile    = 'twilight-arcade-desktop.png'
        AccentHex        = '#FF7A90'
        AccentABGR       = [uint32]::Parse('FF907AFF', [System.Globalization.NumberStyles]::HexNumber)
        InactiveABGR     = [uint32]::Parse('FF4B2834', [System.Globalization.NumberStyles]::HexNumber)
        StartMenuABGR    = [uint32]::Parse('FF502636', [System.Globalization.NumberStyles]::HexNumber)
        Colorization     = [uint32]::Parse('C4FF7A90', [System.Globalization.NumberStyles]::HexNumber)
        HilightRGB       = '255 122 144'
        HotTrackRGB      = '100 226 198'
        PaletteHex       = @('#FFD1DA','#FFA8B8','#FF7A90','#D95B74','#B3425E','#7A2D4A','#3A223B','#64E2C6')
        FolderClosed     = 'folder-default-twilight.ico'
        FolderOpen       = 'folder-open-twilight.ico'
        BrowserHeaderDir = 'HeaderTheme-TwilightArcade'
        TerminalScheme   = 'PixelHaven - Twilight Lo-Fi Arcade'
        VSCodeTheme      = 'PixelHaven: Twilight Lo-Fi Arcade'
        RainmeterInc     = 'Theme-TwilightArcade.inc'
        TaskbarTint      = '#161626'
    }
    'SakuraJRPG' = @{
        DisplayName      = 'Sakura JRPG Pastel'
        ShortKey         = 'sakura'
        WallpaperFile    = 'sakura-jrpg-desktop.png'
        AccentHex        = '#F79AC0'
        AccentABGR       = [uint32]::Parse('FFC09AF7', [System.Globalization.NumberStyles]::HexNumber)
        InactiveABGR     = [uint32]::Parse('FF542842', [System.Globalization.NumberStyles]::HexNumber)
        StartMenuABGR    = [uint32]::Parse('FF5C2A4C', [System.Globalization.NumberStyles]::HexNumber)
        Colorization     = [uint32]::Parse('C4F79AC0', [System.Globalization.NumberStyles]::HexNumber)
        HilightRGB       = '247 154 192'
        HotTrackRGB      = '139 224 184'
        PaletteHex       = @('#FFE0EE','#FFB8D6','#F79AC0','#D1739C','#A8527B','#75375B','#3B2238','#8BE0B8')
        FolderClosed     = 'folder-default-sakura.ico'
        FolderOpen       = 'folder-open-sakura.ico'
        BrowserHeaderDir = 'HeaderTheme-SakuraJRPG'
        TerminalScheme   = 'PixelHaven - Sakura JRPG Pastel'
        VSCodeTheme      = 'PixelHaven: Sakura JRPG Pastel'
        RainmeterInc     = 'Theme-SakuraJRPG.inc'
        TaskbarTint      = '#1D1726'
    }
    'CozyNeon' = @{
        DisplayName      = 'Cozy Neon Synthwave'
        ShortKey         = 'neon'
        WallpaperFile    = 'cozy-neon-desktop.png'
        AccentHex        = '#5CE1E6'
        AccentABGR       = [uint32]::Parse('FFE6E15C', [System.Globalization.NumberStyles]::HexNumber)
        InactiveABGR     = [uint32]::Parse('FF4C2816', [System.Globalization.NumberStyles]::HexNumber)
        StartMenuABGR    = [uint32]::Parse('FF522A14', [System.Globalization.NumberStyles]::HexNumber)
        Colorization     = [uint32]::Parse('C45CE1E6', [System.Globalization.NumberStyles]::HexNumber)
        HilightRGB       = '92 225 230'
        HotTrackRGB      = '255 110 199'
        PaletteHex       = @('#C7F9FA','#8CEEF2','#5CE1E6','#35B8C2','#248EA0','#1A5D75','#162845','#FF6EC7')
        FolderClosed     = 'folder-default-neon.ico'
        FolderOpen       = 'folder-open-neon.ico'
        BrowserHeaderDir = 'HeaderTheme-CozyNeon'
        TerminalScheme   = 'PixelHaven - Cozy Neon Synthwave'
        VSCodeTheme      = 'PixelHaven: Cozy Neon Synthwave'
        RainmeterInc     = 'Theme-CozyNeon.inc'
        TaskbarTint      = '#0F1424'
    }
}

if (-not ('PixelHavenWin32' -as [type])) {
    Add-Type @"
using System;
using System.Runtime.InteropServices;

public static class PixelHavenWin32 {
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern bool SystemParametersInfo(int uAction, int uParam, string lpvParam, int fuWinIni);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool SystemParametersInfo(int uAction, int uParam, IntPtr lpvParam, int fuWinIni);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern IntPtr SendMessageTimeout(
        IntPtr hWnd, uint Msg, UIntPtr wParam, string lParam,
        uint fuFlags, uint uTimeout, out UIntPtr lpdwResult);

    [DllImport("shell32.dll")]
    public static extern void SHChangeNotify(int wEventId, uint uFlags, IntPtr dwItem1, IntPtr dwItem2);

    public static void SetWallpaper(string path) {
        SystemParametersInfo(0x0014, 0, path, 0x01 | 0x02);
    }

    public static void ReloadCursors() {
        SystemParametersInfo(0x0057, 0, IntPtr.Zero, 0x01 | 0x02);
    }

    public static void BroadcastThemeChange() {
        UIntPtr res;
        SendMessageTimeout((IntPtr)0xffff, 0x001A, UIntPtr.Zero, "ImmersiveColorSet", 0x0002, 2000, out res);
        SendMessageTimeout((IntPtr)0xffff, 0x001A, UIntPtr.Zero, "WindowsThemeElement", 0x0002, 2000, out res);
        SHChangeNotify(0x08000000, 0x0000, IntPtr.Zero, IntPtr.Zero);
    }
}
"@
}

function Write-Log([string]$Msg) {
    if (-not $Silent) { Write-Output "[PixelHaven] $Msg" }
}

function Ensure-RegPath([string]$RegPath) {
    if (-not (Test-Path $RegPath)) { New-Item -Path $RegPath -Force | Out-Null }
}

function Sync-PixelHavenAssets {
    New-Item -ItemType Directory -Force -Path $InstallRoot, $BackupDir | Out-Null
    if ($SourceRoot.TrimEnd('\') -ine $InstallRoot.TrimEnd('\')) {
        foreach ($f in @('wallpapers','artwork','cursors','icons','sounds','themes','apps','startpage','scripts')) {
            $src = Join-Path $SourceRoot $f
            $dst = Join-Path $InstallRoot $f
            if (Test-Path $src) {
                New-Item -ItemType Directory -Force -Path $dst | Out-Null
                Copy-Item -Path (Join-Path $src '*') -Destination $dst -Recurse -Force -ErrorAction SilentlyContinue
            }
        }
        $parentDir = Split-Path -Parent $SourceRoot
        $exeSrc = @((Join-Path $parentDir 'PixelHaven.exe'), (Join-Path $SourceRoot 'PixelHaven.exe')) | Where-Object { Test-Path $_ } | Select-Object -First 1
        if ($exeSrc) {
            Copy-Item -Path $exeSrc -Destination (Join-Path $InstallRoot 'PixelHaven.exe') -Force -ErrorAction SilentlyContinue
        }
    }

    $winThemesDir = Join-Path $env:LOCALAPPDATA 'Microsoft\Windows\Themes'
    if (Test-Path $winThemesDir) {
        Get-ChildItem (Join-Path $InstallRoot 'themes\*.theme') -ErrorAction SilentlyContinue | ForEach-Object {
            Copy-Item -Path $_.FullName -Destination (Join-Path $winThemesDir $_.Name) -Force -ErrorAction SilentlyContinue
        }
    }
}

function Get-WindowsTerminalSettingsPath {
    foreach ($c in @(
        (Join-Path $env:LOCALAPPDATA 'Packages\Microsoft.WindowsTerminal_8wekyb3d8bbwe\LocalState\settings.json'),
        (Join-Path $env:LOCALAPPDATA 'Packages\Microsoft.WindowsTerminalPreview_8wekyb3d8bbwe\LocalState\settings.json'),
        (Join-Path $env:LOCALAPPDATA 'Microsoft\Windows Terminal\settings.json')
    )) { if (Test-Path $c) { return $c } }
    return $null
}

function Get-BrowserPrefFiles {
    $list = @()
    $map = @{
        'Chrome' = Join-Path $env:LOCALAPPDATA 'Google\Chrome\User Data\Default\Preferences'
        'Edge'   = Join-Path $env:LOCALAPPDATA 'Microsoft\Edge\User Data\Default\Preferences'
        'Brave'  = Join-Path $env:LOCALAPPDATA 'BraveSoftware\Brave-Browser\User Data\Default\Preferences'
    }
    foreach ($k in $map.Keys) {
        if (Test-Path $map[$k]) { $list += [PSCustomObject]@{ Name = $k; Path = $map[$k] } }
    }
    return $list
}

function Backup-OriginalState {
    if (Test-Path $BackupFile) { return }
    New-Item -ItemType Directory -Force -Path $BackupDir | Out-Null

    $desk = Get-ItemProperty 'HKCU:\Control Panel\Desktop' -ErrorAction SilentlyContinue
    $pers = Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize' -ErrorAction SilentlyContinue
    $dwm  = Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\DWM' -ErrorAction SilentlyContinue
    $acc  = Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Accent' -ErrorAction SilentlyContinue
    $cols = Get-ItemProperty 'HKCU:\Control Panel\Colors' -ErrorAction SilentlyContinue
    $curReg = Get-ItemProperty 'HKCU:\Control Panel\Cursors' -ErrorAction SilentlyContinue
    $shellIcons = Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Shell Icons' -ErrorAction SilentlyContinue
    $sndScheme = (Get-ItemProperty 'HKCU:\AppEvents\Schemes' -ErrorAction SilentlyContinue).'(default)'

    $savedCursors = @{}
    foreach ($cn in @('AppStarting','Arrow','Crosshair','Hand','Help','IBeam','No','NWPen','SizeAll','SizeNESW','SizeNS','SizeNWSE','SizeWE','UpArrow','Wait')) {
        $savedCursors[$cn] = if ($curReg -and $curReg.PSObject.Properties[$cn]) { [string]$curReg.$cn } else { '' }
    }

    $clsidBase = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\CLSID'
    $pcIcon  = (Get-ItemProperty "$clsidBase\{20D04FE0-3AEA-1069-A2D8-08002B30309D}\DefaultIcon" -ErrorAction SilentlyContinue).'(default)'
    $usrIcon = (Get-ItemProperty "$clsidBase\{59031A47-3F72-44A7-89C5-5595FE6B30EE}\DefaultIcon" -ErrorAction SilentlyContinue).'(default)'
    $rbKey   = Get-ItemProperty "$clsidBase\{645FF040-5081-101B-9F08-00AA002F954E}\DefaultIcon" -ErrorAction SilentlyContinue

    $state = [ordered]@{
        BackupDate          = (Get-Date).ToString('o')
        Wallpaper           = if ($desk) { [string]$desk.Wallpaper } else { '' }
        WallpaperStyle      = if ($desk) { [string]$desk.WallpaperStyle } else { '10' }
        AppsUseLightTheme   = if ($pers -and $null -ne $pers.AppsUseLightTheme) { [int]$pers.AppsUseLightTheme } else { 0 }
        SystemUsesLightTheme= if ($pers -and $null -ne $pers.SystemUsesLightTheme) { [int]$pers.SystemUsesLightTheme } else { 0 }
        EnableTransparency  = if ($pers -and $null -ne $pers.EnableTransparency) { [int]$pers.EnableTransparency } else { 1 }
        PersColorPrevalence = if ($pers -and $null -ne $pers.ColorPrevalence) { [int]$pers.ColorPrevalence } else { 0 }
        DwmAccentColor      = if ($dwm -and $null -ne $dwm.AccentColor) { [uint32]$dwm.AccentColor } else { $null }
        DwmAccentInactive   = if ($dwm -and $null -ne $dwm.AccentColorInactive) { [uint32]$dwm.AccentColorInactive } else { $null }
        DwmColorization     = if ($dwm -and $null -ne $dwm.ColorizationColor) { [uint32]$dwm.ColorizationColor } else { $null }
        DwmColorPrevalence  = if ($dwm -and $null -ne $dwm.ColorPrevalence) { [int]$dwm.ColorPrevalence } else { 0 }
        AccentPaletteB64    = if ($acc -and $acc.AccentPalette) { [Convert]::ToBase64String([byte[]]$acc.AccentPalette) } else { $null }
        HilightRGB          = if ($cols) { [string]$cols.Hilight } else { '0 120 215' }
        HotTrackRGB         = if ($cols) { [string]$cols.HotTrackingColor } else { '0 102 204' }
        ShellIcon3          = if ($shellIcons -and $shellIcons.PSObject.Properties['3']) { [string]$shellIcons.'3' } else { $null }
        ShellIcon4          = if ($shellIcons -and $shellIcons.PSObject.Properties['4']) { [string]$shellIcons.'4' } else { $null }
        CursorSchemeName    = if ($curReg -and $curReg.PSObject.Properties['(default)']) { [string]$curReg.'(default)' } else { '' }
        Cursors             = $savedCursors
        SoundScheme         = if ($sndScheme) { [string]$sndScheme } else { '.Default' }
        Icons               = @{
            ThisPC       = $pcIcon
            UserFolder   = $usrIcon
            RecycleEmpty = if ($rbKey) { $rbKey.empty } else { $null }
            RecycleFull  = if ($rbKey) { $rbKey.full } else { $null }
        }
    }
    $state | ConvertTo-Json -Depth 5 | Set-Content -Path $BackupFile -Encoding UTF8

    # Backup Terminal, VS Code, Browser Preferences & Special Folder desktop.ini files once
    $wt = Get-WindowsTerminalSettingsPath
    if ($wt) { Copy-Item $wt (Join-Path $BackupDir 'wt-settings.json.bak') -Force -ErrorAction SilentlyContinue }
    $vsc = Join-Path $env:APPDATA 'Code\User\settings.json'
    if (Test-Path $vsc) { Copy-Item $vsc (Join-Path $BackupDir 'vscode-settings.json.bak') -Force -ErrorAction SilentlyContinue }
    foreach ($bp in (Get-BrowserPrefFiles)) {
        Copy-Item $bp.Path (Join-Path $BackupDir "browser-$($bp.Name)-Preferences.bak") -Force -ErrorAction SilentlyContinue
    }
    Write-Log "Backup penuh tampilan asli Windows tersimpan aman di $BackupDir"
}

function Set-PixelHavenWallpaper {
    param([hashtable]$Cfg)
    $wallPath = Join-Path $InstallRoot "wallpapers\$($Cfg.WallpaperFile)"
    if (Test-Path $wallPath) {
        Set-ItemProperty -Path 'HKCU:\Control Panel\Desktop' -Name 'WallpaperStyle' -Value '10' -ErrorAction SilentlyContinue
        Set-ItemProperty -Path 'HKCU:\Control Panel\Desktop' -Name 'TileWallpaper' -Value '0' -ErrorAction SilentlyContinue
        Set-ItemProperty -Path 'HKCU:\Control Panel\Desktop' -Name 'Wallpaper' -Value $wallPath -ErrorAction SilentlyContinue
        [PixelHavenWin32]::SetWallpaper($wallPath)
        Write-Log "Desktop wallpaper applied: $($Cfg.DisplayName)"
    }

    $picDir = Join-Path ([Environment]::GetFolderPath('MyPictures')) 'PixelHaven'
    New-Item -ItemType Directory -Force -Path $picDir | Out-Null
    Copy-Item -Path (Join-Path $InstallRoot 'wallpapers\*.png') -Destination $picDir -Force -ErrorAction SilentlyContinue

    # Non-admin WinRT Lock Screen apply
    $lockPath = Join-Path $InstallRoot 'wallpapers\pixelhaven-lockscreen.png'
    if (Test-Path $lockPath) {
        try {
            Add-Type -AssemblyName System.Runtime.WindowsRuntime -ErrorAction Stop
            $null = [Windows.Storage.StorageFile, Windows.Storage, ContentType = WindowsRuntime]
            $null = [Windows.System.UserProfile.LockScreen, Windows.System.UserProfile, ContentType = WindowsRuntime]
            $asTaskG = ([System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object { $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1' })[0]
            $asTaskA = ([System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object { $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncAction' })[0]
            $t1 = $asTaskG.MakeGenericMethod([Windows.Storage.StorageFile]).Invoke($null, @([Windows.Storage.StorageFile]::GetFileFromPathAsync($lockPath)))
            $t1.Wait(4000) | Out-Null
            if ($t1.IsCompleted -and $t1.Result) {
                $t2 = $asTaskA.Invoke($null, @([Windows.System.UserProfile.LockScreen]::SetImageFileAsync($t1.Result)))
                $t2.Wait(4000) | Out-Null
                Write-Log "Lock Screen wallpaper applied!"
            }
        } catch {}
    }
}

function Set-PixelHavenColorsAndTaskbar {
    param([hashtable]$Cfg)
    $persPath   = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize'
    $dwmPath    = 'HKCU:\Software\Microsoft\Windows\DWM'
    $accentPath = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Accent'
    $colorsPath = 'HKCU:\Control Panel\Colors'
    Ensure-RegPath $persPath; Ensure-RegPath $dwmPath; Ensure-RegPath $accentPath; Ensure-RegPath $colorsPath

    # Dark Mode + Frosted Transparency + Dedicated Taskbar & Start Menu Theme Color!
    Set-ItemProperty -Path $persPath -Name 'AppsUseLightTheme'    -Value 0 -Type DWord -ErrorAction SilentlyContinue
    Set-ItemProperty -Path $persPath -Name 'SystemUsesLightTheme' -Value 0 -Type DWord -ErrorAction SilentlyContinue
    Set-ItemProperty -Path $persPath -Name 'EnableTransparency'   -Value 1 -Type DWord -ErrorAction SilentlyContinue
    Set-ItemProperty -Path $persPath -Name 'ColorPrevalence'      -Value 1 -Type DWord -ErrorAction SilentlyContinue

    # Active & Inactive File Explorer / Window Header Colors!
    $accentDword   = [BitConverter]::ToInt32([BitConverter]::GetBytes([uint32]$Cfg.AccentABGR), 0)
    $inactiveDword = [BitConverter]::ToInt32([BitConverter]::GetBytes([uint32]$Cfg.InactiveABGR), 0)
    $startDword    = [BitConverter]::ToInt32([BitConverter]::GetBytes([uint32]$Cfg.StartMenuABGR), 0)
    $colorDword    = [BitConverter]::ToInt32([BitConverter]::GetBytes([uint32]$Cfg.Colorization), 0)

    Set-ItemProperty -Path $dwmPath -Name 'AccentColor'              -Value $accentDword   -Type DWord -ErrorAction SilentlyContinue
    Set-ItemProperty -Path $dwmPath -Name 'AccentColorInactive'      -Value $inactiveDword -Type DWord -ErrorAction SilentlyContinue
    Set-ItemProperty -Path $dwmPath -Name 'ColorizationColor'        -Value $colorDword    -Type DWord -ErrorAction SilentlyContinue
    Set-ItemProperty -Path $dwmPath -Name 'ColorizationAfterglow'    -Value $colorDword    -Type DWord -ErrorAction SilentlyContinue
    Set-ItemProperty -Path $dwmPath -Name 'ColorPrevalence'          -Value 1              -Type DWord -ErrorAction SilentlyContinue
    Set-ItemProperty -Path $dwmPath -Name 'EnableWindowColorization' -Value 1              -Type DWord -ErrorAction SilentlyContinue

    # Full 32-byte Explorer AccentPalette (colors Explorer headers, tabs, hover, Start, Taskbar!)
    $palBytes = New-AccentPaletteBytes -HexColors $Cfg.PaletteHex
    Set-ItemProperty -Path $accentPath -Name 'AccentPalette'   -Value $palBytes    -Type Binary -ErrorAction SilentlyContinue
    Set-ItemProperty -Path $accentPath -Name 'AccentColorMenu' -Value $accentDword -Type DWord  -ErrorAction SilentlyContinue
    Set-ItemProperty -Path $accentPath -Name 'StartColorMenu'  -Value $startDword  -Type DWord  -ErrorAction SilentlyContinue

    # File Explorer Selection Highlight Colors
    Set-ItemProperty -Path $colorsPath -Name 'Hilight'          -Value $Cfg.HilightRGB  -ErrorAction SilentlyContinue
    Set-ItemProperty -Path $colorsPath -Name 'HotTrackingColor' -Value $Cfg.HotTrackRGB -ErrorAction SilentlyContinue
    Set-ItemProperty -Path $colorsPath -Name 'MenuHilight'      -Value $Cfg.HilightRGB  -ErrorAction SilentlyContinue

    # Sync TranslucentTB config if installed
    $ttbDirs = Get-ChildItem "$env:LOCALAPPDATA\Packages\*TranslucentTB*\RoamingState" -ErrorAction SilentlyContinue
    $srcCfg = Join-Path $InstallRoot 'apps\translucenttb\config.json'
    if ($ttbDirs -and (Test-Path $srcCfg)) {
        $json = (Get-Content -Path $srcCfg -Raw) -replace '#161626', $Cfg.TaskbarTint
        foreach ($d in $ttbDirs) { Set-Content -Path (Join-Path $d.FullName 'config.json') -Value $json -Encoding UTF8 -ErrorAction SilentlyContinue }
    }

    [PixelHavenWin32]::BroadcastThemeChange()
    Write-Log "Header File Explorer (aktif & nonaktif), warna aksen, dan tema Taskbar ($($Cfg.AccentHex)) aktif!"
}

function Set-FolderDesktopIni {
    param([string]$FolderPath, [string]$IconFile)
    if (-not (Test-Path $FolderPath) -or -not (Test-Path $IconFile)) { return }
    try {
        $iniPath = Join-Path $FolderPath 'desktop.ini'
        $bakName = 'ini-' + (($FolderPath -replace '[^a-zA-Z0-9]', '_') + '.bak')
        $bakPath = Join-Path $BackupDir $bakName
        if ((Test-Path $iniPath) -and (-not (Test-Path $bakPath))) {
            Copy-Item -Path $iniPath -Destination $bakPath -Force -ErrorAction SilentlyContinue
        }
        if (Test-Path $iniPath) {
            $fi = Get-Item $iniPath -Force
            $fi.Attributes = 'Normal'
        }
        $lines = @()
        if (Test-Path $iniPath) {
            $lines = @(Get-Content -Path $iniPath -ErrorAction SilentlyContinue | Where-Object { $_ -notmatch '^\s*(IconResource|IconFile|IconIndex)=' })
        }
        if (-not ($lines -match '^\s*\[.ShellClassInfo\]')) {
            $lines = @('[.ShellClassInfo]') + $lines
        }
        $outLines = New-Object System.Collections.ArrayList
        $inserted = $false
        foreach ($ln in $lines) {
            [void]$outLines.Add($ln)
            if ((-not $inserted) -and ($ln -match '^\s*\[.ShellClassInfo\]')) {
                [void]$outLines.Add("IconResource=$IconFile,0")
                $inserted = $true
            }
        }
        Set-Content -Path $iniPath -Value ($outLines -join "`r`n") -Encoding Unicode
        $fi2 = Get-Item $iniPath -Force
        $fi2.Attributes = 'Hidden, System'
        $dirItem = Get-Item $FolderPath -Force
        $dirItem.Attributes = ($dirItem.Attributes -bor [System.IO.FileAttributes]::ReadOnly)
    } catch {}
}

function Set-PixelHavenFoldersAndIcons {
    param([hashtable]$Cfg)
    $iDir = Join-Path $InstallRoot 'icons'

    # 1. GLOBAL WINDOWS FOLDER SHAPES (transforms EVERY standard folder in File Explorer!)
    $shellIconsKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Shell Icons'
    Ensure-RegPath $shellIconsKey
    $closedIco = Join-Path $iDir $Cfg.FolderClosed
    $openIco   = Join-Path $iDir $Cfg.FolderOpen
    if (Test-Path $closedIco) { Set-ItemProperty -Path $shellIconsKey -Name '3' -Value "$closedIco,0" -ErrorAction SilentlyContinue }
    if (Test-Path $openIco)   { Set-ItemProperty -Path $shellIconsKey -Name '4' -Value "$openIco,0"   -ErrorAction SilentlyContinue }

    # 2. Desktop System Icons (This PC CRT, User Folder, Treasure Chest Recycle Bin)
    $clsidBase = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\CLSID'
    Ensure-RegPath "$clsidBase\{20D04FE0-3AEA-1069-A2D8-08002B30309D}\DefaultIcon"
    Set-ItemProperty -Path "$clsidBase\{20D04FE0-3AEA-1069-A2D8-08002B30309D}\DefaultIcon" -Name '(default)' -Value (Join-Path $iDir 'this-pc.ico') -ErrorAction SilentlyContinue

    Ensure-RegPath "$clsidBase\{59031A47-3F72-44A7-89C5-5595FE6B30EE}\DefaultIcon"
    Set-ItemProperty -Path "$clsidBase\{59031A47-3F72-44A7-89C5-5595FE6B30EE}\DefaultIcon" -Name '(default)' -Value (Join-Path $iDir 'user-folder.ico') -ErrorAction SilentlyContinue

    $rbKey = "$clsidBase\{645FF040-5081-101B-9F08-00AA002F954E}\DefaultIcon"
    Ensure-RegPath $rbKey
    Set-ItemProperty -Path $rbKey -Name '(default)' -Value (Join-Path $iDir 'recycle-empty.ico') -ErrorAction SilentlyContinue
    Set-ItemProperty -Path $rbKey -Name 'empty'     -Value (Join-Path $iDir 'recycle-empty.ico') -ErrorAction SilentlyContinue
    Set-ItemProperty -Path $rbKey -Name 'full'      -Value (Join-Path $iDir 'recycle-full.ico')  -ErrorAction SilentlyContinue

    # 3. Everyday Special Folders custom retro pixel shapes!
    $downloads = Join-Path $env:USERPROFILE 'Downloads'
    $specialMap = @{
        ([Environment]::GetFolderPath('MyDocuments')) = (Join-Path $iDir 'folder-documents.ico')
        $downloads                                    = (Join-Path $iDir 'folder-downloads.ico')
        ([Environment]::GetFolderPath('MyPictures'))  = (Join-Path $iDir 'folder-pictures.ico')
        ([Environment]::GetFolderPath('MyMusic'))     = (Join-Path $iDir 'folder-music.ico')
        ([Environment]::GetFolderPath('MyVideos'))    = (Join-Path $iDir 'folder-videos.ico')
    }
    foreach ($fp in $specialMap.Keys) {
        Set-FolderDesktopIni -FolderPath $fp -IconFile $specialMap[$fp]
    }

    # Refresh Windows Shell Icon Cache immediately!
    try { Start-Process 'ie4uinit.exe' -ArgumentList '-show' -WindowStyle Hidden -ErrorAction SilentlyContinue } catch {}
    [PixelHavenWin32]::BroadcastThemeChange()
    Write-Log "Global folder shapes & everyday special folder icons updated!"
}

function Set-PixelHavenCursors {
    $cDir = Join-Path $InstallRoot 'cursors'
    $curPath = 'HKCU:\Control Panel\Cursors'
    $schemesPath = 'HKCU:\Control Panel\Cursors\Schemes'
    Ensure-RegPath $curPath; Ensure-RegPath $schemesPath
    $map = [ordered]@{
        'Arrow'='Arrow.cur'; 'Help'='Help.cur'; 'AppStarting'='AppStarting.ani'; 'Wait'='Wait.ani';
        'Crosshair'='Cross.cur'; 'IBeam'='IBeam.cur'; 'NWPen'='NWPen.cur'; 'No'='No.cur';
        'SizeNS'='SizeNS.cur'; 'SizeWE'='SizeWE.cur'; 'SizeNWSE'='SizeNWSE.cur'; 'SizeNESW'='SizeNESW.cur';
        'SizeAll'='SizeAll.cur'; 'UpArrow'='UpArrow.cur'; 'Hand'='Hand.cur'
    }
    $vals = @()
    foreach ($k in $map.Keys) {
        $fp = Join-Path $cDir $map[$k]
        if (Test-Path $fp) { Set-ItemProperty -Path $curPath -Name $k -Value $fp -ErrorAction SilentlyContinue; $vals += $fp }
    }
    Set-ItemProperty -Path $curPath -Name '(default)' -Value 'PixelHaven Retro Pixel' -ErrorAction SilentlyContinue
    Set-ItemProperty -Path $curPath -Name 'Scheme Source' -Value 1 -Type DWord -ErrorAction SilentlyContinue
    Set-ItemProperty -Path $schemesPath -Name 'PixelHaven Retro Pixel' -Value ($vals -join ',') -ErrorAction SilentlyContinue
    [PixelHavenWin32]::ReloadCursors()
    Write-Log "15 Kursor Retro Pixel (+ animasi .ani) aktif!"
}

function Set-PixelHavenSounds {
    $sDir = Join-Path $InstallRoot 'sounds'
    $schemeId = 'PixelHavenRetro'
    Ensure-RegPath "HKCU:\AppEvents\Schemes\Names\$schemeId"
    Set-ItemProperty -Path "HKCU:\AppEvents\Schemes\Names\$schemeId" -Name '(default)' -Value 'PixelHaven Retro 16-Bit' -ErrorAction SilentlyContinue
    Set-ItemProperty -Path 'HKCU:\AppEvents\Schemes' -Name '(default)' -Value $schemeId -ErrorAction SilentlyContinue

    $events = @{
        'SystemNotification'='notify.wav'; 'Notification.Default'='notify.wav';
        'DeviceConnect'='device-connect.wav'; 'DeviceDisconnect'='device-disconnect.wav';
        'SystemExclamation'='exclamation.wav'; 'SystemAsterisk'='exclamation.wav';
        'SystemHand'='critical.wav'; 'WindowsLogon'='startup.wav'; 'MenuCommand'='menu-blip.wav'
    }
    foreach ($ev in $events.Keys) {
        $wav = Join-Path $sDir $events[$ev]
        if (Test-Path $wav) {
            foreach ($sub in @('.Current', $schemeId)) {
                $p = "HKCU:\AppEvents\Schemes\Apps\.Default\$ev\$sub"
                Ensure-RegPath $p
                Set-ItemProperty -Path $p -Name '(default)' -Value $wav -ErrorAction SilentlyContinue
            }
        }
    }
    $recWav = Join-Path $sDir 'recycle.wav'
    if (Test-Path $recWav) {
        foreach ($sub in @('.Current', $schemeId)) {
            $p = "HKCU:\AppEvents\Schemes\Apps\Explorer\EmptyRecycleBin\$sub"
            Ensure-RegPath $p
            Set-ItemProperty -Path $p -Name '(default)' -Value $recWav -ErrorAction SilentlyContinue
        }
    }
    Write-Log "Skema suara 16-bit SNES/GBA santai aktif!"
}

function Set-PixelHavenBrowser {
    param([hashtable]$Cfg)
    # 1. Sync active preset into BOTH extension & standalone startpage preset-config.js
    $jsContent = "// Auto-synced by PixelHaven`r`nwindow.PIXELHAVEN_DEFAULT_PRESET = '$($Cfg.ShortKey)';`r`nwindow.PIXELHAVEN_OWNER = 'PLAYER 1';`r`nwindow.PIXELHAVEN_LANG = 'en';`r`n"
    foreach ($cfgPath in @(
        (Join-Path $InstallRoot 'apps\browser\PixelHaven-StartPage-Extension\preset-config.js'),
        (Join-Path $InstallRoot 'startpage\preset-config.js'),
        (Join-Path $SourceRoot  'apps\browser\PixelHaven-StartPage-Extension\preset-config.js'),
        (Join-Path $SourceRoot  'startpage\preset-config.js')
    )) {
        if (Test-Path (Split-Path $cfgPath)) { Set-Content -Path $cfgPath -Value $jsContent -Encoding UTF8 -ErrorAction SilentlyContinue }
    }

    # 2. Set Permanent Startup Page & Homepage on Chrome, Edge, and Brave!
    $startPagePath = Join-Path $InstallRoot 'startpage\startpage.html'
    $startUri = ([System.Uri]$startPagePath).AbsoluteUri
    $updatedBrowsers = @()

    foreach ($bp in (Get-BrowserPrefFiles)) {
        try {
            $raw = Get-Content -Path $bp.Path -Raw -Encoding UTF8
            $obj = $raw | ConvertFrom-Json
            if (-not $obj) { continue }

            foreach ($prop in @(
                @('homepage', $startUri),
                @('homepage_is_newtabpage', $false)
            )) {
                if ($obj.PSObject.Properties[$prop[0]]) { $obj.($prop[0]) = $prop[1] }
                else { $obj | Add-Member -MemberType NoteProperty -Name $prop[0] -Value $prop[1] }
            }

            if (-not $obj.PSObject.Properties['session']) {
                $obj | Add-Member -MemberType NoteProperty -Name 'session' -Value ([PSCustomObject]@{})
            }
            if ($obj.session.PSObject.Properties['restore_on_startup']) { $obj.session.restore_on_startup = 4 }
            else { $obj.session | Add-Member -MemberType NoteProperty -Name 'restore_on_startup' -Value 4 }
            if ($obj.session.PSObject.Properties['startup_urls']) { $obj.session.startup_urls = @($startUri) }
            else { $obj.session | Add-Member -MemberType NoteProperty -Name 'startup_urls' -Value @($startUri) }

            $obj | ConvertTo-Json -Depth 20 -Compress | Set-Content -Path $bp.Path -Encoding UTF8
            $updatedBrowsers += $bp.Name
        } catch {}
    }

    if ($updatedBrowsers.Count -gt 0) {
        Write-Log "Start Page permanen diatur sebagai Startup & Homepage di: $($updatedBrowsers -join ', ')!"
    } else {
        Write-Log "Start Page Extension & Header Theme browser disinkronkan ke $($Cfg.DisplayName)!"
    }
}

function Set-PixelHavenTerminal {
    param([hashtable]$Cfg)
    $wtSettings = Get-WindowsTerminalSettingsPath
    if (-not $wtSettings) { return }
    try {
        $raw = Get-Content -Path $wtSettings -Raw -Encoding UTF8
        $wtObj = ([regex]::Replace($raw, '(?m)^\s*//.*$', '')) | ConvertFrom-Json
        $newSchemes = (Get-Content -Path (Join-Path $InstallRoot 'apps\terminal\pixelhaven-schemes.json') -Raw -Encoding UTF8 | ConvertFrom-Json).schemes
        if (-not $wtObj.PSObject.Properties['schemes']) { $wtObj | Add-Member -MemberType NoteProperty -Name 'schemes' -Value @() }
        $wtObj.schemes = @(@($wtObj.schemes | Where-Object { $_.name -notlike 'PixelHaven - *' }) + $newSchemes)
        if (-not $wtObj.PSObject.Properties['profiles']) { $wtObj | Add-Member -MemberType NoteProperty -Name 'profiles' -Value ([PSCustomObject]@{}) }
        if (-not $wtObj.profiles.PSObject.Properties['defaults']) { $wtObj.profiles | Add-Member -MemberType NoteProperty -Name 'defaults' -Value ([PSCustomObject]@{}) }
        $defs = $wtObj.profiles.defaults
        foreach ($prop in @(@('colorScheme', $Cfg.TerminalScheme), @('useAcrylic', $true), @('opacity', 92), @('cursorShape', 'filledBox'))) {
            if ($defs.PSObject.Properties[$prop[0]]) { $defs.($prop[0]) = $prop[1] }
            else { $defs | Add-Member -MemberType NoteProperty -Name $prop[0] -Value $prop[1] }
        }
        $wtObj | ConvertTo-Json -Depth 15 | Set-Content -Path $wtSettings -Encoding UTF8
        Write-Log "Windows Terminal diperbarui ke '$($Cfg.TerminalScheme)'."
    } catch {}
}

function Set-PixelHavenVSCode {
    param([hashtable]$Cfg)
    $extSrc = Join-Path $InstallRoot 'apps\vscode\pixelhaven-vscode-theme'
    $extDst = Join-Path $env:USERPROFILE '.vscode\extensions\pixelhaven.pixelhaven-retro-anime-theme-2.0.0'
    if (Test-Path $extSrc) {
        New-Item -ItemType Directory -Force -Path $extDst | Out-Null
        Copy-Item -Path (Join-Path $extSrc '*') -Destination $extDst -Recurse -Force -ErrorAction SilentlyContinue
    }
    $vscDir = Join-Path $env:APPDATA 'Code\User'
    $vscSettings = Join-Path $vscDir 'settings.json'
    if (Test-Path $vscDir) {
        try {
            $obj = if (Test-Path $vscSettings) {
                $t = Get-Content $vscSettings -Raw -Encoding UTF8
                if ($t.Trim()) { $t | ConvertFrom-Json } else { [PSCustomObject]@{} }
            } else { [PSCustomObject]@{} }
            if ($obj.PSObject.Properties['workbench.colorTheme']) { $obj.'workbench.colorTheme' = $Cfg.VSCodeTheme }
            else { $obj | Add-Member -MemberType NoteProperty -Name 'workbench.colorTheme' -Value $Cfg.VSCodeTheme }
            $obj | ConvertTo-Json -Depth 10 | Set-Content -Path $vscSettings -Encoding UTF8
            Write-Log "VS Code aktif diatur ke '$($Cfg.VSCodeTheme)'."
        } catch {}
    }
}

function Create-ShortcutFile {
    param([string]$ShortcutPath, [string]$TargetPath, [string]$Arguments = '', [string]$IconPath = '', [string]$Description = '')
    try {
        $shell = New-Object -ComObject WScript.Shell
        $sc = $shell.CreateShortcut($ShortcutPath)
        $sc.TargetPath = $TargetPath
        if ($Arguments) { $sc.Arguments = $Arguments }
        if ($IconPath -and (Test-Path $IconPath)) { $sc.IconLocation = $IconPath }
        if ($Description) { $sc.Description = $Description }
        $sc.WorkingDirectory = $InstallRoot
        $sc.Save()
    } catch {}
}

function Set-ShortcutsAndAutostart {
    param([bool]$Autostart, [bool]$MakeDesktop)
    $appExe = Join-Path $InstallRoot 'PixelHaven.exe'
    $hubIco = Join-Path $InstallRoot 'icons\pixelhaven-hub.ico'
    $startupLnk = Join-Path ([Environment]::GetFolderPath('Startup')) 'PixelHaven-HUD.lnk'

    if ($Autostart -and (Test-Path $appExe)) {
        Create-ShortcutFile -ShortcutPath $startupLnk -TargetPath $appExe -Arguments '--hud' -IconPath $hubIco -Description 'PixelHaven RPG HUD & Taskbar Theme'
    } elseif (Test-Path $startupLnk) {
        Remove-Item $startupLnk -Force -ErrorAction SilentlyContinue
    }

    if ($MakeDesktop -and (Test-Path $appExe)) {
        $desktop = [Environment]::GetFolderPath('Desktop')
        Create-ShortcutFile -ShortcutPath (Join-Path $desktop 'PixelHaven.lnk') -TargetPath $appExe -IconPath $hubIco -Description 'PixelHaven — Retro Anime Windows Theme'
    }
}

function Install-TranslucentTBAddon {
    param([hashtable]$Cfg)
    $winget = Get-Command winget -ErrorAction SilentlyContinue
    if ($winget) { & winget install --id 9PF4KZ2VN4W9 --source msstore --accept-package-agreements --accept-source-agreements --silent 2>&1 | Out-Null }
    $ttbDirs = Get-ChildItem "$env:LOCALAPPDATA\Packages\*TranslucentTB*\RoamingState" -ErrorAction SilentlyContinue
    $srcCfg = Join-Path $InstallRoot 'apps\translucenttb\config.json'
    if ($ttbDirs -and (Test-Path $srcCfg)) {
        $json = (Get-Content -Path $srcCfg -Raw) -replace '#161626', $Cfg.TaskbarTint
        foreach ($d in $ttbDirs) { Set-Content -Path (Join-Path $d.FullName 'config.json') -Value $json -Encoding UTF8 }
    }
    Start-Process 'TranslucentTB.exe' -ErrorAction SilentlyContinue
    Write-Log "TranslucentTB (Taskbar Kaca Acrylic) terpasang!"
}

function Install-RainmeterAddon {
    param([hashtable]$Cfg)
    $rmExe = @('C:\Program Files\Rainmeter\Rainmeter.exe', "$env:LOCALAPPDATA\Programs\Rainmeter\Rainmeter.exe") | Where-Object { Test-Path $_ } | Select-Object -First 1
    if (-not $rmExe) {
        $winget = Get-Command winget -ErrorAction SilentlyContinue
        if ($winget) { & winget install --id Rainmeter.Rainmeter --accept-package-agreements --accept-source-agreements --silent 2>&1 | Out-Null; Start-Sleep -Seconds 2 }
        $rmExe = @('C:\Program Files\Rainmeter\Rainmeter.exe', "$env:LOCALAPPDATA\Programs\Rainmeter\Rainmeter.exe") | Where-Object { Test-Path $_ } | Select-Object -First 1
    }
    $docsRm = Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'Rainmeter\Skins\PixelHaven'
    $srcSkins = Join-Path $InstallRoot 'apps\rainmeter\PixelHaven'
    if (Test-Path $srcSkins) {
        New-Item -ItemType Directory -Force -Path $docsRm | Out-Null
        Copy-Item -Path (Join-Path $srcSkins '*') -Destination $docsRm -Recurse -Force -ErrorAction SilentlyContinue
        $varsFile = Join-Path $docsRm '@Resources\Variables.inc'
        if (Test-Path $varsFile) {
            $v = (Get-Content $varsFile -Raw) -replace '(?m)^ActiveTheme=.*$', "ActiveTheme=$($Cfg.RainmeterInc)"
            $v = $v -replace '(?m)^StartPagePath=.*$', "StartPagePath=$(Join-Path $InstallRoot 'startpage\startpage.html')"
            $v = $v -replace '(?m)^HubExePath=.*$', "HubExePath=$(Join-Path $InstallRoot 'PixelHaven.exe')"
            Set-Content -Path $varsFile -Value $v -Encoding UTF8
        }
    }
    if ($rmExe) {
        Start-Process $rmExe; Start-Sleep -Seconds 2
        & $rmExe '!ActivateConfig' 'PixelHaven\RetroClock' 'RetroClock.ini'
        & $rmExe '!ActivateConfig' 'PixelHaven\RPG-StatusHUD' 'RPG-StatusHUD.ini'
        & $rmExe '!ActivateConfig' 'PixelHaven\QuickDock' 'QuickDock.ini'
    }
    Write-Log "PixelHaven Rainmeter skins ready!"
}

function Restore-OriginalWindows {
    Write-Log "Mengembalikan seluruh tampilan Windows ke pengaturan asli..."
    $startupLnk = Join-Path ([Environment]::GetFolderPath('Startup')) 'PixelHaven-HUD.lnk'
    if (Test-Path $startupLnk) { Remove-Item $startupLnk -Force -ErrorAction SilentlyContinue }

    # Restore Special Folder desktop.ini files
    $downloads = Join-Path $env:USERPROFILE 'Downloads'
    foreach ($fp in @(([Environment]::GetFolderPath('MyDocuments')), $downloads, ([Environment]::GetFolderPath('MyPictures')), ([Environment]::GetFolderPath('MyMusic')), ([Environment]::GetFolderPath('MyVideos')))) {
        if (-not (Test-Path $fp)) { continue }
        $iniPath = Join-Path $fp 'desktop.ini'
        $bakPath = Join-Path $BackupDir ('ini-' + (($fp -replace '[^a-zA-Z0-9]', '_') + '.bak'))
        try {
            if (Test-Path $iniPath) { (Get-Item $iniPath -Force).Attributes = 'Normal' }
            if (Test-Path $bakPath) {
                Copy-Item $bakPath $iniPath -Force
                (Get-Item $iniPath -Force).Attributes = 'Hidden, System'
            } elseif (Test-Path $iniPath) {
                $clean = @(Get-Content $iniPath -ErrorAction SilentlyContinue | Where-Object { $_ -notlike '*PixelHaven*' })
                Set-Content $iniPath ($clean -join "`r`n") -Encoding Unicode
                (Get-Item $iniPath -Force).Attributes = 'Hidden, System'
            }
        } catch {}
    }

    if (Test-Path $BackupFile) {
        $b = Get-Content -Path $BackupFile -Raw -Encoding UTF8 | ConvertFrom-Json
        if ($b.Wallpaper -and (Test-Path $b.Wallpaper)) {
            Set-ItemProperty -Path 'HKCU:\Control Panel\Desktop' -Name 'WallpaperStyle' -Value $b.WallpaperStyle -ErrorAction SilentlyContinue
            [PixelHavenWin32]::SetWallpaper($b.Wallpaper)
        }
        $persPath = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize'
        $dwmPath  = 'HKCU:\Software\Microsoft\Windows\DWM'
        $accPath  = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Accent'
        Set-ItemProperty -Path $persPath -Name 'AppsUseLightTheme'    -Value ([int]$b.AppsUseLightTheme)    -Type DWord -ErrorAction SilentlyContinue
        Set-ItemProperty -Path $persPath -Name 'SystemUsesLightTheme' -Value ([int]$b.SystemUsesLightTheme) -Type DWord -ErrorAction SilentlyContinue
        Set-ItemProperty -Path $persPath -Name 'EnableTransparency'   -Value ([int]$b.EnableTransparency)   -Type DWord -ErrorAction SilentlyContinue
        Set-ItemProperty -Path $persPath -Name 'ColorPrevalence'      -Value ([int]$b.PersColorPrevalence)  -Type DWord -ErrorAction SilentlyContinue
        Set-ItemProperty -Path $dwmPath  -Name 'ColorPrevalence'      -Value ([int]$b.DwmColorPrevalence)   -Type DWord -ErrorAction SilentlyContinue
        if ($null -ne $b.DwmAccentColor) {
            Set-ItemProperty -Path $dwmPath -Name 'AccentColor' -Value ([BitConverter]::ToInt32([BitConverter]::GetBytes([uint32]$b.DwmAccentColor), 0)) -Type DWord -ErrorAction SilentlyContinue
        }
        if ($null -ne $b.DwmAccentInactive) {
            Set-ItemProperty -Path $dwmPath -Name 'AccentColorInactive' -Value ([BitConverter]::ToInt32([BitConverter]::GetBytes([uint32]$b.DwmAccentInactive), 0)) -Type DWord -ErrorAction SilentlyContinue
        } else { Remove-ItemProperty -Path $dwmPath -Name 'AccentColorInactive' -ErrorAction SilentlyContinue }
        if ($null -ne $b.DwmColorization) {
            Set-ItemProperty -Path $dwmPath -Name 'ColorizationColor' -Value ([BitConverter]::ToInt32([BitConverter]::GetBytes([uint32]$b.DwmColorization), 0)) -Type DWord -ErrorAction SilentlyContinue
        }
        if ($b.AccentPaletteB64) {
            Set-ItemProperty -Path $accPath -Name 'AccentPalette' -Value ([Convert]::FromBase64String($b.AccentPaletteB64)) -Type Binary -ErrorAction SilentlyContinue
        }
        Set-ItemProperty -Path 'HKCU:\Control Panel\Colors' -Name 'Hilight'          -Value ([string]$b.HilightRGB)  -ErrorAction SilentlyContinue
        Set-ItemProperty -Path 'HKCU:\Control Panel\Colors' -Name 'HotTrackingColor' -Value ([string]$b.HotTrackRGB) -ErrorAction SilentlyContinue

        # Restore Global Shell Folder Icons
        $siKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Shell Icons'
        if (Test-Path $siKey) {
            if ($b.ShellIcon3) { Set-ItemProperty $siKey '3' $b.ShellIcon3 } else { Remove-ItemProperty $siKey '3' -ErrorAction SilentlyContinue }
            if ($b.ShellIcon4) { Set-ItemProperty $siKey '4' $b.ShellIcon4 } else { Remove-ItemProperty $siKey '4' -ErrorAction SilentlyContinue }
        }

        # Restore Cursors, Sounds, CLSID Icons
        $curPath = 'HKCU:\Control Panel\Cursors'
        if ($b.Cursors) { foreach ($p in $b.Cursors.PSObject.Properties) { Set-ItemProperty -Path $curPath -Name $p.Name -Value ([string]$p.Value) -ErrorAction SilentlyContinue } }
        Set-ItemProperty -Path $curPath -Name '(default)' -Value ([string]$b.CursorSchemeName) -ErrorAction SilentlyContinue
        [PixelHavenWin32]::ReloadCursors()

        $origScheme = if ($b.SoundScheme) { [string]$b.SoundScheme } else { '.Default' }
        Set-ItemProperty -Path 'HKCU:\AppEvents\Schemes' -Name '(default)' -Value $origScheme -ErrorAction SilentlyContinue
        foreach ($ev in @('SystemNotification','Notification.Default','DeviceConnect','DeviceDisconnect','SystemExclamation','SystemAsterisk','SystemHand','WindowsLogon','MenuCommand')) {
            $origWav = (Get-ItemProperty "HKCU:\AppEvents\Schemes\Apps\.Default\$ev\$origScheme" -ErrorAction SilentlyContinue).'(default)'
            $curEv = "HKCU:\AppEvents\Schemes\Apps\.Default\$ev\.Current"
            if (Test-Path $curEv) { Set-ItemProperty -Path $curEv -Name '(default)' -Value ([string]$origWav) -ErrorAction SilentlyContinue }
        }

        $clsidBase = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\CLSID'
        foreach ($pair in @(
            @("$clsidBase\{20D04FE0-3AEA-1069-A2D8-08002B30309D}\DefaultIcon", $b.Icons.ThisPC),
            @("$clsidBase\{59031A47-3F72-44A7-89C5-5595FE6B30EE}\DefaultIcon", $b.Icons.UserFolder)
        )) {
            if ($pair[1]) { Set-ItemProperty -Path $pair[0] -Name '(default)' -Value $pair[1] -ErrorAction SilentlyContinue }
            else { Remove-Item $pair[0] -Recurse -Force -ErrorAction SilentlyContinue }
        }
        $rbKey = "$clsidBase\{645FF040-5081-101B-9F08-00AA002F954E}\DefaultIcon"
        if ($b.Icons.RecycleEmpty) {
            Set-ItemProperty $rbKey '(default)' $b.Icons.RecycleEmpty -ErrorAction SilentlyContinue
            Set-ItemProperty $rbKey 'empty' $b.Icons.RecycleEmpty -ErrorAction SilentlyContinue
            Set-ItemProperty $rbKey 'full' $b.Icons.RecycleFull -ErrorAction SilentlyContinue
        } else { Remove-Item $rbKey -Recurse -Force -ErrorAction SilentlyContinue }

        # Restore Terminal, VS Code, Browser Preferences
        $wtBak = Join-Path $BackupDir 'wt-settings.json.bak'; $wtLive = Get-WindowsTerminalSettingsPath
        if ((Test-Path $wtBak) -and $wtLive) { Copy-Item $wtBak $wtLive -Force -ErrorAction SilentlyContinue }
        $vscBak = Join-Path $BackupDir 'vscode-settings.json.bak'
        if (Test-Path $vscBak) { Copy-Item $vscBak (Join-Path $env:APPDATA 'Code\User\settings.json') -Force -ErrorAction SilentlyContinue }
        foreach ($bp in (Get-BrowserPrefFiles)) {
            $bBak = Join-Path $BackupDir "browser-$($bp.Name)-Preferences.bak"
            if (Test-Path $bBak) { Copy-Item $bBak $bp.Path -Force -ErrorAction SilentlyContinue }
        }
    }

    try { Start-Process 'ie4uinit.exe' -ArgumentList '-show' -WindowStyle Hidden -ErrorAction SilentlyContinue } catch {}
    [PixelHavenWin32]::BroadcastThemeChange()
    Write-Log "SELESAI! Tampilan Windows, folder, taskbar, dan browser sudah dikembalikan ke pengaturan asli."
}

# ============================================================================
# MAIN
# ============================================================================
if ($Restore) { Restore-OriginalWindows; exit 0 }

Sync-PixelHavenAssets
Backup-OriginalState

$cfg = $Presets[$Preset]
([ordered]@{ preset = $Preset; updatedAt = (Get-Date).ToString('o') } | ConvertTo-Json) | Set-Content -Path $StateFile -Encoding UTF8

if ($ApplyAll) {
    $ApplyWallpaper = $true; $ApplyColors = $true; $ApplyFolders = $true
    $ApplyCursors = $true; $ApplySounds = $true; $ApplyBrowser = $true
    $ApplyTerminal = $true; $ApplyVSCode = $true; $EnableHudAutostart = $true; $CreateShortcuts = $true
}

if ($ApplyWallpaper) { Set-PixelHavenWallpaper -Cfg $cfg }
if ($ApplyColors)    { Set-PixelHavenColorsAndTaskbar -Cfg $cfg }
if ($ApplyFolders)   { Set-PixelHavenFoldersAndIcons -Cfg $cfg }
if ($ApplyCursors)   { Set-PixelHavenCursors }
if ($ApplySounds)    { Set-PixelHavenSounds }
if ($ApplyBrowser)   { Set-PixelHavenBrowser -Cfg $cfg }
if ($ApplyTerminal)  { Set-PixelHavenTerminal -Cfg $cfg }
if ($ApplyVSCode)    { Set-PixelHavenVSCode -Cfg $cfg }
if ($EnableHudAutostart -or $CreateShortcuts) { Set-ShortcutsAndAutostart -Autostart:$EnableHudAutostart -MakeDesktop:$CreateShortcuts }
if ($InstallTranslucentTB) { Install-TranslucentTBAddon -Cfg $cfg }
if ($InstallRainmeter)     { Install-RainmeterAddon -Cfg $cfg }

if ($RefreshExplorer) {
    try {
        Stop-Process -Name explorer -Force -ErrorAction SilentlyContinue
        Start-Sleep -Milliseconds 700
        if (-not (Get-Process explorer -ErrorAction SilentlyContinue)) { Start-Process explorer.exe }
    } catch {}
}

$chime = Join-Path $InstallRoot 'sounds\startup.wav'
if ((-not $Silent) -and (Test-Path $chime)) {
    try { (New-Object System.Media.SoundPlayer $chime).Play() } catch {}
}

Write-Log "=== PixelHaven ($($cfg.DisplayName)) applied successfully! ==="
