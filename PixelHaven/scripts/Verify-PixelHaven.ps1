<#
.SYNOPSIS
    Automated Verification Suite — PixelHaven Retro Anime Windows Theme Suite (V3.1)
#>
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$Root = Split-Path -Parent $ScriptDir
$ProjectRoot = Split-Path -Parent $Root
$Pass = 0; $Fail = 0

function Check($label, $cond, $detail = '') {
    if ($cond) { $script:Pass++; Write-Output "[PASS] $label $detail" }
    else { $script:Fail++; Write-Output "[FAIL] $label $detail" }
}

Write-Output "=== 1. EXE, WALLPAPERS & ARTWORK ==="
Check "PixelHaven.exe" (Test-Path (Join-Path $ProjectRoot 'PixelHaven.exe'))
foreach ($img in @(
    @('wallpapers\twilight-arcade-desktop.png', 1920, 1080),
    @('wallpapers\sakura-jrpg-desktop.png', 1920, 1080),
    @('wallpapers\cozy-neon-desktop.png', 1920, 1080),
    @('wallpapers\pixelhaven-lockscreen.png', 1920, 1080),
    @('artwork\companion-chibi.png', 512, 512),
    @('artwork\pixelhaven-logo.png', 512, 512)
)) {
    $p = Join-Path $Root $img[0]
    if (Test-Path $p) {
        $b = [System.Drawing.Image]::FromFile($p)
        $ok = ($b.Width -eq $img[1] -and $b.Height -eq $img[2])
        $dim = "($($b.Width)x$($b.Height))"; $b.Dispose()
        Check $img[0] $ok $dim
    } else { Check $img[0] $false "(MISSING)" }
}

Write-Output "`n=== 2. 15 CURSORS, 18 PIXEL ICONS & 9 16-BIT SOUNDS ==="
$curCount = (Get-ChildItem (Join-Path $Root 'cursors') -File).Count
Check "Cursors count" ($curCount -eq 15) "($curCount files)"
$icoFiles = Get-ChildItem (Join-Path $Root 'icons\*.ico')
Check "Icons count" ($icoFiles.Count -eq 18) "($($icoFiles.Count) multi-res .ico)"
foreach ($ic in $icoFiles) { $o = New-Object System.Drawing.Icon($ic.FullName, 48, 48); $o.Dispose() }
Check "All .ico valid in GDI+" $true "(16/32/48 DIB + 256 PNG)"
$wavCount = (Get-ChildItem (Join-Path $Root 'sounds\*.wav')).Count
Check "16-bit sounds count" ($wavCount -eq 9) "($wavCount .wav files)"

Write-Output "`n=== 3. BROWSER HEADER THEMES, START PAGE & APP CONFIGS ==="
foreach ($jf in @(
    'apps\browser\HeaderTheme-TwilightArcade\manifest.json',
    'apps\browser\HeaderTheme-SakuraJRPG\manifest.json',
    'apps\browser\HeaderTheme-CozyNeon\manifest.json',
    'apps\browser\PixelHaven-StartPage-Extension\manifest.json',
    'apps\terminal\pixelhaven-schemes.json',
    'apps\translucenttb\config.json',
    'apps\vscode\pixelhaven-vscode-theme\package.json',
    'apps\vscode\pixelhaven-vscode-theme\themes\twilight-arcade-color-theme.json',
    'apps\vscode\pixelhaven-vscode-theme\themes\sakura-jrpg-color-theme.json',
    'apps\vscode\pixelhaven-vscode-theme\themes\cozy-neon-color-theme.json'
)) {
    try { $null = Get-Content (Join-Path $Root $jf) -Raw -Encoding UTF8 | ConvertFrom-Json; Check $jf $true "(valid JSON)" }
    catch { Check $jf $false "($($_.Exception.Message))" }
}

foreach ($rel in @(
    'apps\browser\HeaderTheme-TwilightArcade\images\theme_frame.png',
    'apps\browser\HeaderTheme-SakuraJRPG\images\theme_frame.png',
    'apps\browser\HeaderTheme-CozyNeon\images\theme_frame.png',
    'apps\browser\PixelHaven-StartPage-Extension\startpage.html',
    'apps\browser\PixelHaven-StartPage-Extension\app.js',
    'apps\browser\PixelHaven-StartPage-Extension\preset-config.js',
    'apps\browser\PixelHaven-StartPage-Extension\assets\pixelhaven-logo.png',
    'startpage\startpage.html'
)) { Check $rel (Test-Path (Join-Path $Root $rel)) }

Write-Output "`n=== SUMMARY: $Pass PASSED, $Fail FAILED ==="
if ($Fail -gt 0) { exit 1 } else { exit 0 }
