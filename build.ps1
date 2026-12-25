# Builds Deskside.exe, DesksideCamera.dll and the installer with the C# compiler that ships with Windows. Nothing is downloaded.
# -Beta makes a trial copy that says so in its name, for trying out before anything is published.
param([switch]$Beta)
$ErrorActionPreference = 'Stop'
$net = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$src = "$PSScriptRoot\src"
$version = [regex]::Match([IO.File]::ReadAllText("$src\Look.cs"), 'AssemblyVersion\("(\d+\.\d+\.\d+)').Groups[1].Value
if (-not $version) { throw 'No version found in Look.cs.' }
$setup = "$PSScriptRoot\dist\Deskside-Setup-$version$(if ($Beta) { '-beta' }).exe"
$stage = if ($Beta) { '/define:BETA' }
$refs = "$net\WPF\PresentationFramework.dll", "$net\WPF\PresentationCore.dll", "$net\WPF\WindowsBase.dll", "$net\System.Xaml.dll", "$net\System.Web.Extensions.dll",
        "$net\WPF\UIAutomationTypes.dll", "$net\WPF\UIAutomationProvider.dll" | ForEach-Object { "/reference:$_" }

function Invoke-Compiler($what, $options) {
    & "$net\csc.exe" /nologo /optimize+ $stage $options
    if ($LASTEXITCODE -ne 0) { throw "The $what build failed." }
}

# The icon: a lens on a rounded black tile, drawn at each size Windows uses.
$icon = "$src\deskside.ico"
if (-not (Test-Path $icon)) {
    Add-Type -AssemblyName System.Drawing
    $images = foreach ($n in 256, 64, 48, 32, 24, 16) {
        $b = New-Object Drawing.Bitmap $n, $n; $g = [Drawing.Graphics]::FromImage($b); $g.SmoothingMode = 'AntiAlias'; $s = $n / 256.0
        $r = 112 * $s; $e = $n - 8 * $s - $r; $o = 8 * $s
        $tile = New-Object Drawing.Drawing2D.GraphicsPath
        $tile.AddArc($o, $o, $r, $r, 180, 90); $tile.AddArc($e, $o, $r, $r, 270, 90); $tile.AddArc($e, $e, $r, $r, 0, 90); $tile.AddArc($o, $e, $r, $r, 90, 90); $tile.CloseFigure()
        $fill = { param($hex, $x, $y, $d) $brush = New-Object Drawing.SolidBrush ([Drawing.ColorTranslator]::FromHtml($hex)); $g.FillEllipse($brush, [float]($x * $s), [float]($y * $s), [float]($d * $s), [float]($d * $s)) }
        $g.FillPath((New-Object Drawing.SolidBrush ([Drawing.ColorTranslator]::FromHtml('#08090B'))), $tile)
        & $fill '#F4F6F8' 52 52 152; & $fill '#08090B' 76 76 104; & $fill '#6FB7FF' 100 100 56; & $fill '#F4F6F8' 108 104 22
        $m = New-Object IO.MemoryStream; $b.Save($m, [Drawing.Imaging.ImageFormat]::Png); , @($n, $m.ToArray())
    }
    $w = New-Object IO.BinaryWriter ([IO.File]::Create($icon))
    $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$images.Count); $at = 6 + 16 * $images.Count
    foreach ($i in $images) { $d = [byte]($i[0] % 256); $w.Write($d); $w.Write($d); $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([int]$i[1].Length); $w.Write([int]$at); $at += $i[1].Length }
    foreach ($i in $images) { $w.Write([byte[]]$i[1]) }
    $w.Close()
}

Invoke-Compiler 'camera' @('/target:library', '/platform:anycpu', '/unsafe', "/out:$PSScriptRoot\DesksideCamera2.dll", "/reference:$net\System.Drawing.dll", "$src\camera\*.cs", "$src\FramePipe.cs", "$src\Scaler.cs")
# Apps keep a loaded camera by the name it was built with, so change this number whenever the camera changes. The file keeps its name.
Move-Item -Force "$PSScriptRoot\DesksideCamera2.dll" "$PSScriptRoot\DesksideCamera.dll"
# What runs the face model is part of Windows; these files describe it to the compiler.
$windows = ('AI', 'Media', 'Graphics', 'Foundation', 'Storage' | ForEach-Object { "/reference:$env:WINDIR\System32\WinMetadata\Windows.$_.winmd" }) + "/reference:$net\System.Runtime.dll" + "/reference:$net\System.Runtime.InteropServices.WindowsRuntime.dll"
# GitHub writes what changed here, so the app can show it without a connection.
$notes = if (Test-Path "$src\Notes.md") { "/resource:$src\Notes.md,Notes.md" }
Invoke-Compiler 'app' (@('/target:winexe', '/platform:x64', '/unsafe', "/win32icon:$icon", "/out:$PSScriptRoot\Deskside.exe", "/resource:$src\Theme.xaml,Theme.xaml", "/resource:$src\face\yunet.onnx,yunet.onnx", "/resource:$src\face\yunet-near.onnx,yunet-near.onnx", "/resource:$src\person\person.onnx,person.onnx", "/resource:$src\person\person-light.onnx,person-light.onnx", "/resource:$src\hand\palm.onnx,palm.onnx", "/resource:$src\hand\hand.onnx,hand.onnx") + $refs + $windows + $notes + "$src\*.cs")
New-Item -ItemType Directory -Force "$PSScriptRoot\dist" | Out-Null
Invoke-Compiler 'installer' (@('/target:winexe', '/platform:x64', "/win32icon:$icon", "/out:$setup", "/resource:$src\Theme.xaml,Theme.xaml",
    "/resource:$PSScriptRoot\Deskside.exe,Deskside.exe", "/resource:$PSScriptRoot\DesksideCamera.dll,DesksideCamera.dll") + $refs + "$src\setup\*.cs" + "$src\Look.cs" + "$src\CameraSetup.cs" + "$src\FramePipe.cs" + "$src\Running.cs")
"Built $setup"
