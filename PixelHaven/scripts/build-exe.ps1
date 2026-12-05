$ErrorActionPreference = 'Stop'
$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$AssetsRoot = Split-Path -Parent $ScriptDir
$ProjectRoot = Split-Path -Parent $AssetsRoot

$Csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$NetDir = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$WpfDir = Join-Path $NetDir 'WPF'

$SrcFile = Join-Path $AssetsRoot 'app-src\PixelHavenApp.cs'
$IconFile = Join-Path $AssetsRoot 'icons\pixelhaven-hub.ico'
$OutExe = Join-Path $ProjectRoot 'PixelHaven.exe'

& $Csc /nologo /target:winexe /optimize+ /platform:anycpu `
    "/out:$OutExe" "/win32icon:$IconFile" `
    "/reference:$WpfDir\PresentationFramework.dll" `
    "/reference:$WpfDir\PresentationCore.dll" `
    "/reference:$WpfDir\WindowsBase.dll" `
    "/reference:$NetDir\System.Xaml.dll" `
    "/reference:$NetDir\System.Windows.Forms.dll" `
    "/reference:$NetDir\System.Drawing.dll" `
    "/reference:$NetDir\System.Web.Extensions.dll" `
    "/reference:$NetDir\Microsoft.VisualBasic.dll" `
    "/reference:$NetDir\Microsoft.CSharp.dll" `
    $SrcFile

if ($LASTEXITCODE -ne 0) { throw "Compilation failed with exit code $LASTEXITCODE" }
$fi = Get-Item $OutExe
Write-Output "[OK] Built $($fi.FullName) ($($fi.Length) bytes)"
